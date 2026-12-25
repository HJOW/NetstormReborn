#!/usr/bin/env python3
"""cpppj 한 창과 dotnetpj 한 창을 같은 LAN 대기실에 넣어 모드 확인·전투·재접속을 검사한다.

예: python tools/cpp_dn_lan_mods.py --output extracted/cpp-dn-mods --case all
실제 창 두 개를 실행하므로 AGENTS.md의 실행 허용 범위에서만 쓴다. 전용 사용자 폴더를 새로 만들고 설치 자산은 바꾸지 않는다.
런타임 불일치 검사만 DN 개발 빌드의 modding/v0/mod-api.js 끝에 주석을 붙였다가 되돌린다.
2026-12-25 DN 2.459(MOD-5b5)에서 추가했다.
"""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import time

from build_mod_lan_probe import load_probe_fixture, normalize_package
from cpp_lan_opponent import (Peer, battle_ready, fields, mod_probe_events, mod_probe_selected, mod_report_json, player_identity,
                              prepare_mod_probe_user, reconnect_checkpoint_ready)

ROOT = Path(__file__).resolve().parents[1]  # 저장소 루트다.
CPP = ROOT / "cpppj/build/bin/Release/Netstorm.exe"  # cpppj 개발 빌드다.
DN = Path(os.environ.get("CPP_DN_EXE") or ROOT / "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe")  # dotnetpj 개발 빌드다. CPP_DN_EXE로 배포 압축 해제본을 고른다.
LOBBY, CPP_PORT, DN_PORT = 16820, 16823, 16825  # 대기실과 두 게임의 서로 다른 포트다.


def variant(package, **manifest):
    """검사 패키지의 manifest 일부나 본문을 바꾼 정규화 사본을 만든다. body를 주면 원문 끝에 주석을 붙인다."""
    body = manifest.pop("body", None)
    copy = json.loads(json.dumps(package))
    copy["manifest"].update(manifest)
    if body:
        copy["modules"]["main.js"] += "// " + body + "\n"
    normalized = normalize_package(copy)
    return normalized, json.loads(normalized)


class DnPeer:
    """실제 dotnetpj 한 개를 --ui-follow 입력 파일로 조작한다. 화면과 로그만 읽고 게임 상태를 주입하지 않는다."""

    def __init__(self, output, name, probe=None, user=None, port=DN_PORT):
        """새 사용자 폴더 또는 이전 폴더로 시작한다."""
        self.output = output / name  # 이 실행의 화면·출력 폴더다.
        self.output.mkdir()
        self.user = user or self.output / "user"  # 재시작은 이전 저장을 그대로 읽는다.
        if user is None and probe is not None:
            prepare_mod_probe_user(self.user, probe)
        self.follow = self.output / "follow.txt"  # 게임이 계속 읽는 입력 파일이다.
        self.follow.write_text("", encoding="utf8")
        settings = f"passedDiags=1;WelcomeGiven=1;tellTips=0;currentLanguage=english;gameServerPort={port};lanLobbyPort={LOBBY};lanServerAddress=127.0.0.1"
        if user is not None:
            settings += ";startupStateCheck=1"
        self.log = (self.output / "stdout.log").open("wb")  # 원문 진단 출력이다.
        self.process = subprocess.Popen([str(DN), "--window", "--width", "800", "--height", "600", "--mute-audio", "--ui-follow", str(self.follow), "--set", settings],
                                        stdout=self.log, stderr=subprocess.STDOUT, cwd=DN.parent, env=dict(os.environ, NETSTORM_USER_DATA=str(self.user)))
        time.sleep(13)

    def send(self, *lines):
        """입력 줄을 덧붙인다."""
        with self.follow.open("a", encoding="utf8", newline="\n") as file:
            file.write("".join(line + "\n" for line in lines))

    def shot(self, name):
        """현재 화면을 PNG로 남긴다."""
        from PIL import Image
        path = self.output / (name + ".bmp")
        self.send(f"1\tsnapshot\t{path}")
        self.until(path.exists, name + " 화면", 20)
        time.sleep(0.4)
        Image.open(path).convert("RGB").save(path.with_suffix(".png"))
        path.unlink()

    def until(self, predicate, description, seconds=30):
        """조건이 맞을 때까지 기다린다. 게임이 끝났으면 바로 실패한다."""
        deadline = time.monotonic() + seconds
        while time.monotonic() < deadline:  # 로그·파일처럼 밖에서 보이는 결과만 본다.
            if predicate():
                return
            if self.process.poll() is not None:
                raise RuntimeError(f"DN 종료 {self.process.returncode}: {description}")
            time.sleep(0.25)
        raise TimeoutError("DN: " + description)

    def lobby(self, host):
        """메인 메뉴에서 이름을 넣고 LAN 대기실을 열거나 참가한다."""
        self.send("5\tesc", "30\tesc")
        time.sleep(3)
        self.send("5\tclick\tscreen:362,264")
        time.sleep(3)
        self.send("5\ttext\tDnPlayer", "20\tclick\tscreen:370,335", "40\tclick\tscreen:40,579")
        time.sleep(4)
        self.send("5\tclick\t#row:" + ("0" if host else "1"))
        time.sleep(4)

    def text(self):
        """모든 로그를 이어 읽는다."""
        return "".join(path.read_text(encoding="utf-8-sig", errors="replace") for path in sorted((self.user / "logs").glob("*.log")))

    def starts(self):
        """모드의 시작 사건이다."""
        return [event for event in mod_probe_events(self) if event["event"] == "sessionStart"]

    def close(self):
        """정상 종료를 먼저 청하고, 안 되면 이 도구가 띄운 프로세스만 끝낸다."""
        if self.process.poll() is None:
            self.send("3\tquit")
            try:
                self.process.wait(timeout=25)
            except subprocess.TimeoutExpired:
                self.process.kill()
                self.process.wait()
        self.log.close()
        return self.process.returncode


def cpp_peer(output, role, probe, user=None):
    """cpppj 한 개를 띄운다."""
    name = role if user is None else "restarted"
    peer = Peer(CPP, ROOT / "assets/game-data", output, name, LOBBY, CPP_PORT, trace=True, resume_user=user, mod_probe=probe)
    return peer


def enter(output, dn_host, cpp_probe, dn_probe, refused=False):
    """두 게임을 같은 대기실에 넣고, 거부 검사가 아니면 전투까지 시작한다."""
    cpp = dn = None
    try:
        if dn_host:
            dn = DnPeer(output, "dn", dn_probe)
            dn.lobby(True)
            cpp = cpp_peer(output, "bot", cpp_probe)
            cpp.prepare()
        else:
            cpp = cpp_peer(output, "host", cpp_probe)
            cpp.prepare()
            dn = DnPeer(output, "dn", dn_probe)
            dn.lobby(False)
        if refused:
            return cpp, dn
        cpp.wait(lambda text: "DnPlayer" in text, "DN이 보이는 대기실 명단")
        dn.shot("lobby")
        if dn_host:
            dn.send("5\tclick\tStart Battle")
        else:
            cpp.action("click", "Start Battle", 10)
        cpp.wait(battle_ready, "전투 로그인", seconds=60)
        time.sleep(6)
        return cpp, dn
    except Exception:
        for peer in (cpp, dn):  # 띄운 것만 정리하고 실패를 그대로 올린다.
            if peer is not None:
                try:
                    peer.shot("failure") if isinstance(peer, DnPeer) else peer.observe("failure")
                except Exception:
                    pass
                peer.close()
        raise


def same_mods(cpp, dn, owner, active):
    """두 게임의 모드가 같은 난수로 시작했는지, 모드가 없으면 실행 자체가 없는지 본다."""
    report = cpp.report()
    if not active:
        assert mod_report_json(report, "mod_lan") is None and not dn.starts(), "모드 없는 전투에서 모드가 실행됨"
        return None
    report = cpp.wait(lambda text: mod_probe_selected(text, owner), "cpppj 모드의 사제 선택", seconds=35)
    dn.until(lambda: any(event["event"] == "selection" for event in mod_probe_events(dn)), "DN 모드의 사제 선택", 35)
    ours = [event for event in mod_probe_events(cpp) if event["event"] == "sessionStart"][-1]
    theirs = dn.starts()[-1]
    assert ours["samples"] == theirs["samples"], (ours, theirs)
    assert {ours["localOwner"], theirs["localOwner"]} == {1, 2}
    battle = mod_report_json(report, "mod_lan")
    return dict(battleId=battle["battleId"], seed=battle["seed"], config=battle["configSha256"], samples=ours["samples"])


def remove_mod(dn):
    """전투 중인 DN의 상단 메뉴에서 모드를 지운다(800×600 화면의 Options 단추와 Manage Mods 행)."""
    dn.send("5\tesc", "30\tclick\tscreen:215,8")
    time.sleep(2)
    dn.send("5\tclick\tscreen:244,378", "30\tclick\t#row:0")
    time.sleep(2)
    dn.send("5\tclick\tRemove")
    time.sleep(1.5)
    dn.shot("remove-question")
    dn.send("5\tclick\tRemove", "30\tclick\tClose")
    time.sleep(1.5)
    dn.shot("removed")
    state = json.loads((dn.user / "Saves/mods.json").read_text(encoding="utf8"))
    assert state["mods"] == [] and not list((dn.user / "Mods").glob("*/manifest.json")), "모드 삭제가 저장되지 않음"


def play(output, dn_host, probe, takeover, manage=False):
    """전투 하나를 하고, 요청하면 주최자를 끊은 뒤 상대의 인수와 주최자의 재접속까지 본다. manage면 그 전에 DN의 모드를 지운다."""
    cpp, dn = enter(output, dn_host, probe, probe)
    peers = [cpp, dn]
    result = {}
    try:
        owner = 2 if dn_host else 1  # cpppj의 참가자 번호다.
        result["battle"] = same_mods(cpp, dn, owner, probe is not None)
        cpp.observe("battle")
        dn.shot("battle")
        if manage:
            remove_mod(dn)
        if takeover:
            state = dn.user / "Saves/!state.dat"
            dn.until(lambda: state.exists() and state.stat().st_size == 976, "DN 정기 저장", 60)
            time.sleep(12)
            assert reconnect_checkpoint_ready(cpp), "cpppj 정기 저장 없음"
            before = len(dn.starts())
            if dn_host:
                dn.process.kill()
                dn.process.wait()
                dn.log.close()
                peers.remove(dn)
                cpp.wait(lambda text: battle_ready(text) and fields(text, "raw_network_role") == [["1", "1"]], "cpppj 서버 인수", seconds=60)
                dn = DnPeer(output, "dn-restarted", user=dn.user)
                peers.append(dn)
                dn.shot("question")
                dn.send("5\tclick\tscreen:375,342")
            else:
                cpp.process.kill()
                cpp.process.wait()
                peers.remove(cpp)
                time.sleep(15)
                assert dn.process.poll() is None, "인수한 DN이 종료됨"
                cpp = cpp_peer(output, "host", None, user=cpp.user)
                peers.append(cpp)
                cpp.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="cpp-dn-mods", version="1")))
                cpp.wait(lambda text: any("Attempt to reconnect?" in row[-1] for row in fields(text, "raw_html_body")), "재접속 질문")
                cpp.action("click", "Yes", 10)
            cpp.wait(lambda text: battle_ready(text) and all(row["flags"] == 0x43 for row in player_identity(text)), "두 참가자의 재접속", seconds=60)
            time.sleep(5)
            report = cpp.observe("after-resume")
            dn.shot("after-resume")
            assert dn.process.poll() is None, "재접속 뒤 DN 종료"
            result["identity"] = player_identity(report)
            if probe is not None:
                assert dn.starts()[-1]["samples"] == result["battle"]["samples"], "재접속 뒤 난수가 처음 값과 다름"
                assert mod_report_json(report, "mod_lan")["seed"] == result["battle"]["seed"]
                result["dnStarts"] = [before, len(dn.starts())]
        return result
    finally:
        result["exit"] = [peer.close() if isinstance(peer, DnPeer) else (peer.close(), peer.exit_code)[1] for peer in reversed(peers)]


def refuse(output, dn_host, cpp_probe, dn_probe, cause):
    """모드가 다른 참가자가 대기실에서 거부되고 두 게임이 모두 살아 있는지 본다."""
    cpp, dn = enter(output, dn_host, cpp_probe, dn_probe, refused=True)
    try:
        time.sleep(3)
        report = cpp.observe("refused")
        dn.shot("refused")
        assert dn.process.poll() is None and cpp.process.poll() is None, "거부 뒤 게임 종료"
        names = ("DnPlayer" if not dn_host else "LocalHost") in report
        assert not names or dn_host, "거부된 참가자가 명단에 남음"
        code = re.search(r"mod(List|Version|Content|Runtime)Mismatch[^\t ]*", "\n".join(line for line in report.splitlines() if line.startswith("raw_html_body")))
        assert code and code[0].startswith("mod" + ("list" if cause == "none" else cause).capitalize()), f"cpppj 화면의 원인: {code and code[0]}"
        return dict(cppText=code[0])
    finally:
        print([dn.close(), cpp.close()], flush=True)


def main():
    """고른 경우를 차례로 돌리고 result.json에 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--case", default="all", help="쉼표로 나눈 경우 이름 또는 all")
    args = parser.parse_args()
    normalized, package = load_probe_fixture()
    probe = (normalized, package)
    cases = {}  # 이름 → 실행 함수다.
    for dn_host in (False, True):  # 두 방향을 모두 만든다.
        side = "dn-host" if dn_host else "cpp-host"
        cases[side + "-mods"] = lambda out, h=dn_host: play(out, h, probe, True)
        cases[side + "-off"] = lambda out, h=dn_host: play(out, h, None, True)
        for cause, other in (("list", variant(package, id="lan.other-probe")), ("version", variant(package, version="1.0.1")),
                             ("content", variant(package, body="다른 내용")), ("runtime", probe), ("none", None)):  # 네 불일치와 상대의 모드 없음이다.
            cases[f"{side}-refuse-{cause}"] = lambda out, h=dn_host, c=cause, o=other: refuse(out, h, probe, o, c)
    cases["dn-host-manage"] = lambda out: play(out, True, probe, True, manage=True)  # 지운 모드도 저장한 전투에서는 그대로 쓴다.
    chosen = list(cases) if args.case == "all" else args.case.split(",")
    args.output = args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=False)
    results = {}
    api = DN.parent / "modding/v0/mod-api.js"  # 런타임 불일치에서만 잠시 바꾼다.
    for name in chosen:  # 창 두 개씩 차례로만 띄운다.
        folder = args.output / name
        folder.mkdir()
        original = api.read_bytes()
        try:
            if name.endswith("refuse-runtime"):
                api.write_bytes(original + b"\n// runtime mismatch probe\n")
            results[name] = dict(ok=True, **cases[name](folder))
        except Exception as error:  # 한 경우의 실패로 나머지를 건너뛰지 않는다.
            results[name] = dict(ok=False, error=repr(error)[:600])
        finally:
            api.write_bytes(original)
        print(name, json.dumps(results[name], ensure_ascii=False), flush=True)
        (args.output / "result.json").write_text(json.dumps(results, ensure_ascii=False, indent=1), encoding="utf8")
    return 0 if all(row["ok"] for row in results.values()) else 1


if __name__ == "__main__":
    raise SystemExit(main())
