"""독립 C++ 자료로 청크 꼬리 분리와 손상 거부를 검증한다."""
from pathlib import Path
import sys
import unittest

# 저장소의 실제 Python 관측기를 불러온다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "elecpj/tools"))
from cpp_chunk_map_observation import parse_chunk_map, split_chunk_map_sidecar

# 같은 실행의 두 독립 입력 중 최초 원문을 합성 요청의 꼬리로 사용한다.
fixture = (ROOT / "elecpj/tests/fixtures/chunk-map-cpp-20261215.tsv").read_text(encoding="utf8")
marker = "netstorm_chunk_map\t1\n"
samples = [marker + part for part in fixture.split(marker)[1:]]


class ChunkMapTests(unittest.TestCase):
    """정상 분리와 변형 자료를 대조한다."""

    def test_split_preserves_actual_rows(self):
        """실제 자료를 앞 부분과 손실 없이 분리한다."""
        self.assertEqual(len(samples), 2)
        for sample in samples:  # 초기와 전체 명시 입력을 각각 검증한다.
            self.assertEqual(split_chunk_map_sidecar("before\n" + sample, True), ("before\n", sample))
            self.assertEqual(parse_chunk_map(sample), sample)
        self.assertEqual(split_chunk_map_sidecar("before\n", False), ("before\n", None))

    def test_reject_malformed(self):
        """미선택·누락·중복·폭·순서·개행 오류를 거부한다."""
        sample = samples[0]
        # 잘못된 입력을 하나씩 넣어 파서가 거부하는지 확인한다.
        for text, enabled in [(sample, False), ("", True), (sample + sample, True), (sample[:-1], True),
                              (sample.replace("entry\t255", "entry\t254"), True),
                              (sample.replace("map\t1\t16\t16", "map\t1\t17\t16"), True)]:
            with self.subTest(enabled=enabled, length=len(text)), self.assertRaises(ValueError):
                split_chunk_map_sidecar(text, enabled)


if __name__ == "__main__":
    unittest.main()
