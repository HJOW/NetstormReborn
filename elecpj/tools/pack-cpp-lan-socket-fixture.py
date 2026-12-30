"""정상 종료한 같은 세 C++ 실행의 소켓/시각/프레임·패킷·저장·입력을 새 fixture로 보존한다.

사용: python -X utf8 elecpj/tools/pack-cpp-lan-socket-fixture.py --source extracted/<실제 수집> --output elecpj/tests/fixtures/<새 폴더> --build extracted/<검사 빌드>
게임을 실행하지 않으며 기존 결과와 원본 디렉터리는 수정하지 않는다.
"""
import argparse
import gzip
import hashlib
import json
import platform
import re
from pathlib import Path
from cpp_chunk_map_observation import parse_chunk_map  # 같은 요청의 실제 청크다.
from cpp_production_deck_observation import parse_production_deck  # 같은 요청 끝의 실제 생산 Deck이다.
from cpp_surface_lists_observation import parse_surface_lists  # 같은 요청의 실제 표면 목록이다.
from cpp_connection_registry_observation import parse_connection_registry  # 같은 응답의 실제 연결 Registry다.
from cpp_local_state_observation import parse_local_state  # 같은 응답의 실제 State 원문이다.
from cpp_surface_spatial_observation import parse_surface_spatial  # 같은 응답의 실제 공간 원문이다.
from cpp_surface_types_observation import parse_surface_types  # 같은 응답의 실제 TYPE 원문을 검사한다.
from cpp_gameplay_owners_observation import parse_gameplay_owners  # 같은 응답의 하위 owner 원문도 엄격히 검사한다.
from cpp_gameplay_observation import parse_gameplay  # 새 sidecar의 실제 원문 폭을 확인한다.

# 읽기 출처와 신규 출력의 허용 범위를 정하는 저장소 루트다.
REPOSITORY = Path(__file__).resolve().parents[2]


def digest(data):
    """실제 파일 바이트의 SHA-256을 반환하며 텍스트 개행을 변환하지 않는다."""
    return hashlib.sha256(data).hexdigest()


def main():
    """한 실행의 자료를 해시로 묶고 이전 fixture와 격리된 새 폴더에만 쓴다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 실행/출력 경로를 명시하게 한다.
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--build", type=Path, required=True)
    parser.add_argument("--capture", default="E2226", help="같은 실행을 식별할 작업 번호(기본 E2226)")
    parser.add_argument("--crt-clock", action="store_true", help="같은 실행의 별도 실제 CRT clock 기록도 필수로 보존")
    parser.add_argument("--state-allocation", action="store_true", help="빈 State의 실제 현재 할당 입력도 같은 실행으로 보존")
    parser.add_argument("--sp-allocation", action="store_true", help="최초 SP 실제 할당 입력과 직후 물리도 같은 실행으로 보존")
    parser.add_argument("--income-allocation", action="store_true", help="원격 수입의 실제 최초 할당 입력을 같은 실행으로 보존")
    parser.add_argument("--chunk-map", action="store_true", help="같은 응답의 청크 지도도 보존")
    parser.add_argument("--production-deck", action="store_true", help="같은 응답 끝의 생산 Deck 블록도 보존(청크 지도 필요)")
    parser.add_argument("--surface-lists", action="store_true", help="같은 응답의 SID 목록·섬 원문도 보존")
    parser.add_argument("--connection-registry", action="store_true", help="같은 응답의 연결 Registry 원문도 보존")
    parser.add_argument("--local-state", action="store_true", help="같은 응답의 State 원문도 보존")
    parser.add_argument("--surface-spatial", action="store_true", help="같은 응답의 표면 공간 원문도 보존")
    parser.add_argument("--surface-types", action="store_true", help="같은 응답의 표면 TYPE 원문도 보존")
    parser.add_argument("--gameplay-owners", action="store_true", help="같은 응답의 Gameplay 하위 owner 원문·해시도 보존")
    parser.add_argument("--gameplay-globals", action="store_true", help="같은 응답의 Gameplay 원시 비트·해시도 보존")
    parser.add_argument("--client-globals", action="store_true", help="같은 요청의 장기 지형/SP 원문·해시도 보존")
    parser.add_argument("--game-aux", action="store_true", help="같은 요청의 실제 GameAux 필드도 보존")
    parser.add_argument("--game-aux-arrays", action="store_true", help="같은 요청의 실제 GameAux 배열도 보존")
    parser.add_argument("--game-aux-wire", action="store_true", help="같은 요청의 실제 GameAux 헤더·전송도 보존")
    parser.add_argument("--game-aux-owners", action="store_true", help="같은 요청의 실제 별도 표면·finder·진단도 보존")
    parser.add_argument("--session-event", action="store_true", help="같은 요청의 Session 별도 사건도 보존")
    parser.add_argument("--reconnect", action="store_true", help="원격 재접속 수집(E2928)의 네 프로세스(remote2 포함)와 역할별 reconnected 관측까지 보존")
    parser.add_argument("--deadlines", action="store_true", help="같은 프레임 경계에서 읽은 실제 기한 원문도 보존")
    args = parser.parse_args()
    if args.state_allocation and not args.crt_clock:
        parser.error("State 할당 입력에는 같은 실행 CRT 관측이 필요합니다")
    if args.production_deck and not args.chunk_map:
        parser.error("--production-deck에는 같은 응답의 --chunk-map이 필요합니다")
    if args.chunk_map and not args.surface_lists:
        parser.error("청크 관측에는 같은 요청의 표면 목록이 필요합니다")
    if args.surface_lists and not args.connection_registry:
        parser.error("표면 목록에는 같은 요청의 연결 Registry가 필요합니다")
    if args.connection_registry and not args.local_state:
        parser.error("연결 Registry에는 같은 요청의 State가 필요합니다")
    if args.local_state and not args.surface_spatial:
        parser.error("State에는 같은 요청의 공간 관측이 필요합니다")
    if args.surface_spatial and not args.surface_types:
        parser.error("표면 공간에는 같은 요청의 TYPE 관측이 필요합니다")
    if args.surface_types and not args.gameplay_owners:
        parser.error("표면 TYPE에는 같은 요청의 Gameplay 하위 owner가 필요합니다")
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
    if not re.fullmatch(r"E[1-9][0-9]*", args.capture):
        parser.error("수집 작업 번호 형식 오류")
    source, output, build = args.source.resolve(strict=True), args.output.resolve(), args.build.resolve(strict=True)  # 상대 경로 우회 전에 절대 경로를 확인한다.
    if not any(output.is_relative_to(root) and output != root for root in [(REPOSITORY / "extracted").resolve(), (REPOSITORY / "elecpj/tests/fixtures").resolve()]):
        parser.error("출력은 extracted 또는 elecpj/tests/fixtures 하위 새 폴더여야 합니다")
    result_bytes = (source / "result.json").read_bytes()  # 결과 원문 바이트도 그대로 보존한다.
    result = json.loads(result_bytes)
    roles = ["host", "peer", "remote"] + (["remote2"] if args.reconnect else [])  # 실제 생성/입장 역할의 원래 순서다. remote2는 같은 원격의 두 번째 프로세스다.
    clients = {row["role"]: row for row in result["clients"]}
    if not result["passed"] or [row["role"] for row in result["clients"]] != roles or any(result["exitCodes"][role] != 0 for role in roles):
        parser.error("실제 창의 정상 종료/완료 자료가 필요합니다")
    # 역할마다 실제로 남긴 관측 시점만 담는다. remote2는 reconnected만, 재접속하지 않은 remote는 begin·settled만 있다.
    role_labels = {role: [label for label in ["begin", "settled"] + (["reconnected"] if args.reconnect else []) if label in clients[role]] for role in roles}
    if any(not labels for labels in role_labels.values()):
        parser.error("관측 시점이 없는 역할이 있습니다")
    executable = build / "Release/Netstorm.exe"  # 수집에 쓴 실제 검사 실행본의 해시를 재확인한다.
    if digest(executable.read_bytes()) != result["exeSha256"]:
        parser.error("수집 실행본과 빌드 실행본이 다릅니다")
    files, origins, summary, actions, global_requests = {"result.json": result_bytes}, {}, {}, {}, {}  # 검증을 끝낸 뒤 한 번 생성할 새 파일들이다.
    state_allocation_absent = []  # State 할당 원문이 없는 역할(재접속의 remote2만 허용)이다.
    for role in roles:  # 각 역할의 원문을 섞지 않고 같은 실행의 대응 이름으로 보관한다.
        root = source / role
        user = root / "UserData"
        labels = role_labels[role]
        for label in labels:  # 서로 다른 관측 시점을 같은 시각으로 간주하지 않는다.
            files[f"{role}.{label}.tsv.gz"] = (root / f"{label}.session.tsv.gz").read_bytes()
            if args.client_globals:
                packed = (root / f"{label}.globals.tsv.gz").read_bytes()  # 같은 요청에서 분리한 실제 원문이다.
                data = gzip.decompress(packed)
                expected = next(row for row in result["clients"] if row["role"] == role)[label].get("clientGlobals")
                if not expected or len(data) != expected["bytes"] or digest(data) != expected["sha256"]:
                    parser.error("같은 요청의 Client 전역 원문 해시 불일치")
                if not data.startswith(f"netstorm_client_globals\t{6 if args.session_event else 5 if args.game_aux_owners else 4 if args.game_aux_wire else 3 if args.game_aux_arrays else 2 if args.game_aux else 1}\n".encode("ascii")):
                    parser.error("실제 Client 전역의 GameAux 판번호 불일치")
                files[f"{role}.{label}.globals.tsv.gz"] = packed
            expected_chunk = next(row for row in result["clients"] if row["role"] == role)[label].get("chunkMap")  # 같은 응답의 청크다.
            if bool(expected_chunk) != args.chunk_map or (root / f"{label}.chunk-map.tsv.gz").exists() != args.chunk_map:
                parser.error("청크 선언/원문 존재 불일치")
            if args.chunk_map:
                packed = (root / f"{label}.chunk-map.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_chunk_map(data.decode("utf8"))
                if len(data) != expected_chunk["bytes"] or digest(data) != expected_chunk["sha256"]:
                    parser.error("청크 원시 해시 불일치")
                files[f"{role}.{label}.chunk-map.tsv.gz"] = packed
            expected_deck = next(row for row in result["clients"] if row["role"] == role)[label].get("productionDeck")  # 같은 응답 끝의 생산 Deck이다.
            if bool(expected_deck) != args.production_deck or (root / f"{label}.production-deck.tsv.gz").exists() != args.production_deck:
                parser.error("생산 Deck 선언/원문 존재 불일치")
            if args.production_deck:
                packed = (root / f"{label}.production-deck.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_production_deck(data.decode("utf8"))
                if len(data) != expected_deck["bytes"] or digest(data) != expected_deck["sha256"]:
                    parser.error("생산 Deck 원시 해시 불일치")
                files[f"{role}.{label}.production-deck.tsv.gz"] = packed
            expected_lists = next(row for row in result["clients"] if row["role"] == role)[label].get("surfaceLists")  # 같은 응답의 목록이다.
            if bool(expected_lists) != args.surface_lists or (root / f"{label}.surface-lists.tsv.gz").exists() != args.surface_lists:
                parser.error("표면 목록 선언/원문 존재 불일치")
            if args.surface_lists:
                packed = (root / f"{label}.surface-lists.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_surface_lists(data.decode("utf8"))
                if len(data) != expected_lists["bytes"] or digest(data) != expected_lists["sha256"]:
                    parser.error("표면 목록 원시 해시 불일치")
                files[f"{role}.{label}.surface-lists.tsv.gz"] = packed
            expected_registry = next(row for row in result["clients"] if row["role"] == role)[label].get("connectionRegistry")  # 같은 응답의 Registry다.
            if bool(expected_registry) != args.connection_registry or (root / f"{label}.connection-registry.tsv.gz").exists() != args.connection_registry:
                parser.error("연결 Registry 선언/원문 존재 불일치")
            if args.connection_registry:
                packed = (root / f"{label}.connection-registry.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_connection_registry(data.decode("utf8"))
                if len(data) != expected_registry["bytes"] or digest(data) != expected_registry["sha256"]:
                    parser.error("연결 Registry 원시 해시 불일치")
                files[f"{role}.{label}.connection-registry.tsv.gz"] = packed
            expected_local = next(row for row in result["clients"] if row["role"] == role)[label].get("localState")  # 같은 응답의 실제 원문 선언이다.
            if bool(expected_local) != args.local_state or (root / f"{label}.local-state.tsv.gz").exists() != args.local_state:
                parser.error("State 선언/원문 존재 불일치")
            if args.local_state:
                packed = (root / f"{label}.local-state.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_local_state(data.decode("utf8"))
                if len(data) != expected_local["bytes"] or digest(data) != expected_local["sha256"]:
                    parser.error("State 원시 해시 불일치")
                files[f"{role}.{label}.local-state.tsv.gz"] = packed
                if args.connection_registry:
                    registry_data = gzip.decompress(files[f"{role}.{label}.connection-registry.tsv.gz"]).decode("utf8")
                    if data.decode("utf8").splitlines()[11].split("\t")[31] != registry_data.splitlines()[4].split("\t")[2]:
                        parser.error("같은 요청 State/Registry 동기화 토큰 불일치")  # 두 실제 원문의 동일 칸을 검증한다.
            expected_spatial = next(row for row in result["clients"] if row["role"] == role)[label].get("surfaceSpatial")  # 같은 요청의 실제 공간 선언이다.
            if bool(expected_spatial) != args.surface_spatial or (root / f"{label}.surface-spatial.tsv.gz").exists() != args.surface_spatial:
                parser.error("공간 선언/원문 존재 불일치")
            if args.surface_spatial:
                packed = (root / f"{label}.surface-spatial.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_surface_spatial(data.decode("utf8"))
                if len(data) != expected_spatial["bytes"] or digest(data) != expected_spatial["sha256"]:
                    parser.error("공간 원시 해시 불일치")
                files[f"{role}.{label}.surface-spatial.tsv.gz"] = packed
            expected_surface = next(row for row in result["clients"] if row["role"] == role)[label].get("surfaceTypes")  # 같은 요청의 실제 관측 선언이다.
            if bool(expected_surface) != args.surface_types or (root / f"{label}.surface-types.tsv.gz").exists() != args.surface_types:
                parser.error("TYPE 선언/원문 존재 불일치")
            if args.surface_types:
                packed = (root / f"{label}.surface-types.tsv.gz").read_bytes()
                data = gzip.decompress(packed)
                parse_surface_types(data.decode("utf8"))
                if len(data) != expected_surface["bytes"] or digest(data) != expected_surface["sha256"]:
                    parser.error("TYPE 원시 해시 불일치")
                files[f"{role}.{label}.surface-types.tsv.gz"] = packed
            expected_owners = next(row for row in result["clients"] if row["role"] == role)[label].get("gameplayOwners")  # 같은 응답에서 실제로 관측한 선언만 받는다.
            if bool(expected_owners) != args.gameplay_owners or (root / f"{label}.gameplay-owners.tsv.gz").exists() != args.gameplay_owners:
                parser.error("Gameplay 하위 owner 선언/원문 존재 불일치")
            if args.gameplay_owners:
                packed = (root / f"{label}.gameplay-owners.tsv.gz").read_bytes()  # 같은 수집의 원래 압축 BYTE다.
                data = gzip.decompress(packed)
                parse_gameplay_owners(data.decode("utf8"))
                if len(data) != expected_owners["bytes"] or digest(data) != expected_owners["sha256"]:
                    parser.error("Gameplay 하위 owner 원시 해시 불일치")
                files[f"{role}.{label}.gameplay-owners.tsv.gz"] = packed
            expected_gameplay = next(row for row in result["clients"] if row["role"] == role)[label].get("gameplayGlobals")  # 선언만 믿지 않고 같은 응답의 실제 기록을 확인한다.
            if bool(expected_gameplay) != args.gameplay_globals or (root / f"{label}.gameplay.tsv.gz").exists() != args.gameplay_globals:
                parser.error("Gameplay 관측 선언/원문 존재 불일치")
            if args.gameplay_globals:
                packed = (root / f"{label}.gameplay.tsv.gz").read_bytes()  # 실제 같은 요청의 원문만 새 fixture에 넣는다.
                data = gzip.decompress(packed)
                parse_gameplay(data.decode("utf8"))
                if len(data) != expected_gameplay["bytes"] or digest(data) != expected_gameplay["sha256"]:
                    parser.error("Gameplay 관측 원시 해시 불일치")
                files[f"{role}.{label}.gameplay.tsv.gz"] = packed
        # 역할별로 fort, 상태, 설정, 패킷 파일을 최종 상태 그대로 fixture에 담는다.
        for extension, original in [("fort", user / f"CustomMaps/D/Scene{role.rstrip("2").capitalize()}.fort"), ("state.dat", user / "Saves/!state.dat"), ("options.cfg", user / "Saves/options.cfg"), ("dat", user / "Diagnostics/lan-scene-packets.dat")]:
            files[f"{role}.{extension}"] = original.read_bytes()  # 최종 cfg/checkpoint를 초기 입력으로 바꾸지 않는다.
        summary[role] = {}
        for name in ["time.dat", "frames.tsv", "sockets.tsv"] + (["crt-clock.tsv"] if args.crt_clock else []) + (["state-allocation.tsv"] if args.state_allocation else []) + (["sp-allocation.tsv"] if args.sp_allocation else []) + (["income-allocation.tsv"] if args.income_allocation else []) + (["deadlines.tsv"] if args.deadlines else []):  # 같은 실행의 실제 원시 입력과 무손실 압축을 보존한다.
            record = user / ("Diagnostics/lan-scene-" + name)  # 이 역할의 같은 실행 원문 위치다.
            # 재접속한 두 번째 원격(remote2)은 복구 저장의 State를 읽어 새 State를 할당하지 않으므로 기록기가 파일을 만들지 않는다.
            # 그 역할만 부재를 선언하고 합성하지 않는다. (2026-12-23 WB04-E2945, EL-9-81)
            if name == "state-allocation.tsv" and role == "remote2" and not record.exists():
                state_allocation_absent.append(role)
                continue
            data = record.read_bytes()
            files[f"{role}.{name}.gz"] = gzip.compress(data, mtime=0)
            summary[role][name] = {"bytes": len(data), "sha256": digest(data)}
        mcp = (root / "mcp.json").read_bytes()  # 입력 선택 전 전체 출처를 검증 가능하게 한다.
        origins[role] = {"source": str((root / "mcp.json").relative_to(REPOSITORY)), "bytes": len(mcp), "sha256": digest(mcp)}
        actions[role] = [row for row in json.loads(mcp) if row.get("request", {}).get("params", {}).get("name") == "netstorm_input"]
        if args.client_globals:
            requests = [row for row in json.loads(mcp) if row.get("request", {}).get("params", {}).get("name") == "netstorm_session_with_globals"]  # 실제 도구 요청/응답만 선택한다.
            if len(requests) != len(labels):
                parser.error("같은 요청의 관측 시점마다 하나씩 필요합니다")
            global_requests[role] = {}
            for label, request in zip(labels, requests):  # 같은 원문 응답이 분리된 두 파일과 바이트 단위로 같아야 한다.
                combined = gzip.decompress(files[f"{role}.{label}.tsv.gz"]) + gzip.decompress(files[f"{role}.{label}.globals.tsv.gz"])
                if args.gameplay_globals:
                    combined += gzip.decompress(files[f"{role}.{label}.gameplay.tsv.gz"])  # Session 사건 뒤 붙은 같은 응답의 끝부분이다.
                if args.gameplay_owners:
                    combined += gzip.decompress(files[f"{role}.{label}.gameplay-owners.tsv.gz"])  # 기존 Gameplay 뒤 같은 응답 끝의 하위 owner다.
                if args.surface_types:
                    combined += gzip.decompress(files[f"{role}.{label}.surface-types.tsv.gz"])  # 같은 MCP 응답의 마지막 TYPE이다.
                if args.surface_spatial:
                    combined += gzip.decompress(files[f"{role}.{label}.surface-spatial.tsv.gz"])  # 같은 MCP 응답의 마지막 공간 물리다.
                if args.local_state:
                    combined += gzip.decompress(files[f"{role}.{label}.local-state.tsv.gz"])  # 같은 응답의 마지막 State다.
                if args.connection_registry:
                    combined += gzip.decompress(files[f"{role}.{label}.connection-registry.tsv.gz"])  # 마지막 Registry 원문이다.
                if args.surface_lists:
                    combined += gzip.decompress(files[f"{role}.{label}.surface-lists.tsv.gz"])  # 같은 응답의 마지막 목록 원문이다.
                if args.chunk_map:
                    combined += gzip.decompress(files[f"{role}.{label}.chunk-map.tsv.gz"])  # 같은 응답의 청크다.
                if args.production_deck:
                    combined += gzip.decompress(files[f"{role}.{label}.production-deck.tsv.gz"])  # 같은 응답의 마지막 생산 Deck이다.
                if request["result"]["content"][0]["text"].encode("utf8") != combined:
                    parser.error("Session/Client 전역이 같은 실제 MCP 응답이 아닙니다")
                global_requests[role][label] = {"requestId": request["request"]["id"], "sha256": digest(combined)}
        startup = root / "startup.json"  # 새 수집만 부팅 전 설정/CLI 증거를 추가한다. 옛 자료에 없는 원문을 합성하지 않는다.
        if startup.exists():
            original = startup.read_bytes()
            record = json.loads(original)
            if record.get("format") != 2 or record.get("userDataExisted") is not bool(record.get("startupFort")) or record.get("verifiedUnchangedOnExit") is not True:
                parser.error("부팅 전 격리/설정 원문 안정성 관측이 필요합니다")
            files[f"{role}.startup.json"] = original
            if record.get("startupFort"):  # 두 번째 실행의 시작 Fort 원문을 재생 입력으로 보존한다(E2918).
                files[f"{role}.startup.fort"] = (root / "startup.fort").read_bytes()
                if (root / "startup.options.cfg").exists():
                    files[f"{role}.startup.options.cfg"] = (root / "startup.options.cfg").read_bytes()
            if role == "remote2":  # 다시 띄운 원격이 시작 때 읽은 복구 저장이다. 앞선 원격이 정상 종료한 뒤의 두 파일이며 새 프로세스가 복사해 썼다. (2026-12-23 EL-9-85)
                # 다시 띄운 원격이 시작할 때 읽은 두 복구 저장 파일을 fixture에 담는다.
                for name in ("!state.dat", "!state.dat.lan"):
                    files[f"{role}.startup.{name[1:]}"] = (source / "remote" / "UserData" / "Saves" / name).read_bytes()
            for name, expected in record["files"].items():  # 실제로 존재했던 초기 후보만 해당 원문 해시와 함께 복사한다.
                if expected["existed"]:
                    snapshot = expected.get("snapshot")
                    if not isinstance(snapshot, str) or not re.fullmatch(r"startup\.[0-5]\.cfg", snapshot):
                        parser.error("부팅 설정 원문 파일명 오류")
                    data = (root / snapshot).read_bytes()
                    if len(data) != expected["bytes"] or digest(data) != expected["sha256"]:
                        parser.error("부팅 설정 원문 해시 불일치")
                    files[f"{role}.{snapshot}"] = data
    files["actions.json"] = (json.dumps(actions, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    sources = {}  # 검사 사본과 원래 제품 파일의 출처만 기록하며 해당 파일들은 수정하지 않는다.
    # 수집 도구와 제품 원천 파일의 해시를 출처로 기록한다.
    for item in ["elecpj/tools/lan-scene-oracle/CMakeLists.txt", "elecpj/tools/lan-scene-oracle/observed-time.cpp", "elecpj/tools/lan-scene-oracle/observed-frames.cpp", "elecpj/tools/lan-scene-oracle/observed-sockets.cpp", "elecpj/tools/lan-scene-oracle/observed-sockets.h", "elecpj/tools/capture-cpp-lan-scene.py", "cpppj/src/client/LocalTcpTransport.cpp", "cpppj/src/client/ClientMain.cpp"]:
        sources[item] = digest((REPOSITORY / item).read_bytes())
    if result.get("remoteIncome"):
        item = "elecpj/tools/cpp_remote_income.py"  # 원격 자원 반납에 실제 사용한 입력 시나리오 출처다.
        sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.crt_clock:
        for item in ["elecpj/tools/lan-scene-oracle/observed-crt-clock.cpp", "elecpj/tools/lan-scene-oracle/observed-crt-clock.h", "cpppj/src/client/CampaignClientServices.cpp", "cpppj/src/client/UberGump.cpp"]:  # 새 실제 CRT 경계의 원문/관측기 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.state_allocation:
        for item in ["elecpj/tools/lan-scene-oracle/observed-state-allocation.cpp", "elecpj/tools/lan-scene-oracle/observed-state-allocation.h", "cpppj/src/client/NativeFortSnapshot.cpp", "cpppj/src/client/CurrentAllocationBytes.h"]:  # 초기화 전 할당 입력의 원문/관측기 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.sp_allocation:
        for item in ["elecpj/tools/lan-scene-oracle/observed-sp-allocation.cpp", "elecpj/tools/lan-scene-oracle/observed-sp-allocation.h", "cpppj/src/client/ClientSpGlobals.cpp", "cpppj/src/client/CurrentAllocationBytes.h", "cpppj/src/o/SpStore.cpp"]:  # 실제 최초 할당의 관측기와 원문 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.income_allocation:
        for item in ["elecpj/tools/lan-scene-oracle/observed-income-allocation.cpp", "elecpj/tools/lan-scene-oracle/observed-income-allocation.h", "cpppj/src/client/CurrentAllocationBytes.h"]:  # 실제 수입 입력 공급자와 관측기 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    for name in ["LocalTcpTransportScene.cpp", "ClientTimeSourceScene.cpp", "ClientMainScene.cpp"] + (["CampaignClientServicesCrtScene.cpp", "UberGumpCrtScene.cpp"] if args.crt_clock else []) + (["NativeFortSnapshotAllocationScene.cpp"] if args.state_allocation else []) + (["ClientSpGlobalsAllocationScene.cpp"] if args.sp_allocation else []):  # 실제 빌드된 생성 사본의 해시다.
        original = build / name
        sources[str(original.relative_to(REPOSITORY)).replace("\\", "/")] = digest(original.read_bytes())
    manifest = {"format": 1, "kind": "cpp-lan-sockets", "capture": args.capture, "crtClock": args.crt_clock, "host": platform.node(), "roles": roles, "source": str(source.relative_to(REPOSITORY)), "exeSha256": result["exeSha256"], "origins": origins, "raw": summary, "sources": sources, "files": {name: digest(data) for name, data in files.items()}}
    if args.reconnect:
        manifest["reconnect"] = True  # 네 프로세스와 역할별 관측 시점을 담은 재접속 자료다.
        manifest["labels"] = role_labels
    if args.state_allocation:
        manifest["stateAllocation"] = True  # 실제 원문이 있는 새 실행만 선언한다.
        if state_allocation_absent:
            manifest["stateAllocationAbsent"] = state_allocation_absent  # 할당 호출이 없어 원문이 없는 역할이다(E2945).
    if args.sp_allocation:
        manifest["spAllocation"] = True  # 관측하지 않은 실행에는 선언하지 않는다.
    if args.income_allocation:
        manifest["incomeAllocation"] = True  # 세 역할의 실제 기록이 모두 있을 때만 선언한다.
    if args.chunk_map:
        manifest["chunkMap"] = True  # 모든 같은 요청 원문을 검증했다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-chunk-map.cpp", "elecpj/tools/lan-scene-oracle/observed-chunk-map.h", "elecpj/tools/cpp_chunk_map_observation.py", "elecpj/tools/cpp-chunk-map.mjs", "cpppj/src/o/ChunkMap.h"]:  # 실제 관측 및 parser 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.production_deck:
        manifest["productionDeck"] = True  # 모든 같은 요청 원문을 검증했다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-production-deck.cpp", "elecpj/tools/lan-scene-oracle/observed-production-deck.h", "elecpj/tools/cpp_production_deck_observation.py", "elecpj/tools/cpp-production-deck.mjs", "cpppj/src/o/RawProductionDeck.h"]:  # 실제 관측 및 parser 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.surface_lists:
        manifest["surfaceLists"] = True  # 여섯 원문과 같은 응답을 검증했다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-surface-lists.cpp", "elecpj/tools/lan-scene-oracle/observed-surface-lists.h", "elecpj/tools/cpp_surface_lists_observation.py", "elecpj/tools/cpp-surface-lists.mjs", "cpppj/src/o/RawStateSidLists.h", "cpppj/src/o/RawIslandRuntime.h"]:  # 실제 관측 및 파서의 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.connection_registry:
        manifest["connectionRegistry"] = True  # 모든 같은 요청의 원문/관계를 검증했다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-connection-registry.cpp", "elecpj/tools/lan-scene-oracle/observed-connection-registry.h", "elecpj/tools/cpp_connection_registry_observation.py", "elecpj/tools/cpp-connection-registry.mjs", "cpppj/src/o/RawConnectionRegistry.h"]:  # 관측과 parser의 실제 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.local_state:
        manifest["localState"] = True  # 여섯 관측과 같은 응답 검증을 모두 마친 경우다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-local-state.cpp", "elecpj/tools/lan-scene-oracle/observed-local-state.h", "elecpj/tools/cpp_local_state_observation.py", "elecpj/tools/cpp-local-state.mjs", "cpppj/src/client/ClientLocalStateGlobals.h", "cpppj/src/client/ClientConnectionActivityGlobals.h", "cpppj/src/client/ClientRandomGlobals.h"]:  # 관측과 판독의 실제 원천이다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.surface_spatial:
        manifest["surfaceSpatial"] = True  # 여섯 요청 모두의 원문과 해시 검증이 끝난 경우다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-surface-spatial.cpp", "elecpj/tools/lan-scene-oracle/observed-surface-spatial.h", "elecpj/tools/cpp_surface_spatial_observation.py", "elecpj/tools/cpp-surface-spatial.mjs", "cpppj/src/o/SidPool.h", "cpppj/src/o/SquidHash.h"]:  # 물리 및 파서의 원천이다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.surface_types:
        manifest["surfaceTypes"] = True  # 여섯 요청 모두의 원문과 해시 검증이 끝난 경우다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-surface-types.cpp", "elecpj/tools/lan-scene-oracle/observed-surface-types.h", "elecpj/tools/cpp_surface_types_observation.py", "elecpj/tools/cpp-surface-types.mjs", "cpppj/src/o/RiftType.h"]:  # 원래 필드와 독립 파서의 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.gameplay_owners:
        manifest["gameplayOwners"] = True  # 세 역할·두 요청의 실제 원문이 모두 있을 때만 선언한다.
        for item in ['elecpj/tools/lan-scene-oracle/observed-gameplay-owners.cpp', 'elecpj/tools/lan-scene-oracle/observed-gameplay-owners.h', 'elecpj/tools/cpp_gameplay_owners_observation.py', 'elecpj/tools/cpp-gameplay-owners.mjs', 'cpppj/src/client/ClientGameplayGlobals.h', 'cpppj/src/client/ClientCursorGlobals.h', 'cpppj/src/client/RawCursorDrop.h', 'cpppj/src/client/RawCursorLifecycle.h', 'cpppj/src/client/RawCursorPlacement.h', 'cpppj/src/client/ClientUserSelectionGlobals.h', 'cpppj/src/client/ClientCameraGlobals.h', 'cpppj/src/client/ClientAiDebugGlobals.h']:  # 현재 실제 관측 필드/비트 폭과 strict 파서의 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.gameplay_globals:
        manifest["gameplayGlobals"] = True  # 원문을 관측한 새 실행만 선언한다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-gameplay.cpp", "elecpj/tools/lan-scene-oracle/observed-gameplay.h", "cpppj/src/client/ClientGameplayGlobals.h", "elecpj/tools/cpp_gameplay_observation.py"]:  # 실제 관측과 검증의 원천이다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.game_aux:
        manifest["gameAux"] = True  # 실제 같은 요청에서 수집한 새 실행에만 선언한다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-game-aux.cpp", "elecpj/tools/lan-scene-oracle/observed-game-aux.h", "cpppj/src/o/RawGameAuxState.h"]:  # 실제 추가 필드와 검사 본문의 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
    if args.game_aux_arrays:
        manifest["gameAuxArrays"] = True  # 같은 요청에 실제 배열 원문이 있을 때만 선언한다.
    if args.game_aux_wire:
        manifest["gameAuxWire"] = True  # 실제 헤더·전송 원문이 있는 실행에만 선언한다.
    if args.game_aux_owners:
        manifest["gameAuxOwners"] = True  # 실제 표면·finder·진단 원문이 있는 실행에만 선언한다.
        sources["cpppj/src/client/RawSurfaceWorld.h"] = digest((REPOSITORY / "cpppj/src/client/RawSurfaceWorld.h").read_bytes())
    if args.session_event:
        manifest["sessionEvent"] = True  # 같은 요청에서 실제 Session 사건을 선택한 실행만 선언한다.
        # Session 사건 관측에 쓴 원천 파일의 해시를 출처에 더한다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-session-event.cpp", "elecpj/tools/lan-scene-oracle/observed-session-event.h", "cpppj/src/client/RawCampaignSession.cpp"]:
            sources[item] = digest((REPOSITORY / item).read_bytes())
        scene = build / "RawCampaignSessionEventScene.cpp"  # 실제 빌드한 검사 사본의 출처도 포함한다.
        sources[str(scene.relative_to(REPOSITORY)).replace("\\", "/")] = digest(scene.read_bytes())
    if args.deadlines:
        manifest["deadlines"] = True  # 실제 기한 원문이 있는 실행에서만 선언한다.
    if args.client_globals:
        manifest["clientGlobals"] = True  # 관측하지 않은 실행에는 선언/전역 파일을 만들지 않는다.
        manifest["clientGlobalsRequests"] = global_requests  # 같은 MCP 응답 원문의 ID와 결합 해시다.
        for item in ["elecpj/tools/lan-scene-oracle/observed-client-globals.cpp", "elecpj/tools/lan-scene-oracle/observed-client-globals.h"]:  # 실제 검사 본문의 출처다.
            sources[item] = digest((REPOSITORY / item).read_bytes())
        sources[str((build / "McpServerScene.cpp").relative_to(REPOSITORY)).replace("\\", "/")] = digest((build / "McpServerScene.cpp").read_bytes())
    output.mkdir(parents=True, exist_ok=False)
    for name, data in files.items():  # 기존 자료를 덮어쓰지 않고 원문 바이트만 새 파일로 생성한다.
        with (output / name).open("xb") as target:
            target.write(data)
    (output / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"output": str(output), "files": len(files), "bytes": sum(map(len, files.values()))}, ensure_ascii=False))


if __name__ == "__main__":
    main()
