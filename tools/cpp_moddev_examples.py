#!/usr/bin/env python3
"""moddev 세 예제를 실제 cpppj 설치 저장소와 Tutorial2에서 확인한다."""
import argparse
import hashlib
import json
from pathlib import Path
import time

from build_mod_lan_probe import normalize_package
from cpp_lan_opponent import Peer, fields
from packet_execution_evidence import GUEST, read_execution

ROOT = Path(__file__).resolve().parents[1]  # 제품 실행과 분리된 소스 문서의 기준 경로다.
PRIEST_TYPE = 158  # 패치판 RawCarrierArrival·RawConstructionNotice의 실제 사제 TYPE 번호다.


def hashes(paths):
    """보호 파일과 설치본의 내용·파일 목록을 전후 대조할 해시를 만든다."""
    result = {}  # 검사 전의 같은 파일 이름과 SHA256을 유지한다.
    for base in paths:  # 지정한 디렉터리 밖 사용자 저장소는 열지 않는다.
        for file in sorted(base.rglob("*")) if base.is_dir() else [base]:  # 디렉터리는 파일만 해시한다.
            if file.is_file():
                result[str(file.relative_to(ROOT))] = hashlib.sha256(file.read_bytes()).hexdigest()
    return result


def prepare(user, package, normalized):
    """새 격리 루트에 다중 모듈을 포함한 실제 Store 표현을 준비한다."""
    user.mkdir()
    saves = user / "Saves"  # 기존 사용자 설정이나 설치 자료를 덮지 않는다.
    saves.mkdir()
    installed = user / "Mods" / package["manifest"]["id"]  # 검증된 manifest ID만 디렉터리로 쓴다.
    installed.mkdir(parents=True)
    (installed / "manifest.json").write_text(json.dumps(package["manifest"], ensure_ascii=False), encoding="utf8")
    for name, source in package["modules"].items():  # 실제 WB 검증기가 허용한 상대 경로만 새 루트 안에 배치한다.
        target = (installed / name).resolve()
        if not target.is_relative_to(installed.resolve()):
            raise ValueError("모듈 경로 이탈")
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(source, encoding="utf8", newline="\n")
    state = dict(version=1, mods=[dict(package=normalized, enabled=True, lastError=None)])  # 제품 Store가 파일/원문/AST를 다시 검증한다.
    (saves / "mods.json").write_text(json.dumps(state, ensure_ascii=False), encoding="utf8")


def run(package_root, output, example, index):
    """미션의 실제 guest 사건·로그·선택 효과와 정상 종료를 관측한다."""
    package = json.loads(example.read_text(encoding="utf8"))  # 실제 문서에 동봉한 패키지다.
    normalized = normalize_package(package)
    user = output / (example.stem + "-user")  # 모든 시험 사용자는 extracted 아래 새 경로만 쓴다.
    prepare(user, package, normalized)
    peer = None  # 자기 자식 하나만 반납한다.
    result = dict(example=example.name, passed=False, normalizedSha256=hashlib.sha256(normalized.encode("utf8")).hexdigest())
    try:
        peer = Peer(package_root / "Netstorm.exe", package_root / "game", output, example.stem,
                    20800 + index * 10, 20799 + index * 10, resume_user=user, mission="Tutorial2")
        peer.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="moddev-examples", version="1")))
        first = None  # 현재 게임 시각의 절대 크기 대신 두 실제 표본의 차이를 사용한다.
        deadline = time.monotonic() + 75
        while time.monotonic() < deadline:  # 전투 속도나 승리 조건은 변경하지 않는다.
            report = peer.report()
            rows = fields(report, "mod_diag")
            if len(rows) != 1:
                raise AssertionError("MOD 진단 행 누락")
            diag = json.loads(rows[0][0])
            state = (diag.get("snapshot") or {}).get("state") or {}  # 준비 전의 null은 정상 대기 상태다.
            if diag["active"] == 1 and state.get("sessionId") and not state.get("paused", True):
                if first is None:
                    first = state["gameSeconds"]
                if state["gameSeconds"] >= first + 4:
                    entries = read_execution(report)
                    if any(entries[key] != 1 for key in GUEST):
                        raise AssertionError("실제 guest 생성·등록·시작 계수 불일치")
                    result.update(guestEntries={key: entries[key] for key in GUEST}, elapsedGameSeconds=state["gameSeconds"] - first,
                                  snapshot=diag["snapshot"], active=diag["active"])
                    peer.observe("example-running")
                    break
            for row in fields(report, "raw_html_button"):  # 실제 보이는 브리핑의 버튼만 정상 입력으로 누른다.
                if len(row) >= 2 and row[-2] == "1" and row[-1] in ("OK", "MORE", "Go!", "Begin", "Continue"):
                    peer.action("click", row[-1], 6)
                    break
            peer.call("netstorm_wait_frames", frames=12)
        else:
            peer.observe("timeout")
            raise TimeoutError("실제 예제 사건 대기")
    except Exception as error:
        result["error"] = str(error)
    finally:
        if peer is not None:
            peer.close()
            result["exitCode"] = peer.exit_code
            logs = "\n".join(file.read_text(encoding="utf8", errors="replace") for file in (user / "logs").glob("*.log"))
            prefix = "tutorial-0" + str(index + 1) + " "  # 예제가 실제로 만든 행만 뽑는다.
            events = []
            for line in logs.splitlines():  # 종료 시 flush된 로그에서 JSON 원문을 읽는다.
                if prefix in line:
                    events.append(json.loads(line.split(prefix, 1)[1]))
            result["events"] = events
            names = [event["event"] for event in events]
            required = ("start", "tick") if index < 2 else ("start", "request", "result", "selection")
            result["passed"] = ("error" not in result and result.get("active") == 1 and peer.exit_code == 0
                                and all(name in names for name in required))
            if index == 2 and result["passed"]:
                selections = [event["selection"] for event in events if event["event"] == "selection"]
                result["passed"] = all(row["typeId"] == PRIEST_TYPE and row["owner"] == result["snapshot"]["state"]["localOwner"] for row in selections)
        (output / (example.stem + "-result.json")).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
    return result


def main():
    """보호 해시를 확인하며 문서 예제만 순차 실행하고 결과를 보존한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--package", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--example", choices=("01-observer", "02-modules", "03-selection"))  # 교정한 경로만 재검사할 때 사용한다.
    args = parser.parse_args()
    package_root, output = args.package.resolve(strict=True), args.output.resolve()
    if not output.is_relative_to(ROOT / "extracted"):
        raise ValueError("시험 루트는 extracted 아래여야 함")
    output.mkdir(exist_ok=False)
    protected = [ROOT / "AGENTS.md", ROOT / "originals", ROOT / "originalCD", package_root]  # 원본·설치본과 실제 사용자 저장소를 분리한다.
    before = hashes(protected)
    results = []  # 실패해도 이후 예제를 수행하며 각 최초 결과를 남긴다.
    # moddev 예제를 하나씩 실제 설치본에서 실행해 결과를 모은다.
    for index, example in enumerate(sorted((ROOT / "moddev/examples").glob("*.nsmod.json"))):
        if args.example and example.name != args.example + ".nsmod.json":
            continue
        results.append(run(package_root, output, example, index))
    unchanged = before == hashes(protected)
    summary = dict(passed=unchanged and len(results) == (1 if args.example else 3) and all(row["passed"] for row in results),
                   protectedFiles=len(before), protectedUnchanged=unchanged, results=results)
    (output / "result.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps(dict(passed=summary["passed"], protectedFiles=len(before), protectedUnchanged=unchanged,
                          examples=[{key: row.get(key) for key in ("example", "passed", "exitCode", "error")} for row in results]), ensure_ascii=False))
    return 0 if summary["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
