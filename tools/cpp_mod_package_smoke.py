#!/usr/bin/env python3
"""압축 해제된 제품과 동봉 관찰 예제로 실제 단일 미션 진입·대기만 검사한다."""
import argparse
import json
from pathlib import Path
import time

from build_mod_lan_probe import normalize_package
from cpp_lan_opponent import Peer, fields
from packet_execution_evidence import GUEST, read_execution


def diagnostic(report):
    """현재 제품이 보고한 MOD 진단의 값 사본을 읽는다."""
    rows = fields(report, "mod_diag")  # 합성 상태 대신 실제 보고 한 행을 사용한다.
    if len(rows) != 1:
        raise AssertionError("MOD 진단 행 수 불일치")
    return json.loads(rows[0][0])


def main():
    """배포본의 신뢰 자산과 동봉 JSON을 사용하고 자기 게임 자식만 정상 종료한다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 원본/개발 자산 경로를 받지 않는 실행 인자다.
    parser.add_argument("--package", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--example", choices=("session-observer", "hello-observer"), default="session-observer")  # 배포된 두 고정 관찰 예제만 선택한다.
    args = parser.parse_args()  # 모든 실행 자료는 이 압축 해제 디렉토리 아래에서 찾는다.
    package, output = args.package.resolve(strict=True), args.output.resolve()  # 기존 검사 결과를 덮어쓰지 않는다.
    output.mkdir(exist_ok=False)
    # 배포본에 필요한 실행 파일과 모드 자료가 있는지 확인한다.
    for leaf in ("Netstorm.exe", "modding/v0/mod-api.js", "modding/v0/mod-math.js", "modding/v0/acorn.mjs"):
        if not (package / leaf).is_file():
            raise RuntimeError("배포 실행 자료 누락: " + leaf)
    example = json.loads((package / "examples/modding" / (args.example + ".nsmod.json")).read_text(encoding="utf8"))  # ZIP의 실제 예제 원문이다.
    normalized = normalize_package(example)  # WB/Acorn 정적 검사이며 guest를 실행하지 않는다.
    peer = None  # 예외에서도 이 검사 자신이 만든 프로세스만 정리한다.
    result = dict(passed=False, package=str(package), normalized=normalized)  # 최종 관측과 종료 결과를 보존한다.
    try:
        peer = Peer(package / "Netstorm.exe", package / "game", output, "observer", 19800, 19799,
                    mod_probe=(normalized, json.loads(normalized)), mission="Tutorial2")
        peer.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="package-observer", version="1")))
        deadline = time.monotonic() + 60  # 실제 OS 시각으로 제한하며 게임 시계를 고정하지 않는다.
        first_game = None  # 원본 게임 시각의 절대 크기를 경과 초로 오인하지 않는 실제 시작 표본이다.
        # 실제 시간 60초 안에서 미션이 시작돼 진행할 때까지 보고를 확인한다.
        while time.monotonic() < deadline:
            report = peer.report()  # 미션의 실제 모달/VM/공개 시각을 관측한다.
            value = diagnostic(report)  # 공개 조회와 같은 실제 세션 스냅샷이다.
            state = (value["snapshot"] or {}).get("state") or {}  # 적재 전에는 snapshot/state가 null인 정상 경계를 기다린다.
            if value["active"] == 1 and state.get("sessionId") and not state.get("paused"):
                if first_game is None:
                    first_game = state["gameSeconds"]
            if first_game is not None and not state.get("paused", True) and state.get("gameSeconds", 0) >= first_game + 3:
                entries = read_execution(report)  # 실제 guest 생성/등록/시작 진입을 진단 스냅샷과 함께 대조한다.
                if value["active"] != 1 or any(entries[key] != 1 for key in GUEST):
                    raise AssertionError("배포 관찰 예제 guest 진입 계수 불일치")
                result["guestEntries"] = {key: entries[key] for key in GUEST}
                result["elapsedGameSeconds"] = state["gameSeconds"] - first_game
                result["diagnostic"] = value
                peer.observe("running-example")
                break
            # 표시 중인 실제 브리핑 버튼만 클릭하고 전투/생산 명령은 보내지 않는다.
            for row in fields(report, "raw_html_button"):
                if len(row) >= 2 and row[-2] == "1" and row[-1] in ("OK", "MORE", "Go!", "Begin", "Continue"):
                    peer.action("click", row[-1], 6)
                    break
            peer.call("netstorm_wait_frames", frames=12)
        else:
            peer.observe("timeout")
            raise TimeoutError("배포 관찰 예제의 실제 미션/tick 대기")
    except Exception as error:
        result["error"] = str(error)[:2048]
    finally:
        if peer is not None:
            peer.close()
            result["exitCode"] = peer.exit_code
            logs = b"\n".join(path.read_bytes() for path in (peer.user / "logs").glob("*.log"))  # 정상 종료 후 flush된 실제 로그만 확인한다.
            result["logSession"] = b'"mission":' in logs and example["manifest"]["id"].encode("utf8") in logs
            result["logTick"] = b'"sample":' in logs
            result["logPolicy"] = "info-buffered-until-warning-or-error"  # 정상 INFO만으로 디스크 로그 생성을 요구하지 않는다.
            result["passed"] = "error" not in result and peer.exit_code == 0 and "guestEntries" in result
            if args.example == "hello-observer":
                result["passed"] = result["passed"] and result["logSession"] and result["logTick"]  # 시작 경고가 연 파일에 후속 INFO도 기록되어야 한다.
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps({key: value for key, value in result.items() if key not in ("normalized", "diagnostic")}, ensure_ascii=False))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
