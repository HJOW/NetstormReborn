#!/usr/bin/env python3
"""두 실제 cpppj 클라이언트를 MCP로 조작하는 로컬 TCP/IP 상대 봇이다.

예: python tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe
    --game extracted/cpp-reset-all-1325/game --output extracted/lan-run
실제 창 두 개를 실행한다. AGENTS.md의 실행 허용 범위에서 사용한다.
전용 사용자 루트와 새 Fort를 쓰며 원본/설치 자산과 실제 사용자 저장소를 수정하지 않는다.
게임 프로토콜을 모방하거나 ACK/월드/참가자 상태를 주입하지 않는다.
--mod-probe는 Node.js의 실제 WB/Acorn 정적 검증기를 사용하며 실제 게임의 모드 입력을 검사한다.
"""
import argparse
import base64
from collections import Counter
import hashlib
import json
import os
from pathlib import Path
import queue
import re
import subprocess
import threading
import time

from build_mod_lan_probe import LOG_PREFIX, PROBE_ID, load_probe_fixture
from build_mod_lan_vectors import vector
from bridge_recovery_evidence import BridgeEvidenceError, prove_bridge_recovery


def prepare_mod_probe_user(user, probe):
    """새 격리 사용자에 WB가 검증한 기본/불일치용 단일 모듈 검사 패키지를 준비한다."""
    normalized, package = probe  # 실제 WB 출력 문자열과 그 값 사본이다.
    mod_id = package["manifest"]["id"]  # 단일 경로 성분만 허용하여 사용자 폴더 밖 파일을 만들지 않는다.
    if (type(mod_id) is not str or not re.fullmatch(r"[a-z0-9][a-z0-9._-]{0,63}", mod_id)
            or set(package["modules"]) != {"main.js"} or json.loads(normalized) != package):
        raise AssertionError("TCP 검사 패키지의 경로/모듈/정규화 사본 불일치")
    user.mkdir(exist_ok=False)  # 기존 사용자·재접속 저장소를 준비 단계에서 덮지 않는다.
    saves, installed = user / "Saves", user / "Mods" / mod_id  # 검증한 한 ID와 고정 main.js만 새 사용자 아래에 배치한다.
    saves.mkdir()
    installed.mkdir(parents=True)
    (installed / "manifest.json").write_text(json.dumps(package["manifest"], ensure_ascii=False), encoding="utf8", newline="\n")
    (installed / "main.js").write_text(package["modules"]["main.js"], encoding="utf8", newline="\n")
    state = dict(version=1, mods=[dict(package=normalized, enabled=True, lastError=None)])  # 네이티브 Store가 시작 때 원문/AST/파일을 다시 확인한다.
    (saves / "mods.json").write_text(json.dumps(state, ensure_ascii=False), encoding="utf8", newline="\n")


def mod_runtime_assets(exe):
    """실제 제품과 같은 배포 경로/개발 fallback의 신뢰 자산 디렉토리만 찾는다."""
    directory = exe.parent  # 현재 제품의 신뢰 자산 기준이며 --game/사용자 Mods와 다르다.
    assets = directory / "modding" / "v0"
    if not (assets / "mod-api.js").exists():
        project = directory.parent.parent.parent  # 제품 개발 빌드에만 허용된 기존 fallback이다.
        if project.name != "cpppj" or directory.parent.name != "bin" or directory.parent.parent.name != "build":
            raise RuntimeError("실제 Netstorm.exe 옆 모드 실행 자료가 없습니다")
        assets = project / "assets" / "modding" / "v0"
    return assets


def mod_probe_config(exe, normalized):
    """실제 EXE와 같은 신뢰 자산을 읽고 독립 Python 구성 벡터로 예상 해시를 구한다."""
    assets = mod_runtime_assets(exe)
    contract = json.loads((Path(__file__).resolve().parents[1] / "shared/modding/lan-v1/contract.json").read_text(encoding="utf8"))
    return vector("actual-tcp-probe", [normalized], (assets / "mod-api.js").read_bytes().decode("utf8"),
                  (assets / "mod-math.js").read_bytes().decode("utf8"), contract)


def mod_probe_samples(seed, mod_id=PROBE_ID):
    """공통 FNV-1a/xorshift32를 독립 계산하여 로그 표본이 고정 초기 seed에서 왔는지 검사한다."""
    state = 2166136261  # 공통 모드 ID/십진 seed 해시의 초기값이다.
    for byte in f"{seed}\n{mod_id}".encode("utf8"):  # 공개 API와 같은 실제 검사 ID/UTF-8 원문만 해시한다.
        state = ((state ^ byte) * 16777619) & 0xffffffff
    state = state or 0x6d2b79f5
    samples = []  # sessionStart가 실제로 소비하는 첫 세 난수 값이다.
    for _ in range(3):  # 게임 RNG를 읽거나 진행하지 않는 별도 순수 계산이다.
        state = (state ^ (state << 13)) & 0xffffffff
        state = (state ^ (state >> 17)) & 0xffffffff
        state = (state ^ (state << 5)) & 0xffffffff
        samples.append(state % 2147483647)
    return samples


class Peer:
    """실제 Netstorm.exe 한 개와 제한 시간이 있는 MCP 입출력을 소유한다."""

    def __init__(self, exe, game, output, role, lobby_port, game_port, trace=False, resume_user=None, mod_probe=None, simulconnect=None, mission=None):
        """새 사용자 또는 지정한 이전 격리 저장소로 시작하고 관측 파일을 역할별로 보존한다."""
        self.output = output / role  # 이 참가자의 관측·사용자 파일만 저장한다.
        self.output.mkdir()
        self.role = role  # 사람이 읽을 역할이며 게임 Player 번호를 대신하지 않는다.
        self.game_port = game_port  # 다른 참가자의 접속 대상과 구별한 이 프로세스의 로컬 게임 포트다.
        self.simulconnect = simulconnect  # None은 --set에 키를 넣지 않고 원본 setup.cfg 기본값을 읽게 한다.
        self.next_id = 0  # 현재 stdio 연결의 단조 증가 요청 번호다.
        self.replies = queue.Queue()  # 읽기 스레드가 받은 실제 응답 또는 EOF다.
        self.transcript = []  # 큰 이미지 본문을 제외한 도구/응답 요약이다.
        self.exit_code = None  # 최종 실제 프로세스 종료 코드다.
        self.user = resume_user or self.output / "user"  # 재시작은 이전 실제 Fort/복구 파일을 그대로 읽는다.
        self.mod_probe = mod_probe  # 새 사용자 준비에만 쓰고 재시작 저장소는 그대로 둔다.
        if mod_probe is not None and resume_user is None:
            prepare_mod_probe_user(self.user, mod_probe)
        settings = (f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;edgeScroll=0;"
                    f"SCREENW=1024;SCREENH=768;currentLanguage=english;"
                    f"lanServerAddress=127.0.0.1;"
                    f"lanLobbyPort={lobby_port};gameServerPort={game_port}")  # 표준 옵션으로 새 Fort·서로 다른 오프라인 등록ID·로컬 주소를 선택한다.
        if resume_user is None:
            settings += (f";registeredSubId={0x610001 if role == 'host' else 0x610002}"
                         f";lastMultiplayerFort=LanBot{role}")  # 최초 두 프로필에만 새 ID/이름을 지정한다.
        else:
            settings += ";startupStateCheck=1"  # 제품의 기존 시작 복구 안내를 켜며 저장 내용은 바꾸지 않는다.
        if trace:
            settings += ";tracelevel=29"  # 원문1d 결과 로그를 표준 필터 옵션으로 선택한다.
        if simulconnect is not None:
            settings += f";simulconnect={simulconnect}"  # 명시 선택만 덮어쓰며 원본 기본값 검사를 보존한다.
        command = [str(exe), "--run", str(game), "--mcp", "--window", "--no-audio", "--set", settings]  # 고정 시각/자동 전투 옵션을 사용하지 않는다.
        if mission is not None:
            command += ["--mission", mission]  # 배포 사본 검사는 같은 제품 CLI의 단일 미션 진입만 추가한다.
        self.stderr = (self.output / "stderr.log").open("wb")  # 게임 진단 stdout은 MCP가 stderr로 분리한다.
        self.process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                        stderr=self.stderr, env=dict(os.environ, NETSTORM_USER_DATA=str(self.user)),
                                        creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
        self.reader = threading.Thread(target=self._read, daemon=True)  # stdout의 큰 PNG 응답도 계속 비운다.
        self.reader.start()

    def _read(self):
        """한 줄 JSON-RPC를 대기열로 전달하며 종료도 즉시 알린다."""
        try:
            for line in self.process.stdout:  # 응답 하나마다 실제 JSON 경계를 유지한다.
                self.replies.put(json.loads(line))
        except Exception as error:
            self.replies.put(error)
        finally:
            self.replies.put(None)

    def request(self, method, params=None, timeout=30):
        """실제 응답의 ID/오류를 검사하고 정지한 자식을 무한 대기하지 않는다."""
        self.next_id += 1
        message = dict(jsonrpc="2.0", id=self.next_id, method=method)  # 현재 요청의 독립 봉투다.
        if params is not None:
            message["params"] = params
        self.process.stdin.write((json.dumps(message) + "\n").encode("utf8"))
        self.process.stdin.flush()
        reply = self.replies.get(timeout=timeout)  # OS 시계에 따른 제한이며 게임 시계를 변경하지 않는다.
        if isinstance(reply, Exception):
            raise reply
        if reply is None:
            raise RuntimeError(f"{self.role}: MCP EOF, process={self.process.poll()}")
        if reply.get("id") != self.next_id or "error" in reply:
            raise RuntimeError(reply)
        result = reply["result"]  # 프로토콜 성공과 도구의 isError를 별도로 검사한다.
        compact = dict(result)  # 이미지 바이트는 별도 PNG로만 보존한다.
        if "content" in result:
            compact["content"] = [{k: v for k, v in item.items() if k != "data"} for item in result["content"]]
        self.transcript.append(dict(request=message, result=compact, seconds=time.time()))
        if result.get("isError"):
            raise RuntimeError(result)
        return result

    def call(self, name, **arguments):
        """노출된 MCP 도구에만 요청을 전달한다."""
        return self.request("tools/call", dict(name=name, arguments=arguments))

    def action(self, operation, argument, frames=5):
        """같은 게임 입력 큐로 한 동작을 전달하고 프레임 완료를 기다린다."""
        return self.call("netstorm_input", actions=[dict(op=operation, arg=argument)], wait_frames=frames, screenshot=False)

    def report(self):
        """현재 실제 월드/로그인/화면의 읽기 전용 보고를 반환한다."""
        return self.call("netstorm_report")["content"][0]["text"]

    def observe(self, name):
        """같은 참가자의 보고와 실제 PNG를 파일로 보존한다."""
        text = self.report()  # 현재 원문 상태를 관측하며 성공값을 생성하지 않는다.
        (self.output / (name + ".tsv")).write_text(text, encoding="utf8")
        content = self.call("netstorm_screenshot")["content"]  # 화면은 런타임이 생성한 PNG를 그대로 저장한다.
        picture = next(item["data"] for item in content if item["type"] == "image")
        (self.output / (name + ".png")).write_bytes(base64.b64decode(picture))
        return text

    def wait(self, predicate, description, seconds=30):
        """실제 보고가 조건에 도달할 때까지 기다리며 실패 자료를 남긴다."""
        deadline = time.monotonic() + seconds  # 각 작업의 실제 제한 시간이다.
        while time.monotonic() < deadline:  # 두 게임 프로세스는 기다리는 동안에도 자연 진행한다.
            text = self.report()
            if predicate(text):
                return text
            self.call("netstorm_wait_frames", frames=6)
        self.observe("timeout")
        raise TimeoutError(f"{self.role}: {description}")

    def prepare(self):
        """일반 메뉴와 새 Fort/이름 입력을 실제 UI로 완료한다."""
        self.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="lan-opponent", version="1")))
        self.wait(lambda text: "phase\t0\n" in text, "메인 메뉴")
        self.action("click", "Multiplayer", 30)
        self.observe("name-prompt")
        self.action("text", "LocalHost" if self.role == "host" else "OpponentBot")
        self.action("click", "screen:480,420", 15)  # 1024×768 기본 이름 입력창의 실제 OK 버튼이다.
        self.observe("fort")
        self.action("click", "screen:40,746")  # 전용 옵션 돌 버튼은 라벨 조회 대상이 아니므로 실제 하단 Connect 좌표를 누른다.
        self.action("click", "Host Local Battle" if self.role == "host" else "Join Local Battle", 12)

    def close(self):
        """정상 종료를 우선하고 제한 시간 뒤 자기 자식만 정리한다."""
        try:
            if self.process.poll() is None:
                try:
                    self.call("netstorm_quit")
                except (OSError, RuntimeError):
                    self.process.wait(timeout=2)  # EOF와 프로세스 종료 통지 사이의 짧은 경합은 실제 종료 코드로 수집한다.
            self.exit_code = self.process.wait(timeout=15)
        finally:
            if self.process.poll() is None:
                self.process.kill()
                self.exit_code = self.process.wait(timeout=15)
            if self.exit_code is None:
                self.exit_code = self.process.poll()
            try:
                self.process.stdin.close()  # 오류 종료한 게임의 깨진 파이프도 Python 종료 전에 명시 반납한다.
            except OSError:
                pass  # 이미 결과에 보존한 실제 자식 종료 코드를 바꾸지 않는다.
            self.reader.join(timeout=1)
            self.process.stdout.close()
            self.stderr.close()
            (self.output / "mcp.json").write_text(json.dumps(self.transcript, ensure_ascii=False, indent=2), encoding="utf8")


def fields(report, key):
    """탭 보고의 지정 행을 원문 열 순서대로 읽는다."""
    return [line.split("\t")[1:] for line in report.splitlines() if line.startswith(key + "\t")]


def battle_ready(report):
    """실제 일반 로그인14와 로컬 PlayerKnown 비영을 함께 확인한다."""
    inputs, sessions = fields(report, "raw_input"), fields(report, "raw_session")  # 화면 단계와 구별한 실제 Session 관측이다.
    return (any(len(row) > 2 and row[2] == "14" for row in inputs)
            and any(len(row) > 1 and int(row[0]) in range(1, 9) and int(row[1]) != 0 for row in sessions))


def check_network_options(peer, report, host_port=None):
    """실제 simul/로컬 포트와 전투 진입 뒤 원문·TCP9의 호스트 접속 대상까지 확인한다."""
    expected_simul = 1 if peer.simulconnect is None else peer.simulconnect  # 미지정은 원본 setup.cfg의 기본1이 실제 반영돼야 한다.
    rows = fields(report, "raw_network_options")  # 원문 Simulconnect와 장기 GameServerPort의 읽기 전용 관측이다.
    if rows != [[str(expected_simul), str(peer.game_port)]]:
        raise AssertionError(f"{peer.role}: 실제 simul/로컬 게임 포트 불일치: {rows}")
    result = dict(role=peer.role, simulconnect=expected_simul, localGamePort=peer.game_port,
                  source="setup.cfg" if peer.simulconnect is None else "explicit")
    if host_port is not None:
        host = peer.role == "host"  # 최초 호스트의 zlocal 내부 접속에는 OS TCP9가 없다.
        expected_target = [str(host_port), "0" if host else str(host_port), "0.0.0.0" if host else "127.0.0.1"]
        target = fields(report, "raw_network_target")  # 실제 현재 State+7c와 공유 TCP9의 원문20BYTE 주소다.
        if target != [expected_target]:
            raise AssertionError(f"{peer.role}: 실제 원문/TCP 호스트 접속 대상 불일치: {target}")
        result.update(nativeTargetPort=int(target[0][0]), tcp9TargetPort=int(target[0][1]), tcp9Address=target[0][2])
    return result


def mod_report_json(report, key):
    """전체 MCP 보고의 한 줄 JSON 진단을 정확히 하나만 읽으며 성공값을 보충하지 않는다."""
    rows = fields(report, key)  # 네이티브 보고가 직접 만든 탭 열이다.
    if len(rows) != 1 or len(rows[0]) != 1:
        raise AssertionError(f"실제 MOD 보고 행 없음/중복/열 오류: {key}")
    return json.loads(rows[0][0])


def mod_probe_selected(report, owner):
    """실제 선택 SID의 사제 객체와 같은 프레임에 캐시한 공개 선택의 owner/HP를 대조한다."""
    diagnostic = mod_report_json(report, "mod_diag")
    battle = mod_report_json(report, "mod_lan")
    if not diagnostic or not battle or not battle["ready"] or diagnostic["active"] != 1:
        return False
    snapshot = diagnostic["snapshot"]  # 보고 조회 중 새 snapshot/RNG/VM을 만들지 않는 Runner 사본이다.
    if not snapshot or snapshot["state"]["localOwner"] != owner:
        return False
    selection = snapshot["selection"]  # 명령이 queued여도 실제 선택이 아직 없으면 기다린다.
    selected = fields(report, "selected")
    if not selection or selection["owner"] != owner or len(selected) != 1:
        return False
    objects = [row for row in fields(report, "object") if row[0] == selected[0][0]]  # 원문 선택 SID의 실제 객체 행만 고른다.
    return (len(objects) == 1 and objects[0][1].lower() == "priest" and int(objects[0][2]) == owner
            and int(objects[0][13]) == selection["health"])


def mod_probe_events(peer):
    """현재 격리 사용자 로그의 고정 모드 표식 뒤 JSON만 읽으며 stderr를 로그로 대신하지 않는다."""
    events = []  # 실제 ErrorLog가 파일로 쓴 고정 fixture 사건이다.
    for path in sorted((peer.user / "logs").glob("*.log")):  # 해당 참가자의 사용자 폴더 밖 로그는 읽지 않는다.
        for line in path.read_text(encoding="utf-8-sig").splitlines():  # UTF-8 BOM과 일반 줄 경계를 함께 처리한다.
            if LOG_PREFIX in line:
                events.append(json.loads(line.split(LOG_PREFIX, 1)[1]))
    return events


def check_mod_probe(peers, expected):
    """같은 실제 LAN 구성/seed와 독립 RNG 표본·기존 p FIFO의 사제 선택 효과를 검사한다."""
    reports = []  # 실제 두 참가자의 같은 관문 관측이며 전체 snapshot을 서로 동일하다고 가정하지 않는다.
    for owner, peer in enumerate(peers, 1):  # 기본 Host/Join이 확정한 원본 owner1/2를 확인한다.
        peer.wait(lambda text: mod_probe_selected(text, owner), "MOD p 입력 뒤 실제 소유 사제 선택", seconds=35)
        reports.append(peer.observe("mod-probe-selected"))
    diagnostics = [mod_report_json(report, "mod_diag") for report in reports]  # 순수 캐시 조회의 현재 실행 진단이다.
    battles = [mod_report_json(report, "mod_lan") for report in reports]  # 게임 TCP가 고정한 구성/seed 진단이다.
    identity = {(battle["battleId"], battle["configSha256"], battle["seed"]) for battle in battles}
    if len(identity) != 1:
        raise AssertionError("두 실제 LAN 모드 battleId/구성/초기 seed 불일치")
    evidence = []  # 현재 입력/사건/로그의 증거를 결과 JSON에도 보존한다.
    for owner, (peer, report, diagnostic, battle) in enumerate(zip(peers, reports, diagnostics, battles), 1):
        # 각 참가자의 실행이 처음 합의한 활성 원문/신뢰 자산으로 계속 동작하는지 확인한다.
        if (diagnostic["active"] != 1 or diagnostic["forcedOff"] or not diagnostic["sessionId"]
                or not battle["seedKnown"] or not battle["ready"] or battle["disposed"]
                or battle["failure"] or battle["faultedIds"] or battle["configSha256"] != expected["sha256"]
                or type(battle["seed"]) is not int or not 0 <= battle["seed"] <= 0xffffffff
                or diagnostic["seed"] != battle["seed"]):
            raise AssertionError(f"{peer.role}: 실제 모드 VM/고정 구성/seed/오류 상태 불일치")
        snapshot = diagnostic["snapshot"]  # 전체 공개 state는 localOwner/시각/선택이 참가자마다 다르다.
        if (snapshot["state"]["sessionId"] != diagnostic["sessionId"] or snapshot["state"]["mission"] != "LAN"
                or not mod_probe_selected(report, owner)):
            raise AssertionError(f"{peer.role}: 캐시 snapshot과 실제 사제 선택 불일치")
        events = mod_probe_events(peer)
        starts = [event for event in events if event["event"] == "sessionStart"]  # 실제 시작 경계를 구별한다.
        requests = [event for event in events if event["event"] == "request"]  # tick의 p 요청/재시도만 고른다.
        results = [result for event in events if event["event"] == "commandResult" for result in event["results"]]  # 각 사건의 실제 명령 결과를 순서대로 편다.
        selections = [event for event in events if event["event"] == "selection"]  # 큐 수용과 구별한 실제 선택 로그다.
        queued = [result for result in results if result["status"] == "queued"]  # 성공 수용은 정확히 한 번이어야 한다.
        # seed는 guest에 공개하지 않고 동일 초기값에서 나온 난수의 최초 세 표본을 독립 계산한다.
        if (len(starts) != 1 or starts[0]["sessionId"] != diagnostic["sessionId"]
                or starts[0]["localOwner"] != owner or starts[0]["samples"] != mod_probe_samples(battle["seed"], expected["identities"][0]["id"])
                or not requests or any(event["key"] != "p" for event in requests) or len(queued) != 1
                or len(results) != len(requests) or len(selections) != 1
                or selections[0]["localOwner"] != owner or selections[0]["selection"] != snapshot["selection"]):
            raise AssertionError(f"{peer.role}: 실제 모드 시작/RNG/입력 결과/선택 로그 불일치")
        if any(result["status"] != "queued" and (result["status"] != "rejected" or result["code"] != "inputBlocked") for result in results):
            raise AssertionError(f"{peer.role}: 초기 모달 차단 이외의 모드 입력 거부")
        evidence.append(dict(role=peer.role, localOwner=owner, sessionId=diagnostic["sessionId"],
                             selected=int(fields(report, "selected")[0][0]), selection=snapshot["selection"],
                             samples=starts[0]["samples"], attempts=len(requests), queued=queued[0]))
    return dict(battleId=battles[0]["battleId"], configSha256=battles[0]["configSha256"], seed=battles[0]["seed"],
                packages=expected["identities"], runtimeSha256=expected["runtimeSha256"], peers=evidence)


def player_identity(report):
    """실제180BYTE Player 기록에서 두 참가자의 ID·이름·참여/로그인/Ready 비트를 읽는다."""
    result = []  # 카메라·로컬 표시 비트와 구별한 두 공통 참가자 기록이다.
    for row in fields(report, "raw_player_record"):  # 일반 LAN의 실제 두 슬롯만 관측한다.
        if int(row[0]) not in (1, 2):
            continue
        record = bytes.fromhex(row[1])  # 보고서의 원문 바이트를 그대로 읽는다.
        result.append(dict(owner=int(row[0]), subscriber=int.from_bytes(record[44:48], "little"),
                           name=record[12:44].split(b"\0")[0].decode("ascii"), flags=int.from_bytes(record[80:84], "little") & 0x43))
    return result


def owned_objects(report, asset, owner=1):
    """실제 객체 보고에서 지정 자산/소유자의 현재 SID·좌표·HP만 선택한다."""
    return [dict(sid=int(row[0]), asset=row[1], owner=int(row[2]),
                 x=float(row[6]), y=float(row[7]), hp=int(row[13]))
            for row in fields(report, "object") if row[1].lower() == asset.lower() and (owner is None or int(row[2]) == owner)]


def select_legal_site(peer, expected_type, name):
    """현재 커서에 실제 마우스 이동을 보내고 원본 배치 허용을 통과한 화면 위치를 고른다."""
    candidates = [(600, 420), (560, 420), (560, 450), (600, 450), (450, 420), (500, 450),
                  (620, 380), (580, 360), (480, 380), (640, 460), (520, 440),
                  (720, 400), (700, 500), (500, 540), (640, 540), (440, 500), (580, 560)]  # 고정1024×768 화면의 자기 섬 주변 후보이며 성공값을 만들지 않는다.
    for x, y in candidates:  # 각 후보의 실제 Query/표시/소스 허용을 모두 읽은 뒤 선택한다.
        peer.action("pointer", f"0,{x},{y}", 8)
        rows = fields(peer.report(), "raw_cursor")
        if rows and rows[0][1] == "1" and rows[0][2] == str(expected_type) and rows[0][8:11] == ["1", "1", "1"]:
            peer.observe(name)
            return x, y
    peer.observe(name + "-rejected")
    raise AssertionError(f"TYPE{expected_type} 실제 허용 배치 위치를 찾지 못했습니다")


def open_priest_construct(peer, name):
    """이미 선택한 유닛의 정상 우클릭 해제를 구별해 실제 사제 Construct 메뉴를 연다."""
    before = peer.report()  # MOD 입력이 먼저 선택한 상태도 UI 보고에서만 관측한다.
    selected = fields(before, "selected")
    had_selection = bool(selected and int(selected[0][0]))
    peer.action("right", "world:priest", 10)
    report = peer.report()  # 첫 우클릭이 메뉴를 열었으면 추가 입력을 보내지 않는다.
    visible = lambda text: any(row[5] == "1" and row[6] == "Construct" for row in fields(text, "raw_menu_item"))  # 현재 실제 메뉴 행만 판정한다.
    if not visible(report) and had_selection and fields(report, "selected") == [["0"]]:
        peer.observe(name + "-cleared-selection")
        peer.action("right", "world:priest", 10)  # 선택 해제 이후의 별도 정상 우클릭으로만 메뉴를 연다.
        report = peer.report()
    if not visible(report):
        peer.observe(name + "-missing")
        raise AssertionError("실제 사제 Construct 메뉴가 열리지 않았습니다")
    peer.observe(name)


def produce_golem(peers):
    """실제 신전 건설과 생산 아이콘 입력으로 골렘 한 개를 배치하고 두 TCP 수신 결과를 대조한다."""
    host, bot = peers  # 호스트만 조작하며 상대는 실제 소켓으로 생산/배치 결과를 받는다.
    initial = host.observe("production-initial")
    if owned_objects(initial, "sunWalker"):
        raise AssertionError("새 Fort에 이미 골렘이 있어 신규 생산을 구별할 수 없습니다")
    open_priest_construct(host, "production-priest-menu")
    host.action("click", "Construct", 10)
    host.action("click", "Temple", 10)
    menu = host.observe("production-temple-menu")
    choices = [row for row in fields(menu, "raw_menu_item") if row[5] == "1" and "Wind" in row[6]]  # 현재 실제 보이는 신전 하위 메뉴에서만 항목을 고른다.
    if len(choices) != 1:
        raise AssertionError("실제 Wind 신전 메뉴 항목을 하나로 구별하지 못했습니다")
    choice = choices[0]  # 명령/인자는 보고된 실제 항목의 클릭 위치 조회에만 사용한다.
    host.action("click", f"menu-command:{int(choice[3]):x},{int(choice[4]):x}", 10)
    temple_site = select_legal_site(host, 123, "production-temple-preview")
    host.action("click", f"screen:{temple_site[0]},{temple_site[1]}", 120)
    for peer in peers:  # 완성된 실제 신전과 전송 수신 뒤에만 생산 아이콘을 사용한다.
        peer.wait(lambda text: any(row["hp"] == 5000 for row in owned_objects(text, "windVortex")), "실제 Wind 신전 완성", seconds=60)
    host.wait(lambda text: any(row[2] == "133" for row in fields(text, "raw_production_item")), "신전의 골렘 생산 아이콘", seconds=30)
    before = [peer.observe("production-before-unit") for peer in peers]  # 비용과 신규 SID 대조의 실제 시작 상태다.
    before_sp = [list(map(int, fields(text, "raw_sp")[0][1:])) for text in before]
    if before_sp[0] != before_sp[1] or before_sp[0][0] != 1500:
        raise AssertionError("신전 비용 차감 뒤 두 실제 SP가1500으로 일치하지 않습니다")
    host.action("click", "production:133", 10)  # 실제 아이콘의 불투명 픽셀을 클릭하며 생산/재고 경로를 우회하지 않는다.
    unit_site = select_legal_site(host, 133, "production-unit-preview")
    host.action("click", f"screen:{unit_site[0]},{unit_site[1]}", 120)
    for peer in peers:  # 새 객체가 양쪽 월드에 실제 등록될 때까지 자연 프레임을 기다린다.
        peer.wait(lambda text: bool(owned_objects(text, "sunWalker")), "실제 신규 골렘", seconds=30)
    after = [peer.observe("production-unit-settled") for peer in peers]
    units = [owned_objects(text, "sunWalker") for text in after]
    after_sp = [list(map(int, fields(text, "raw_sp")[0][1:])) for text in after]
    if len(units[0]) != 1 or units[0] != units[1] or units[0][0]["hp"] != 50:
        raise AssertionError("신규 골렘의 양쪽 SID/자산/owner/좌표/HP 불일치")
    expected_sp = before_sp[0].copy()  # 실제 비용 기본값400은 원본 TYPE 후처리에서 적용된다.
    expected_sp[0] -= 400
    if after_sp != [expected_sp, expected_sp]:
        raise AssertionError("골렘 비용400의 실제 SP 차감 또는 두 수신 결과 불일치")
    saved = host.output / "user/Saves/!state.dat"
    image = saved.read_bytes()  # 커서 배치가 실제 작성한 호스트 복구 파일이다.
    if int.from_bytes(image[260:264], "little") != 1 or int.from_bytes(image[268:272], "little") != expected_sp[0]:
        raise AssertionError("실제 복구 저장의 owner/SP 불일치")
    (host.output / "production-after-unit-state.dat").write_bytes(image)
    return dict(templeSite=temple_site, unitSite=unit_site, beforeSp=before_sp[0], afterSp=after_sp[0],
                units=units, saved=dict(bytes=len(image), owner=1, sp=expected_sp[0], sha256=hashlib.sha256(image).hexdigest()))


def first_bridge(report):
    """실제 첫 다리 아이콘의 내용물 SID와 원본 패턴/품질을 대응시킨다."""
    items = [row for row in fields(report, "raw_production_item") if row[2] == "82"]
    if not items:
        return None
    return next((row for row in fields(report, "raw_production_bridge") if row[0] == items[0][1]), None)


def workshop_finished(report):
    """같은 Factory TYPE의 건설 중/완성을 최대HP와 원본 abstract bit 해제로 구별한다."""
    extras = {int(row[0]): int(row[2]) for row in fields(report, "raw_asset_fields")}  # 현재 실제 자산 확장 플래그이며 보고서 값을 수정하지 않는다.
    return any(row["hp"] == 3000 and row["sid"] in extras and not (extras[row["sid"]] & 1)
               for row in owned_objects(report, "sunFactory"))


def build_extra(peers):
    """실제 사제 메뉴로 썬 워크샾을 완성하고 자연 공급된 단일 다리를 정상 클릭으로 배치한다."""
    host, bot = peers  # 상태는 호스트의 실제 명령이 전송한 결과로만 비교한다.
    initial = [peer.observe("extra-before-workshop") for peer in peers]
    before_sp = [list(map(int, fields(text, "raw_sp")[0][1:])) for text in initial]
    if before_sp[0] != before_sp[1] or before_sp[0][0] != 1100:
        raise AssertionError("추가 건설 전 실제 두 SP1100 불일치")
    open_priest_construct(host, "extra-priest-menu")
    host.action("click", "Construct", 10)
    host.action("click", "Workshop", 10)
    menu = host.observe("extra-workshop-menu")
    choices = [row for row in fields(menu, "raw_menu_item") if row[5] == "1" and "Sun Workshop" in row[6]]
    if len(choices) != 1:
        raise AssertionError("현재 보이는 썬 워크샾 건설 항목 불일치")
    choice = choices[0]  # 읽은 항목의 실제 클릭점을 조회한다. 직접 건설 명령을 호출하지 않는다.
    host.action("click", f"menu-command:{int(choice[3]):x},{int(choice[4]):x}", 10)
    site = select_legal_site(host, 85, "extra-workshop-preview")
    host.action("click", f"screen:{site[0]},{site[1]}", 120)
    for peer in peers:  # 일반 건설/수신 본체가 같은 워크샾을 등록해야 한다.
        peer.wait(workshop_finished, "실제 썬 워크샾 완성/최대HP/abstract 해제", seconds=60)
    built = [peer.observe("extra-workshop-settled") for peer in peers]
    workshops = [owned_objects(text, "sunFactory") for text in built]
    after_sp = [list(map(int, fields(text, "raw_sp")[0][1:])) for text in built]
    expected_sp = before_sp[0].copy()  # 명시 비용800을 원래 SP 차감 결과와 대조한다.
    expected_sp[0] -= 800
    if len(workshops[0]) != 1 or workshops[0] != workshops[1] or workshops[0][0]["hp"] != 3000 or after_sp != [expected_sp, expected_sp]:
        raise AssertionError("썬 워크샾 실제 객체/HP3000/비용800의 두 수신 결과 불일치")
    host.wait(lambda text: (row := first_bridge(text)) is not None and row[1:3] == ["0", "2"], "자연 공급된 단일 다리의 품질2", seconds=30)
    before = host.observe("extra-before-bridge")
    bridge = first_bridge(before)  # 실제 내용물의 패턴0·품질2를 강제로 수정하지 않고 읽는다.
    existing = {int(row[0]) for row in fields(before, "object") if row[1].lower() == "bridge"}
    priest = owned_objects(before, "priest")[0]  # 원래 사제 좌표 주변의 지도 칸을 탐색 목표로 정한다.
    host.action("click", "production:82", 10)
    host.action("click", f"placement-reach:{int(priest['x']) + 12},{int(priest['y'])}", 120)  # 현재 커서의 실제 허용 위치만 탐색하고 생성은 정상 클릭이 수행한다.
    for peer in peers:  # 새 다리의 네트워크 수신도 실제 객체 목록으로 확인한다.
        peer.wait(lambda text: any(int(row[0]) not in existing for row in fields(text, "object") if row[1].lower() == "bridge"), "실제 신규 다리", seconds=30)
    settled = [peer.observe("extra-bridge-settled") for peer in peers]
    bridges = [[row for row in fields(text, "object") if row[1].lower() == "bridge" and int(row[0]) not in existing] for text in settled]
    bridge_sp = [list(map(int, fields(text, "raw_sp")[0][1:])) for text in settled]
    if len(bridges[0]) != 1 or bridges[0] != bridges[1] or bridge_sp != [expected_sp, expected_sp]:
        raise AssertionError("새 단일 다리의 양쪽 전체 객체 행 또는0 SP 비용 불일치")
    image = (host.output / "user/Saves/!state.dat").read_bytes()  # 워크샾 비용 이후의 실제 복구 저장을 확인한다.
    if int.from_bytes(image[260:264], "little") != 1 or int.from_bytes(image[268:272], "little") != expected_sp[0]:
        raise AssertionError("추가 건설 뒤 복구 저장의 실제 owner/SP 불일치")
    (host.output / "extra-after-build-state.dat").write_bytes(image)
    return dict(workshopSite=site, workshops=workshops, beforeSp=before_sp[0], afterSp=expected_sp,
                sourceBridge=bridge, bridges=bridges, saved=dict(bytes=len(image), owner=1, sp=expected_sp[0], sha256=hashlib.sha256(image).hexdigest()))


def shared_world(report):
    """공유 객체는 SID를 보존하고 로컬 Player/접속부 SID와 비동기 그림 프레임만 구별한다."""
    objects = {}  # 서버가 공유하는 실제 SID별 나머지 객체 필드다.
    connectors = Counter()  # 각 클라이언트가 따로 만드는 접속부/종유석은 나머지 전체 필드의 다중집합이다.
    for row in fields(report, "object"):  # 원문 행을 복사하고 비교 대상에서 제외한 열만 분리한다.
        if row[1].lower() == "player":
            continue
        stable = tuple(row[1:8] + row[9:])  # 현재 그림 프레임8을 제외하고 위치/목표/수량/HP/내용물 수는 유지한다.
        if int(row[0]) < 15000 and row[1].lower() in ("bridgeconnector", "islandstalag", "island"):
            connectors[tuple(row[1:])] += 1  # flags2로 만든 로컬 받침/종유석/접속부만 구별하고 색/방향 frame도 보존한다.
        else:
            objects[row[0]] = tuple(row[1:]) if row[1].lower() == "bridge" else stable  # 다리의 품질/손상 frame을 일반 애니메이션과 구별한다.
    bridges = sorted(tuple(row) for row in fields(report, "raw_bridge_fields"))  # 수명WORD와 frame code flags도 같은 실제SID로 대조한다.
    return objects, connectors, bridges


def compare_recovery_worlds(host_report, client_report, watched_sid=None):
    """공유 상태는 엄격히 대조하며 관측 다리만 입증된 Native 사슬로 분리한다."""
    host, client = shared_world(host_report), shared_world(client_report)  # 실제 보고를 복사하고 원문은 수정하지 않는다.
    if watched_sid is None:
        if host != client:
            raise BridgeEvidenceError("관측 없는 공유 월드 불일치")
        return None
    proof = prove_bridge_recovery(host_report, client_report, watched_sid)  # 완전히 같은 현재값도 송수신/Pop 증거를 생략하지 않는다.
    sid = str(watched_sid)  # 보고서에서 실제로 제공한 SID의 문자열 표현이다.
    objects = [{key: value for key, value in world[0].items() if key != sid} for world in (host, client)]  # 나머지 모든 공유 객체 필드는 기존 기준 그대로다.
    bridges = [[row for row in world[2] if row[0] != sid] for world in (host, client)]  # 증명한 한 다리 이외 WORD/flags는 전부 보존한다.
    if objects[0] != objects[1] or host[1] != client[1] or bridges[0] != bridges[1]:
        raise BridgeEvidenceError("입증한 한 다리 이외 공유 객체/로컬 표면/다리 필드 불일치")
    return proof


def mod_probe_running(report, owner, expected):
    """최초 전투와 같은 합의/seed로 실제 VM과 같은 세션의 공개 캐시가 살아 있는지 확인한다."""
    diagnostic = mod_report_json(report, "mod_diag")
    battle = mod_report_json(report, "mod_lan")
    if not diagnostic or not battle or diagnostic["active"] != 1 or diagnostic["forcedOff"]:
        return False
    if (not battle["ready"] or battle["disposed"] or battle["failure"] or battle["faultedIds"]
            or not battle["seedKnown"] or not diagnostic["sessionId"]
            or diagnostic["seed"] != expected["seed"]):
        return False
    if any(battle[key] != expected[key] for key in ("battleId", "configSha256", "seed")):  # 기존 객체/SP 복구만으로 다른 모드 합의를 통과시키지 않는다.
        return False
    snapshot = diagnostic["snapshot"]  # 새 프로세스가 현재 VM에 실제로 전달한 마지막 공개 사본이다.
    return bool(snapshot and snapshot["state"]["sessionId"] == diagnostic["sessionId"]
                and snapshot["state"]["localOwner"] == owner)


def reconnect_checkpoint_ready(peer):
    """로그인 완료 직전의 임시 저장 대신 원본 정기 저장이 남긴 복구 가능976BYTE만 기다린다."""
    try:
        image = (peer.user / "Saves/!state.dat").read_bytes()  # 파일을 수정하거나 게임의 저장을 직접 호출하지 않는다.
    except OSError:
        return False
    if len(image) != 976 or int.from_bytes(image[:4], "little") != 0xA004E or int.from_bytes(image[972:976], "little") != 0:
        return False
    participants = 0  # 실제 Native reader와 같은 참여 bit/제외 bit를 검사한다.
    for owner in range(8):  # 저장된 고정8행의 flags만 읽으며 현재 게임 상태를 합성하지 않는다.
        offset = 272 + owner * 86 + 68
        flags = int.from_bytes(image[offset:offset + 4], "little")
        if flags & 1 and not flags & 0x200:
            participants += 1
    return participants >= 2


def restart_peer(peers, args, mod_probe_start=None, bridge_watch=None):
    """기존 상대를 정상 종료한 뒤 같은 저장소의 새 프로세스에서 원본 복구 안내를 실제로 선택한다."""
    host, previous = peers  # 새 ID 중도 참가와 구별하여 이전 참가자의 가입 기록을 유지한다.
    previous.wait(lambda text: battle_ready(text) and reconnect_checkpoint_ready(previous),
                  "로그인 종료 뒤 실제 정기 복구 저장", seconds=30)  # 원본 완료 callback은 end=0을 쓰기 전에 저장하므로 다음10초 주기를 기다린다.
    before_close = previous.observe("restart-before-close")
    if previous.mod_probe is not None:
        if mod_probe_start is None or not mod_probe_running(before_close, 2, mod_probe_start):
            raise AssertionError("재시작 전 실제 VM/최초 LAN 모드 합의 불일치")
    previous.close()
    if previous.exit_code != 0:
        raise AssertionError("재시작 전 상대가 정상 종료하지 않았습니다")
    host.wait(lambda text: any(row["owner"] == 2 and not (row["flags"] & 1) for row in player_identity(text)),
              "이전 참가자의 실제 연결 비트 해제", seconds=45)
    host.observe("restart-peer-disconnected")
    saved = previous.user / "Saves/!state.dat"
    image = saved.read_bytes()  # 실제 정상 종료가 남긴 복구 파일을 복사 관측만 한다.
    (previous.output / "restart-state.dat").write_bytes(image)
    metadata = previous.user / "Saves/!state.dat.lan"
    if metadata.exists():
        (previous.output / "restart-state.dat.lan").write_bytes(metadata.read_bytes())  # 동일 정상 종료 checkpoint의 별도 기록도 원시 자료로 보존한다.
    if len(image) != 976:
        raise AssertionError("이전 참가자의 실제 복구 저장 크기 불일치")
    resumed = Peer(args.exe, args.game, args.output, "restarted", args.lobby_port, previous.game_port,
                   trace=True, resume_user=previous.user, mod_probe=previous.mod_probe,
                   simulconnect=previous.simulconnect)  # 기존 cfg/Fort/저장/모드와 자기 로컬 포트/명시 옵션을 보존한다.
    peers.append(resumed)
    resumed.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="lan-opponent-restart", version="1")))
    resumed.wait(lambda text: any("Attempt to reconnect?" in row[-1] for row in fields(text, "raw_html_body")),
                 "저장 파일의 실제 시작 복구 안내", seconds=30)
    resumed.observe("restart-prompt")
    if bridge_watch is not None:
        resumed.call("netstorm_watch_bridge", sid=bridge_watch["sid"])  # 새 프로세스의 Native 복구 전에 같은 SID 관측만 켠다.
    resumed.action("click", "Yes", 10)
    resumed.wait(battle_ready, "재시작 참가자의 실제 일반 로그인14/PlayerKnown", seconds=60)
    if previous.mod_probe is not None:
        resumed.wait(lambda text: mod_probe_running(text, 2, mod_probe_start),
                     "재시작 뒤 최초 LAN 구성/seed와 실제 VM/세션 캐시 복구", seconds=30)
    if bridge_watch is not None:
        hold = time.monotonic() + bridge_watch["seconds"]  # Native 후속 감소를 관찰할 실제 OS 대기이며 게임 시각은 변경하지 않는다.
        while time.monotonic() < hold:
            resumed.call("netstorm_wait_frames", frames=120)  # 정상 프레임을 진행하며 각 대기는 짧게 끝낸다.
        host.observe("bridge-observation")
        resumed.observe("bridge-observation")
    deadline = time.monotonic() + 30  # phase14 이후 도착하는 전체 월드도 실제로 다 받을 때까지 기다린다.
    while time.monotonic() < deadline:  # 완전 수신과 유실 없는 관측 사슬을 모두 기다린다.
        current = [peer.report() for peer in (host, resumed)]
        try:
            compare_recovery_worlds(current[0], current[1], bridge_watch["sid"] if bridge_watch else None)
            if fields(current[0], "raw_sp")[0][1:] == fields(current[1], "raw_sp")[0][1:]:
                break
        except BridgeEvidenceError:
            pass  # 아직 수신 중일 수 있으나 최종 보고에서는 같은 실패를 반드시 반환한다.
        resumed.call("netstorm_wait_frames", frames=30)
    settled = [peer.observe("restart-settled") for peer in (host, resumed)]
    worlds = [shared_world(text) for text in settled]
    identities = [player_identity(text) for text in settled]
    sp = [list(map(int, fields(text, "raw_sp")[0][1:])) for text in settled]
    try:
        bridge_proof = compare_recovery_worlds(settled[0], settled[1], bridge_watch["sid"] if bridge_watch else None)
        if sp[0] != sp[1]:
            raise BridgeEvidenceError("공유 SP 불일치")
    except BridgeEvidenceError as error:
        delta = [sid for sid in worlds[0][0].keys() | worlds[1][0].keys() if worlds[0][0].get(sid) != worlds[1][0].get(sid)]  # 실패한 실제 SID를 숨기지 않고 결과에 남긴다.
        raise AssertionError(f"재시작 뒤 공유 월드/SP 증거 불일치: {error}, SID={delta[:30]}, SP={sp}") from error
    if identities[0] != identities[1] or any(row["flags"] != 0x43 for row in identities[0]):
        raise AssertionError("재시작 뒤 두 실제 참가자 ID/이름/로그인/Ready 불일치")
    if fields(settled[1], "raw_session")[0][0] != "2":
        raise AssertionError("재시작 참가자가 이전 owner2 슬롯을 복구하지 못했습니다")
    result = dict(identity=identities[0], sp=sp[0], sharedObjects=len(worlds[0][0]),
                  localDerivedObjects=sum(worlds[0][1].values()),
                  saved=dict(bytes=len(image), sha256=hashlib.sha256(image).hexdigest()),
                  roles=[fields(text, "raw_network_role") for text in settled])
    if bridge_proof is not None:
        result["bridgeRecovery"] = bridge_proof  # 권한 차이로 분리한 정확한 SID/원문/전후 사슬을 결과에도 보존한다.
    result["networkOptions"] = [check_network_options(peer, report, args.game_port) for peer, report in zip((host, resumed), settled)]  # 새 프로세스도 이전 로컬 포트/옵션과 같은 호스트 목표를 실제로 사용해야 한다.
    if previous.mod_probe is not None:
        for owner, report in enumerate(settled, 1):  # 전체 복구가 안정된 뒤 호스트/새 상대 VM도 함께 유지돼야 한다.
            if not mod_probe_running(report, owner, mod_probe_start):
                raise AssertionError("복구 월드 안정 뒤 실제 VM/최초 LAN 모드 합의 불일치")
        result["modProbe"] = dict(battleId=mod_probe_start["battleId"], configSha256=mod_probe_start["configSha256"],
                                  seed=mod_probe_start["seed"],
                                  diagnostics=[mod_report_json(report, "mod_diag") for report in settled])  # 복구 이후 VM0을 통과시키지 않은 실제 캐시 증거다.
    return result


def main():
    """새 검증 디렉터리에 호스트와 상대 봇을 생성해 로비/전투를 검사한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--lobby-port", type=int, default=16800)
    parser.add_argument("--game-port", type=int, default=16799)
    parser.add_argument("--peer-game-port", type=int, help="상대 봇의 로컬 게임 포트(기본 호스트+2, 범위 초과 시 호스트-2)")
    parser.add_argument("--simulconnect", type=int, choices=(0, 1), help="원본 동시 접속 옵션(미지정은 --set 없이 setup.cfg 기본값1 검사)")
    parser.add_argument("--lobby-only", action="store_true")
    parser.add_argument("--steady-seconds", type=float, default=4, help="두 참가자의 시작 후 실제 OS 시계 대기 초")
    parser.add_argument("--takeover", action="store_true", help="시작 검사 후 이 도구의 호스트만 강제 종료해 상대의 서버 인수를 검사")
    parser.add_argument("--produce-golem", action="store_true", help="실제 Wind 신전과 골렘 생산/배치 뒤 양쪽 객체·SP·복구 저장을 대조")
    parser.add_argument("--extra-build", action="store_true", help="골렘 생산 뒤 실제 썬 워크샾·단일 다리 건설을 추가 검증")
    parser.add_argument("--restart-peer", action="store_true", help="이전 참가자 정상 종료 후 같은 저장소의 새 프로세스에서 복구 안내·공유 월드/SP를 검증")
    parser.add_argument("--mod-probe", action="store_true", help="WB 검증 고정 모드를 새 사용자에 활성화하고 실제 LAN seed/RNG/p 사제 선택을 검사")
    parser.add_argument("--trace-bridge-recovery", action="store_true", help="다리의 Native 송수신/Pop/감소를 관측하고 실제15초 뒤 입증한 단일 SID 권한 차이만 분리")
    args = parser.parse_args()  # 사용자 선택은 실제 포트·자산·출력 경로로만 제한한다.
    if args.peer_game_port is None:
        args.peer_game_port = args.game_port + 2 if args.game_port <= 65533 else args.game_port - 2  # 기본 자동 선택도 로비 충돌은 아래에서 거절한다.
    ports = (args.lobby_port, args.game_port, args.peer_game_port)  # 제어 listener와 실제 두 게임 listener가 서로 충돌하지 않아야 한다.
    if any(port < 1 or port > 65535 for port in ports) or len(set(ports)) != 3:  # 범위 밖/중복 자동 선택을 다른 포트로 조용히 바꾸지 않는다.
        parser.error("대기실·호스트 게임·상대 게임 포트는 서로 다른1~65535여야 합니다.")
    if not 0 <= args.steady_seconds <= 3600:
        parser.error("실시간 대기는0~3600초 범위여야 합니다.")
    if args.takeover and args.lobby_only:
        parser.error("서버 인수는 실제 전투 시작 검사와 함께 사용해야 합니다.")
    if args.produce_golem and (args.lobby_only or args.takeover):
        parser.error("골렘 생산은 대기실 전용/서버 인수 검사와 함께 선택할 수 없습니다.")
    if args.extra_build and not args.produce_golem:
        parser.error("추가 건설은 --produce-golem과 함께 선택해야 합니다.")
    if args.restart_peer and (args.lobby_only or args.takeover):
        parser.error("참가자 재시작은 일반 전투와 함께 사용해야 합니다.")
    if args.mod_probe and args.lobby_only:
        parser.error("모드 입력 검사는 실제 전투 시작과 함께 사용해야 합니다.")
    if args.trace_bridge_recovery and not (args.extra_build and args.restart_peer):
        parser.error("다리 복구 관측은 --extra-build --restart-peer와 함께 사용해야 합니다.")
    args.exe, args.game, args.output = args.exe.resolve(strict=True), args.game.resolve(strict=True), args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=False)
    peers = []  # 이 호출이 실행한 두 자식만 종료 대상으로 보관한다.
    result = dict(passed=False, exe=str(args.exe), exeSha256=hashlib.sha256(args.exe.read_bytes()).hexdigest(), peers=[])
    try:
        probe = load_probe_fixture() if args.mod_probe else None  # 기본 봇은 Node/패키지/모드 저장소를 새로 조회하지 않는다.
        expected_probe = mod_probe_config(args.exe, probe[0]) if probe is not None else None  # 같은 실제 실행 자료의 독립 해시 기준이다.
        for role in ("host", "bot"):  # 봇도 실제 두 번째 클라이언트/등록표/프로토콜을 사용한다.
            local_port = args.game_port if role == "host" else args.peer_game_port  # 상대의 접속 대상 포트를 자기 listener 설정으로 덮지 않는다.
            peer = Peer(args.exe, args.game, args.output, role, args.lobby_port, local_port,
                        trace=args.takeover, mod_probe=probe, simulconnect=args.simulconnect)
            peers.append(peer)
            peer.prepare()
        result["lobbyNetworkOptions"] = []  # 로비 합의 전부터 실제 프로세스별 옵션을 관측한다.
        for peer in peers:  # 두 이름이 실제 수신된 명단에 함께 나타나야 한다.
            peer.wait(lambda text: "LocalHost" in text and "OpponentBot" in text, "두 참가자 로비 명단")
            roster = peer.observe("roster")
            result["lobbyNetworkOptions"].append(check_network_options(peer, roster))
        if not args.lobby_only:
            peers[0].action("click", "Start Battle", 10)
            for peer in peers:  # 실제 phase14/PlayerKnown과 게임 입력 설치를 확인한다.
                peer.wait(battle_ready, "전투 로그인14/PlayerKnown", seconds=45)
                peer.observe("battle")
            started = time.monotonic()  # 고정 게임 시각 대신 실제 OS 경과를 측정한다.
            while time.monotonic() - started < args.steady_seconds:  # 양쪽 프레임을 작은 구간으로 기다려 종료/오류도 즉시 수집한다.
                for peer in peers:  # 상대도 계속 실제 패킷을 수신하며 현재 제품 프레임으로 실행된다.
                    peer.call("netstorm_wait_frames", frames=120)
            result["steadySeconds"] = time.monotonic() - started
            steady = [peer.observe("steady") for peer in peers]  # 자연 대기 뒤 명단·월드와 로그인창 소멸을 독립 비교한다.
            identities = [player_identity(text) for text in steady]  # 원격 수신 뒤의 실제 Player9 기록이다.
            expected = [dict(owner=1, subscriber=0x610001, name="LocalHost", flags=0x43),
                        dict(owner=2, subscriber=0x610002, name="OpponentBot", flags=0x43)]  # 새 격리 프로필의 명시 등록/이름 입력과 원문 Ready 비트다.
            if identities != [expected, expected] or any(fields(text, "raw_mission_loading") for text in steady):
                raise AssertionError("두 참가자/Ready 또는 일반 시작 안내 소멸 불일치")
            if fields(steady[0], "world") != fields(steady[1], "world"):
                raise AssertionError("두 초기 월드의 객체/타일 수 불일치")
            result["identity"] = identities[0]
            result["world"] = fields(steady[0], "world")
            result["networkOptions"] = [check_network_options(peer, report, args.game_port) for peer, report in zip(peers, steady)]  # 각 로컬 포트는 유지하며 두 참가자의 원문 목표는 호스트 포트여야 한다.
            if args.mod_probe:
                result["modProbe"] = check_mod_probe(peers, expected_probe)
            if args.produce_golem:
                result["production"] = produce_golem(peers)
            if args.extra_build:
                result["extraBuild"] = build_extra(peers)
                if args.trace_bridge_recovery:
                    watched_sid = int(result["extraBuild"]["bridges"][0][0][0])  # 실제 배치가 만든 SID만 읽어 관측하며 번호를 합성하지 않는다.
                    peers[0].call("netstorm_watch_bridge", sid=watched_sid)
                    peers[0].observe("bridge-watch-start")
                    result["bridgeWatch"] = dict(sid=watched_sid, seconds=15)
            if args.restart_peer:
                result["restart"] = restart_peer(peers, args, result.get("modProbe"), result.get("bridgeWatch"))
            if args.takeover:
                host, bot = peers  # 이 호출이 직접 만든 실제 두 자식만 대상으로 삼는다.
                if fields(steady[1], "raw_network_role") != [["0", "0"]]:
                    raise AssertionError("서버 인수 전 상대의 실제 client 권한 불일치")
                host.process.kill()  # 호스트 장애를 실제 소켓 단절로 재현하고 게임 상태를 변경하지 않는다.
                result["hostTermination"] = dict(requested=True, exitCode=host.process.wait(timeout=15))
                bot.wait(lambda text: battle_ready(text) and fields(text, "raw_network_role") == [["1", "1"]],
                         "실제 서버 인수와 재접속14", seconds=45)
                bot.call("netstorm_wait_frames", frames=120)
                taken = bot.observe("takeover")  # 실제 재접속 수신과 권한 전환 뒤의 상태/화면이다.
                if not battle_ready(taken) or fields(taken, "raw_network_role") != [["1", "1"]]:
                    raise AssertionError("인수 후 실제 권한/로그인 불일치")
                result["takeover"] = dict(role=fields(taken, "raw_network_role"), session=fields(taken, "raw_session"), world=fields(taken, "world"))
                result["takeover"]["networkOptions"] = check_network_options(bot, taken)  # 권한 인수 뒤에도 자기 로컬 포트/명시 옵션이 유지돼야 한다.
                diagnostic = mod_report_json(taken, "mod_diag")  # 인수 후 실제 VM을 다시 확인해 종료된 실행을 통과시키지 않는다.
                if args.mod_probe:
                    expected = result["modProbe"]
                    if not mod_probe_running(taken, 2, expected) or diagnostic["sessionId"] != expected["peers"][1]["sessionId"]:
                        raise AssertionError("서버 인수 후 최초 MOD 구성/seed/같은 VM 세션 유지 실패")
                    result["takeover"]["modProbe"] = dict(diagnostic=diagnostic, battle=mod_report_json(taken, "mod_lan"))
                elif diagnostic["active"] != 0 or mod_report_json(taken, "mod_lan") is not None:
                    raise AssertionError("모드 없는 서버 인수에서 MOD 실행이 활성화됐습니다")
        result["passed"] = True
    except Exception as error:
        result["error"] = repr(error)
        print(result["error"], flush=True)
        for peer in peers:  # 대기실 거부 등 양쪽 상태가 다른 실패도 각 실제 화면/보고를 보존한다.
            if peer.process.poll() is None:
                try:
                    peer.observe("failure")
                except Exception as observation_error:
                    result.setdefault("observationErrors", []).append(repr(observation_error))
    finally:
        for peer in reversed(peers):  # 상대 봇부터 종료하며 자기 프로세스 밖의 서버/게임을 건드리지 않는다.
            try:
                peer.close()
            except Exception as error:
                result.setdefault("closeErrors", []).append(repr(error))
            result["peers"].append(dict(role=peer.role, exitCode=peer.exit_code))
        if any(peer.exit_code != 0 and not (peer.role == "host" and result.get("hostTermination", {}).get("requested")) for peer in peers) or result.get("closeErrors"):
            result["passed"] = False
        if result.get("takeover"):
            log = (peers[1].output / "stderr.log").read_text(encoding="utf8", errors="replace")  # 실제 정상 종료의 CRT flush 뒤 결과 로그를 검증한다.
            result["takeover"]["acceptedLog"] = "Reconnection accepted" in log
            if not result["takeover"]["acceptedLog"]:
                result["passed"] = False
                result["error"] = "정상 종료 후 실제 재접속 수락 로그 없음"
        (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(json.dumps(result, ensure_ascii=False), flush=True)
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
