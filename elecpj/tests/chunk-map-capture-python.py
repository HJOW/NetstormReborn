"""합성 응답에 독립 C++ 청크를 붙여 한 MCP 요청의 분리를 검증한다."""
import gzip
import hashlib
import importlib.util
from pathlib import Path
import sys
import tempfile
import unittest

# 독립 관측 데이터와 기존 parser를 임시 수집기에서 불러온다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "elecpj/tools"))


def load(name, path):
    """지정한 Python 도구를 실행하지 않고 모듈로 적재한다."""
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


class ChunkCaptureTests(unittest.TestCase):
    """게임 창을 열지 않는 합성 수집 봉투다."""

    def test_one_response(self):
        """실제 C++ 독립 청크 원문은 마지막에서 분리되고 해시가 보존된다."""
        existing = load("existing_capture_tests", ROOT / "elecpj/tests/surface-lists-capture-python.py")
        fixture = existing.LocalRegistryCaptureTests()
        fixture.setUp()
        capture = load("chunk_capture", ROOT / "elecpj/tools/capture-cpp-lan-scene.py")
        old = ROOT / "elecpj/tests/fixtures/cpp-lan-socket-input-e2303"
        session = gzip.decompress((old / "host.begin.tsv.gz").read_bytes()).decode("utf8")
        globals_text = gzip.decompress((old / "host.begin.globals.tsv.gz").read_bytes()).decode("utf8")
        marker = "netstorm_chunk_map\t1\n"
        chunk = marker + (ROOT / "elecpj/tests/fixtures/chunk-map-cpp-20261215.tsv").read_text(encoding="utf8").split(marker)[1]
        peer = capture.ScenePeer.__new__(capture.ScenePeer)
        peer.client_globals = peer.game_aux = peer.game_aux_arrays = peer.game_aux_wire = peer.game_aux_owners = peer.session_event = peer.gameplay_globals = True
        peer.surface_lists = peer.connection_registry = peer.local_state = peer.surface_spatial = peer.surface_types = peer.gameplay_owners = peer.chunk_map = True
        peer.observe = lambda label: None
        calls = []

        def call(name):
            """기존 독립 자료를 연결한 합성 응답을 정확히 한 번 반환한다."""
            calls.append(name)
            return {"content": [{"text": session + globals_text + fixture.text + fixture.owners + fixture.surface + fixture.spatial + fixture.state + fixture.registry + fixture.lists + chunk}]}

        peer.call = call
        with tempfile.TemporaryDirectory(prefix="chunk-capture-") as temporary:
            peer.output = Path(temporary)
            record = peer.capture("begin")
            self.assertEqual(calls, ["netstorm_session_with_globals"])
            self.assertEqual(gzip.decompress((peer.output / "begin.chunk-map.tsv.gz").read_bytes()), chunk.encode("utf8"))
            self.assertEqual(record["chunkMap"], {"bytes": len(chunk.encode("utf8")), "sha256": hashlib.sha256(chunk.encode("utf8")).hexdigest()})
            self.assertEqual(gzip.decompress((peer.output / "begin.surface-lists.tsv.gz").read_bytes()), fixture.lists.encode("utf8"))


if __name__ == "__main__":
    unittest.main()
