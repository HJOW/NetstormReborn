#!/usr/bin/env python3
"""moddev 튜토리얼의 세 예제를 실제 dotnetpj 배포본의 두 번째 훈련에서 실행해 로그를 확인한다.

예: python tools/dn_moddev_examples.py --exe <압축 해제본>/Netstorm.exe --output extracted/moddev-dn
실제 창을 하나씩 띄우므로 AGENTS.md의 실행 허용 범위에서만 쓴다. 사용자 폴더는 --output 아래에 새로 만든다.
2026-12-26 DN 2.478(DN-MODDEV-1)에서 추가했다. cpppj 쪽은 tools/cpp_moddev_examples.py다.
"""
import argparse
import json
import os
from pathlib import Path
import subprocess
import time

from build_mod_lan_probe import normalize_package
from cpp_moddev_examples import PRIEST_TYPE, prepare

ROOT = Path(__file__).resolve().parents[1]  # 저장소 루트다.
SETTINGS = "intro=1;welcomeGiven=1;tellTips=0;autoDemo=0;passedDiags=1;sound=0;music=0;currentLanguage=english"  # 인트로 영상·첫 안내·소리를 끈 시험 설정이다.

BUTTONS = ("OK", "MORE", "Go!", "Begin", "Continue")  # 브리핑과 첫 안내 창에 나오는 영어 단추다. 없으면 건너뛴다.


def events(user, index):
    """예제가 남긴 tutorial-0N 로그 줄의 JSON을 순서대로 돌려준다."""
    prefix = f"tutorial-0{index + 1} "  # 예제마다 정해진 접두어다.
    text = "".join(file.read_text(encoding="utf-8-sig", errors="replace") for file in sorted((user / "logs").glob("*.log")))
    return [json.loads(line.split(prefix, 1)[1]) for line in text.splitlines() if prefix in line]


def complete(found, index):
    """예제가 약속한 사건이 모두 나왔는지 본다. 첫 두 예제는 게임 시각 4초 이상의 tick까지 기다린다."""
    names = [event["event"] for event in found]
    if index == 2:
        return all(name in names for name in ("start", "request", "result", "selection"))
    return "start" in names and names.count("tick") >= 4


def run(exe, output, example, index):
    """예제 하나를 켠 채 미션에 들어가 브리핑을 닫고 사건과 정상 종료를 확인한다."""
    package = json.loads(example.read_text(encoding="utf8"))  # 문서에 실린 그대로의 패키지다.
    user = output / (example.name.split(".")[0] + "-user")
    prepare(user, package, normalize_package(package))
    follow, shot = user / "follow.txt", output / (example.name.split(".")[0] + ".bmp")
    follow.write_text("", encoding="utf8")
    result = dict(example=example.name, passed=False)
    with (user / "stdout.log").open("wb") as log:
        process = subprocess.Popen([str(exe), "--window", "--width", "800", "--height", "600", "--mute-audio", "--mission", "Tutorial2",
                                    "--ui-follow", str(follow), "--set", SETTINGS],
                                   stdout=log, stderr=subprocess.STDOUT, cwd=exe.parent, env=dict(os.environ, NETSTORM_USER_DATA=str(user)))
        try:
            deadline = time.monotonic() + 90
            time.sleep(12)
            # 브리핑과 안내 창의 보이는 단추를 누르며 사건을 기다린다. 전투 상태는 바꾸지 않는다.
            while time.monotonic() < deadline and process.poll() is None and not complete(events(user, index), index):
                with follow.open("a", encoding="utf8", newline="\n") as file:
                    file.write("".join(f"3\tclick-if\t{label}\n" for label in BUTTONS))
                time.sleep(2)
            with follow.open("a", encoding="utf8", newline="\n") as file:
                file.write(f"5\tsnapshot\t{shot}\n30\tquit\n")
            result["exitCode"] = process.wait(timeout=30)
        finally:
            if process.poll() is None:  # 이 도구가 띄운 프로세스만 끝낸다.
                process.kill()
                process.wait()
    found = result["events"] = events(user, index)
    result["passed"] = result.get("exitCode") == 0 and complete(found, index)
    if index == 2 and result["passed"]:  # 큐 수용과 별도로 자기 사제가 실제로 선택됐는지 본다.
        chosen = [event["selection"] for event in found if event["event"] == "selection"]
        result["passed"] = all(row["typeId"] == PRIEST_TYPE and row["owner"] == found[0]["state"]["localOwner"] for row in chosen)
    return result


def main():
    """세 예제를 차례로 돌리고 result.json에 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", required=True, type=Path, help="배포 압축 해제본의 Netstorm.exe")
    parser.add_argument("--output", required=True, type=Path, help="extracted 아래의 새 폴더")
    args = parser.parse_args()
    exe, output = args.exe.resolve(strict=True), args.output.resolve()
    if not output.is_relative_to(ROOT / "extracted"):
        raise ValueError("시험 폴더는 extracted 아래여야 합니다")
    output.mkdir()
    # 배포본에 들어 있는 예제를 쓰므로 문서와 게임을 함께 확인한다.
    results = [run(exe, output, example, index) for index, example in enumerate(sorted((exe.parent / "moddev/examples").glob("*.nsmod.json")))]
    passed = len(results) == 3 and all(row["passed"] for row in results)
    (output / "result.json").write_text(json.dumps(dict(passed=passed, results=results), ensure_ascii=False, indent=2), encoding="utf8")
    # 예제마다 통과 여부, 종료 코드, 앞 8개 사건을 출력한다.
    for row in results:
        print(row["example"], row["passed"], row.get("exitCode"), [event["event"] for event in row["events"]][:8])
    return 0 if passed else 1


if __name__ == "__main__":
    raise SystemExit(main())
