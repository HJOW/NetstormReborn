#!/usr/bin/env python3
"""실제 TCP의 관리 삭제/로컬 오류 뒤 최초 고정 원문과 오류 중지를 복구한다."""
import argparse
import copy
import json
from pathlib import Path
import time

from build_mod_lan_probe import load_probe_fixture, normalize_package
from cpp_lan_opponent import (battle_ready, compare_recovery_worlds, fields, mod_probe_config,
    mod_probe_running, player_identity, reconnect_checkpoint_ready, shared_world)
from cpp_mod_mismatch_lobby import body
from cpp_mod_mismatch_recovery import (checkpoint, close_owned, disconnect_saved,
    restore_matching, resume_prompt, start_pair)
from packet_execution_evidence import read_execution
from bridge_recovery_evidence import BridgeEvidenceError


def row(report, key):
    """필수 단일 JSON 보고 행을 실제 값으로 읽고 누락/중복을 거부한다."""
    values = fields(report, key)
    if len(values) != 1 or len(values[0]) != 1:
        raise AssertionError("필수 단일 JSON 보고 없음: " + key)
    return json.loads(values[0][0])


def installed(peer):
    """게임이 쓴 현재 관리 설정만 읽고 내용/활성 상태를 수정하지 않는다."""
    return json.loads((peer.user / "Saves/mods.json").read_text(encoding="utf8"))["mods"]


def failure_record(error, output):
    """큰 프로토콜 오류 원시는 별도 파일에 보존하고 JSON/콘솔에는 짧은 원인만 남긴다."""
    if isinstance(error, UnicodeDecodeError):
        (output / "mcp-invalid-reply.bin").write_bytes(error.object)
        return f"UnicodeDecodeError({error.encoding!r}, start={error.start}, end={error.end}, reason={error.reason!r}; mcp-invalid-reply.bin)"
    detail = repr(error)  # 긴 월드 비교 원인도 버리지 않고 별도 UTF-8 파일에 남긴다.
    if len(detail) > 1024:
        (output / "exception.txt").write_text(detail, encoding="utf8")
        return detail[:1024] + "... (exception.txt)"
    return detail


def visible_button(report, label):
    """본문 문자열과 구별하여 실제 붙은 HTML 버튼의 표시 상태/라벨을 읽는다."""
    return any(len(value) >= 2 and value[-2] == "1" and value[-1] == label for value in fields(report, "raw_html_button"))  # 닫히거나 숨긴 버튼은 준비 완료가 아니다.


def fault_records(peer):
    """정상 종료로 flush된 로그에서 의도한 owner2 오류의 실제 원인을 읽는다."""
    records = []  # 다른 오류로 중지된 실행을 목표 오류로 세지 않는다.
    for path in sorted((peer.user / "logs").glob("*.log")):  # 이 참가자의 실제 사용자 로그만 읽는다.
        for line in path.read_text(encoding="utf8", errors="replace").splitlines():  # 원래 로그의 ASCII 원인 표식을 대조한다.
            if "frozen-recovery-owner2-fault" in line and "[ERROR] [mod lan.tcp-probe]" in line:
                records.append(dict(file=path.name, line=line[:2048]))
    return records


def open_detail(peer, enabled):
    """원래 Escape/Options와 실제 HTML 버튼으로 검사 MOD의 상세를 연다."""
    peer.action("esc", "", 10)
    peer.action("click", "Options", 10)
    peer.action("click", "Manage Mods", 10)
    peer.action("click", "lan.tcp-probe (" + ("On" if enabled else "Off") + ")", 10)
    peer.wait(lambda report: visible_button(report, "Disable" if enabled else "Enable"), "실제 관리 상세 창")
    peer.observe("management-detail")


def fault_package():
    """같은 공개 probe에 owner2의30번째 tick 오류만 추가해 WB에서 비실행 검증한다."""
    package = copy.deepcopy(load_probe_fixture()[1])  # 저장소 공통 예제를 직접 수정하지 않는다.
    source = package["modules"]["main.js"]
    if not source.endswith("}\n"):
        raise AssertionError("고정 probe의 등록 함수 꼬리 불일치")
    extra = """    let faultTicks = 0; // 최초 입장/선택을 확인할 시간을 확보하는 로컬 tick 계수다.
    // 같은 패키지를 실행해도 owner2만 공개 사건에서 오류 중지한다.
    ns.on('tick', () => {
        if (ns.getState().localOwner === 2 && ++faultTicks >= 30) throw new Error('frozen-recovery-owner2-fault');
    });
"""  # 최초 전투 구성은 양쪽 모두 같으며 호스트/원래 패킷을 조작하지 않는다.
    package["modules"]["main.js"] = source[:-2] + extra + "}\n"
    normalized = normalize_package(package)
    return normalized, json.loads(normalized)


def restore_faulted(args, output, host, previous, probe, expected, peers):
    """활성화된 다음 설정이 있어도 같은 전투의 오류 원문은 새 guest를 만들지 않아야 한다."""
    peer, _ = resume_prompt(args, output, "recovered", args.exe, previous.user, probe, peers)
    peer.action("click", "Yes", 10)
    peer.wait(battle_ready, "오류 owner2의 실제 Native 복구", seconds=60)
    peer.wait(lambda report: row(report, "mod_lan")["ready"] and row(report, "mod_diag")["active"] == 0,
              "고정 오류 목록 적용 후 실제 VM0", seconds=30)
    deadline = time.monotonic() + 30  # Native 전체 동기화를 기다려 공유 객체를 엄격 비교한다.
    while time.monotonic() < deadline:  # 어느 공유 객체 차이도 예외로 숨기지 않는다.
        try:
            compare_recovery_worlds(host.report(), peer.report())
            break
        except BridgeEvidenceError:
            peer.call("netstorm_wait_frames", frames=30)
    reports = [side.observe("fault-recovered") for side in (host, peer)]
    compare_recovery_worlds(*reports)
    identities = [player_identity(report) for report in reports]
    required = [dict(owner=1, subscriber=0x610001, name="LocalHost", flags=0x43), dict(owner=2, subscriber=0x610002, name="OpponentBot", flags=0x43)]  # 원래 두 참가자의 정확한 복구 정체성이다.
    if identities != [required, required] or fields(reports[1], "raw_session")[0][0] != "2":
        raise AssertionError("오류 복구의 실제 owner/ID/이름/flags 불일치")
    if fields(reports[0], "raw_sp")[0][1:] != fields(reports[1], "raw_sp")[0][1:]:
        raise AssertionError("오류 복구의8칸 SP 불일치")
    for owner, report in enumerate(reports, 1):  # host VM은 유지하고 새 owner2 VM은 전혀 생성하지 않는다.
        lan, vm, ledger = row(report, "mod_lan"), row(report, "mod_diag"), read_execution(report)
        if not lan["ready"] or lan["configSha256"] != expected["configSha256"] or lan["seed"] != expected["seed"] or lan["battleId"] != expected["battleId"]:
            raise AssertionError("최초 고정 구성/전투 ID/seed 변경")
        if lan["faultedIds"] != ([] if owner == 1 else ["lan.tcp-probe"]) or vm["active"] != (1 if owner == 1 else 0):
            raise AssertionError("로컬 오류가 다른 참가자에 전파되거나 복구에서 해제됨")
        if any(ledger[key] != (1 if owner == 1 else 0) for key in ("guestCreateEntered", "guestRegisterEntered", "guestStartEntered")):
            raise AssertionError("오류 복구에서 새 guest 진입 또는 host VM 재생성")
    if len(installed(peer)) != 1 or installed(peer)[0]["enabled"] is not True or installed(peer)[0]["lastError"] is not None:
        raise AssertionError("복구가 실제 다음 활성 설정을 덮어씀")
    world = shared_world(reports[0])
    return dict(identity=identities[0], sp=fields(reports[0], "raw_sp")[0][1:], sharedObjects=len(world[0]), localDerivedObjects=sum(world[1].values()), nextEnabled=True, recoveredGuestEntries=0)


def run_case(args, kind):
    """관리 삭제 또는 로컬 오류/재활성 뒤 실제 기존 ID를 새 프로세스로 복구한다."""
    output = args.output / kind
    output.mkdir(exist_ok=False)
    probe = fault_package() if kind == "fault" else load_probe_fixture()
    config = mod_probe_config(args.exe, probe[0])
    peers = []  # 자신이 시작한 host/기존 bot/복구 bot만 반납한다.
    result = dict(passed=False, kind=kind, peers=[], config=config)
    try:
        (host, previous), expected = start_pair(args, output, args.exe, probe, config, peers)
        result["initial"] = expected
        if kind == "removed":
            open_detail(previous, True)
            previous.action("click", "Disable", 10)
            previous.wait(lambda report: visible_button(report, "Enable"), "다음 설정 실제 비활성")
            previous.observe("disabled-current-retained")
            if installed(previous)[0]["enabled"] is not False or row(previous.report(), "mod_diag")["active"] != 1:
                raise AssertionError("다음 비활성 설정이 현재 VM을 중지함")
            previous.action("click", "Remove", 10)
            previous.wait(lambda report: "Remove this mod?" in body(report), "실제 삭제 확인 창")
            previous.action("click", "Remove", 10)
            previous.wait(lambda report: "No mods installed." in body(report), "실제 관리 삭제 완료")
            previous.observe("removed-current-retained")
            if installed(previous) or row(previous.report(), "mod_diag")["active"] != 1:
                raise AssertionError("실제 삭제가 현재 VM을 끄거나 설치를 남김")
            previous.action("click", "Close", 10)
            result["checkpoint"] = disconnect_saved(host, previous, expected)
            _, reports, result["recovery"] = restore_matching(args, output, host, previous, args.exe, probe, expected, peers)
            if installed(peers[-1]):
                raise AssertionError("고정 원문 복구가 삭제한 다음 설치를 되살림")
        else:
            previous.wait(lambda report: row(report, "mod_lan")["faultedIds"] == ["lan.tcp-probe"] and row(report, "mod_diag")["active"] == 0,
                          "owner2 공개 tick 실제 오류 중지", seconds=75)
            previous.observe("local-fault")
            if installed(previous)[0]["enabled"] is not False or not mod_probe_running(host.report(), 1, expected):
                raise AssertionError("오류의 다음 설정 비활성/host 계속 실행 실패")
            open_detail(previous, False)
            previous.action("click", "Enable", 10)
            previous.wait(lambda report: visible_button(report, "Disable"), "실제 다음 설정 재활성")
            previous.observe("next-enabled-current-faulted")
            if installed(previous)[0]["enabled"] is not True or row(previous.report(), "mod_diag")["active"] != 0:
                raise AssertionError("다음 재활성이 현재 오류 VM을 되살림")
            previous.action("click", "Close", 10)
            previous.wait(lambda report: battle_ready(report) and reconnect_checkpoint_ready(previous), "오류 상태 실제 정기 Native 저장", seconds=30)
            previous.observe("fault-checkpoint-before-close")
            previous.close()
            if previous.exit_code != 0:
                raise AssertionError("오류 원래 참가자의 정상 종료 실패")
            host.wait(lambda report: any(player["owner"] == 2 and not (player["flags"] & 1) for player in player_identity(report)), "오류 기존 ID 연결 비트 해제", seconds=45)
            result["faultErrorRecords"] = fault_records(previous)
            if not result["faultErrorRecords"]:
                raise AssertionError("의도한 owner2 공개 tick 오류의 실제 로그 없음")
            result["checkpoint"] = checkpoint(previous.user)
            result["recovery"] = restore_faulted(args, output, host, previous, probe, expected, peers)
        result["passed"] = True
    except Exception as error:
        result["error"] = failure_record(error, output)
        for peer in peers:  # 오류 당시 살아 있는 실제 화면과 장부를 보존한다.
            if peer.exit_code is None:
                try:
                    peer.observe("failure")
                except Exception as observed:
                    result.setdefault("observationErrors", []).append(dict(role=peer.role, error=failure_record(observed, peer.output)))
    finally:
        close_owned(peers, result)
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    return result


def main():
    """새 격리 사용자와 정상 시계의 실제 두 TCP 사례만 선택 실행한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--case", choices=("removed", "fault", "all"), default="all")
    parser.add_argument("--lobby-port", type=int, default=17800)
    parser.add_argument("--game-port", type=int, default=17799)
    parser.add_argument("--peer-game-port", type=int, default=17801)
    args = parser.parse_args()
    ports = (args.lobby_port, args.game_port, args.peer_game_port)  # 서로 다른 실제 로컬 포트만 사용한다.
    if len(set(ports)) != 3 or any(port < 1 or port > 65535 for port in ports):
        parser.error("서로 다른1..65535 포트 필요")
    args.exe, args.game, args.output = args.exe.resolve(strict=True), args.game.resolve(strict=True), args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=False)
    result = dict(passed=False, cases=[])
    for kind in (("removed", "fault") if args.case == "all" else (args.case,)):  # 두 관문은 독립 결과/정상 종료로 기록한다.
        case = run_case(args, kind)
        result["cases"].append(case)
        result["passed"] = all(value["passed"] for value in result["cases"])
        (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(json.dumps(dict(kind=kind, passed=case["passed"], error=case.get("error")), ensure_ascii=False), flush=True)
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
