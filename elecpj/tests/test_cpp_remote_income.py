"""자원 반납 수집기의 소유자별 클릭점과 실패 경계를 게임 실행 없이 검사한다."""
import sys
import unittest
from pathlib import Path

# 검사 대상과 기존 MCP 보고 판독기를 저장소의 도구 경로에서만 가져온다.
REPOSITORY = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPOSITORY / "tools"))
sys.path.insert(0, str(REPOSITORY / "elecpj/tools"))
from cpp_remote_income import own_point  # noqa: E402


class ReportPeer:
    """실제 보고와 같은 열을 반환하는 읽기 전용 검사 장치다."""

    def __init__(self, text):
        """인수로 받은 원문을 수정하지 않고 보관한다."""
        self.text = text  # 검사 한 건의 보고 원문이다.

    def report(self):
        """게임·입력·파일 접근 없이 같은 보고를 반환한다."""
        return self.text


class OwnPointTests(unittest.TestCase):
    """호스트 객체를 원격 참가자의 자기 객체로 잘못 선택하지 않는지 검사한다."""

    def test_remote_owner_and_camera(self):
        """실제 E2286 관측 좌표로 원격 사제의 화면 위치만 선택한다."""
        peer = ReportPeer(
            "raw_session\t2\t1\ncamera\t1520\t133\n"
            "object\t15000\tpriest\t1\t-1\t124\t207\t124\t207\t0\t0\t0\t0\t0\t100\t0\n"
            "object\t15005\tpriest\t2\t-1\t128\t48\t128\t48\t0\t0\t0\t0\t0\t100\t0\n"
        )
        self.assertEqual(own_point(peer, "priest"), "screen:520,383")

    def test_missing_or_duplicate_is_not_a_success(self):
        """객체가 없거나 여러 개면 임의의 첫 유닛을 조작하지 않는다."""
        text = "raw_session\t2\t1\ncamera\t1520\t133\n"
        with self.assertRaisesRegex(AssertionError, "하나로"):
            own_point(ReportPeer(text), "sunWalker")
        row = "object\t15335\tsunWalker\t2\t-1\t123\t47\t123\t47\t0\t0\t0\t0\t0\t50\t0\n"
        with self.assertRaisesRegex(AssertionError, "하나로"):
            own_point(ReportPeer(text + row + row), "sunWalker")


if __name__ == "__main__":
    unittest.main()
