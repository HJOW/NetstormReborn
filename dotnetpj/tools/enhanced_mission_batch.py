# 「향상된 에셋 사용」을 끈 실행과 켠 실행의 논리 화면이 같은지 34경로(31미션·3데모)에서 확인한다 (DN-ENH-5).
# 사용법(저장소 루트): python -X utf8 dotnetpj/tools/enhanced_mission_batch.py [--only thewarbegins,surrounded] [--out extracted/dn-enh5]
# 같은 고정 시각·난수로 두 번 실행해 snapshot BMP를 견주고, 켠 실행이 묶음을 실제로 썼는지와 종료 코드를 함께 본다.
# 실제 창이 뜨므로 AGENTS.md 예외 PC에서만 확인 없이 실행한다. 2026-12-25 DN 2.453에서 추가했다.
import argparse
import json
import os
import subprocess
import sys
from pathlib import Path

from l2_compare import DEMOS, MISSIONS
from l4a_mission_batch import ROOT, entry_steps

# 두 실행의 공통 옵션이다. 1920×1080 표시는 1280×720 논리 화면을 키우므로 두 배 층을 쓴다.
OPTIONS = "SCREENW=1920;SCREENH=1080;fsr1=1;WelcomeGiven=1;autoDemo=0;tellTips=0;currentLanguage=english"
# 확인할 프레임이다. 진입 직후와 전투가 움직이기 시작한 뒤를 본다.
FRAMES = (60, 240)


def run(mission, demo, enhanced, folder):
    """한 경로를 한 상태로 실행하고 종료 코드와 화면 파일, 두 배 층을 쓴 횟수를 돌려준다."""
    folder.mkdir(parents=True, exist_ok=True)
    steps = folder / "steps.tsv"
    steps.write_text(entry_steps("dn", FRAMES, demo, mission).replace("{OUT}", folder.as_posix()), encoding="utf-8")
    args = [str(ROOT / "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe"), "--mission", mission, "--handle", "Youpson",
            *(["--demo"] if demo else []), "--window", "--mute-audio", "--frames", str(max(FRAMES) + 10), "--fixed-frame-ms", "25",
            "--fixed-unix-seconds", "1760000000", "--set", f"{OPTIONS};enhancedAssets={int(enhanced)}",
            "--ui-script", str(steps), "--ui-report", str(folder / "report.tsv")]
    env = dict(os.environ, NETSTORM_USER_DATA=str(folder / "user"), NETSTORM_GFX_DIAG="1")
    done = subprocess.run(args, cwd=ROOT, env=env, capture_output=True, timeout=300)
    # Windows 콘솔 출력은 시스템 코드 페이지, 그 밖은 UTF-8이다.
    text = (done.stdout + done.stderr).decode("oem" if os.name == "nt" else "utf-8", "replace")
    (folder / "console.txt").write_text(text, encoding="utf-8")
    return done.returncode, [(folder / f"f{frame}.bmp").read_bytes() if (folder / f"f{frame}.bmp").exists() else None for frame in FRAMES], \
        next((line for line in text.splitlines() if line.startswith("향상된 에셋 합성")), "")


def main():
    """경로마다 끔·켬을 실행해 표를 만들고, 다른 것이 하나라도 있으면 1로 끝낸다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--only", default="", help="쉼표로 구분한 미션 키(데모는 demo:키)")
    parser.add_argument("--out", default="extracted/dn-enh5", help="산출물 폴더(저장소 상대)")
    args = parser.parse_args()
    routes = [(m, False) for m in MISSIONS] + [(m, True) for m in DEMOS]
    if args.only:
        wanted = set(args.only.split(","))
        routes = [r for r in routes if ("demo:" if r[1] else "") + r[0] in wanted]
    rows, bad = [], 0
    # 경로를 하나씩 끔·켬 순서로 실행한다.
    for mission, demo in routes:
        name = ("demo:" if demo else "") + mission
        base = ROOT / args.out / name.replace(":", "-")
        off_code, off, _ = run(mission, demo, False, base / "off")
        on_code, on, used = run(mission, demo, True, base / "on")
        ok = off_code == on_code == 0 and None not in off and off == on and bool(used)
        bad += not ok
        rows.append({"route": name, "ok": ok, "exit": [off_code, on_code], "same": [a is not None and a == b for a, b in zip(off, on)], "composed": used})
        print(name, "통과" if ok else "실패", rows[-1], flush=True)
    (ROOT / args.out / "summary.json").write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{len(rows) - bad}/{len(rows)} 통과")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
