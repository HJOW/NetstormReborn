"""격리 CPP의 실제 직접 서버 입력·메타·전투 또는 UDP 검색을 관측한다."""
import argparse
import hashlib
import json
import os
import re
from pathlib import Path
import shutil
import socket
import subprocess
import time

from cpp_deck_reactivation_smoke import protection
from cpp_lan_opponent import fields
from cpp_lan_typing_probe import ROOT, observations
from cpp_meta_master_loss_probe import choose_port


def main():
    """자기 서버/Client만 실행하고 정상 종료·현재 보고·보호 파일을 함께 판정한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--port", type=int, default=24180)
    parser.add_argument("--mode", choices=("root", "node", "udp", "invalid", "refused", "timeout"), default="root")
    parser.add_argument("--remote-server", action="store_true")  # R의 명시 원격 허용 설정을 실제 읽기/로그인 경로에서 확인한다.
    args = parser.parse_args()
    if not 1024 <= args.port <= 64800:
        parser.error("검사 시작 포트는 1024..64800 범위여야 합니다")
    if args.remote_server and args.mode not in ("root", "udp"):
        parser.error("--remote-server는 R을 사용하는 root/udp 사례에만 적용합니다")
    output = args.output.resolve();output.mkdir(parents=True, exist_ok=False)
    port = choose_port(args.port)  # 병행 세션 포트 충돌은 자기 서버를 시작하기 전에 다른 묶음으로 재시도한다.
    before = protection()  # 기존 원본·fixture·AGENTS의 내용과 경로를 게임 실행 전에 보존한다.
    data = output / "game";shutil.copytree(ROOT / "assets/game-data", data)
    shutil.copy2(ROOT / "cpppj/build/bin/Release/R.exe", data / "R.exe")
    (data / "d/user.cfg").write_text(f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={port}\nrootServerBroadcastPort={port+1}\nrootAllowRemoteConnections={1 if args.remote_server else 0}\n", encoding="utf8")
    processes = {};logs = [];silent = None  # 직접 만든 프로세스와 자기 파일/무응답 검사 소켓만 소유한다.
    result = dict(mode=args.mode, port=port, remoteServer=args.remote_server, passed=False,
                  binarySha256=hashlib.sha256((ROOT / "cpppj/build/bin/Release/Netstorm.exe").read_bytes()).hexdigest())
    try:
        if args.mode == "timeout":
            silent = socket.socket(socket.AF_INET, socket.SOCK_STREAM);silent.bind(("127.0.0.1", port));silent.listen(1)  # 연결은 받지만 게임 응답을 만들지 않는 자기 서버다.
        if args.mode in ("root", "node", "udp"):
            logs.append((output / "server.log").open("wb"))
            command = (["node", str(ROOT / "elecpj/server/netstorm-server.cjs"), "--port", str(port), "--broadcast-port", str(port+1), "--user-data", str(output / "server-user")]
                       if args.mode == "node" else [str(data / "R.exe"), "lan"])
            processes["server"] = subprocess.Popen(command, cwd=data, stdin=subprocess.PIPE,
                env=dict(os.environ, NETSTORM_USER_DATA=str(output / "server-user")), stdout=logs[-1], stderr=logs[-1], creationflags=subprocess.CREATE_NO_WINDOW)
            time.sleep(1)
            if processes["server"].poll() is not None:
                raise RuntimeError("자기 서버가 시작 중 종료됨")
        roles = ("host", "bot") if args.mode in ("root", "node", "udp") else ("host",)  # 오류 검사는 한 Client만 필요하다.
        for role in roles:  # 같은 링의 master가 먼저 들어가도록 시작 순서를 고정한다.
            folder = output / role;folder.mkdir();limit = 4300 if len(roles) == 2 else (1900 if args.mode == "timeout" else 650)
            steps = [(20, "click", "Multiplayer"), (40, "text", "DirectHost" if role == "host" else "DirectBot"),
                     (55, "click", "screen:480,420"), (90, "report", "fort"), (91, "click", "screen:40,746"), (100, "report", "choice"), (101, "snapshot", str(folder / "choice.bmp"))]
            if args.mode == "udp":
                steps.append((110, "click", "Find Multiplayer Server"))
            else:
                steps += [(110, "click", "Connect to Multiplayer Server"), (120, "report", "address"), (121, "snapshot", str(folder / "address.bmp")),
                          (130, "text", "127.0.0.1:70000" if args.mode == "invalid" else f"127.0.0.1:{port}"), (140, "key", "enter")]
            if args.mode == "invalid":
                steps += [(160, "report", "invalid"), (161, "snapshot", str(folder / "invalid.bmp")), (170, "click-if", "OK"),
                          (180, "report", "retained-input"), (190, "click", "Cancel"), (220, "report", "cancelled-input"),
                          (230, "click", "Cancel"), (260, "click", "screen:110,746"), (300, "report", "main")]
            elif args.mode in ("refused", "timeout"):
                frame = 1750 if args.mode == "timeout" else 250  # 실제 15초 기한이 지난 뒤 오류 안내를 관측한다.
                steps += [(frame, "report", "failed"), (frame+1, "snapshot", str(folder / "failed.bmp")), (frame+20, "click-if", "OK"), (frame+50, "report", "main")]
            else:
                for frame in range(180, 751, 30):  # 실제 서버 안내창만 일반 OK 입력으로 닫는다.
                    steps.append((frame, "click-if", "OK"))
                if role == "bot":
                    steps.append((700, "script-command", f"Config,gameServerPort={port+99}"))  # 이미 열린 두 번째 리스너를 유지하고 master 목적지만 동일하게 맞춘다.
                steps += [(750, "report", "meta"), (760, "click", "screen:350,110" if role == "host" else "screen:260,140"),
                          (920, "click", "screen:8,43" if role == "host" else "screen:8,84"), (960, "report", "prepared")]
                if role == "host":
                    steps += [(1190, "report", "before-start"), (1200, "click", "screen:80,63")]  # 실제 시작 단추의 현재 준비/권한을 클릭 직전에 기록한다.
                steps += [(1350, "report", "battle"), (1351, "snapshot", str(folder / "battle.bmp")), (2000, "report", "started"), (3000, "report", "progress"), (4070, "report", "end"), (4071, "snapshot", str(folder / "end.bmp"))]
            script = folder / "steps.tsv";script.write_text("".join(f"{f}\t{op}\t{arg}\n" for f,op,arg in sorted(steps)), encoding="utf8")
            settings = (f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;tracelevel=29;SCREENW=1024;SCREENH=768;currentLanguage=english;"
                        f"registeredSubId={8457003 if role=='host' else 8457004};lastMultiplayerFort=Direct{role};rootServerBasePort={port+50};"
                        f"rootServerBroadcastPort={port+1};gameServerPort={port+(99 if role=='host' else 101)}")  # 직접 입력 포트가 설정의 기본 포트를 실제로 덮어쓰는지 확인한다.
            if args.mode == "udp":
                settings += f";rootServerBasePort={port}"
            logs.append((folder / "client.log").open("wb"))
            processes[role] = subprocess.Popen([str(ROOT / "cpppj/build/bin/Release/Netstorm.exe"), "--run", str(data), "--window", "--no-audio", "--set", settings,
                "--frames", str(limit), "--ui-script", str(script), "--ui-report", str(folder / "report.tsv")], cwd=data,
                env=dict(os.environ, NETSTORM_USER_DATA=str(folder / "user")), stdout=logs[-1], stderr=logs[-1], creationflags=subprocess.CREATE_NO_WINDOW)
            if role == "host" and len(roles) == 2:
                time.sleep(1)
        deadline = time.monotonic() + 130  # 프로세스의 현재 종료 상태를 유한 시간 동안 관측한다.
        while any(processes[role].poll() is None for role in roles):
            if time.monotonic() >= deadline:
                raise TimeoutError("직접 서버 시험 시간 초과")
            time.sleep(.05)
        result["exits"] = {role: processes[role].returncode for role in roles}
        result["observations"] = {role: observations(output / role / "report.tsv") for role in roles}
        result["passed"] = all(code == 0 for code in result["exits"].values())
        if len(roles) == 2:
            result["battleReady"] = {role: any(row["battleReady"] for row in result["observations"][role]) for role in roles}
            result["passed"] &= all(result["battleReady"].values())
            result["startCompleted"] = {}
            for role in roles:  # phase14와 달리 실제 Begin 소비 뒤 타이머0·복구 저장 허용1·후속 활동을 확인한다.
                report = (output / role / "report.tsv").read_text(encoding="utf8")
                sections = re.split(r"(?m)^frame\t", report)[1:]
                completed = any(len(row) >= 3 and row[1] == "0.000000" and row[2] == "1" for row in fields(sections[-1], "raw_login_start"))
                heartbeats = [row for row in fields(sections[-1], "raw_packets") if "100" in row]
                result["startCompleted"][role] = bool(completed and heartbeats and fields(sections[-1], "page") == [["battle"]])
            result["passed"] &= all(result["startCompleted"].values())
        else:
            report = (output / "host/report.tsv").read_text(encoding="utf8")
            bodies = "\n".join(str(row) for row in fields(report, "raw_html_body"))  # 오류 문구는 실제 표시 본문에서 읽는다.
            result["errorShown"] = ("Invalid server address" if args.mode == "invalid" else "Multiplayer server connection failed") in bodies
            result["mainSeen"] = any(row["tag"] == "main" and row["page"] == [["main"]] for row in result["observations"]["host"])
            result["passed"] &= result["errorShown"] and result["mainSeen"]
    except Exception as error:
        result["error"] = repr(error)
    finally:
        result["cleanup"] = []
        for role, process in processes.items():  # 타 세션 PID/서버에는 접근하지 않는다.
            if process.poll() is None:
                if role == "server" and args.mode == "node":
                    process.communicate(b"stop\n", timeout=15)
                else:
                    process.kill();process.wait(timeout=15)
                result["cleanup"].append(dict(role=role, exit=process.returncode))
        for log in logs:  # 원시 출력은 비교 근거용 Git 제외 폴더에만 남긴다.
            log.close()
        if silent is not None:
            silent.close()
        result["protectedUnchanged"] = protection() == before
        result["passed"] &= result["protectedUnchanged"]
        if args.remote_server and args.mode in ("root", "udp"):
            result["remoteServerPolicyRead"] = "RemoteConnections=1" in (output / "server.log").read_text(encoding="utf8", errors="replace")
            result["passed"] &= result["remoteServerPolicyRead"]
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2)+"\n", encoding="utf8")
    print(json.dumps({key:value for key,value in result.items() if key != "observations"}, ensure_ascii=False))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
