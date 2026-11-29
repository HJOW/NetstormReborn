#!/usr/bin/env python3
"""A의 실제 정상 checkpoint를 다른 구성의 B 전투에 복구하여 게임 TCP 거부를 검사한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import time

from build_mod_lan_probe import load_probe_fixture
from cpp_lan_opponent import (Peer, battle_ready, check_mod_probe, check_network_options,
    compare_recovery_worlds, fields, mod_probe_config, mod_probe_running, player_identity,
    reconnect_checkpoint_ready, shared_world)
from cpp_mod_mismatch_lobby import body, rejected
from bridge_recovery_evidence import BridgeEvidenceError
from mod_mismatch_cases import KINDS, prepare_case
from packet_execution_evidence import prove_rejected_attempt, prove_retained_attempt, read_execution


def checkpoint(user):
    """정상 종료한 프로세스의 Native/별도 원문 기록을 읽고 digest만 반환한다."""
    result = {}  # 원본 두 파일을 수정하지 않고 지문만 보관한다.
    for name in ("!state.dat", "!state.dat.lan"):  # 두 파일을 함께 복사/검증해야 같은 실제 세대다.
        image = (user / "Saves" / name).read_bytes()
        if name == "!state.dat" and (len(image) != 976 or int.from_bytes(image[:4], "little") != 0xA004E or int.from_bytes(image[972:976], "little") != 0):
            raise AssertionError("실제 복구 가능한 Native976B가 아닙니다")
        if name.endswith(".lan") and (len(image) < 12 or image[:8] != b"NSLREC01" or int.from_bytes(image[8:12], "little") != 1):
            raise AssertionError("정상 원문 기록의 NSLREC01/v1 파일이 아닙니다")
        result[name] = dict(bytes=len(image), sha256=hashlib.sha256(image).hexdigest())
    return result


def start_pair(args, output, exe, probe, expected, peers):
    """같은 실제 패키지/실행 자산을 쓰는 새 host/bot을 일반 로비에서 시작한다."""
    created = []  # 호출자가 전체 프로세스의 종료 책임을 별도로 보유한다.
    for role in ("host", "bot"):  # 실제 일반 대기실의 두 역할만 준비한다.
        peer = Peer(exe, args.game, output, role, args.lobby_port, args.game_port if role == "host" else args.peer_game_port, mod_probe=probe)
        peers.append(peer)
        created.append(peer)
        peer.prepare()
    for peer in created:  # 실제 명단에 두 사용자가 도착하기 전에는 Start를 누르지 않는다.
        peer.wait(lambda report: "LocalHost" in body(report) and "OpponentBot" in body(report), "실제 두 참가자 로비")
        peer.observe("roster")
    created[0].action("click", "Start Battle", 10)
    for peer in created:  # Native 로그인/PlayerKnown과 실제 VM/p/RNG를 함께 확인한다.
        peer.wait(battle_ready, "일반 전투 로그인14/PlayerKnown", seconds=60)
        peer.observe("battle")
    verified = check_mod_probe(created, expected)
    snapshots = [peer.observe("initial-verified") for peer in created]
    identities = [player_identity(report) for report in snapshots]
    required = [dict(owner=1, subscriber=0x610001, name="LocalHost", flags=0x43), dict(owner=2, subscriber=0x610002, name="OpponentBot", flags=0x43)]  # 실제 두 새 Fort의 정확한 ID/이름을 대조한다.
    if identities != [required, required] or fields(snapshots[0], "world") != fields(snapshots[1], "world") or fields(snapshots[0], "raw_sp")[0][1:] != fields(snapshots[1], "raw_sp")[0][1:]:
        raise AssertionError("실제 초기 두 참가자/월드/SP 불일치")
    return created, verified


def disconnect_saved(host, previous, expected):
    """실제 정기976B 저장을 기다려 정상 종료하고 host의 연결 비트 해제까지 확인한다."""
    previous.wait(lambda report: battle_ready(report) and reconnect_checkpoint_ready(previous), "원래 정기 복구 가능 저장", seconds=30)
    before = previous.observe("checkpoint-before-close")
    if not mod_probe_running(before, 2, expected):
        raise AssertionError("정상 종료 직전 실제 VM/고정 구성/seed 불일치")
    previous.close()
    if previous.exit_code != 0:
        raise AssertionError("기존 ID 참가자가 정상 종료하지 않았습니다")
    host.wait(lambda report: any(row["owner"] == 2 and not (row["flags"] & 1) for row in player_identity(report)), "기존 owner2 연결 비트 해제", seconds=45)
    return checkpoint(previous.user)


def resume_prompt(args, output, role, exe, user, probe, peers):
    """같은 격리 저장을 새 프로세스가 읽고 실제 시작 복구 안내를 표시하도록 기다린다."""
    peer = Peer(exe, args.game, output, role, args.lobby_port, args.peer_game_port, trace=True, resume_user=user, mod_probe=probe)
    peers.append(peer)
    peer.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="mod-mismatch-recovery", version="1")))
    peer.wait(lambda report: "Attempt to reconnect?" in body(report), "실제 저장의 시작 복구 질문", seconds=30)
    before = peer.observe("resume-prompt")
    data = read_execution(before)
    if data["count"] or any(data[key] for key in ("guestCreateEntered", "guestRegisterEntered", "guestStartEntered")):
        raise AssertionError("Yes 전 새 프로세스가 TCP/guest를 먼저 시작했습니다")
    return peer, before


def close_owned(peers, result):
    """이 호출이 만든 자식만 정상 종료하고 실제 종료 코드를 기록한다."""
    for peer in reversed(peers):  # 이미 정상 종료한 checkpoint 소유자는 다시 조작하지 않는다.
        try:
            if peer.exit_code is None:
                peer.close()
        except Exception as error:
            result["passed"] = False
            result.setdefault("shutdownErrors", []).append(dict(role=peer.role, error=repr(error)))
        result["peers"].append(dict(role=peer.role, exitCode=peer.exit_code))
    if any(row["exitCode"] != 0 for row in result["peers"]):
        result["passed"] = False


def make_source(args):
    """실제 A 두 참가자의 정상 저장을 만들고 두 프로세스를 종료해 불변 원문을 남긴다."""
    output = args.output / "source"
    output.mkdir(exist_ok=False)
    probe = load_probe_fixture()
    config = mod_probe_config(args.exe, probe[0])
    peers = []  # 소스 전투가 실패해도 자기 프로세스를 모두 반납한다.
    result = dict(passed=False, peers=[], exeSha256=hashlib.sha256(args.exe.read_bytes()).hexdigest(), config=config,
                  ports=dict(lobby=args.lobby_port, game=args.game_port, peer=args.peer_game_port))  # 재사용도 같은 실제 경로를 가리켜야 한다.
    try:
        (host, bot), expected = start_pair(args, output, args.exe, probe, config, peers)
        result.update(checkpoint=disconnect_saved(host, bot, expected), modProbe=expected, user=str(bot.user), passed=True)
    except Exception as error:
        result["error"] = repr(error)
    finally:
        close_owned(peers, result)
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    if not result["passed"]:
        raise AssertionError("정상 A checkpoint 생성 실패: " + repr(result.get("error")))
    return output, result


def load_source(args):
    """지정한 이전 실제 A 결과는 파일 지문/현재 EXE/고정 구성까지 다시 대조한다."""
    if args.source_checkpoint is None:
        return make_source(args)
    path = args.source_checkpoint.resolve(strict=True)
    source = json.loads((path / "result.json").read_text(encoding="utf8"))
    if (not source["passed"] or source["exeSha256"] != hashlib.sha256(args.exe.read_bytes()).hexdigest()
            or source["checkpoint"] != checkpoint(Path(source["user"]))
            or source["ports"] != dict(lobby=args.lobby_port, game=args.game_port, peer=args.peer_game_port)
            or source["config"] != mod_probe_config(args.exe, load_probe_fixture()[0])):
        raise AssertionError("이전 실제 A checkpoint의 파일/제품/구성이 달라졌습니다")
    return path, source


def restore_matching(args, output, host, old, exe, probe, expected, peers):
    """B의 원래 기존 ID를 정상 복구하고 엄격 공유 월드/SP·같은 VM/seed를 대조한다."""
    peer, before = resume_prompt(args, output, "recovered", exe, old.user, probe, peers)
    peer.action("click", "Yes", 10)
    peer.wait(battle_ready, "B 기존 owner2의 실제 정상 복구", seconds=60)
    peer.wait(lambda report: mod_probe_running(report, 2, expected), "B의 원래 고정 원문/seed와 새 VM", seconds=30)
    deadline = time.monotonic() + 30  # 원본 전체 동기화가 끝날 때까지 실제 프레임만 진행한다.
    while time.monotonic() < deadline:  # 일반 애니메이션 외 기존 공유 필드를 엄격 비교한다.
        reports = host.report(), peer.report()
        try:
            compare_recovery_worlds(*reports)
            if fields(reports[0], "raw_sp")[0][1:] == fields(reports[1], "raw_sp")[0][1:]:
                break
        except BridgeEvidenceError:
            pass  # 최종 관측에서 다시 같은 엄격 증명을 요구한다.
        peer.call("netstorm_wait_frames", frames=30)
    final = [side.observe("normal-recovered") for side in (host, peer)]
    compare_recovery_worlds(*final)
    identities = [player_identity(report) for report in final]
    required = [dict(owner=1, subscriber=0x610001, name="LocalHost", flags=0x43), dict(owner=2, subscriber=0x610002, name="OpponentBot", flags=0x43)]  # A와 B의 ID가 같더라도 구성/전투 사본은 별개다.
    if (identities != [required, required]
            or fields(final[1], "raw_session")[0][0] != "2" or fields(final[0], "raw_sp")[0][1:] != fields(final[1], "raw_sp")[0][1:]):
        raise AssertionError("B 정상 기존 ID 복구의 참가자/owner2/SP 불일치")
    for owner, report in enumerate(final, 1):  # host의 기존 VM과 새 owner2 VM이 최초 B 합의를 유지해야 한다.
        if not mod_probe_running(report, owner, expected):
            raise AssertionError("B 정상 복구 뒤 최초 VM/구성/seed 유지 실패")
    state = read_execution(final[1])
    if any(state[key] != 1 for key in ("guestCreateEntered", "guestRegisterEntered", "guestStartEntered")):
        raise AssertionError("B 복구 VM의 생성/등록/시작이 정확히 한 번이 아닙니다")
    world = shared_world(final[0])
    return peer, final, dict(identity=identities[0], sp=fields(final[0], "raw_sp")[0][1:], sharedObjects=len(world[0]), localDerivedObjects=sum(world[1].values()),
                             networkOptions=[check_network_options(side, report, args.game_port) for side, report in zip((host, peer), final)], modProbe=expected)


def run_case(args, source, kind):
    """살아 있는 B에서 A를 거부한 뒤 같은 B 원래 참가자의 복구까지 검사한다."""
    output = args.output / kind
    output.mkdir(exist_ok=False)
    a, b, exe, fixture = prepare_case(args.exe, output, kind)
    peers = []  # 정상 B 두 명/외래 A/정상 복구 B의 네 실제 프로세스다.
    result = dict(passed=False, kind=kind, fixture=fixture, peers=[])
    try:
        (host, old), expected = start_pair(args, output, exe, b, fixture["b"], peers)
        if expected["battleId"] == source["modProbe"]["battleId"]:
            raise AssertionError("A와 B가 독립 실제 전투 ID를 만들지 못했습니다")
        result["bCheckpoint"] = disconnect_saved(host, old, expected)
        user = output / "foreign-user"  # 새 복사본만 원래 A와 같은 현재 설정/파일로 시작한다.
        shutil.copytree(Path(source["user"]), user)
        if checkpoint(user) != source["checkpoint"]:
            raise AssertionError("외래 복구 전 A의 실제 Native/원문 사본이 달라졌습니다")
        result["aCheckpoint"] = checkpoint(user)
        foreign, before_foreign = resume_prompt(args, output, "foreign", args.exe, user, a, peers)
        host.wait(lambda report: mod_probe_running(report, 1, expected), "기존 B host의 VM 유지")
        before_host = host.observe("before-foreign")
        foreign.action("click", "Yes", 10)
        code, mid = fixture["code"], ("" if kind == "runtime" else b[1]["manifest"]["id"])
        foreign.wait(lambda report: rejected(report, code), "실제 외래 A 복구의 구성 거부", seconds=45)
        host.wait(lambda report: rejected(report, code), "B host의 실제 같은 구성 거부", seconds=45)
        foreign.wait(lambda report: fields(report, "page") == [["mod-lan-error"]] and not fields(report, "world") and code in body(report), "거부 뒤 실제 World 정리와 최초 오류 창")
        before_count = read_execution(before_host)["count"]  # 최초 거부 뒤 생긴 자동 재접속도 최종 닫힘까지 함께 관측한다.
        host.wait(lambda report: all(node["closed"] for node in read_execution(report)["nodes"][before_count:]), "후속 미합의 TCP 닫힘", seconds=15)
        host_after, foreign_after = host.observe("foreign-rejected"), foreign.observe("rejected")
        h = prove_rejected_attempt(before_host, host_after, code, mid, "game", None, guest="unchanged", closed_followups=True)
        f = prove_rejected_attempt(before_foreign, foreign_after, code, mid, "game", None, closed_followups=True)
        if not any(node["incoming"] for node in h["nodes"]) or not any(not node["incoming"] for node in f["nodes"]):
            raise AssertionError("실제 B 수락/A 송신 방향의 거부가 없습니다")
        foreign.wait(lambda report: fields(report, "page") == [["mod-lan-error"]] and not fields(report, "world"), "거부 뒤 실제 World 정리와 오류 창")
        cleaned = foreign.observe("failure-cleaned")
        retained = prove_retained_attempt(f, cleaned)
        prove_rejected_attempt(before_foreign, cleaned, code, mid, "game", None, closed_followups=True)
        foreign.action("click", "Back", 12)
        foreign.wait(lambda report: code not in body(report), "오류 Back 뒤 실제 창 반납")
        dismissed = foreign.observe("failure-dismissed")
        prove_retained_attempt(f, dismissed)
        foreign.close()
        if foreign.exit_code != 0:
            raise AssertionError("거부한 외래 A가 정상 종료하지 않았습니다")
        _, final, control = restore_matching(args, output, host, old, exe, b, expected, peers)
        result.update(hostRejection=h, foreignRejection=f, retainedAfterCleanup=retained,
                      retainedAfterNormal=prove_retained_attempt(h, final[0]), positiveControl=control, passed=True)
        if checkpoint(Path(source["user"])) != source["checkpoint"]:
            raise AssertionError("원본 A의 실제 checkpoint를 변경했습니다")
    except Exception as error:
        result["passed"] = False
        result["error"] = repr(error)
        for peer in peers:  # 살아 있는 실제 실패 화면/장부만 보존한다.
            if peer.exit_code is not None:
                continue
            try:
                peer.observe("failure")
            except Exception as observed:
                result.setdefault("observationErrors", []).append(dict(role=peer.role, error=repr(observed)))
    finally:
        close_owned(peers, result)
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    return result


def main():
    """실제 source 생성 또는 검증된 이전 source를 사용해 새 출력에서 네 사례를 검사한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", required=True, type=Path)
    parser.add_argument("--game", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--source-checkpoint", type=Path, help="이 도구가 이전 실제 A에서 만든 source 폴더(읽기 전용 재사용)")
    parser.add_argument("--case", choices=KINDS + ("all",), nargs="+", default=["all"])
    parser.add_argument("--lobby-port", type=int, default=16800)
    parser.add_argument("--game-port", type=int, default=16799)
    parser.add_argument("--peer-game-port", type=int, default=16801)
    args = parser.parse_args()
    if len(set(args.case)) != len(args.case) or ("all" in args.case and len(args.case) != 1):
        parser.error("all은 단독으로, 각 개별 사례는 중복 없이 지정합니다")
    ports = (args.lobby_port, args.game_port, args.peer_game_port)  # 원래 source와 B도 동일한 호스트/로컬 포트를 사용한다.
    if any(port < 1 or port > 65535 for port in ports) or len(set(ports)) != 3:
        parser.error("로비/두 게임 포트는 서로 다른1..65535여야 합니다")
    args.exe, args.game, args.output = args.exe.resolve(strict=True), args.game.resolve(strict=True), args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=False)
    result = dict(passed=False, exeSha256=hashlib.sha256(args.exe.read_bytes()).hexdigest(), cases=[])
    source_path, source = load_source(args)
    result.update(sourcePath=str(source_path), source=source)
    for kind in (KINDS if args.case == ["all"] else args.case):  # 통과한 사례를 반복하지 않고 지정한 나머지도 독립 검사할 수 있다.
        try:
            case = run_case(args, source, kind)
        except Exception as error:
            case = dict(kind=kind, passed=False, error=repr(error), peers=[])
        result["cases"].append(case)
        (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(json.dumps(dict(kind=kind, passed=case["passed"], error=case.get("error")), ensure_ascii=False), flush=True)
    result["passed"] = all(case["passed"] for case in result["cases"])
    (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
