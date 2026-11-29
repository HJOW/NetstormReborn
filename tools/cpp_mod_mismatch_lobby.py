#!/usr/bin/env python3
"""실제 제품 세 프로세스로 로비의 네 MOD 불일치와 정상 상대의 후속 시작을 검사한다."""
import argparse
import hashlib
import json
from pathlib import Path

from cpp_lan_opponent import Peer, battle_ready, check_mod_probe, fields, player_identity
from mod_mismatch_cases import KINDS, prepare_case
from packet_execution_evidence import read_execution, prove_rejected_attempt, prove_retained_attempt


def body(report):
    """실제 HTML 본문만 읽어 이름/오류 표시를 다른 캐시 문자열과 구별한다."""
    return "\n".join(row[-1] for row in fields(report, "raw_html_body"))  # 현재 창들의 표시 본문만 합친다.


def rejected(report, code):
    """대기 중 장부에 실제 원인 코드가 들어온 때만 다음 증명으로 넘어간다."""
    return any(node["rejected"] and node["closed"] and node["rejectionCode"] == code for node in read_execution(report)["nodes"])  # 미완 제어 송수신은 성공으로 추정하지 않는다.


def run_case(args, kind):
    """실제 A host→B 거부/취소→정상 A 상대와 전투까지 진행하고 자기 자식만 닫는다."""
    output = args.output / kind
    output.mkdir(exist_ok=False)
    a, b, bad_exe, fixture = prepare_case(args.exe, output, kind)
    peers = []  # 이 사례가 직접 만든 프로세스만 정리한다.
    result = dict(passed=False, kind=kind, fixture=fixture, peers=[])
    try:
        host = Peer(args.exe, args.game, output, "host", args.lobby_port, args.game_port, mod_probe=a)
        peers.append(host)
        host.prepare()
        before_host = host.observe("awaiting-bad-peer")
        bad = Peer(bad_exe, args.game, output, "bad", args.lobby_port, args.peer_game_port, mod_probe=b)
        peers.append(bad)
        bad.prepare()
        before_bad = (bad.output / "name-prompt.tsv").read_text(encoding="utf8")  # 접속 전의 실제 보고를 그대로 사용한다.
        code, mod_id = fixture["code"], ("" if kind == "runtime" else a[1]["manifest"]["id"])
        bad.wait(lambda report: rejected(report, code), "실제 잘못된 MOD 상대의 로비 거부", seconds=30)
        host.wait(lambda report: rejected(report, code), "host의 같은 실제 로비 거부 기록", seconds=30)
        host_after, bad_after = host.observe("bad-peer-rejected"), bad.observe("rejected")
        require_display = code in body(host_after) and code in body(bad_after) and "OpponentBot" not in body(host_after)
        if not require_display:
            raise AssertionError("실제 거부 창/미가입 로비 명단 불일치")
        host_proof = prove_rejected_attempt(before_host, host_after, code, mod_id, "lobby", True)
        bad_proof = prove_rejected_attempt(before_bad, bad_after, code, mod_id, "lobby", False)
        bad.action("click", "Cancel", 12)  # 실제 UI로 로비 owner를 반납하며 진단을 직접 초기화하지 않는다.
        bad.wait(lambda report: code not in body(report), "Cancel 뒤 실제 거부 창 반납")
        cancelled = bad.observe("cancelled")
        cancel_proof = prove_retained_attempt(bad_proof, cancelled)
        prove_rejected_attempt(before_bad, cancelled, code, mod_id, "lobby", False)
        bad.close()
        if bad.exit_code != 0:
            raise AssertionError("거부 상대가 정상 종료하지 않았습니다")
        good = Peer(args.exe, args.game, output, "bot", args.lobby_port, args.peer_game_port, mod_probe=a)
        peers.append(good)
        good.prepare()
        for peer in (host, good):  # 호스트는 새로 만들지 않고 같은 살아 있는 로비를 계속 사용한다.
            peer.wait(lambda report: "LocalHost" in body(report) and "OpponentBot" in body(report), "거부 뒤 정상 두 참가자 로비")
            peer.observe("normal-roster")
        host.action("click", "Start Battle", 10)
        for peer in (host, good):  # 실제 Native 로그인/PlayerKnown을 완료한 뒤에만 VM을 검사한다.
            peer.wait(battle_ready, "정상 상대의 전투 로그인14/PlayerKnown", seconds=60)
            peer.observe("normal-battle")
        result["positiveControl"] = check_mod_probe((host, good), fixture["a"])
        final = [peer.observe("positive-control") for peer in (host, good)]
        identities = [player_identity(report) for report in final]
        expected = [dict(owner=1, subscriber=0x610001, name="LocalHost", flags=0x43), dict(owner=2, subscriber=0x610002, name="OpponentBot", flags=0x43)]  # 실제 준비한 새 Fort의 ID/이름/원본 참여 비트다.
        if identities != [expected, expected] or fields(final[0], "world") != fields(final[1], "world") or fields(final[0], "raw_sp")[0][1:] != fields(final[1], "raw_sp")[0][1:]:
            raise AssertionError("거부 후 정상 시작의 실제 참가자/월드/SP 불일치")
        result.update(hostRejection=host_proof, badRejection=bad_proof, retainedAfterCancel=cancel_proof,
                      retainedAfterPositive=prove_retained_attempt(host_proof, final[0]), identity=identities[0], passed=True)
    except Exception as error:
        result["error"] = repr(error)
        for peer in peers:  # 살아 있는 실제 실패 화면/장부를 가능한 한 보존한다.
            try:
                peer.observe("failure")
            except Exception as observed:
                result.setdefault("observationErrors", []).append(dict(role=peer.role, error=repr(observed)))
    finally:
        for peer in reversed(peers):  # 정상 종료를 먼저 요청하고 다른 프로세스는 만지지 않는다.
            try:
                if peer.exit_code is None:
                    peer.close()
            except Exception as error:
                result["passed"] = False
                result.setdefault("shutdownErrors", []).append(dict(role=peer.role, error=repr(error)))
            result["peers"].append(dict(role=peer.role, exitCode=peer.exit_code))
        if any(peer["exitCode"] != 0 for peer in result["peers"]):
            result["passed"] = False
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    return result


def main():
    """기존 저장/패킷을 수정하지 않는 로비 네 사례를 새 격리 출력 아래 순서대로 실행한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", required=True, type=Path)
    parser.add_argument("--game", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--case", choices=KINDS + ("all",), default="all")
    parser.add_argument("--lobby-port", type=int, default=16800)
    parser.add_argument("--game-port", type=int, default=16799)
    parser.add_argument("--peer-game-port", type=int, default=16801)
    args = parser.parse_args()
    ports = (args.lobby_port, args.game_port, args.peer_game_port)  # 이 사례가 사용하는 실제 listener들은 모두 달라야 한다.
    if any(port < 1 or port > 65535 for port in ports) or len(set(ports)) != 3:
        parser.error("로비/두 게임 포트는 서로 다른1..65535여야 합니다")
    args.exe, args.game, args.output = args.exe.resolve(strict=True), args.game.resolve(strict=True), args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=False)
    result = dict(passed=False, exe=str(args.exe), exeSha256=hashlib.sha256(args.exe.read_bytes()).hexdigest(), cases=[])
    for kind in (KINDS if args.case == "all" else (args.case,)):  # 실패 사례도 남기고 다음 독립 사례를 계속 검사한다.
        try:
            case = run_case(args, kind)
        except Exception as error:
            case = dict(passed=False, kind=kind, error=repr(error), peers=[])
        result["cases"].append(case)
        (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(json.dumps(dict(kind=kind, passed=case["passed"], error=case.get("error")), ensure_ascii=False), flush=True)
    result["passed"] = all(case["passed"] for case in result["cases"])
    (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
