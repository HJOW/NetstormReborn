"""실제 로컬 R/메타 두 참가자의 채팅과 전투 시작을 관측한다."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time

from cpp_lan_opponent import battle_ready, fields
from cpp_deck_reactivation_smoke import protection

ROOT = Path(__file__).resolve().parents[1]  # 소유 게임/도구/에셋의 저장소 경로다.
sys.path.insert(0, str(ROOT / "tools/testing"))
from native_menu_start import run_menu


def chat_state(report):
    """16진수 입력 바이트와 실제 Console 표시 비트를 읽는다."""
    return {"inputs": [{"token": row[0], "hex": row[1], "text": bytes.fromhex(row[1]).decode("latin-1")} for row in fields(report, "raw_chat_input")],
            "windows": fields(report, "raw_chat_window"),
            "consoleVisible": any((int(row[1]) & 1) and int(row[2]) != 0 and (int(row[4]) & 1) for row in fields(report, "raw_chat_window"))}


def observations(path):
    """완성된 프레임별 보고를 읽으며 메타 준비와 실제 전투를 구별한다."""
    text = path.read_text(encoding="utf-8")
    markers = list(re.finditer(r"(?m)^frame\t(\d+)\t([^\n]*)\n", text))
    result = []
    for index, marker in enumerate(markers):  # 같은 실제 보고 구간의 상태만 묶는다.
        report = text[marker.end():markers[index + 1].start() if index + 1 < len(markers) else len(text)]
        state = chat_state(report)
        state.update(frame=int(marker[1]), tag=marker[2], page=fields(report, "page"), captions=fields(report, "raw_nsinfo_caption"), controls=fields(report, "raw_nsinfo_control"), battleReady=battle_ready(report))
        result.append(state)
    return result


def run_client(output, data, role, port, without_input=False):
    """원문 로컬 검색·키·좌표 클릭을 같은 유한 CLI 큐로 실행한다."""
    folder = output / role
    folder.mkdir()
    steps = [(5, "snapshot", str(folder / "ready.bmp")), (20, "click", "Multiplayer"),
             (40, "text", "LocalHost" if role == "host" else "OpponentBot"),
             (55, "click", "screen:480,420"), (90, "report", "fort"), (100, "test-local-server-search", "local")]
    for frame in range(150, 751, 30):  # 실제 안내가 있을 때만 OK 버튼을 누른다.
        steps.extend([(frame, "click-if", "OK"), (frame + 1, "report", "entry")])
    if role == "bot":
        steps.extend([(700, "script-command", f"Config,gameServerPort={port + 99}"), (701, "report", "port-aligned")])  # Native Listen 뒤 실제 Config 명령으로 공통 접속 대상 포트만 맞춘다. 기존 리스너는 별도 포트를 유지한다.
    point = "screen:350,110" if role == "host" else "screen:260,140"  # 서로 다른 초기 카메라에서 같은 첫 링의 관측 좌표다.
    steps.extend([(760, "click", point), (770, "report", "room")])
    for index, y in enumerate((43,) if role == "host" else (84,)):  # 자기 슬롯의 준비 버튼만 활성이고 타 참가자는 클릭을 거부한다.
        steps.append((920 + index * 3, "click", f"screen:8,{y}"))
    steps.extend([(960, "report", "prepared"), (961, "snapshot", str(folder / "prepared.bmp"))])
    if role == "bot" and not without_input:
        steps.extend([(1050, "key", "f3"), (1055, "key", "enter"), (1060, "text", "nativepending"), (1070, "report", "typed")])
    elif role == "host":
        steps.extend([(1200, "click", "screen:80,63"), (1210, "report", "start")])
    steps.extend([(1350, "report", "after"), (1351, "snapshot", str(folder / "after.bmp")), (1480, "report", "end")])
    script = folder / "steps.tsv"
    script.write_text("".join(f"{frame}\t{op}\t{argument}\n" for frame, op, argument in sorted(steps)), encoding="utf-8")
    settings = (f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;SCREENW=1024;SCREENH=768;currentLanguage=english;"
                f"registeredSubId={6357003 if role == 'host' else 6357004};rootServerBasePort={port};rootServerBroadcastPort={port + 1};"
                f"gameServerPort={port + (99 if role == 'host' else 101)};lastMultiplayerFort=Native{role};passedDiags=1;tracelevel=29")
    command = [str(ROOT / "cpppj/build/bin/Release/Netstorm.exe"), "--run", str(data), "--window", "--no-audio", "--set", settings,
               "--frames", "1700", "--ui-script", str(script), "--ui-report", str(folder / "report.tsv")]  # 최종 관측 뒤 양쪽 생존 여유를 두어 유한 호스트 종료의 재접속을 NB12 실패로 세지 않는다.
    with (folder / "client.log").open("wb") as log:
        return run_menu(command, cwd=data, env=dict(os.environ, NETSTORM_USER_DATA=str(folder / "user")), log=log, ready_file=folder / "ready.bmp", timeout=110)


def main():
    """새 격리 환경에서 양끝을 실행하고 준비·완료 관측을 구별한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--port", type=int, default=20780)
    parser.add_argument("--without-input", action="store_true", help="채팅 없는 실제 전투 시작을 대조 실행한다")
    args = parser.parse_args()
    if not 1024 <= args.port <= 65434:
        parser.error("port는1024..65434 범위여야 합니다")
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    before = protection()
    data = output / "game"
    shutil.copytree(ROOT / "assets/game-data", data)
    shutil.copy2(ROOT / "cpppj/build/bin/Release/R.exe", data / "R.exe")
    (data / "d/user.cfg").write_text(f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={args.port}\nrootServerBroadcastPort={args.port + 1}\n", encoding="utf-8")
    result = {"passed": False, "route": "실제 로컬 R 메타/원문 검색·준비 버튼·Start Battle", "inputExpected": not args.without_input}
    with (output / "server.log").open("wb") as log:
        server = subprocess.Popen([str(data / "R.exe"), "lan"], cwd=data, env=dict(os.environ, NETSTORM_USER_DATA=str(output / "server-user")), stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
        try:
            time.sleep(1)
            with ThreadPoolExecutor(max_workers=2) as executor:
                first = executor.submit(run_client, output, data, "host", args.port, args.without_input)
                time.sleep(.5)
                second = executor.submit(run_client, output, data, "bot", args.port, args.without_input)
                for role, task in (("host", first), ("bot", second)):  # 한 참가자 실패 뒤에도 다른 소유 프로세스의 종료를 기다린다.
                    try:
                        result[role] = task.result()
                    except Exception as error:
                        result[role] = {"error": repr(error)}
            result["observations"] = {role: observations(output / role / "report.tsv") for role in ("host", "bot")}
            typed = [row for row in result["observations"]["bot"] if row["tag"] == "typed"]
            result["preparedInput"] = any(row["consoleVisible"] and any(item["text"] in ("nativepending", "BATTLE :nativepending") for item in row["inputs"]) for row in typed)
            result["battleReady"] = {role: any(row["tag"] == "end" and row["battleReady"] and row["page"] != [["meta"]] for row in result["observations"][role]) for role in ("host", "bot")}
            ended = [row for row in result["observations"]["bot"] if row["tag"] == "end"]  # 실제 최종 보고가 없으면 입력 정리를 성공으로 추측하지 않는다.
            result["inputCleared"] = any(not row["consoleVisible"] and not any("nativepending" in item["text"] for item in row["inputs"]) for row in ended)
            result["passed"] = result["preparedInput"] == result["inputExpected"] and result["inputCleared"] and all(result["battleReady"].values()) and all(result[role].get("exit") == 0 for role in ("host", "bot"))
        except Exception as error:
            result["error"] = repr(error)
        finally:
            if server.poll() is None:
                server.kill()
                server.wait(timeout=10)
            result["protectedUnchanged"] = before == protection()
            result["passed"] = result["passed"] and result["protectedUnchanged"]
            (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: value for key, value in result.items() if key != "observations"}, ensure_ascii=False), flush=True)
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
