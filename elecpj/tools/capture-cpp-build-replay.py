"""Electron에서 확인한 같은 .rec를 격리된 C++ 실제 창에서 재생해 원문 증거를 보존한다.

사용: python -X utf8 elecpj/tools/capture-cpp-build-replay.py --input extracted/<Electron 결과>
      --exe <관측 Netstorm.exe> --game <자료 사본> --output extracted/<새 결과>
AGENTS 창 실행 규칙 대상이며 공격·포획·희생·승리 명령을 사용하지 않는다.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import struct
import subprocess

# 새 출력은 저장소의 격리된 조사 경로에서만 만든다.
REPOSITORY = Path(__file__).resolve().parents[2]


def sha(data):
    """원문 파일 바이트를 변환하지 않고 해시로 식별한다."""
    return hashlib.sha256(data).hexdigest()


def snapshot(file, kind):
    """실제 전체 Session에서 해당 제단의 원문 슬롯·등록·SP 비트를 읽는다."""
    rows = [line.split("\t") for line in file.read_text(encoding="utf-8").splitlines()]
    if not rows or rows[0] != ["netstorm_session_dump", "1"]:
        raise ValueError("C++ Session 덤프 판번호 오류")
    objects = []  # 다른 종류나 free 슬롯을 완성된 제단으로 합치지 않는다.
    # 덤프 행에서 slot 행만 골라 50바이트 객체 기록을 해석한다.
    for row in rows:
        if row[0] != "slot":
            continue
        raw = bytes.fromhex(row[2])
        if len(raw) != 50:
            raise ValueError("C++ PATCH 슬롯 폭 오류")
        if raw[10] == kind and not (raw[11] & 3) and raw[34] == 1:
            objects.append({"sid": int(row[1]), "vtable": struct.unpack_from("<I", raw)[0],
                            "x": struct.unpack_from("<f", raw, 14)[0], "y": struct.unpack_from("<f", raw, 18)[0],
                            "hp": struct.unpack_from("<I", raw, 26)[0], "flags": raw[40], "raw": raw.hex()})
    player = bytes.fromhex(next(row[2] for row in rows if row[0] == "player" and row[1] == "1"))
    sp = next(row for row in rows if row[0] == "sp")
    return {"objects": objects, "registered": list(struct.unpack_from("<4I", player, 0x8c)),
            "sp": sp, "frame": next(row[1:] for row in rows if row[0] == "frame")}


def main():
    """검증된 기록만 복사하고 실제 C++ 입력·덤프·종료와 실행본 출처를 새 폴더에 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 실행과 출력 범위를 명시하게 한다.
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--exe", required=True, type=Path)
    parser.add_argument("--game", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    source, exe, game = args.input.resolve(strict=True), args.exe.resolve(strict=True), args.game.resolve(strict=True)
    output = args.output.resolve()
    if not output.is_relative_to(REPOSITORY / "extracted") or output == REPOSITORY / "extracted":
        parser.error("출력은 extracted 하위 새 폴더여야 합니다")
    reference = json.loads((source / "report.json").read_text(encoding="utf-8"))
    if reference.get("failure") or reference.get("exit", {}).get("code") != 0 or reference.get("errors") or reference.get("external"):
        parser.error("정상 종료·검증한 Electron 실제 기록 자료가 필요합니다")
    record = (source / "UserData/Captures/BuildRecords/d/0.rec").read_bytes()
    if sha(record) != reference["record"]["sha256"]:
        parser.error("Electron 기록 파일의 원문 해시 불일치")
    output.mkdir(parents=True, exist_ok=False)
    user = output / "UserData"  # 실제 Saved Games·원본 게임 자료는 쓰지 않는다.
    records = user / "Captures/BuildRecords/d"
    records.mkdir(parents=True)
    (records / "0.rec").write_bytes(record)
    steps = []  # 일반 미션 진입·개발자 보조 키·기록 재생·읽기 관측만 사용한다.
    # 지정한 프레임에서 화면, 클릭, Session 덤프, 보고를 수행할 단계를 차례로 실행한다.
    for frame, operation, argument in [
        (100, "snapshot", str(output / "briefing.bmp")),
        (110, "click-if", "Play Mission"),
        (180, "session-dump", str(output / "before.session.tsv")),
        (180, "report", "before"),
        (190, "command", "ToggleDebug,0,5612676"),
        (200, "key", "ctrl+f7"),
        (204, "session-dump", str(output / "initial.session.tsv")),
        (204, "report", "initial"),
        (950, "session-dump", str(output / "after.session.tsv")),
        (950, "snapshot", str(output / "completed.bmp")),
        (950, "report", "after"),
    ]:
        steps.append(f"{frame}\t{operation}\t{argument}")
    script = output / "steps.tsv"
    script.write_text("\n".join(steps) + "\n", encoding="utf-8")
    command = [str(exe), "--run", str(game), "--window", "--no-audio", "--frames", "980",
               "--fixed-frame-ms", "25", "--mission", "thewarbegins",
               "--set", "SCREENW=1024;SCREENH=768;welcomeGiven=1;tellTips=0;autoDemo=0;currentLanguage=english;edgeScroll=0",
               "--ui-script", str(script), "--ui-report", str(output / "report.tsv")]
    result = {"passed": False, "command": command, "exeSha256": sha(exe.read_bytes()),
              "recordSha256": sha(record), "source": str(source.relative_to(REPOSITORY))}
    try:
        # 원래 제품 입력 큐와 고정 프레임만 실행하고 실제 OS 종료를 기다린다.
        with (output / "stdout.log").open("wb") as stdout, (output / "stderr.log").open("wb") as stderr:
            run = subprocess.run(command, cwd=exe.parent, env=dict(os.environ, NETSTORM_USER_DATA=str(user)),
                                 stdout=stdout, stderr=stderr, timeout=120, check=False)
        result["exitCode"] = run.returncode
        if run.returncode != 0:
            raise RuntimeError(f"C++ 실제 종료 코드 {run.returncode}")
        result["observations"] = {}
        # 같은 실행의 세 시점 원문과 해시를 모두 보존한다.
        for label in ["before", "initial", "after"]:
            file = output / f"{label}.session.tsv"
            result["observations"][label] = {"sha256": sha(file.read_bytes()), **snapshot(file, reference["plan"]["type"])}
        final = result["observations"]["after"]
        built = [item for item in final["objects"] if item["x"] == reference["plan"]["x"] and item["y"] == reference["plan"]["y"]]
        if len(built) != 1 or (built[0]["flags"] & 9) or built[0]["sid"] not in final["registered"]:
            raise AssertionError("C++ 같은 기록의 실제 제단 완성/등록을 확인하지 못했습니다")
        result["built"] = built[0]
        result["passed"] = True  # 실제 실행·완성 관문 뒤에만 표시하며 C++↔JS 전체 동일성 판정은 아니다.
    except Exception as error:
        result["failure"] = repr(error)
    finally:
        result["sources"] = {str(file.relative_to(REPOSITORY)).replace("\\", "/"): sha(file.read_bytes()) for file in [
            Path(__file__).resolve(), REPOSITORY / "cpppj/src/client/ClientBuildReplay.cpp",
            REPOSITORY / "cpppj/src/client/RawBuildReplay.cpp", REPOSITORY / "cpppj/src/client/AiDebugCommandInput.cpp"]}
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(json.dumps(result, ensure_ascii=False))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
