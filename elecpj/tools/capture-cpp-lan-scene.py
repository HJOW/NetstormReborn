"""실제 C++ 세 Client의 로비·전투와 전체 Session을 읽기 전용 MCP로 수집한다.

사용: python -X utf8 elecpj/tools/capture-cpp-lan-scene.py --exe <관측용 Netstorm.exe>
      --game <게임 자료> --output <extracted 안 새 폴더>
게임 창 세 개를 실행하므로 AGENTS.md의 실행 확인/호스트 예외 규칙을 적용한다.
"""
import argparse
import gzip
import hashlib
import json
import os
from pathlib import Path
import queue
import socket
import shutil
import subprocess
import sys
import threading
import time  # 실제 저장 주기가 지나도록 기다릴 때 OS 경과만 측정한다.

# 검증된 공통 MCP 입출력·종료/실패 수집만 재사용하며 기존 도구는 수정하지 않는다.
REPOSITORY = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPOSITORY / "tools"))
from cpp_production_deck_observation import split_production_deck_sidecar  # 청크 지도 뒤에 붙은 가장 마지막 생산 Deck 관측부터 분리한다.
from cpp_chunk_map_observation import split_chunk_map_sidecar  # 생산 Deck 다음의 청크 관측을 분리한다.
from cpp_surface_lists_observation import split_surface_lists_sidecar  # 마지막 목록 관측부터 분리한다.
from cpp_connection_registry_observation import split_connection_registry_sidecar  # 마지막 연결 관측부터 분리한다.
from cpp_local_state_observation import split_local_state_sidecar  # 마지막 State 원문부터 분리한다.
from cpp_surface_spatial_observation import split_surface_spatial_sidecar  # 같은 응답의 마지막 공간 꼬리를 먼저 떼어낸다.
from cpp_surface_types_observation import split_surface_types_sidecar  # 같은 응답의 마지막 TYPE 꼬리를 먼저 떼어낸다.
from cpp_gameplay_owners_observation import split_gameplay_owners_sidecar  # 먼저 마지막 하위 owner 꼬리를 분리한다.
from cpp_gameplay_observation import split_gameplay_sidecar  # 같은 응답의 읽기 전용 Gameplay 분리다.
from cpp_lan_opponent import Peer, battle_ready  # noqa: E402


class ScenePeer(Peer):
    """원본 봇의 MCP 장치를 빌리되 세 고유 참가자와 격리된 새 사용자 루트를 선택한다."""

    def __init__(self, exe, game, output, index, lobby_port, game_port, client_globals=False, game_aux=False, game_aux_arrays=False, game_aux_wire=False, game_aux_owners=False, session_event=False, gameplay_globals=False, gameplay_owners=False, surface_types=False, surface_spatial=False, local_state=False, connection_registry=False, surface_lists=False, chunk_map=False, production_deck=False, extra_settings=(), reuse_user_from=None, role=None, reuse_from_role=None, keep_recovery=False):
        """성공 상태를 주입하지 않고 실제 프로그램 인수·설정만 준비해 실행한다."""
        self.role = role or ("host", "peer", "remote")[index]  # 이 실행만 소유한 관측/PID의 역할이다(재접속 두 번째 프로세스는 `remote2` 같은 별도 역할 이름을 쓴다, E2928).
        self.surface_lists = surface_lists  # 같은 요청의 표면 목록 원문을 선택한다.
        self.chunk_map = chunk_map  # 같은 요청의 실제 청크 물리 선택이다.
        self.production_deck = production_deck  # 같은 요청 끝의 생산 Deck 블록 관측 선택이다(E2900).
        self.reuse_user_from = reuse_user_from  # 이전 실행 출력 폴더이며 각 역할의 UserData를 새 실행의 시작 상태로 복사한다(E2915).
        self.extra_settings = tuple(extra_settings)  # 같은 --set 문자열 끝에 붙일 추가 설정(키=값)이다(E2900).
        self.connection_registry = connection_registry  # 같은 요청의 Registry 원문을 선택한다.
        self.local_state = local_state  # 같은 요청의 State 원문을 명시한다.
        self.surface_spatial = surface_spatial  # 같은 요청 끝의 전체 공간 물리를 선택한다.
        self.surface_types = surface_types  # 같은 응답 끝의 실제 표면 TYPE을 선택한다.
        self.gameplay_owners = gameplay_owners  # 같은 요청 끝의 별도 하위 owner를 선택한다.
        self.gameplay_globals = gameplay_globals  # 같은 요청 끝의 Gameplay 원시 비트를 선택한다.
        self.client_globals = client_globals  # 같은 요청의 장기 지형/SP 관측을 명시 선택한다.
        self.game_aux = game_aux  # 같은 응답에 보조 전역이 포함된 검사 실행만 선택한다.
        self.game_aux_arrays = game_aux_arrays  # 같은 응답의 장기 배열 관측도 명시적으로 선택한다.
        self.game_aux_wire = game_aux_wire  # 같은 응답의 헤더·전송 버퍼 관측을 선택한다.
        self.game_aux_owners = game_aux_owners  # 같은 응답의 별도 장기 소유자 관측을 선택한다.
        self.session_event = session_event  # 같은 덤프 요청의 Session 소유 사건도 선택한다.
        self.output = output / self.role  # 다른 채팅·이전 결과의 파일은 열지 않는다.
        self.output.mkdir()
        self.user = self.output / "UserData"  # 실제 사용자 Saved Games와 분리한다.
        self.name = ("SceneHost", "ScenePeer", "SceneRemote")[index]  # 실제 이름 입력창으로 전달한다.
        self.game_port, self.simulconnect = game_port, None  # 원본 기본 동시 접속 옵션은 유지한다.
        self.next_id, self.exit_code, self.mod_probe = 0, None, None  # 상속한 MCP 수명 장치의 초기 상태다.
        self.replies, self.transcript = queue.Queue(), []  # 실제 응답·관측 기록이며 결과값을 생성하지 않는다.
        settings = (f"SCREENW=1024;SCREENH=768;WelcomeGiven=1;autoDemo=0;tellTips=0;tracelevel=1;"
                    f"lanLobbyPort={lobby_port};gameServerPort={game_port};lanServerAddress=127.0.0.1;"
                    f"registeredSubId={0x610001 + index};lastMultiplayerFort={self.name}" + "".join(";" + item for item in self.extra_settings))  # 세 고유 ID/새 Fort와 추가 설정을 선택한다.
        command = [str(exe), "--run", str(game), "--mcp", "--window", "--no-audio", "--set", settings]  # 실제 OS 시계·정상 전투 입력만 쓴다.
        if reuse_user_from is not None:  # 이전 수집의 종료 때 UserData(저장된 Fort/설정)를 새 폴더로 복사한다. 원본 폴더는 읽기만 한다.
            previous = Path(reuse_user_from) / (reuse_from_role or self.role) / "UserData"
            if not previous.is_dir():
                raise RuntimeError("이전 수집의 UserData가 없습니다: " + str(previous))
            shutil.copytree(previous, self.user)
            shutil.rmtree(self.user / "Diagnostics", ignore_errors=True)
            for start_fort in sorted((self.user / "CustomMaps" / "D").glob("*.fort")):  # 두 번째 실행의 시작 Fort를 재생 입력으로 보존한다(E2918).
                shutil.copyfile(start_fort, self.output / "startup.fort")
            if (self.user / "Saves" / "options.cfg").is_file():  # 첫 실행이 저장한 옵션(`intro` 표지 등)이 두 번째 실행의 시작 흐름을 정하므로 재생 입력으로 보존한다.
                shutil.copyfile(self.user / "Saves" / "options.cfg", self.output / "startup.options.cfg")
            for recovery in (() if keep_recovery else ("!state.dat", "!state.dat.lan")):  # 직전 전투의 복구 저장은 "Reconnecting to Game Server"/복구 오류 화면을 시작하므로 저장된 Fort와 설정만 이어받는다.
                (self.user / "Saves" / recovery).unlink(missing_ok=True)
        elif self.user.exists():
            raise RuntimeError("실제 수집의 사용자 디렉터리는 부팅 전에 없어야 합니다")
        environment = {name: os.environ.get(name) for name in ["IDENTITY", "USER"]}  # 실제 C++가 선택하는 두 환경 값만 보존한다.
        identity = environment["IDENTITY"] or environment["USER"] or ""
        if any(character in identity for character in "/\\:"):
            raise RuntimeError("경로가 포함된 identity 설정 파일의 관측은 지원하지 않습니다")
        names = ([identity + ".cfg"] if identity else []) + ["user.cfg", "options.cfg", "dev.cfg", "guild.cfg", "setup.cfg"]  # 실제 ConfigInterface::Startup의 우선순위다. demo.cfg는 로드하지 않는다.
        self.startup_sources = {name: game / "d" / name for name in names}  # 실제 기본/이관 후보의 경로이며 원본은 읽기만 한다.
        self.startup = {"format": 2, "userDataExisted": reuse_user_from is not None, "command": command[1:], "environment": environment, "files": {}}  # 실제 Popen 인수와 최초 파일 존재/원문이다.
        self.startup["startupFort"] = (self.output / "startup.fort").exists()  # 두 번째 실행의 시작 Fort 보존 여부다(E2918).
        for index, (name, original) in enumerate(self.startup_sources.items()):  # Native 프로세스가 뜨기 전에 원문 바이트를 별도 새 관측 파일로 보존한다.
            exists = original.is_file()
            data = original.read_bytes() if exists else None
            snapshot = f"startup.{index}.cfg" if exists else None  # 환경 값이 출력 경로에 들어가지 않는 고정 숫자 파일명이다.
            self.startup["files"][name] = {"existed": exists, "bytes": len(data) if data is not None else None, "sha256": hashlib.sha256(data).hexdigest() if data is not None else None, "snapshot": snapshot}
            if data is not None:
                with (self.output / snapshot).open("xb") as target:
                    target.write(data)
        (self.output / "startup.json").write_text(json.dumps(self.startup, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        self.stderr = (self.output / "stderr.log").open("wb")  # stdio MCP와 게임 진단을 분리한다.
        self.process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=self.stderr,
                                        env=dict(os.environ, NETSTORM_USER_DATA=str(self.user)),
                                        creationflags=subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0)
        self.reader = threading.Thread(target=self._read, daemon=True)  # 큰 전체 덤프도 같은 JSON 경계로 읽는다.
        self.reader.start()

    def close(self):
        """자기 실제 프로세스를 종료한 뒤 최초 원본 설정의 존재/바이트 불변을 독립 확인한다."""
        try:
            super().close()
        finally:
            unchanged = True  # 새 관측의 원본 설정 안정성 결과이며 게임 성공을 만들지 않는다.
            for name, original in self.startup_sources.items():  # 종료 전후의 실제 원본 파일을 읽기만 하고 덮어쓰기/삭제하지 않는다.
                before = self.startup["files"][name]
                data = original.read_bytes() if original.is_file() else None
                after = {"existed": data is not None, "bytes": len(data) if data is not None else None, "sha256": hashlib.sha256(data).hexdigest() if data is not None else None}
                before["after"] = after
                unchanged = unchanged and all(before[key] == after[key] for key in ["existed", "bytes", "sha256"])
            self.startup["verifiedUnchangedOnExit"] = unchanged
            (self.output / "startup.json").write_text(json.dumps(self.startup, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            if not unchanged:
                raise RuntimeError("실제 수집 전후의 원본 설정이 달라졌습니다")

    def prepare(self):
        """세 참가자의 실제 이름·Fort와 Host/Join 메뉴 입력을 수행한다."""
        self.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="cpp-lan-scene", version="1")))
        tools = self.request("tools/list")["tools"]  # 관측 실행본인지 확인한 뒤 전체 덤프를 요청한다.
        if sum(item["name"] == "netstorm_session_dump" for item in tools) != 1:
            raise RuntimeError("읽기 전용 Session 관측 도구가 정확히 하나 필요합니다")
        if self.client_globals and sum(item["name"] == "netstorm_session_with_globals" for item in tools) != 1:
            raise RuntimeError("원자적 Session/Client 전역 관측 도구가 정확히 하나 필요합니다")
        self.wait(lambda text: "phase\t0\n" in text, "메인 메뉴")
        self.action("click", "Multiplayer", 30)
        self.action("text", self.name)
        self.action("click", "screen:480,420", 15)
        self.observe("fort")
        self.action("click", "screen:40,746")
        self.action("click", "Host Local Battle" if self.role == "host" else "Join Local Battle", 12)

    def capture(self, label):
        """현재 전체 50바이트 슬롯과 원래 보고·화면을 바꾸지 않고 저장한다."""
        self.observe(label)
        text = self.call("netstorm_session_with_globals" if self.client_globals else "netstorm_session_dump")["content"][0]["text"]  # 전역 선택 시 같은 요청의 실제 Session 뒤에만 전역이 온다.
        deck_enabled = getattr(self, "production_deck", False)  # 옛 수집은 선택 OFF다.
        text, deck_text = split_production_deck_sidecar(text, deck_enabled)  # 청크 뒤의 마지막 원문이므로 가장 먼저 분리한다.
        deck_record = None  # 관측하지 않은 실행에는 Deck을 합성하지 않는다.
        if deck_text is not None:
            deck_data = deck_text.encode("utf8")
            with (self.output / (label + ".production-deck.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(deck_data, mtime=0))
            deck_record = dict(sha256=hashlib.sha256(deck_data).hexdigest(), bytes=len(deck_data))
        chunk_enabled = getattr(self, "chunk_map", False)  # 옛 수집은 선택 OFF다.
        text, chunk_text = split_chunk_map_sidecar(text, chunk_enabled)
        chunk_record = None  # 관측하지 않은 실행에는 청크를 합성하지 않는다.
        if chunk_text is not None:
            chunk_data = chunk_text.encode("utf8")
            with (self.output / (label + ".chunk-map.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(chunk_data, mtime=0))
            chunk_record = dict(sha256=hashlib.sha256(chunk_data).hexdigest(), bytes=len(chunk_data))
        lists_enabled = getattr(self, "surface_lists", False)  # 이전 수집 시험은 기본 OFF다.
        text, lists_text = split_surface_lists_sidecar(text, lists_enabled)
        lists_record = None  # 관측하지 않은 이전 실행의 목록을 만들지 않는다.
        if lists_text is not None:
            lists_data = lists_text.encode("utf8")
            with (self.output / (label + ".surface-lists.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(lists_data, mtime=0))
            lists_record = dict(sha256=hashlib.sha256(lists_data).hexdigest(), bytes=len(lists_data))
        registry_enabled = getattr(self, "connection_registry", False)  # 이전 collector 시험에서는 기본 OFF다.
        text, registry_text = split_connection_registry_sidecar(text, registry_enabled)
        registry_record = None  # 실제로 관측하지 않은 원문은 만들지 않는다.
        if registry_text is not None:
            registry_data = registry_text.encode("utf8")
            with (self.output / (label + ".connection-registry.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(registry_data, mtime=0))
            registry_record = dict(sha256=hashlib.sha256(registry_data).hexdigest(), bytes=len(registry_data))
        local_state_enabled = getattr(self, "local_state", False)  # 기존 생성자 없는 collector 시험도 기본 OFF를 유지한다.
        text, local_text = split_local_state_sidecar(text, local_state_enabled)
        if registry_text is not None:
            if local_text is None or local_text.splitlines()[11].split("\t")[31] != registry_text.splitlines()[4].split("\t")[2]:
                raise ValueError("같은 요청 State/Registry 동기화 토큰 불일치")  # 두 실제 소유자의 같은 칸을 확인한다.
        local_record = None  # 이전 수집에서 State 원문을 합성하지 않는다.
        if local_text is not None:
            local_data = local_text.encode("utf8")
            with (self.output / (label + ".local-state.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(local_data, mtime=0))
            local_record = dict(sha256=hashlib.sha256(local_data).hexdigest(), bytes=len(local_data))
        text, spatial_text = split_surface_spatial_sidecar(text, self.surface_spatial)
        spatial_record = None  # 실제로 관측하지 않은 공간 물리는 만들지 않는다.
        if spatial_text is not None:
            spatial_data = spatial_text.encode("utf8")  # 같은 응답의 원래 ASCII TSV 바이트다.
            with (self.output / (label + ".surface-spatial.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(spatial_data, mtime=0))
            spatial_record = dict(sha256=hashlib.sha256(spatial_data).hexdigest(), bytes=len(spatial_data))
        text, surface_text = split_surface_types_sidecar(text, self.surface_types)
        surface_record = None  # 실제로 관측하지 않은 TYPE은 합성하지 않는다.
        if surface_text is not None:
            surface_data = surface_text.encode("utf8")  # 같은 응답의 원래 ASCII TSV 바이트다.
            with (self.output / (label + ".surface-types.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(surface_data, mtime=0))
            surface_record = dict(sha256=hashlib.sha256(surface_data).hexdigest(), bytes=len(surface_data))
        text, owners_text = split_gameplay_owners_sidecar(text, self.gameplay_owners)
        owners_record = None  # 실제 관측하지 않은 입력에는 새 자료를 만들지 않는다.
        if owners_text is not None:
            owners_data = owners_text.encode("utf8")  # 같은 응답에서 분리한 원래 BYTE다.
            with (self.output / (label + ".gameplay-owners.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(owners_data, mtime=0))
            owners_record = dict(sha256=hashlib.sha256(owners_data).hexdigest(), bytes=len(owners_data))
        text, gameplay_text = split_gameplay_sidecar(text, self.gameplay_globals)
        gameplay_record = None  # 관측하지 않은 이전 실행은 원문을 합성하지 않는다.
        if gameplay_text is not None:
            gameplay_data = gameplay_text.encode("utf8")  # 같은 응답에서 분리한 원래 비트/개행이다.
            with (self.output / (label + ".gameplay.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(gameplay_data, mtime=0))
            gameplay_record = dict(sha256=hashlib.sha256(gameplay_data).hexdigest(), bytes=len(gameplay_data))
        globals_record = None  # 구 실행에 없는 장기 전역을 합성하지 않는다.
        if self.client_globals:
            version = 6 if self.session_event else 5 if self.game_aux_owners else 4 if self.game_aux_wire else 3 if self.game_aux_arrays else 2 if self.game_aux else 1  # 추가 전역의 유무를 다른 실행에서 합성하지 않는다.
            text, marker, globals_text = text.partition(f"netstorm_client_globals\t{version}\n")
            if not marker or "netstorm_client_globals" in globals_text:
                raise RuntimeError("원자적 Client 전역의 판번호/유일성 오류")
            if self.session_event:
                events = [row.split("\t") for row in globals_text.splitlines() if row.startswith("sessionEvent\t")]  # 실제 월드 요청에 관측된 사건만 받는다.
                if len(events) != 1 or len(events[0]) != 3 or events[0][1] != "1" or not events[0][2].isascii() or not events[0][2].isdigit() or int(events[0][2]) > 0xffffffff:
                    raise RuntimeError("실제 전투 Session 사건 관측 누락/형식 오류")
            globals_data = (marker + globals_text).encode("utf8")  # 같은 응답을 분리할 뿐 두 번째 MCP 요청은 하지 않는다.
            with (self.output / (label + ".globals.tsv.gz")).open("xb") as target:
                target.write(gzip.compress(globals_data, mtime=0))
            globals_record = dict(sha256=hashlib.sha256(globals_data).hexdigest(), bytes=len(globals_data))
        lines = [line.split("\t") for line in text.splitlines()]  # 판번호·물리 폭을 독립 검증한다.
        if lines[0] != ["netstorm_session_dump", "1"] or ["world", "1"] not in lines:
            raise RuntimeError("실제 전투 Session 전체 덤프가 아닙니다")
        pool = next(row for row in lines if row[0] == "pool")  # 원문 풀 메타를 문자열 그대로 남긴다.
        slots = [row for row in lines if row[0] == "slot"]  # free를 제외한 원문 전체 슬롯이다.
        if int(pool[2]) != 50 or any(len(bytes.fromhex(row[2])) != 50 for row in slots):
            raise RuntimeError("PATCH 10.78의 실제 50바이트 물리가 아닙니다")
        data = text.encode("utf8")  # gzip 앞 실제 TSV의 해시를 보존한다.
        with (self.output / (label + ".session.tsv.gz")).open("xb") as target:
            target.write(gzip.compress(data, mtime=0))
        return dict(sha256=hashlib.sha256(data).hexdigest(), bytes=len(data), slots=len(slots), pool=pool[1:],
                    frame=next(row[1:] for row in lines if row[0] == "frame"),
                    random=next(row[1:] for row in lines if row[0] == "random"),
                    **({"clientGlobals": globals_record} if self.client_globals else {}),
                    **({"gameplayGlobals": gameplay_record} if self.gameplay_globals else {}),
                    **({"gameplayOwners": owners_record} if self.gameplay_owners else {}),
                    **({"surfaceTypes": surface_record} if self.surface_types else {}),
                    **({"surfaceSpatial": spatial_record} if self.surface_spatial else {}),
                    **({"localState": local_record} if local_state_enabled else {}),
                    **({"connectionRegistry": registry_record} if registry_enabled else {}),
                    **({"surfaceLists": lists_record} if lists_enabled else {}),
                    **({"chunkMap": chunk_record} if chunk_enabled else {}),
                    **({"productionDeck": deck_record} if deck_enabled else {}))


def choose_ports(count):
    """같은 PC의 TCP/UDP 양쪽에서 비어 있는 서로 다른 로컬 포트를 선택한다."""
    held, ports = [], []  # 전부 선택할 때까지 예약해 이 호출 안의 중복을 막는다.
    try:
        # 필요한 로비·게임 포트만 OS에 요청한다. 이미 점유된 다른 프로세스는 건드리지 않는다.
        while len(ports) < count:
            tcp = socket.socket(socket.AF_INET, socket.SOCK_STREAM)  # 실제 TCP 예약 소켓이다.
            tcp.bind(("127.0.0.1", 0))
            port = tcp.getsockname()[1]  # OS가 선택한 현재 포트다.
            udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)  # 같은 번호의 UDP 점유도 확인한다.
            try:
                udp.bind(("127.0.0.1", port))
            except OSError:
                tcp.close()
                udp.close()
                continue
            held.extend((tcp, udp))
            ports.append(port)
        return ports
    finally:
        # 실제 제품 listener를 만들기 전에 이 도구의 예약만 반납한다.
        for handle in held:
            handle.close()


def main():
    """실제 로비 Start·Ready·전체 관측·정상 종료를 실행하고 모든 실패도 기록한다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 명시한 실행본/자료와 새 결과 경로만 받는다.
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--steady-seconds", type=float, default=0, help="로컬 로그인 뒤 자연 진행 대기(0~30초, 기본0)")
    parser.add_argument("--chunk-map", action="store_true", help="같은 MCP 응답의 청크 지도 전체를 관측")
    parser.add_argument("--reuse-user-from", type=Path, default=None, help="이전 수집 출력 폴더의 각 역할 UserData를 시작 상태로 복사(두 번째 실행, E2915)")
    parser.add_argument("--production-deck", action="store_true", help="같은 MCP 응답 끝에서 실제 생산 Deck 블록을 관측(청크 지도 필요)")
    parser.add_argument("--extra-setting", action="append", default=[], metavar="키=값", help="세 Client의 --set 문자열 끝에 설정을 추가(반복 가능, 예 getTeleportTechFree=0)")
    parser.add_argument("--surface-lists", action="store_true", help="같은 MCP 응답의 SID 목록·섬 원문도 관측")
    parser.add_argument("--connection-registry", action="store_true", help="같은 MCP 응답의 연결 Registry도 관측")
    parser.add_argument("--local-state", action="store_true", help="같은 MCP 응답의 State와 연결 활동도 관측")
    parser.add_argument("--surface-spatial", action="store_true", help="같은 MCP 응답의 실제 공간 물리도 관측")
    parser.add_argument("--surface-types", action="store_true", help="같은 MCP 응답의 실제 표면 TYPE도 관측")
    parser.add_argument("--gameplay-owners", action="store_true", help="같은 MCP 응답의 실제 Gameplay 하위 owner도 관측")
    parser.add_argument("--gameplay-globals", action="store_true", help="같은 MCP 응답 끝의 Gameplay 원시 비트도 관측")
    parser.add_argument("--client-globals", action="store_true", help="같은 MCP 요청에서 Session·장기 지형/SP를 함께 관측")
    parser.add_argument("--game-aux", action="store_true", help="같은 요청에서 실제 GameAux 필드도 함께 관측")
    parser.add_argument("--game-aux-arrays", action="store_true", help="같은 요청에서 실제 GameAux 배열도 함께 관측")
    parser.add_argument("--game-aux-wire", action="store_true", help="같은 요청에서 실제 GameAux 헤더·전송도 함께 관측")
    parser.add_argument("--game-aux-owners", action="store_true", help="같은 요청에서 실제 별도 표면·finder·진단도 관측")
    parser.add_argument("--session-event", action="store_true", help="같은 Session 덤프 요청의 별도 내용물 UI 사건도 관측")
    parser.add_argument("--workshop-production", action="store_true", help="원격 참가자의 작업장 건설·동일 TYPE 두 번 생산 입력을 추가(EL-9-77, --remote-income과 함께 쓰면 그 뒤에 실행)")
    parser.add_argument("--reconnect-remote", action="store_true", help="원격 참가자를 정기 복구 저장 뒤 정상 종료하고 같은 저장으로 다시 띄워 시작 복구 질문에 Yes로 재접속(역할 remote2, E2928)")
    parser.add_argument("--remote-income", action="store_true", help="원격 참가자의 실제 신전·골렘·다리와 자원 반납 입력을 추가")
    args = parser.parse_args()
    if not 0 <= args.steady_seconds <= 30:
        parser.error("자연 진행 대기는0~30초여야 합니다")
    if args.production_deck and not args.chunk_map:
        parser.error("--production-deck에는 같은 요청의 --chunk-map이 필요합니다")
    if args.chunk_map and not args.surface_lists:
        parser.error("청크 관측에는 같은 요청의 표면 목록이 필요합니다")
    if args.surface_lists and not args.connection_registry:
        parser.error("표면 목록에는 같은 요청의 연결 Registry가 필요합니다")
    if args.connection_registry and not args.local_state:
        parser.error("연결 Registry에는 같은 요청의 State가 필요합니다")
    if args.local_state and not args.surface_spatial:
        parser.error("State 관측에는 같은 요청의 공간 관측이 필요합니다")
    if args.surface_spatial and not args.surface_types:
        parser.error("표면 공간에는 같은 요청의 TYPE 관측이 필요합니다")
    if args.surface_types and not args.gameplay_owners:
        parser.error("표면 TYPE에는 같은 요청의 Gameplay 하위 owner 관측이 필요합니다")
    if args.gameplay_owners and not args.gameplay_globals:
        parser.error("Gameplay 하위 owner에는 같은 요청의 Gameplay 관측이 필요합니다")
    if args.gameplay_globals and not args.client_globals:
        parser.error("Gameplay 관측에는 같은 요청의 Client 전역이 필요합니다")
    if args.game_aux and not args.client_globals:
        parser.error("GameAux 관측에는 같은 요청의 Client 전역이 필요합니다")
    if args.game_aux_arrays and not args.game_aux:
        parser.error("GameAux 배열 관측에는 같은 요청의 GameAux 필드가 필요합니다")
    if args.game_aux_wire and not args.game_aux_arrays:
        parser.error("GameAux 송신 관측에는 같은 요청의 배열이 필요합니다")
    if args.game_aux_owners and not args.game_aux_wire:
        parser.error("별도 소유자 관측에는 같은 요청의 송신 물리가 필요합니다")
    if args.session_event and not args.game_aux_owners:
        parser.error("Session 사건 관측에는 같은 요청의 별도 소유자가 필요합니다")
    args.exe, args.game, args.output = args.exe.resolve(strict=True), args.game.resolve(strict=True), args.output.resolve()
    allowed = (REPOSITORY / "extracted").resolve()  # 사용자 저장소·이전 결과 밖 새 작업 루트만 허용한다.
    if not args.output.is_relative_to(allowed) or args.output == allowed:
        parser.error("결과는 저장소 extracted 하위의 새 폴더여야 합니다")
    args.output.mkdir(parents=True, exist_ok=False)
    ports, peers = choose_ports(4), []  # 새 소켓 번호와 이 호출이 소유한 프로세스 목록이다.
    result = dict(passed=False, exeSha256=hashlib.sha256(args.exe.read_bytes()).hexdigest(), ports=ports, clients=[])
    def make_peer(index, **extra):  # 같은 관측 선택으로 참가자 한 명을 만든다(재접속 두 번째 프로세스도 같은 선택을 쓴다, E2928).
        return ScenePeer(args.exe, args.game, args.output, index, ports[0], ports[index + 1], args.client_globals, args.game_aux, args.game_aux_arrays, args.game_aux_wire, args.game_aux_owners, args.session_event, args.gameplay_globals, args.gameplay_owners, args.surface_types, args.surface_spatial, args.local_state, args.connection_registry, args.surface_lists, args.chunk_map, args.production_deck, args.extra_setting, reuse_user_from=extra.pop("reuse_user_from", args.reuse_user_from), **extra)
    try:
        # 각 Client의 일반 메뉴와 원래 로비 경로를 순서대로 준비한다.
        for index in range(3):
            peer = make_peer(index)
            peers.append(peer)
            peer.prepare()
        # 실제로 수신한 세 이름이 각 로비 명단에 모두 있어야 Start를 누른다.
        for peer in peers:
            peer.wait(lambda text: all(side.name in text for side in peers), "실제 세 참가자 로비 명단")
            peer.observe("roster")
        peers[0].action("click", "Start Battle", 10)
        # 각 Client의 원래 로그인 완료를 기다린 뒤 현재 장면 전체를 읽는다.
        for peer in peers:
            peer.wait(battle_ready, "실제 전투14·PlayerKnown", seconds=60)
            result["clients"].append(dict(role=peer.role, begin=peer.capture("begin")))
        if args.remote_income:
            from cpp_remote_income import remote_collector_income  # 명시 선택한 실제 UI 시나리오만 적재한다.
            result["remoteIncome"] = remote_collector_income(peers)
        if args.workshop_production:
            from cpp_workshop_production import workshop_production  # 명시 선택한 실제 UI 시나리오만 적재한다.
            result["workshopProduction"] = workshop_production(peers)
        if args.steady_seconds:
            started = time.monotonic()  # 저장/로그인 완료의 원래 주기를 가상 시각으로 건너뛰지 않는다.
            # 세 게임은 원래 소켓/프레임으로 진행하며 성공 결과를 설정하지 않는다.
            while time.monotonic() - started < args.steady_seconds:
                for peer in peers:
                    peer.call("netstorm_wait_frames", frames=12)
            result["steadySeconds"] = time.monotonic() - started
        # 원문 프레임으로 조금 더 기다린 별도 시점도 관측하며 같은 시각이라고 가정하지 않는다.
        for peer, row in zip(peers, result["clients"]):
            peer.call("netstorm_wait_frames", frames=30)
            row["settled"] = peer.capture("settled")
        if args.reconnect_remote:
            from cpp_lan_opponent import reconnect_checkpoint_ready  # 정기 976바이트 복구 저장 확인은 기존 도구를 그대로 쓴다.
            from cpp_mod_mismatch_lobby import body
            remote = peers[2]
            remote.wait(lambda report: battle_ready(report) and reconnect_checkpoint_ready(remote), "원격의 정기 복구 가능 저장", seconds=45)
            remote.close()  # 정상 종료하고 원본 설정 불변을 확인한다.
            if remote.exit_code != 0:
                raise RuntimeError("원격이 정상 종료하지 않았습니다")
            for peer in peers[:2]:
                peer.call("netstorm_wait_frames", frames=120)  # 남은 두 참가자가 끊김을 실제 프레임으로 겪게 한다.
            second = make_peer(2, role="remote2", reuse_user_from=args.output, reuse_from_role="remote", keep_recovery=True)
            peers.append(second)
            second.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="cpp-lan-scene", version="1")))
            second.wait(lambda report: "Attempt to reconnect?" in body(report), "실제 저장의 시작 복구 질문", seconds=30)
            result["reconnectPrompt"] = second.observe("resume-prompt")
            second.action("click", "Yes", 10)
            second.wait(battle_ready, "원격의 실제 정상 복구(전투14)", seconds=60)
            rows = {row["role"]: row for row in result["clients"]}
            for peer in (peers[0], peers[1], second):
                peer.call("netstorm_wait_frames", frames=30)
            for peer in (peers[0], peers[1], second):
                row = rows.get(peer.role) or dict(role=peer.role)
                row["reconnected"] = peer.capture("reconnected")
                if row["role"] not in rows:
                    result["clients"].append(row)
        result["passed"] = True
    except Exception as error:
        result["failure"] = repr(error)
    finally:
        # 같은 호출에서 생성한 PID만 정상 종료를 우선하며 최종 코드를 기록한다.
        for peer in reversed(peers):
            try:
                peer.close()
            except Exception as error:
                result.setdefault("closeErrors", []).append(dict(role=peer.role, error=repr(error)))
        result["exitCodes"] = {peer.role: peer.exit_code for peer in peers}
        result["passed"] = result["passed"] and len(peers) == (4 if args.reconnect_remote else 3) and all(peer.exit_code == 0 for peer in peers) and not result.get("closeErrors")
        (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(json.dumps(result, ensure_ascii=False))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
