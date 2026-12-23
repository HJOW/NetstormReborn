#!/usr/bin/env python3
"""격리 사본에서 실제 R.exe와 Netstorm.exe의 Native UDP 발견·TCP 접속을 확인한다.

실제 게임 창을 열므로 AGENTS.md의 실행 허용 규칙을 따른다.
원본 게임이나 사용자 저장소를 변경하지 않으며 psutil은 자기 자식의 관측·정리에만 사용한다.
"""
import argparse
import json
import os
from pathlib import Path
import shutil
import socket
import subprocess
import time

import psutil


def listeners(process):
    """지정한 자기 자식 프로세스의 실제 TCP/UDP 주소·상태만 읽는다."""
    try:
        return [dict(type=int(row.type), local=list(row.laddr), remote=list(row.raddr), status=row.status)
                for row in process.net_connections(kind="inet")]  # 관측값을 바꾸거나 성공 연결을 만들지 않는다.
    except psutil.NoSuchProcess:
        return []  # 정상 종료와 OS 조회 사이에 사라진 자기 자식은 열린 소켓이 없는 상태다.


def run(args):
    """사본·전용 포트·새 사용자로 서버 선실행 또는 State37 내부 실행을 검사한다."""
    output = args.output.resolve()  # 기존 결과를 덮지 않는 이번 단위의 새 디렉토리다.
    output.mkdir(parents=True, exist_ok=False)
    game = output / "game"  # 원본 및 기존 배포 사본을 쓰기 대상에서 제외한다.
    shutil.copytree(args.game.resolve(), game)
    shutil.copy2(args.root.resolve(), game / "R.exe")
    (game / "d" / "user.cfg").write_text(
        f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={args.port}\n"
        f"rootServerBroadcastPort={args.port + 1}\nrootServerThrowExceptionOnAssert=1\n"
        "rootServerTraceLevel=29\nrootServerTraceToStdErr=1\nrootServerFlushAfterTrace=1\n"
        "rootServerZacketRecordFile=discovery.zak\n",
        encoding="utf8")  # 읽기 전용 설치 자산 대신 새 사본의 정상 설정 우선순위를 쓴다.
    settings = ("welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;edgeScroll=0;"
                "SCREENW=1024;SCREENH=768;currentLanguage=english;registeredSubId=6357001;"
                f"rootServerBasePort={args.port};rootServerBroadcastPort={args.port + 1};"
                "rootServerExe=R.exe;lastMultiplayerFort=DiscoveryBot;tracelevel=29")
    steps = ["20\tclick\tMultiplayer", "40\ttext\tDiscoveryBot", "55\tclick\tscreen:480,420",
             "90\treport\tfort", "100\ttest-local-server-search\tlocal"]  # 일반 Fort까지 실제 메뉴·이름 입력을 사용한다.
    for frame in sorted({110, 200, 400, 650, args.frames - 50}):  # 실제 프레임이 소비한 검색·연결 상태를 중간마다 보존한다.
        steps += [f"{frame}\treport\tsearch-{frame}", f"{frame}\tsnapshot\t{output / (str(frame) + '.bmp')}"]
    if args.cancel_search:
        steps += ["130\tclick\tCancel", "180\treport\tafter-cancel"]  # 검색 안내의 실제 Cancel 버튼을 누르고 정리 뒤 상태를 읽는다.
    steps.sort(key=lambda step: int(step.split("\t", 1)[0]))  # 추가 입력도 실제 프레임 순서로 실행한다.
    script = output / "steps.tsv"  # 제품 CLI에 전달할 유한 입력 일정이다.
    script.write_text("\n".join(steps) + "\n", encoding="utf8")
    result = dict(mode=args.mode, port=args.port, udpPort=args.port + 1, cancelSearch=args.cancel_search, observations=[])
    server = None  # 선실행 모드에서 이 도구가 직접 소유하는 자식이다.
    client = None  # Netstorm.exe의 실제 종료 코드를 수집하는 자식이다.
    children = {}  # Client가 실제 생성한 R.exe만 PID·생성 시각과 함께 추적한다.
    handles = []  # 두 자식의 출력 파일을 예외 때도 닫는다.
    try:
        if args.mode == "prestarted":
            for name in ("server.stdout.log", "server.stderr.log"):  # 자기 서버의 원시 출력을 각각 보존한다.
                handles.append((output / name).open("wb"))
            server = subprocess.Popen([str(game / "R.exe"), "lan"], cwd=game,
                                      env=dict(os.environ, NETSTORM_USER_DATA=str(output / "server-user")),
                                      stdout=handles[-2], stderr=handles[-1], creationflags=subprocess.CREATE_NO_WINDOW)
            deadline = time.monotonic() + 15  # 실제 listen 이전에 Client를 시작하지 않는다.
            while time.monotonic() < deadline:  # 준비 상태는 OS 소켓 소유자로 확인한다.
                if server.poll() is not None:
                    raise RuntimeError("R.exe가 준비 전에 종료했습니다")
                if any(row["type"] == socket.SOCK_DGRAM and row["local"][1] == args.port + 1
                       for row in listeners(psutil.Process(server.pid))):
                    break
                time.sleep(0.1)
            else:
                raise TimeoutError("서버 UDP bind 관측 시간 초과")
            result["serverBeforeClient"] = listeners(psutil.Process(server.pid))
        handles.append((output / "client.stdout.log").open("wb"))
        handles.append((output / "client.stderr.log").open("wb"))
        command = [str(args.exe.resolve()), "--run", str(game), "--window", "--no-audio", "--set", settings,
                   "--frames", str(args.frames), "--ui-script", str(script), "--ui-report", str(output / "report.tsv")]
        client = subprocess.Popen(command, cwd=game, env=dict(os.environ, NETSTORM_USER_DATA=str(output / "client-user")),
                                  stdout=handles[-2], stderr=handles[-1], creationflags=subprocess.CREATE_NO_WINDOW)
        deadline = time.monotonic() + 180  # 정지한 게임을 무한 대기하지 않는 실제 OS 제한이다.
        while client.poll() is None and time.monotonic() < deadline:  # 연결 상태는 실제 두 PID에서만 수집한다.
            process = psutil.Process(client.pid)  # 현재 살아 있는 자기 Client다.
            try:
                spawned = process.children(recursive=True)  # OS 조회 도중 종료된 Client와의 경합을 별도로 처리한다.
            except psutil.NoSuchProcess:
                if client.poll() is None:
                    raise
                break
            for child in spawned:  # 내부 실행 모드에서 제품이 연 자기 서버만 기억한다.
                if child.name().lower() == "r.exe":
                    children[child.pid] = child
            row = dict(client=listeners(process))  # 성공 판정에 쓰는 실제 ESTABLISHED·목적지 주소다.
            servers = [psutil.Process(server.pid)] if server else list(children.values())
            row["servers"] = [dict(pid=item.pid, sockets=listeners(item)) for item in servers if item.is_running()]
            result["observations"].append(row)
            time.sleep(0.2)
        if client.poll() is None:
            raise TimeoutError("Client 실제 실행 시간 초과")
        result["clientExit"] = client.wait()
        trace = (output / "client.stderr.log").read_text(encoding="utf8", errors="replace")
        result["states"] = [int(line.split()[1]) for line in trace.splitlines() if line.startswith("State ")]
        result["tcpEstablished"] = any(
            row["remote"] and row["remote"][1] == args.port and row["status"] == "ESTABLISHED"
            for sample in result["observations"] for row in sample["client"])  # 원격 목적지의 실제 TCP 연결만 성공으로 센다.
        result["tcpPaired"] = any(
            client_socket["status"] == "ESTABLISHED" and client_socket["remote"] and client_socket["remote"][1] == args.port
            and server_socket["status"] == "ESTABLISHED" and client_socket["local"] == server_socket["remote"]
            and client_socket["remote"] == server_socket["local"]
            for sample in result["observations"] for client_socket in sample["client"]
            for owner in sample["servers"] for server_socket in owner["sockets"])  # 자기 R과 Client의 양끝 주소가 같은 실제 연결인지 확인한다.
        expected = (34, 35, 36, 26, 28, 29, 33) if args.mode == "prestarted" else (34, 35, 37, 38, 26, 28, 29, 33)  # 발견/실행 뒤 실제 로그인 응답과 연결 대기까지 요구한다.
        result["passed"] = result["clientExit"] == 0 and result["tcpPaired"] and all(state in result["states"] for state in expected)
        if args.cancel_search:
            label = ""  # 보고의 현재 프레임 이름이며 앞선 Fort 모달과 검색 모달을 구별한다.
            windows = {}  # 프레임별 실제 HTML 창 존재를 읽기만 한다.
            for line in (output / "report.tsv").read_text(encoding="utf8").splitlines():  # 입력 전/후 같은 공통 창 상태를 대조한다.
                fields = line.split("\t")
                if fields[0] == "frame":
                    label = fields[2]
                elif fields[0] == "html_window_state":
                    windows[label] = int(fields[1])
            result["searchWindows"] = windows
            states = result["states"]  # 검색 뒤 실제 메뉴 복귀만 판정하고 상태를 주입하지 않는다.
            tail = states[states.index(35) + 1:] if 35 in states else []
            result["passed"] = result["clientExit"] == 0 and windows.get("search-110") == 1 and windows.get("after-cancel") == 0 and 3 in tail and 4 in tail and 37 not in tail
    except Exception as error:
        result["error"] = repr(error)
        result["passed"] = False
    finally:
        if client and client.poll() is None:
            client.kill()
            result["clientCleanupExit"] = client.wait(timeout=15)
        result["serverCleanup"] = []
        if server and server.poll() is None:
            server.kill()
            result["serverCleanup"].append(dict(pid=server.pid, exit=server.wait(timeout=15), forced=True))
        for child in children.values():  # 외부 서버·다른 사용자 프로세스에는 접근하지 않는다.
            if child.is_running():
                child.kill()
                result["serverCleanup"].append(dict(pid=child.pid, exit=child.wait(timeout=15), forced=True))
        for handle in handles:  # 정리 후 원시 로그를 닫고 최종 JSON을 쓴다.
            handle.close()
        (output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    summary = {key: value for key, value in result.items() if key != "observations"}  # 원시는 JSON에 두고 콘솔에서는 반복 State33만 줄인다.
    summary["states"] = list(dict.fromkeys(result.get("states", [])))
    print(json.dumps(summary, ensure_ascii=False))
    return 0 if result.get("passed") else 1


def main():
    """실제 게임·서버·설치 사본과 새 결과 경로 및 격리 포트를 명시적으로 받는다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--root", type=Path, required=True)
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--mode", choices=("prestarted", "launch"), default="prestarted")
    parser.add_argument("--port", type=int, default=18720)
    parser.add_argument("--cancel-search", action="store_true")  # 서버 실행 전에 검색 창을 취소하는 독립 경로를 확인한다.
    parser.add_argument("--frames", type=int, default=720)  # 서버 시작 후에도 실제 수신을 관측할 프레임 한도다.
    args = parser.parse_args()
    if os.name != "nt" or not 1024 <= args.port <= 65534 or not 720 <= args.frames <= 6000:
        parser.error("Windows와 1024..65534의 로컬 포트 및 720..6000프레임이 필요합니다")
    if args.cancel_search and args.mode != "launch":
        parser.error("검색 취소 검사는 --mode launch가 필요합니다")
    return run(args)


if __name__ == "__main__":
    raise SystemExit(main())
