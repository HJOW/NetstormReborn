"""창·네트워크 없이 Python 수집기의 같은 응답 분리와 엄격 파서를 검사한다."""
import gzip
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

# 저장소의 실제 도구를 가져오며 ScenePeer 생성자는 실행하지 않는다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "elecpj/tools"))
from cpp_surface_lists_observation import parse_surface_lists, split_surface_lists_sidecar
from cpp_connection_registry_observation import parse_connection_registry, split_connection_registry_sidecar
from cpp_local_state_observation import parse_local_state, split_local_state_sidecar
from cpp_surface_spatial_observation import parse_surface_spatial, split_surface_spatial_sidecar
from cpp_surface_types_observation import parse_surface_types, split_surface_types_sidecar
from cpp_gameplay_owners_observation import HEADER as OWNERS_HEADER, parse_gameplay_owners, split_gameplay_owners_sidecar
from cpp_gameplay_observation import HEADER, parse_gameplay, split_gameplay_sidecar  # noqa: E402


class LocalRegistryCaptureTests(unittest.TestCase):
    """C++ 프로브 원문과 기존 실제 Session을 합친 명시 합성 응답만 사용한다."""

    def setUp(self):
        """각 시험의 독립 C++ 프로브 첫 관측을 읽는다."""
        self.text = HEADER + (ROOT / "elecpj/tests/fixtures/gameplay-globals-cpp-20261215.tsv").read_text(encoding="utf8").split(HEADER)[1]
        lists_marker="netstorm_surface_lists\t1\n"  # 독립 C++ 최초 관측이며 같은 LAN 수집은 아니다.
        self.lists=lists_marker+(ROOT / "elecpj/tests/fixtures/surface-lists-cpp-20261215.tsv").read_text(encoding="utf8").split(lists_marker)[1]
        chunk_marker="netstorm_chunk_map\t1\n"
        self.chunk=chunk_marker+(ROOT / "elecpj/tests/fixtures/chunk-map-cpp-20261215.tsv").read_text(encoding="utf8").split(chunk_marker)[1]  # 독립 C++ 관측이며 LAN 자료가 아니다.
        registry_marker = "netstorm_connection_registry\t1\n"  # C++ 독립 최초 연결 표다.
        self.registry = registry_marker + (ROOT / "elecpj/tests/fixtures/connection-registry-cpp-20261215.tsv").read_text(encoding="utf8").split(registry_marker)[1]
        marker = "netstorm_local_state\t1\n"  # C++ 독립 출력의 첫 상태다.
        self.state = marker + (ROOT / "elecpj/tests/fixtures/local-state-cpp-20261215.tsv").read_text(encoding="utf8").split(marker)[1]
        self.spatial = gzip.decompress((ROOT / "elecpj/tests/fixtures/surface-spatial-cpp-20261215.tsv.gz").read_bytes()).decode("ascii")  # 실제 LAN이 아닌 독립 C++ 입력이다.
        self.surface = (ROOT / "elecpj/tests/fixtures/surface-types-cpp-20261215.tsv").read_text(encoding="utf8")  # 독립 C++ 출력이며 LAN 기록이 아니다.
        self.owners = OWNERS_HEADER + (ROOT / "elecpj/tests/fixtures/gameplay-owners-cpp-20261215.tsv").read_text(encoding="utf8").split(OWNERS_HEADER)[1]  # 독립 C++ 초기값이며 실제 LAN 관측이 아니다.

    def test_parser_and_declarations(self):
        """현재 TYPE과 하위 owner의 원문/선언/순서/길이를 엄격히 검증한다."""
        self.assertEqual(parse_surface_lists(self.lists),self.lists)
        self.assertEqual(split_surface_lists_sidecar("before\n"+self.lists,True),("before\n",self.lists))
        for damaged,enabled in [(self.lists,False),("before\n",True),(self.lists+self.lists,True),(self.lists+self.registry,True)]:  # 선언과 마지막 순서를 검증한다.
            with self.assertRaises(ValueError):
                split_surface_lists_sidecar(damaged,enabled)
        self.assertEqual(parse_connection_registry(self.registry),self.registry)
        self.assertEqual(split_connection_registry_sidecar("before\n"+self.registry,True),("before\n",self.registry))
        for damaged,enabled in [(self.registry,False),("before\n",True),(self.registry+self.registry,True),(self.registry.replace("connection_registry\t1","connection_registry\t2",1),True),(self.registry+self.state,True)]:  # 마지막 원문의 선언과 역순을 검사한다.
            with self.assertRaises(ValueError):
                split_connection_registry_sidecar(damaged,enabled)
        self.assertEqual(parse_local_state(self.state), self.state)
        self.assertEqual(split_local_state_sidecar("before\n"+self.state,True),("before\n",self.state))
        for damaged,enabled in [(self.state,False),("before\n",True),(self.state+self.state,True),(self.state.replace("local_state\t1","local_state\t2",1),True),(self.state+self.spatial,True)]:  # 선언·중복·순서를 검증한다.
            with self.assertRaises(ValueError):
                split_local_state_sidecar(damaged,enabled)
        self.assertEqual(parse_surface_spatial(self.spatial), self.spatial)
        self.assertEqual(split_surface_spatial_sidecar("before\n"+self.spatial,True),("before\n",self.spatial))
        for damaged,enabled in [(self.spatial,False),("before\n",True),(self.spatial+self.spatial,True),(self.spatial.replace("surface_spatial\t1", "surface_spatial\t2", 1),True),(self.spatial+self.surface,True)]:  # 선언·중복·판번호·순서를 검사한다.
            with self.assertRaises(ValueError):
                split_surface_spatial_sidecar(damaged,enabled)
        self.assertEqual(parse_surface_types(self.surface), self.surface)
        self.assertEqual(split_surface_types_sidecar("before\n"+self.surface,True),("before\n",self.surface))
        for damaged,enabled in [(self.surface,False),("before\n",True),(self.surface+self.surface,True),(self.surface.replace("surface_types\t1", "surface_types\t2", 1),True),(self.surface+self.owners,True)]:  # 선언·중복·판번호·순서를 검증한다.
            with self.assertRaises(ValueError):
                split_surface_types_sidecar(damaged,enabled)
        self.assertEqual(parse_gameplay_owners(self.owners), self.owners)
        self.assertEqual(split_gameplay_owners_sidecar("before\n"+self.owners,True),("before\n",self.owners))
        self.assertEqual(split_gameplay_owners_sidecar("name\tnetstorm_gameplay_owners\n",False),("name\tnetstorm_gameplay_owners\n",None))
        for text,enabled in [(self.owners,False),("before\n",True),(self.owners+self.owners,True),(self.owners.replace("\t1\n","\t2\n",1),True),(self.owners+self.text,True)]:  # 중복/역순/선언 누락은 합성해 맞추지 않는다.
            with self.assertRaises(ValueError):
                split_gameplay_owners_sidecar(text,enabled)
        for text in [self.owners.rstrip(),self.owners.replace("\n","\r\n"),self.owners.replace("gameplayPlayer","other",1),self.owners.replace("gameplayPlayerFlags\t0","gameplayPlayerFlags\t2"),self.owners.replace("gameplayMultiple\t30","gameplayMultiple\t31"),self.owners.replace("gameplayCostText\t1\t0\t","gameplayCostText\t0\t0\t"),self.owners.replace("gameplayAssertionDetail\t0\t0\t","gameplayAssertionDetail\t0\t1\t00")]:  # 폭/문자열/개행의 독립 손상이다.
            with self.assertRaises(ValueError):
                parse_gameplay_owners(text)
        before,owners=split_gameplay_owners_sidecar("session\n"+self.text+self.owners,True)  # 뒤 조각부터 떼야 기존 엄격 파서와 연결된다.
        self.assertEqual(owners,self.owners);self.assertEqual(split_gameplay_sidecar(before,True),("session\n",self.text))

    def test_capture_uses_single_response(self):
        """생성자/실행/화면 캡처를 대체한 순수 collector 호출이 원문 여덟 조각을 보존한다."""
        spec = importlib.util.spec_from_file_location("capture_scene", ROOT / "elecpj/tools/capture-cpp-lan-scene.py")  # 기존 실제 수집 본문만 가져온다.
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        original = ROOT / "elecpj/tests/fixtures/cpp-lan-socket-input-e2303"
        session = gzip.decompress((original / "host.begin.tsv.gz").read_bytes()).decode("utf8")
        globals_text = gzip.decompress((original / "host.begin.globals.tsv.gz").read_bytes()).decode("utf8")
        calls = []  # 한 번의 요청에서 여덟 원문이 분리되는지 확인한다.
        peer = module.ScenePeer.__new__(module.ScenePeer)
        peer.client_globals = peer.game_aux = peer.game_aux_arrays = peer.game_aux_wire = peer.game_aux_owners = peer.session_event = peer.gameplay_globals = True
        peer.surface_lists = True  # 합성 봉투의 목록 원문을 명시한다.
        peer.connection_registry = True  # 같은 응답에 연결 원문이 있다.
        peer.local_state = True  # 이 합성 봉투에 State 원문이 포함된다.
        peer.surface_spatial = True  # 생성자를 생략한 시험의 공간 선택값이다.
        peer.surface_types = True  # 생성자를 생략한 시험에서 실제 관측을 명시한다.
        peer.gameplay_owners = True  # 실제 생성자 대신 필요한 새 선택값도 명시한다.
        peer.observe = lambda label: None

        def call(name):
            """관측기 연결 시험 전용 합성 응답이며 게임 결과/실제 수집 자료가 아니다."""
            calls.append(name)
            return {"content": [{"text": session + globals_text + self.text + self.owners + self.surface + self.spatial + self.state + self.registry + self.lists}]}

        peer.call = call
        with tempfile.TemporaryDirectory(prefix="netstorm-gameplay-capture-") as temporary:
            peer.output = Path(temporary)
            record = peer.capture("begin")
            self.assertEqual(calls, ["netstorm_session_with_globals"])
            for suffix, expected in [("session", session), ("globals", globals_text), ("gameplay", self.text), ("gameplay-owners", self.owners), ("surface-types", self.surface), ("surface-spatial", self.spatial), ("local-state", self.state), ("connection-registry", self.registry), ("surface-lists", self.lists)]:  # 여덟 원문 모두 바이트까지 대조한다.
                self.assertEqual(gzip.decompress((peer.output / ("begin." + suffix + ".tsv.gz")).read_bytes()), expected.encode("utf8"))
            self.assertEqual(record["gameplayGlobals"], {"bytes": len(self.text.encode("utf8")), "sha256": hashlib.sha256(self.text.encode("utf8")).hexdigest()})
            self.assertEqual(record["gameplayOwners"], {"bytes": len(self.owners.encode("utf8")), "sha256": hashlib.sha256(self.owners.encode("utf8")).hexdigest()})
            self.assertEqual(record["surfaceTypes"], {"bytes": len(self.surface.encode("utf8")), "sha256": hashlib.sha256(self.surface.encode("utf8")).hexdigest()})
            self.assertEqual(record["connectionRegistry"], {"bytes": len(self.registry.encode("utf8")), "sha256": hashlib.sha256(self.registry.encode("utf8")).hexdigest()})
            self.assertEqual(record["surfaceLists"], {"bytes": len(self.lists.encode("utf8")), "sha256": hashlib.sha256(self.lists.encode("utf8")).hexdigest()})
            self.assertEqual(record["localState"], {"bytes": len(self.state.encode("utf8")), "sha256": hashlib.sha256(self.state.encode("utf8")).hexdigest()})
            self.assertEqual(record["surfaceSpatial"], {"bytes": len(self.spatial.encode("utf8")), "sha256": hashlib.sha256(self.spatial.encode("utf8")).hexdigest()})

    def test_packer_round_trip_and_rejection(self):
        """패커에 명시 합성 수집 봉투를 전달해 여덟 원문의 결합·선언·해시 검사를 확인한다."""
        original = ROOT / "elecpj/tests/fixtures/cpp-lan-socket-input-e2247"  # 기존 기록의 원문은 읽기만 한다.
        result = json.loads((original / "result.json").read_bytes())
        actions = json.loads((original / "actions.json").read_bytes())
        (ROOT / "extracted").mkdir(exist_ok=True)  # Git 제외 폴더라 새 체크아웃에는 없다.
        with tempfile.TemporaryDirectory(prefix="gameplay-pack-test-", dir=ROOT / "extracted") as temporary:
            base = Path(temporary)
            source, build = base / "source", base / "build"
            source.mkdir()
            (build / "Release").mkdir(parents=True)
            executable = b"synthetic packer envelope, never executed"  # 실제 실행본을 가장하지 않는 직렬화 시험 입력이다.
            (build / "Release/Netstorm.exe").write_bytes(executable)
            result["exeSha256"] = hashlib.sha256(executable).hexdigest()
            for name in ["LocalTcpTransportScene.cpp", "ClientTimeSourceScene.cpp", "ClientMainScene.cpp", "McpServerScene.cpp"]:  # 패커가 보존하는 출처 봉투이며 컴파일/실행하지 않는다.
                (build / name).write_text("// 합성 패커 시험의 출처 봉투\n", encoding="utf8")
            for client in result["clients"]:  # 각 역할의 같은 응답 여덟 조각과 원래 입력 파일을 임시 수집 트리로 배치한다.
                role = client["role"]
                root = source / role
                root.mkdir()
                requests = list(actions[role])
                for label in ["begin", "settled"]:  # 같은 합성 응답을 분리된 파일과 다시 결합해 검사한다.
                    session = gzip.decompress((original / f"{role}.{label}.tsv.gz").read_bytes())
                    globals_data = gzip.decompress((original / f"{role}.{label}.globals.tsv.gz").read_bytes())
                    for suffix, data in [("session", session), ("globals", globals_data), ("gameplay", self.text.encode("utf8")), ("gameplay-owners", self.owners.encode("utf8")), ("surface-types", self.surface.encode("utf8")), ("surface-spatial", self.spatial.encode("utf8")), ("local-state", self.state.encode("utf8")), ("connection-registry", self.registry.encode("utf8")), ("surface-lists", self.lists.encode("utf8")), ("chunk-map", self.chunk.encode("utf8"))]:  # 출력 원문은 모두 독립 압축 파일이다.
                        (root / f"{label}.{suffix}.tsv.gz").write_bytes(gzip.compress(data, mtime=0))
                    client[label]["gameplayGlobals"] = {"bytes": len(self.text.encode("utf8")), "sha256": hashlib.sha256(self.text.encode("utf8")).hexdigest()}
                    client[label]["gameplayOwners"] = {"bytes": len(self.owners.encode("utf8")), "sha256": hashlib.sha256(self.owners.encode("utf8")).hexdigest()}
                    client[label]["surfaceTypes"] = {"bytes": len(self.surface.encode("utf8")), "sha256": hashlib.sha256(self.surface.encode("utf8")).hexdigest()}
                    client[label]["surfaceSpatial"] = {"bytes": len(self.spatial.encode("utf8")), "sha256": hashlib.sha256(self.spatial.encode("utf8")).hexdigest()}
                    client[label]["localState"] = {"bytes": len(self.state.encode("utf8")), "sha256": hashlib.sha256(self.state.encode("utf8")).hexdigest()}
                    client[label]["connectionRegistry"] = {"bytes": len(self.registry.encode("utf8")), "sha256": hashlib.sha256(self.registry.encode("utf8")).hexdigest()}
                    client[label]["surfaceLists"] = {"bytes": len(self.lists.encode("utf8")), "sha256": hashlib.sha256(self.lists.encode("utf8")).hexdigest()}
                    client[label]["chunkMap"] = {"bytes": len(self.chunk.encode("utf8")), "sha256": hashlib.sha256(self.chunk.encode("utf8")).hexdigest()}
                    requests.append({"request": {"id": len(requests) + 1, "params": {"name": "netstorm_session_with_globals"}}, "result": {"content": [{"text": (session + globals_data).decode("utf8") + self.text + self.owners + self.surface + self.spatial + self.state + self.registry + self.lists + self.chunk}]}})
                (root / "mcp.json").write_text(json.dumps(requests), encoding="utf8")
                for extension, target in [("fort", f"CustomMaps/D/Scene{role.capitalize()}.fort"), ("state.dat", "Saves/!state.dat"), ("options.cfg", "Saves/options.cfg"), ("dat", "Diagnostics/lan-scene-packets.dat")]:  # 기존 파일 경로와 입력을 같은 봉투에 넣는다.
                    destination = root / "UserData" / target
                    destination.parent.mkdir(parents=True, exist_ok=True)
                    destination.write_bytes((original / f"{role}.{extension}").read_bytes())
                for name in ["time.dat", "frames.tsv", "sockets.tsv"]:  # 세 원시 입력도 기존 원문을 복사한다.
                    (root / "UserData/Diagnostics" / ("lan-scene-" + name)).write_bytes(gzip.decompress((original / f"{role}.{name}.gz").read_bytes()))
            (source / "result.json").write_text(json.dumps(result), encoding="utf8")
            command = [sys.executable, "-X", "utf8", str(ROOT / "elecpj/tools/pack-cpp-lan-socket-fixture.py"), "--source", str(source), "--build", str(build), "--capture", "E2352", "--client-globals", "--gameplay-globals", "--gameplay-owners", "--surface-types", "--surface-spatial", "--local-state", "--connection-registry", "--surface-lists", "--chunk-map"]  # 창 없이 패커만 실행한다.
            packed = subprocess.run(command + ["--output", str(base / "output")], capture_output=True, text=True, encoding="utf8")
            self.assertEqual(packed.returncode, 0, packed.stdout + packed.stderr)
            manifest = json.loads((base / "output/manifest.json").read_bytes())
            self.assertTrue(manifest["gameplayGlobals"]);self.assertTrue(manifest["gameplayOwners"]);self.assertTrue(manifest["surfaceTypes"]);self.assertTrue(manifest["surfaceSpatial"]);self.assertTrue(manifest["localState"]);self.assertTrue(manifest["connectionRegistry"]);self.assertTrue(manifest["surfaceLists"]);self.assertTrue(manifest["chunkMap"])
            for role in ["host", "peer", "remote"]:  # 보존된 여섯 요청의 원문 결합과 해시를 다시 확인한다.
                # 세 역할의 시작·안정화 요청마다 원문을 결합해 해시를 확인한다.
                for label in ["begin", "settled"]:
                    combined = b"".join(gzip.decompress((base / "output" / f"{role}.{label}{suffix}.tsv.gz").read_bytes()) for suffix in ["", ".globals", ".gameplay", ".gameplay-owners", ".surface-types", ".surface-spatial", ".local-state", ".connection-registry", ".surface-lists", ".chunk-map"])
                    self.assertEqual(hashlib.sha256(combined).hexdigest(), manifest["clientGlobalsRequests"][role][label]["sha256"])
            # 모두 유효한 원문이어도 같은 요청의 두 동기화 칸이 다르면 거부한다.
            registry_path = source / "host/begin.connection-registry.tsv.gz"
            original_registry = registry_path.read_bytes()
            rows = [line.split("\t") for line in self.registry.rstrip("\n").split("\n")]
            rows[4][2] = "9"; rows[59] = ["node", "sync", "0", "9", "1"] + ["-"] * 8
            bad_registry = ("\n".join("\t".join(row) for row in rows)+"\n").encode("utf8")
            registry_path.write_bytes(gzip.compress(bad_registry,mtime=0))
            host = next(client for client in result["clients"] if client["role"] == "host")
            original_declaration = host["begin"]["connectionRegistry"]
            host["begin"]["connectionRegistry"] = {"bytes": len(bad_registry), "sha256": hashlib.sha256(bad_registry).hexdigest()}
            (source / "result.json").write_text(json.dumps(result),encoding="utf8")
            mismatch = subprocess.run(command + ["--output",str(base / "rejected-sync")],capture_output=True,text=True,encoding="utf8")
            self.assertNotEqual(mismatch.returncode,0);self.assertIn("동기화 토큰 불일치",mismatch.stderr)
            registry_path.write_bytes(original_registry);host["begin"]["connectionRegistry"] = original_declaration
            (source / "result.json").write_text(json.dumps(result),encoding="utf8")
            lists_path=source / "host/begin.surface-lists.tsv.gz"  # 새 목록만 손상해 별도 검증한다.
            original_lists=lists_path.read_bytes()
            lists_path.write_bytes(gzip.compress(self.lists.replace("surface_lists\t1","surface_lists\t2",1).encode("utf8"),mtime=0))
            bad_lists=subprocess.run(command+["--output",str(base / "rejected-lists")],capture_output=True,text=True,encoding="utf8")
            self.assertNotEqual(bad_lists.returncode,0);self.assertIn("판번호/행",bad_lists.stderr);self.assertFalse((base / "rejected-lists").exists())
            lists_path.write_bytes(original_lists)
            undeclared=subprocess.run([argument for argument in command if argument!="--surface-lists"]+["--output",str(base / "rejected-declaration")],capture_output=True,text=True,encoding="utf8")
            self.assertNotEqual(undeclared.returncode,0);self.assertIn("청크 관측에는 같은 요청의 표면 목록",undeclared.stderr);self.assertFalse((base / "rejected-declaration").exists())
            chunk_path=source / "host/begin.chunk-map.tsv.gz"  # 청크 형식 손상도 원문 parser가 거부한다.
            original_chunk=chunk_path.read_bytes()
            chunk_path.write_bytes(gzip.compress(self.chunk.replace("chunk_map\t1","chunk_map\t2",1).encode("utf8"),mtime=0))
            bad_chunk=subprocess.run(command+["--output",str(base / "rejected-chunk")],capture_output=True,text=True,encoding="utf8")
            self.assertNotEqual(bad_chunk.returncode,0);self.assertIn("청크 원문 판번호",bad_chunk.stderr);self.assertFalse((base / "rejected-chunk").exists())
            chunk_path.write_bytes(original_chunk)
            (source / "host/begin.surface-spatial.tsv.gz").write_bytes(gzip.compress((self.spatial + "extra\t1\n").encode("utf8")))
            rejected = subprocess.run(command + ["--output", str(base / "rejected")], capture_output=True, text=True, encoding="utf8")
            self.assertNotEqual(rejected.returncode, 0)
            self.assertFalse((base / "rejected").exists())


if __name__ == "__main__":
    unittest.main()
