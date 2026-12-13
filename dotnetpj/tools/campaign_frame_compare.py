"""CPP와 DN의 캠페인 초반 프레임을 수집하고 시각·상태·화면 차이를 기록한다.

예외 PC에서 수집: python -X utf8 dotnetpj/tools/campaign_frame_compare.py --capture --out extracted/dotnet-campaign-2057
기존 자료 재분석: python -X utf8 dotnetpj/tools/campaign_frame_compare.py --out extracted/dotnet-campaign-2057
게임 상태를 바꾸는 입력은 CPP의 미션 시작 클릭뿐이며 아군 AI 자동 플레이는 켜지 않는다.
"""

import argparse
import collections
import json
import os
from pathlib import Path
import socket
import subprocess

from PIL import Image

import l2_compare
from l4a_mission_batch import diff_count

# 저장소 루트이며 실행 디렉터리와 무관하게 자료와 실행 파일을 찾는다.
ROOT = Path(__file__).resolve().parents[2]
# 논리 화면을 촬영할 시작 구간과 정기 간격이다. 상태 덤프는 매 프레임 수집한다.
EARLY_SHOTS = {1, 5, 6, 10, 30, 40, 60, 90}
# 서로 겹치지 않는 화면 영역이다. 합계는 1024×768 전체 픽셀 수다.
REGIONS = {
    "top": (0, 0, 1024, 30),
    "deck": (0, 30, 80, 688),
    "minimap": (0, 688, 80, 768),
    "world": (80, 30, 1024, 672),
    "bottom": (80, 672, 1024, 768),
}


def protected_hashes():
    """보호 원본과 CD의 경로·해시를 읽어 생성·수정·삭제를 함께 검출한다."""
    result = {}
    # 두 보호 디렉터리의 모든 파일을 동일한 순서로 감사한다.
    for folder in ("originals", "originalCD"):
        # 파일 내용만 읽으며 보호 디렉터리에는 기록하지 않는다.
        for path in sorted((ROOT / folder).rglob("*")):
            if path.is_file():
                result[path.relative_to(ROOT).as_posix()] = l2_compare.sha256(path)
    return result


def capture(engine, args, out):
    """새 사용자 루트에서 한 엔진만 실행하고 모든 프레임의 원시 상태를 보존한다."""
    dest = out / engine
    dest.mkdir()
    (dest / "user").mkdir()
    exe = ROOT / ("cpppj/build/bin/Release/Netstorm.exe" if engine == "cpp" else
                  "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe")
    data = ROOT / "extracted/dotnet-oracle-data"
    steps = []
    # 같은 프레임의 입력을 관측보다 앞에 배치하고 파일명은 프레임 번호를 그대로 쓴다.
    for frame in range(1, args.frames + 1):
        if engine == "cpp" and frame in args.play_frames:
            steps.append(f"{frame}\tclick-if\tPlay Mission")
        steps.append(f"{frame}\tsession-dump\t{(dest / f'f{frame:04d}.tsv').as_posix()}")
        if engine == "cpp" and frame in args.reports:
            steps.append(f"{frame}\treport\tclock{frame}")
        if frame in EARLY_SHOTS or frame in args.shots or frame % 60 == 0 or frame == args.frames:
            steps.append(f"{frame}\tsnapshot\t{(dest / f'f{frame:04d}.bmp').as_posix()}")
    script = dest / "steps.tsv"
    script.write_text("\n".join(steps) + "\n", encoding="utf-8")
    command = [str(exe)]
    if engine == "cpp":
        command += ["--run", str(data)]
    command += ["--mission", args.mission]
    if engine == "dn":
        command += ["--handle", "Youpson"]
    command += ["--window", "--mute-audio", "--frames", str(args.frames),
                "--fixed-frame-ms", str(args.frame_ms), "--fixed-unix-seconds", str(args.seed),
                "--set", l2_compare.OPTIONS, "--ui-script", str(script),
                "--ui-report", str(dest / "report.tsv")]
    # DN의 EXE는 apphost이므로 실행 로직을 담은 같은 디렉터리 DLL도 식별한다.
    dlls = {path.name: l2_compare.sha256(path) for path in sorted(exe.parent.glob("Netstorm*.dll"))} if engine == "dn" else {}
    metadata = {"argv": command, "host": socket.gethostname(), "requested_frames": args.frames,
                "exe_sha256": l2_compare.sha256(exe), "managed_sha256": dlls, "exit_code": None}
    env = dict(os.environ, NETSTORM_DATA=str(data), NETSTORM_USER_DATA=str(dest / "user"))
    try:
        with (dest / "console.txt").open("wb") as log:
            metadata["exit_code"] = subprocess.run(
                command, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT,
                timeout=300).returncode
    except subprocess.TimeoutExpired:
        metadata["timeout"] = True
    finally:
        (dest / "run.json").write_text(json.dumps(metadata, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{engine}: exit={metadata['exit_code']}", flush=True)


def index_dumps(dest):
    """world1을 관측한 실제 프레임과 시각을 모으고 미션 이전 덤프를 따로 센다."""
    index, nonworld = {}, 0
    # 실패로 중단된 실행도 존재하는 덤프까지만 읽어 증거를 유지한다.
    for path in sorted(dest.glob("f*.tsv")):
        rows = [line.split("\t") for line in path.read_text(encoding="ascii").splitlines()]
        if ["world", "1"] not in rows:
            nonworld += 1
            continue
        clock = l2_compare.frame_clock(rows)
        index[int(path.stem[1:])] = {"path": path, "clock": clock}
    return index, nonworld


def pixel_diff(left, right):
    """실제 논리 BMP의 전체·영역별 차이 픽셀 수를 센다."""
    first, second = Image.open(left).convert("RGB"), Image.open(right).convert("RGB")
    if first.size != (1024, 768) or second.size != first.size:
        raise ValueError("1024×768 논리 화면 조건 위반")
    return {"full": diff_count(first, second),
            **{name: diff_count(first, second, box) for name, box in REGIONS.items()}}


def analyze(out, dn_dir=None, report_name="comparison.json"):
    """같은 호스트 프레임과 같은 절대 게임 시각을 기록한다. 전투 시작 경과의 동등성을 뜻하지 않는다."""
    indexes, summary = {}, {"engines": {}, "same_frame": {}, "same_game_time": {},
                           "pixels": {}, "same_game_time_pixels": {},
                           "same_game_time_scope": "클라이언트 절대 게임 시각이며 전투 시작 경과는 별도로 정렬해야 한다"}
    # 양쪽 종료 상태와 실제 미션 덤프 범위를 먼저 확인한다.
    for engine in ("cpp", "dn"):
        directory = dn_dir if engine == "dn" and dn_dir is not None else out / engine
        indexes[engine], nonworld = index_dumps(directory)
        run = directory / "run.json"
        summary["engines"][engine] = {
            "run": json.loads(run.read_text(encoding="utf-8")) if run.exists() else None,
            "world_frames": len(indexes[engine]), "nonworld_frames": nonworld,
            "frame_label_mismatches": [frame for frame, row in indexes[engine].items()
                                       if frame != row["clock"]["frame"]],
            "first": next((row["clock"] for row in indexes[engine].values()), None),
            "last": next((row["clock"] for row in reversed(indexes[engine].values())), None),
        }
    cpp, dn = indexes["cpp"], indexes["dn"]
    # 같은 프레임은 시간이 다르더라도 그 사실과 원시 차이를 숨기지 않는다.
    for frame in sorted(cpp.keys() & dn.keys()):
        summary["same_frame"][frame] = l2_compare.compare(cpp[frame]["path"], dn[frame]["path"])
    by_time = collections.defaultdict(list)
    # 같은 시각이 반복되는 정지 구간에서도 첫 대응 프레임을 보존한다.
    for frame, row in dn.items():
        by_time[row["clock"]["game_bits"]].append(frame)
    # 게임 시각 비트까지 같은 쌍만 별도 비교하며 근삿값으로 상태를 고치지 않는다.
    for frame, row in cpp.items():
        matches = by_time.get(row["clock"]["game_bits"], [])
        if matches:
            other = matches[0]
            summary["same_game_time"][frame] = {"dn_frame": other,
                **l2_compare.compare(row["path"], dn[other]["path"])}
    # 정기 화면은 상태 덤프와 별개로 논리 픽셀 전체와 영역별로 비교한다.
    for left in sorted((out / "cpp").glob("f*.bmp")):
        right = (dn_dir or out / "dn") / left.name
        if right.exists():
            summary["pixels"][int(left.stem[1:])] = pixel_diff(left, right)
        match = summary["same_game_time"].get(int(left.stem[1:]))
        if match is not None:
            right = (dn_dir or out / "dn") / f"f{match['dn_frame']:04d}.bmp"
            if right.exists():
                summary["same_game_time_pixels"][int(left.stem[1:])] = {
                    "dn_frame": match["dn_frame"], **pixel_diff(left, right)}
    (out / report_name).write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"engines": {key: {field: value for field, value in row.items() if field != "run"}
                                    for key, row in summary["engines"].items()},
                      "same_frame_pairs": len(summary["same_frame"]),
                      "same_game_time_pairs": len(summary["same_game_time"]),
                      "pixels": summary["pixels"],
                      "same_game_time_pixels": summary["same_game_time_pixels"]}, ensure_ascii=False, indent=2))
    return summary


def main():
    """수집은 명시 옵션과 예외 호스트에서만 허용하고 기본 동작은 기존 자료 분석이다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--capture", action="store_true")
    parser.add_argument("--engine", choices=("cpp", "dn", "both"), default="both")
    parser.add_argument("--mission", default="dissolvedalliance", choices=l2_compare.MISSIONS)
    parser.add_argument("--frames", type=int, default=600)
    parser.add_argument("--frame-ms", type=int, default=25, help="고정 가상 시계의 프레임당 밀리초")
    parser.add_argument("--play-frames", default="5,30,60", help="CPP 미션 시작 조건부 클릭의 프레임 번호")
    parser.add_argument("--reports", default="", help="CPP의 벽시각·정지 상태도 관측할 프레임 번호")
    parser.add_argument("--seed", type=int, default=1760000000)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--dn-dir", type=Path, help="재수집한 DN 자료 경로로 기존 CPP와 게임 시각을 맞춰 분석한다")
    parser.add_argument("--shots", default="", help="추가 촬영 프레임 번호를 쉼표로 구분한다")
    parser.add_argument("--report", default="comparison.json", help="출력 디렉터리 안에 쓸 JSON 파일명")
    args = parser.parse_args()
    args.shots = {int(frame) for frame in args.shots.split(",") if frame}
    args.play_frames = {int(frame) for frame in args.play_frames.split(",") if frame}
    args.reports = {int(frame) for frame in args.reports.split(",") if frame}
    if args.frames < 1:
        parser.error("프레임 수는 1 이상이어야 한다")
    if not 1 <= args.frame_ms <= 60000:
        parser.error("고정 시각 간격은 1~60000ms이어야 한다")
    if Path(args.report).name != args.report:
        parser.error("보고서는 경로 대신 파일명만 지정한다")
    out = args.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    if args.capture:
        if socket.gethostname().lower() not in l2_compare.EXECUTION_HOSTS:
            parser.error("실제 창 수집은 AGENTS.md 예외 PC에서만 허용된다")
        before = protected_hashes()
        try:
            # SDL과 창 입력 수명이 겹치지 않도록 엔진 실행은 순차 처리한다.
            for engine in (("cpp", "dn") if args.engine == "both" else (args.engine,)):
                capture(engine, args, out)
        finally:
            after = protected_hashes()
            audit = {"files": len(before), "unchanged": before == after,
                     "changed": sorted(key for key in before.keys() | after.keys() if before.get(key) != after.get(key))}
            (out / f"protected-{args.engine}.json").write_text(
                json.dumps(audit, ensure_ascii=False, indent=2), encoding="utf-8")
            if not audit["unchanged"]:
                raise RuntimeError("보호 원본/CD 해시 변경")
    summary = analyze(out, args.dn_dir.resolve() if args.dn_dir else None, args.report)
    # 수집 실패를 픽셀 차이와 구별한다. 비교 불일치는 보고서에 남기며 수집 실패는 종료 2다.
    if any(row["run"] and row["run"].get("exit_code") != 0 for row in summary["engines"].values()):
        raise SystemExit(2)


if __name__ == "__main__":
    main()
