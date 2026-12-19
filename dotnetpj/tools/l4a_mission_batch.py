# 여러 미션의 진입·N프레임 논리 화면을 CPP 오라클과 DN 새 경로로 견준다 (R5-5b).
# 사용법(저장소 루트): python -X utf8 dotnetpj/tools/l4a_mission_batch.py --missions thewarbegins,tutorial1,surrounded --frames 40,90
# 데모 경로(데모 시작과 미션 시작은 별도 경로다. L2의 34경로 중 3데모에 해당)는 --demos 에 같은 키를 적는다.
# 예: python -X utf8 dotnetpj/tools/l4a_mission_batch.py --missions demostormrages,guardmyback,dissolvedalliance --demos demostormrages,guardmyback,dissolvedalliance --out extracted/dotnet-l4a-group5
# 각 미션·엔진마다 --window 1024x768 고정 조건으로 실행해 snapshot BMP를 남기고,
# 미니맵 일치(0~1픽셀)로 정렬을 가드한 뒤 전체·영역별 차이를 JSON로 요약한다.
# 실제 창이 뜨므로 AGENTS.md 예외 PC에서만 확인 없이 실행한다.
# 2026-12-07 R5-5b1용으로 추가했다.
# 2026-12-07 R5-5b2d용으로 데모 진입을 확장했다. L2(l2_compare.py)의 진입 규약을 따른다.
import argparse
import hashlib
import json
import os
import socket
import subprocess
import sys
from pathlib import Path
from PIL import Image, ImageChops

# 저장소 루트다. 호출 디렉터리에 의존하지 않는다.
ROOT = Path(__file__).resolve().parents[2]
# L2와 같은 고정 조건이다. 시각·RNG 정렬은 L2 방식을 따른다.
OPTIONS = "SCREENW=1024;SCREENH=768;WelcomeGiven=1;autoDemo=0;tellTips=0;currentLanguage=english"
# 패널 영역 정의다(좌, 위, 우, 아래).
PANELS = {
    "deck": (0, 0, 80, 688),
    "topbar": (0, 0, 1024, 30),
    "bottom": (0, 672, 1024, 768),
    "minimap": (0, 688, 80, 768),
}


def sha256(path):
    """파일 전체 SHA-256을 반환한다. 실행 파일 식별에 쓴다."""
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def entry_steps(engine, frames, demo=False, mission=""):
    """엔진·데모 여부에 따른 ui-script 진입부를 만든다. CPP 데모만 StartDemo 명령을 쓰고 DN 데모는 --demo로 연다.
    두 판본의 미션 직접 진입은 메뉴와 같은 경로라 같은 브리핑 닫기를 쓴다(2026-12-20 2.335)."""
    # L2의 진입 규약을 따른다. CPP 데모는 메뉴 클릭 대신 StartDemo 로 데모를 시작한다.
    # 2026-12-07 R5-5b2d 데모 3경로용으로 demo 분기를 추가했다.
    lines = []
    if engine == "cpp" and demo:
        lines.append(f"5\tscript-command\tStartDemo,{mission}")
    elif not demo:
        # 검증된 순서(1.169)를 유지한다. 미션 안에서는 같은 이름의 버튼이 없어 조용히 넘어간다.
        lines.append("5\tclick-if\tPlay Mission")
        lines.append("30\tclick-if\tPlay Mission")
    for frame in frames:
        lines.append(f"{frame}\tsnapshot\t{{OUT}}/f{frame}.bmp")
    return "\n".join(lines) + "\n"


def run_mission(engine, mission, frames, out_dir, seed, demo=False):
    """한 미션·한 엔진을 새 사용자 루트로 실행하고 프레임별 BMP를 남긴다."""
    # L2의 진입 인자 규약을 따른다. CPP 데모는 --mission 없이 StartDemo 로 들어가고,
    # DN 데모는 --mission 과 --handle 에 --demo 를 더한다(DN --demo 는 데모 1을 강제한다).
    # 2026-12-07 R5-5b2d 데모 3경로용으로 demo 분기를 추가했다.
    dest = out_dir / mission / engine
    dest.mkdir(parents=True, exist_ok=True)
    steps = (dest / "steps.tsv")
    steps.write_text(entry_steps(engine, frames, demo=demo, mission=mission).replace("{OUT}", dest.as_posix()), encoding="utf-8")
    exe = ROOT / ("cpppj/build/bin/Release/Netstorm.exe" if engine == "cpp"
                  else "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe")
    data = ROOT / "extracted/dotnet-oracle-data"
    args = [str(exe)]
    if engine == "cpp":
        args += ["--run", str(data)]
    if not demo or engine == "dn":
        args += ["--mission", mission]
    if engine == "dn":
        args += ["--handle", "Youpson"]
        if demo:
            args += ["--demo"]
    args += ["--window", "--mute-audio", "--frames", str(max(frames) + 30), "--fixed-frame-ms", "25",
             "--fixed-unix-seconds", str(seed), "--set", OPTIONS,
             "--ui-script", str(steps), "--ui-report", str(dest / "report.tsv")]
    env = dict(os.environ, NETSTORM_USER_DATA=str(dest / "user"), NETSTORM_DATA=str(data))
    result = {"exe_sha256": sha256(exe), "host": socket.gethostname()}
    with (dest / "console.txt").open("wb") as log:
        try:
            process = subprocess.run(args, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=300)
            result["exit_code"] = process.returncode
        except subprocess.TimeoutExpired:
            result["timeout"] = True
    (dest / "run.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    return result


def diff_count(a, b, box=None):
    """두 BMP의 다른 픽셀 수를 센다. 영역을 주면 그 안만 본다."""
    if box is not None:
        a, b = a.crop(box), b.crop(box)
    return sum(1 for pixel in ImageChops.difference(a, b).getdata() if pixel != (0, 0, 0))


def main():
    """지정한 미션들을 순서대로 견주고 미니맵 가드와 함께 JSON 요약을 쓴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--missions", required=True, help="쉼표로 구분한 미션 키 목록")
    parser.add_argument("--frames", default="40,90", help="쉼표로 구분한 촬영 프레임 목록")
    parser.add_argument("--seed", type=int, default=1760000000, help="고정 유닉스 시각")
    parser.add_argument("--out", default="extracted/dotnet-l4a-missions", help="산출물 루트(저장소 상대)")
    parser.add_argument("--demos", default="", help="쉼표로 구분한 데모 경로 키 목록(L2의 3데모, StartDemo/--demo 진입)")
    args = parser.parse_args()
    missions = [m for m in args.missions.split(",") if m]
    demos = {m for m in args.demos.split(",") if m}
    frames = sorted(int(f) for f in args.frames.split(",") if f)
    out = ROOT / args.out
    summary = {}
    for mission in missions:
        entry = {}
        demo = mission in demos
        for engine in ("cpp", "dn"):
            result = run_mission(engine, mission, frames, out, args.seed, demo=demo)
            entry[engine] = result
            if result.get("exit_code", 1) != 0:
                entry["failed"] = engine
        entry["frames"] = {}
        for frame in frames:
            a = out / mission / "cpp" / f"f{frame}.bmp"
            b = out / mission / "dn" / f"f{frame}.bmp"
            if not a.exists() or not b.exists():
                entry["frames"][str(frame)] = {"missing": True}
                continue
            ia = Image.open(a).convert("RGB")
            ib = Image.open(b).convert("RGB")
            row = {"full": diff_count(ia, ib)}
            for name, box in PANELS.items():
                row[name] = diff_count(ia, ib, box)
            row["aligned"] = row["minimap"] <= 1
            entry["frames"][str(frame)] = row
        summary[mission] = entry
    (out / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(summary, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
