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
import struct
import time

from cpp_deck_reactivation_smoke import protection
from cpp_lan_opponent import fields
from fort import FORT_MAGIC, SECTION_NAMES
from cpp_lan_typing_probe import ROOT, observations
from cpp_meta_master_loss_probe import choose_port



def rank_save_state(output, expected):
    """희생 뒤 실제 Fort와976BYTE 복구 파일의 같은 Core가 저장됐는지 독립 형식 판독으로 확인한다."""
    path = output / "host/user/CustomMaps/D/Directhost.fort";data = path.read_bytes()
    if not data or data[0] != FORT_MAGIC:
        raise ValueError("실제 랭크 Fort 머리 오류")
    at = 2;sections = {}  # 원본 로더의 고정35섹션 뒤 미사용 꼬리는 추가 섹션으로 읽지 않는다.
    # 고정된 섹션 이름 순서대로 길이를 읽어 섹션을 나눈다.
    for name in SECTION_NAMES:
        if at+2 > len(data):
            raise ValueError("실제 랭크 Fort 섹션 머리 부족")
        size = struct.unpack_from("<H", data, at)[0]
        if not 2 <= size <= len(data)-at:
            raise ValueError("실제 랭크 Fort 섹션 범위 오류")
        sections[name] = data[at+2:at+size];at += size
    core = sections["CoreData"][:10];checkpoint = (output / "host/user/Saves/!state.dat").read_bytes()
    owner = struct.unpack_from("<I", checkpoint, 260)[0] if len(checkpoint) == 976 else 0
    saved = checkpoint[272+(owner-1)*86+76:272+owner*86] if 1 <= owner <= 8 else b""
    return dict(fortCore=core.hex(), checkpointCore=saved.hex(), checkpointBytes=len(checkpoint), owner=owner,
                passed=len(core) == 10 and core[4] == expected and saved == core)


def main():
    """자기 서버/Client만 실행하고 정상 종료·현재 보고·보호 파일을 함께 판정한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--port", type=int, default=24180)
    parser.add_argument("--exe", type=Path, default=ROOT / "cpppj/build/bin/Release/Netstorm.exe")  # 압축 해제본도 같은 실제 접속/희생 경계로 검증한다.
    parser.add_argument("--game", type=Path, default=ROOT / "assets/game-data")  # 원본을 바꾸지 않고 별도 작업 사본으로만 서버 설정을 준비한다.
    parser.add_argument("--mode", choices=("root", "node", "udp", "invalid", "refused", "timeout"), default="root")
    parser.add_argument("--music", action="store_true")  # 전투 중 내 사제 곁의 제단을 의식 중/의식 전으로 바꾸며 음악 감독이 고르는 곡을 확인한다(2026-12-30 CP1600).
    parser.add_argument("--sacrifice", action="store_true")  # 두 참가자의 실제 시작 뒤 준비한 희생 마지막 구간을 실행한다.
    parser.add_argument("--native-ring-input", action="store_true")  # 첫 링7의 좌석0/1에 원래 클릭이 게시하는 일반 ChalSailJoinBattle 명령을 넣는다. 화면 카메라/고정 픽셀에 의존하지 않는다.
    parser.add_argument("--remote-server", action="store_true")  # R의 명시 원격 허용 설정을 실제 읽기/로그인 경로에서 확인한다.
    args = parser.parse_args()
    if not 1024 <= args.port <= 64800:
        parser.error("검사 시작 포트는 1024..64800 범위여야 합니다")
    if args.remote_server and args.mode not in ("root", "udp"):
        parser.error("--remote-server는 R을 사용하는 root/udp 사례에만 적용합니다")
    if args.sacrifice and args.mode not in ("root", "node", "udp"):
        parser.error("--sacrifice는 두 참가자 전투 사례에만 적용합니다")
    output = args.output.resolve();output.mkdir(parents=True, exist_ok=False)
    port = choose_port(args.port)  # 병행 세션 포트 충돌은 자기 서버를 시작하기 전에 다른 묶음으로 재시도한다.
    before = protection()  # 기존 원본·fixture·AGENTS의 내용과 경로를 게임 실행 전에 보존한다.
    executable = args.exe.resolve(strict=True)  # 지정한 제품과 같은 배포 폴더의 R.exe만 사용한다.
    data = output / "game";shutil.copytree(args.game.resolve(strict=True), data)
    shutil.copy2(executable.parent / "R.exe", data / "R.exe")
    (data / "d/user.cfg").write_text(f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={port}\nrootServerBroadcastPort={port+1}\nrootAllowRemoteConnections={1 if args.remote_server else 0}\n", encoding="utf8")
    processes = {};logs = [];silent = None  # 직접 만든 프로세스와 자기 파일/무응답 검사 소켓만 소유한다.
    result = dict(mode=args.mode, sacrifice=args.sacrifice, port=port, remoteServer=args.remote_server, passed=False,
                  nativeRingInput=args.native_ring_input, lateStartFrames=1400 if args.native_ring_input else 0,
                  binarySha256=hashlib.sha256(executable.read_bytes()).hexdigest())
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
            folder = output / role;folder.mkdir();limit = (5700 if args.native_ring_input else 4300) if len(roles) == 2 else (1900 if args.mode == "timeout" else 650)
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
                if args.native_ring_input:
                    steps = [(frame, "command", f"ChalSailJoinBattle,0,{(7<<8)+(0 if role=='host' else 1)}") if frame==760 else (frame, operation, value) for frame, operation, value in steps]  # 원문 명령 큐→1Eh 송신/서버 판정/수신을 그대로 거치며 참가 성공·Ready/Begin을 합성하지 않는다.
                if role == "host":
                    steps += [(1190, "report", "before-start"), (1200, "click", "screen:80,63")]  # 실제 시작 단추의 현재 준비/권한을 클릭 직전에 기록한다.
                steps += [(1350, "report", "battle"), (1351, "snapshot", str(folder / "battle.bmp")), (2000, "report", "started"), (3000, "report", "progress"), (4070, "report", "end"), (4071, "snapshot", str(folder / "end.bmp"))]
                if args.music:
                    steps += [(frame, "music-next", "") for frame in (2050, 2110, 2200, 2300, 2410)]  # 의식 전, 의식 중 세 번, 의식이 끝난 뒤다.
                    if role == "host":
                        steps += [(2100, "test-lan-ritual-music", "on"), (2400, "test-lan-ritual-music", "off")]
                if args.sacrifice:
                    if role == "host":
                        steps.append((2100, "test-prepare-lan-sacrifice", "rank"))  # 실제 시작 완료 뒤 격리 포획/선택 보상 상태만 준비한다.
                    steps += [(2120, "report", "sacrifice-prepared"), (2350, "report", "sacrifice"), (2351, "snapshot", str(folder / "sacrifice.bmp")), (2600, "report", "reward")]
                    if role == "host":
                        steps.append((2700, "click-if", "OK"))  # 현재 NewRank 모달을 원래 확인 입력으로 닫아 후행 snapshot/송신까지 반환시킨다.
                    steps += [(2850, "report", "death-notice"), (2851, "snapshot", str(folder / "death-notice.bmp"))]
                    if role == "bot":
                        steps.append((3100, "click-if", "OK"))
                    steps.append((3250, "report", "after-notice"))
                    if role == "bot":
                        steps += [(frame, "report", "death-trace") for frame in range(1990, 2131, 20)]  # 상대 시작 지연을 포함해 일시 Warning도 원래 프레임 진행 중 관측한다.
            if args.native_ring_input and len(roles)==2:
                steps = [(frame+(1400 if frame>=1190 else 0), operation, value) for frame, operation, value in steps]  # 첫 Client의 적재가 끝난 뒤 늦게 뜬 상대도 준비 클릭을 마치도록 시작 이후 관측만 함께 늦춘다. 게임 시각/ACK는 바꾸지 않는다.
            script = folder / "steps.tsv";script.write_text("".join(f"{f}\t{op}\t{arg}\n" for f,op,arg in sorted(steps)), encoding="utf8")
            settings = (f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;tracelevel=29;SCREENW=1024;SCREENH=768;currentLanguage=english;"
                        f"registeredSubId={8457003 if role=='host' else 8457004};lastMultiplayerFort=Direct{role};rootServerBasePort={port+50};"
                        f"rootServerBroadcastPort={port+1};gameServerPort={port+(99 if role=='host' else 101)}")  # 직접 입력 포트가 설정의 기본 포트를 실제로 덮어쓰는지 확인한다.
            if args.mode == "udp":
                settings += f";rootServerBasePort={port}"
            logs.append((folder / "client.log").open("wb"))
            processes[role] = subprocess.Popen([str(executable), "--run", str(data), "--window", "--mute-audio" if args.music else "--no-audio", "--set", settings,
                "--frames", str(limit), "--ui-script", str(script), "--ui-report", str(folder / "report.tsv")], cwd=data,
                env=dict(os.environ, NETSTORM_USER_DATA=str(folder / "user"), **({"NETSTORM_CPP_NO_AUDIO": "0"} if args.music else {})), stdout=logs[-1], stderr=logs[-1], creationflags=subprocess.CREATE_NO_WINDOW)
            if role == "host" and len(roles) == 2:
                ready = folder / ("choice.bmp" if args.mode == "udp" else "address.bmp")  # 먼저 시작한 Client가 실제 자료 적재/입력창까지 도달한 뒤 상대를 연다.
                ready_deadline = time.monotonic() + 40  # 단순 프로세스 생성 시각으로 로그인/초기 카메라 순서를 추정하지 않는다.
                # 첫 Client의 입력창 그림이 생기거나 프로세스가 끝날 때까지 기다린다.
                while not ready.exists() and processes[role].poll() is None:
                    if time.monotonic() >= ready_deadline:
                        raise TimeoutError("첫 Client 실제 입력창 대기 시간 초과")
                    time.sleep(.05)
                time.sleep(1)
        deadline = time.monotonic() + (200 if args.native_ring_input else 130)  # 실제 상대 적재 대기를 늘린 경우에도 유한 OS 기한으로 소유 프로세스만 관측한다.
        # 두 역할의 프로세스가 모두 끝날 때까지 기한 안에서 기다린다.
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
                start_frame = 3400 if args.native_ring_input else 2000  # 준비 대기를 늘린 계획도 희생 전에 이미 시작 완료였는지 같은 실제 표본으로 판정한다.
                target = next(part for part in sections if part.startswith(f"{start_frame}\t")) if args.sacrifice else sections[-1]  # 의식 시작 전에 이미 정상 전투였음을 별도로 확인한다.
                completed = any(len(row) >= 3 and row[1] == "0.000000" and row[2] == "1" for row in fields(target, "raw_login_start"))
                heartbeats = [row for row in fields(target, "raw_packets") if "100" in row]
                result["startCompleted"][role] = bool(completed and heartbeats and fields(target, "page") == [["battle"]])
            result["passed"] &= all(result["startCompleted"].values())
            if args.music:
                # 의식을 치르는 쪽만 의식 중에 희생 곡을 고르고, 앞뒤와 상대는 날씨 곡을 골라야 한다.
                result["music"] = {role: [row[1] for row in fields((output / role / "report.tsv").read_text(encoding="utf8"), "music")] for role in roles}
                result["passed"] &= [name == "sacrifice.mus" for name in result["music"]["host"]] == [False, True, True, True, False] and len(result["music"]["bot"]) == 5 and "sacrifice.mus" not in result["music"]["bot"]
            if args.sacrifice:
                setup = fields((output / "host/client.log").read_text(encoding="utf8", errors="replace"), "test_dais_prepared")  # 실제 제품 준비 함수가 완료한 SID/현재 입력만 읽는다.
                result["sacrificeSetup"] = setup
                host_report = (output / "host/report.tsv").read_text(encoding="utf8")
                bot_report = (output / "bot/report.tsv").read_text(encoding="utf8")
                result["sacrificeRankApplied"] = bool(setup and any(len(row[0]) >= 10 and int(row[0][8:10], 16) == int(setup[-1][-1])+1 for row in fields(host_report, "raw_fort_core")))
                result["rankNoticeSeen"] = any("rank" in " ".join(row).lower() for row in fields(host_report, "raw_html_body"))
                result["priestDeathNotices"] = [row for row in fields(bot_report, "warning") if "your priest has been sacrificed by" in " ".join(row).lower() and "DirectHost" in " ".join(row)]
                result["priestDeathNoticeSeen"] = bool(result["priestDeathNotices"])
                result["priestDeathTellSeen"] = any(row == ["MultiplayerPriestDead"] for row in fields(bot_report, "raw_tell_current"))  # 원문은 HTML창 대신 inline Warning만 생성하는 섹션이다.
                result["sharedRegularReceived"] = any("126" in row for row in fields(bot_report, "raw_packets"))  # 실제7eh 수신을 같은 보고에서 확인한다.
                result["passed"] &= bool(setup and result["sacrificeRankApplied"] and result["rankNoticeSeen"] and result["priestDeathTellSeen"] and result["priestDeathNoticeSeen"] and result["sharedRegularReceived"])
                result["rankPersistence"] = rank_save_state(output, int(setup[-1][-1])+1) if setup and result["sacrificeRankApplied"] else {"passed": False}
                result["passed"] &= result["rankPersistence"]["passed"]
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
