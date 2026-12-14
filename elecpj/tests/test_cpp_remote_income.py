"""자원 반납 수집기의 소유자별 클릭점과 실패 경계를 게임 실행 없이 검사한다."""
import sys
import unittest
from pathlib import Path

# 검사 대상과 기존 MCP 보고 판독기를 저장소의 도구 경로에서만 가져온다.
REPOSITORY = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPOSITORY / "tools"))
sys.path.insert(0, str(REPOSITORY / "elecpj/tools"))
from cpp_remote_income import own_point, cancel_active_preview, select_own_object  # noqa: E402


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


class ActionPeer(ReportPeer):
    """읽기로는 전진하지 않고 실제 입력 호출마다 준비한 다음 보고로 바뀌는 검사 장치다."""

    def __init__(self, text, after=()):
        """입력 전후의 원문과 기록할 동작 목록을 준비한다."""
        super().__init__(text)
        self.after = list(after)  # 입력 한 번이 끝난 뒤의 원문 보고다.
        self.actions = []  # 실제 호출된 동작·인수·대기 프레임을 보관한다.

    def action(self, operation, argument, frames):
        """입력 종류를 바꾸지 않고 기록한 뒤 준비한 보고로 전환한다."""
        self.actions.append((operation, argument, frames))
        if self.after:
            self.text = self.after.pop(0)


class CursorAndSelectionTests(unittest.TestCase):
    """회전·취소·선택·이동을 구별하는 수집기 관문을 검사한다."""

    def test_escape_only_for_active_preview(self):
        """빈 커서는 Esc 게임 메뉴를 열지 않고 실제 미리보기만 취소한다."""
        empty = "raw_cursor\t2\t1\t82\t0\t115\t55\t0\t0\t1\t1\t1\n"
        peer = ActionPeer(empty)
        self.assertEqual(cancel_active_preview(peer), empty)
        self.assertEqual(peer.actions, [])
        held = empty.replace("\t82\t0\t", "\t82\t47\t")
        peer = ActionPeer(held, [empty])
        self.assertEqual(cancel_active_preview(peer), empty)
        self.assertEqual(peer.actions, [("esc", "", 5)])
        with self.assertRaisesRegex(AssertionError, "취소"):
            cancel_active_preview(ActionPeer(held))

    def test_selection_is_observed_before_movement(self):
        """이미 선택된 골렘을 재클릭하지 않으며 다른 선택은 해제 후 골렘을 고른다."""
        text = ("raw_session\t2\t1\ncamera\t1520\t133\nselected\t15335\n"
                "object\t15335\tsunWalker\t2\t-1\t123\t47\t123\t47\t0\t0\t0\t0\t0\t50\t0\n")
        peer = ActionPeer(text)
        self.assertEqual(select_own_object(peer, "sunWalker"), 15335)
        self.assertEqual(peer.actions, [])
        peer = ActionPeer(text.replace("selected\t15335", "selected\t15005"),
                          [text.replace("selected\t15335", "selected\t0"), text])
        self.assertEqual(select_own_object(peer, "sunWalker"), 15335)
        self.assertEqual([action[0] for action in peer.actions], ["right", "click"])


if __name__ == "__main__":
    unittest.main()
