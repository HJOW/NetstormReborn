"""독립 C++ 공간 관측의 Python 판독과 마지막 꼬리 분리를 검사한다."""
import gzip
from pathlib import Path
import sys
import unittest

# 기존 실제 검사 도구를 가져오되 게임이나 창은 실행하지 않는다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "elecpj/tools"))
from cpp_surface_spatial_observation import parse_surface_spatial, split_surface_spatial_sidecar


class SurfaceSpatialObservationTests(unittest.TestCase):
    """독립 C++ 프로브의 원문과 의도적 손상을 대조한다."""

    def test_original_and_damage(self):
        """실제 24000칸 전체와 손상된 선언·폭·순서를 검사한다."""
        packed = (ROOT / "elecpj/tests/fixtures/surface-spatial-cpp-20261215.tsv.gz").read_bytes()
        text = gzip.decompress(packed).decode("ascii")  # 실제 LAN이 아닌 독립 C++ 관측이다.
        self.assertEqual(parse_surface_spatial(text), text)
        self.assertEqual(split_surface_spatial_sidecar("before\n" + text, True), ("before\n", text))
        self.assertEqual(split_surface_spatial_sidecar("before\n", False), ("before\n", None))
        for damaged, enabled in [(text, False), ("before\n", True), (text + text, True),
                                 (text.replace("surface_spatial\t1", "surface_spatial\t2", 1), True),
                                 (text.replace("deletions\t0\t20", "deletions\t0\t19", 1), True),
                                 (text.replace("hash\t3\t256", "hash\t3\t255", 1), True),
                                 (text + "other\t1\n", True)]:  # 각 선언·크기·행 손상을 독립적으로 거부한다.
            with self.assertRaises(ValueError):
                split_surface_spatial_sidecar(damaged, enabled)


if __name__ == "__main__":
    unittest.main()
