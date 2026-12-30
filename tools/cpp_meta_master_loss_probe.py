"""격리 R/두 CPP Client의 메타 링에서 master 이탈 또는 서버 종료를 관측한다."""
import argparse
import json
import os
from pathlib import Path
import shutil
import socket
import subprocess
import time

from cpp_lan_opponent import fields
from cpp_lan_typing_probe import ROOT, observations


def frames(path):
    """실제 UI 보고에 기록된 프레임만 읽고 미완성 마지막 행은 무시한다."""
    if not path.exists():
        return []
    return [int(line.split("\t")[1]) for line in path.read_text(encoding="utf8").splitlines()
            if line.startswith("frame\t") and line.count("\t") >= 2]


def choose_port(first):
    """병행 세션 포트 충돌에는 기존 프로세스를 건드리지 않고 최대3회 다른 묶음을 시도한다."""
    for attempt in range(4):  # 최초 한 번과 사용자 허용 재시도 세 번이다.
        port = first + attempt * 200  # Root·검색·두 게임 리스너의 묶음을 함께 바꾼다.
        probes = []  # 검사에서 임시로 연 소켓만 반납한다.
        try:
            for kind, number in ((socket.SOCK_STREAM, port), (socket.SOCK_DGRAM, port + 1),
                                 (socket.SOCK_STREAM, port + 99), (socket.SOCK_STREAM, port + 101)):  # 필요한 실제 포트를 미리 확인한다.
                probe = socket.socket(socket.AF_INET, kind);probes.append(probe);probe.bind(("0.0.0.0", number))
            return port
        except OSError as error:
            if error.winerror not in (10013, 10048) or attempt == 3:
                raise
        finally:
            for probe in probes:  # 타 세션 소켓은 소유하지 않는다.
                probe.close()
    raise RuntimeError("사용 가능한 포트 묶음 없음")


def main():
    """현재 제품을 복사한 새 경로에서만 유한 입력·종료를 실행한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--port", type=int, default=19180)
    parser.add_argument("--server-close", action="store_true")
    parser.add_argument("--battle-options", action="store_true")  # 실제 Game Options 머리글의 메뉴 생성도 확인한다.
    parser.add_argument("--result-continue", action="store_true")  # 실제 전투 철수 뒤 결과 창의 Continue를 누른다.
    parser.add_argument("--dialog-menu", action="store_true")  # 메타 링 안내의 Esc 닫기 뒤 게임 메뉴 재진입을 확인한다.
    args = parser.parse_args()
    if sum((args.server_close, args.battle_options, args.result_continue, args.dialog_menu)) > 1:
        parser.error("서버 종료·옵션 메뉴·결과 Continue·메타 안내 메뉴 사례는 각각 실행합니다")
    if not 1024 <= args.port <= 64800:
        parser.error("포트는1024..64800 범위여야 합니다")
    output = args.output.resolve();output.mkdir(parents=True, exist_ok=False)
    port = choose_port(args.port)  # 이번 소유 서버와 두 Client가 공유할 Root 포트다.
    data = output / "game";shutil.copytree(ROOT / "assets/game-data", data)
    shutil.copy2(ROOT / "cpppj/build/bin/Release/R.exe", data / "R.exe")
    (data / "d/user.cfg").write_text(f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={port}\nrootServerBroadcastPort={port+1}\n", encoding="utf8")
    processes = {}  # 직접 만든 자식만 PID와 Popen으로 소유한다.
    logs = []  # 예외 정리에서도 자기 로그 핸들을 닫는다.
    result = dict(port=port, serverClose=args.server_close, battleOptions=args.battle_options, resultContinue=args.result_continue, dialogMenu=args.dialog_menu, passed=False)
    try:
        logs.append((output / "server.log").open("wb"))
        processes["server"] = subprocess.Popen([str(data / "R.exe"), "lan"], cwd=data,
            env=dict(os.environ, NETSTORM_USER_DATA=str(output / "server-user")), stdout=logs[-1], stderr=logs[-1], creationflags=subprocess.CREATE_NO_WINDOW)
        time.sleep(1)
        for role in ("host", "bot"):  # 먼저 로그인한 Client가 같은 링의 master가 되게 시작 순서를 유지한다.
            folder = output / role;folder.mkdir()
            limit = (1800 if args.server_close else 1200) if role == "host" else 1600
            if args.result_continue:
                limit = 2400 if role == "host" else 2600
            steps = [(20, "click", "Multiplayer"), (40, "text", "MetaHost" if role == "host" else "MetaBot"),
                     (55, "click", "screen:480,420"), (100, "test-local-server-search", "local")]
            for frame in range(150, 751, 30):  # 실제 안내가 있을 때만 닫는다.
                steps.append((frame, "click-if", "OK"))
            seat = ("screen:295,102" if role == "host" else "screen:203,93") if args.dialog_menu else ("screen:350,110" if role == "host" else "screen:260,140")  # 화면비에 맞는 원래 링 좌석의 실제 클릭이다.
            steps.append((760, "click", seat))
            if args.dialog_menu and role == "host":
                steps += [(900, "script-command", "Tell,QueryLeaveChalBattle"), (910, "report", "meta-dialog"), (911, "snapshot", str(folder / "meta-dialog.bmp")),
                          (920, "esc", ""), (930, "report", "meta-closed"), (940, "click", "screen:293,8"),
                          (950, "report", "meta-menu"), (951, "snapshot", str(folder / "meta-menu.bmp")),
                          (960, "esc", ""), (980, "esc", ""), (990, "report", "meta-open"), (991, "snapshot", str(folder / "meta-open.bmp"))]  # 시나리오 상태 변경 없이 제보와 같은 메뉴 입력만 보낸다.
            if args.result_continue:
                if role == "bot":
                    steps.append((700, "script-command", f"Config,gameServerPort={port+99}"))  # 실제 리스너는 별도 포트로 유지하고 master 접속 대상만 맞춘다.
                steps += [(920, "click", "screen:8,43" if role == "host" else "screen:8,84"), (1750, "report", "pre-retreat")]
                if role == "host":
                    steps += [(1200, "click", "screen:80,63"), (1800, "script-command", "LeaveBattle,1"), (2000, "report", "battle-over"),
                              (2001, "snapshot", str(folder / "battle-over.bmp")), (2100, "click", "Continue"), (2200, "report", "continued"),
                              (2201, "snapshot", str(folder / "continued.bmp"))]  # 승리를 주입하지 않고 실제 철수·복귀·단추만 실행한다.
            for frame in range(800, limit, 30 if args.result_continue else 10):  # master 이탈 전후 같은 상태를 읽는다.
                steps.append((frame, "report", str(frame)))
            if args.battle_options and role == "host":
                steps += [(1000, "click", "screen:35,423"), (1010, "report", "options"), (1011, "snapshot", str(folder / "options.bmp"))]  # 실제 Battle Options 부모를 연다.
            steps += [(1001, "snapshot", str(folder / "seated.bmp")), (limit-2, "snapshot", str(folder / "last.bmp"))]
            script = folder / "steps.tsv";script.write_text("".join(f"{f}\t{op}\t{arg}\n" for f,op,arg in sorted(steps)), encoding="utf8")
            size = "SCREENW=800;SCREENH=600" if args.dialog_menu else "SCREENW=1024;SCREENH=768"  # 메타 안내 제보의 실제800×600 크기다.
            settings = (f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;tracelevel=29;{size};currentLanguage=english;"
                        f"registeredSubId={7357003 if role=='host' else 7357004};lastMultiplayerFort=Master{role};rootServerBasePort={port};"
                        f"rootServerBroadcastPort={port+1};gameServerPort={port+(99 if role=='host' else 101)}")
            logs.append((folder / "client.log").open("wb"))
            processes[role] = subprocess.Popen([str(ROOT / "cpppj/build/bin/Release/Netstorm.exe"), "--run", str(data), "--window", "--no-audio", "--set", settings,
                "--frames", str(limit), "--ui-script", str(script), "--ui-report", str(folder / "report.tsv")], cwd=data,
                env=dict(os.environ, NETSTORM_USER_DATA=str(folder / "user")), stdout=logs[-1], stderr=logs[-1], creationflags=subprocess.CREATE_NO_WINDOW)
            if role == "host":
                time.sleep(1)
        deadline = time.monotonic() + 120  # 자기 자식만 유한 시간 대기한다.
        # host와 bot 프로세스가 끝날 때까지 유한 시간 감시한다.
        while any(processes[role].poll() is None for role in ("host", "bot")):
            if time.monotonic() > deadline:
                raise TimeoutError("메타 종료 시험 시간 초과")
            if args.server_close and processes["server"].poll() is None and max(frames(output / "bot/report.tsv"), default=0) >= 1590:
                processes["server"].kill();result["serverForcedExit"] = processes["server"].wait(timeout=15);result["serverClosedAtBotFrame"] = max(frames(output / "bot/report.tsv"), default=0)
            time.sleep(.02)
        result["exits"] = {role:processes[role].returncode for role in ("host", "bot")}
        result["panels"] = {role:fields((output / role / "report.tsv").read_text(encoding="utf8"), "raw_nsinfo_caption") for role in ("host", "bot")}
        result["optionsMenuSeen"] = any("Battle Options" in str(row) for row in fields((output / "host/report.tsv").read_text(encoding="utf8"), "raw_menu_heading"))
        result["passed"] = (not args.battle_options or result["optionsMenuSeen"]) and all(code == 0 for code in result["exits"].values()) and all(any("Players in Battle" in str(row) for row in rows) for rows in result["panels"].values()) and (not args.server_close or "serverClosedAtBotFrame" in result)
        if args.dialog_menu:
            host_report = (output / "host/report.tsv").read_text(encoding="utf8")  # 실제 생성된 안내/메뉴와 종료 상태를 함께 검사한다.
            result["dialogSeen"] = any(("Leave current battle?" in str(row) or "depart from this battle?" in str(row)) for row in fields(host_report, "raw_html_body"))
            result["menuSeen"] = any(row["tag"] == "meta-open" and any(page[0] in ("mission", "meta") for page in row["page"]) for row in observations(output / "host/report.tsv")) and any(len(row)>1 and row[1]=="1" for row in fields(host_report, "game_menu_bar"))
            result["passed"] = result["dialogSeen"] and result["menuSeen"] and all(code == 0 for code in result["exits"].values())
        if args.result_continue:
            result["enteredBattle"] = {role:any(row["tag"] == "pre-retreat" and row["battleReady"] for row in observations(output / role / "report.tsv")) for role in ("host", "bot")}
            host_report = (output / "host/report.tsv").read_text(encoding="utf8")  # 실제 결과 버튼과 연결 선택 창을 함께 확인한다.
            result["continueCommandSeen"] = any(len(row) > 4 and row[3] == str(0x020000c4) and row[4] == "1" for row in fields(host_report, "raw_html_button"))
            result["lanChoiceSeen"] = any("Local TCP/IP Battle" in str(row) for row in fields(host_report, "raw_html_body"))
            result["passed"] = all(code == 0 for code in result["exits"].values()) and all(result["enteredBattle"].values()) and result["continueCommandSeen"] and result["lanChoiceSeen"]
    except Exception as error:
        result["error"] = repr(error)
    finally:
        result["cleanup"] = []
        for role, process in processes.items():  # 자기 자식 이외의 프로세스는 종료하지 않는다.
            if process.poll() is None:
                process.kill();result["cleanup"].append(dict(role=role, exit=process.wait(timeout=15), forced=True))
        for log in logs:  # 원시 로그를 닫은 뒤 결과를 저장한다.
            log.close()
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(json.dumps({key:value for key,value in result.items() if key != "panels"}, ensure_ascii=False))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
