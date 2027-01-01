#!/usr/bin/env python3
"""keep_island_check.py 가 잘못된 21차 캠페인 자료를 실제로 잡는지 확인한다.

사용법(저장소 루트 기준): python tools/test_keep_island_check.py
원본 자료를 임시 폴더에 복사해 한 곳씩 망가뜨리며, 저장소 파일은 바꾸지 않는다. (2026-12-29 CM-KYIS-01 추가)
"""
import json
import shutil
import tempfile
import unittest
from pathlib import Path

from keep_island_check import DEFAULT_ROOT, Checker


class KeepIslandCheckTest(unittest.TestCase):
    """정상 자료는 통과하고 망가진 자료는 걸러지는지 본다. (2026-12-29 CM-KYIS-01)"""

    def setUp(self):
        """시험마다 새 임시 사본을 만든다. (2026-12-29 CM-KYIS-01)"""
        self.temporary = tempfile.TemporaryDirectory()
        self.root = Path(self.temporary.name) / "data"
        shutil.copytree(DEFAULT_ROOT, self.root)

    def tearDown(self):
        """임시 사본을 지운다. (2026-12-29 CM-KYIS-01)"""
        self.temporary.cleanup()

    def edited(self, change):
        """stages.json 에 change(정의)를 적용하고 문제 목록을 한 문자열로 돌려준다. (2026-12-29 CM-KYIS-01)"""
        path = self.root / "stages.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        change(data)
        path.write_text(json.dumps(data), encoding="utf-8")
        return "\n".join(Checker(self.root).run().problems)

    def test_endless(self):
        """무한 모드의 규칙·이름·경로와 대본의 문제를 잡는다. (2027-01-01 CM-KYIS-19)"""
        path = self.root / "endless.json"
        original = path.read_text(encoding="utf-8")
        # 한 곳씩 망가뜨린 자료와 기대하는 안내이다.
        for change, wanted in ((lambda stage: stage["endless"].update(hpPercent=0), "endless 는"), (lambda stage: stage.update(id="KeepIsland8"), "스테이지 이름은"), (lambda stage: stage["waves"].pop(), "웨이브는 40개"), (lambda stage: stage["paths"][0].pop(), "경로 끝이 신전에")):
            data = json.loads(original)
            change(data["stage"])
            path.write_text(json.dumps(data), encoding="utf-8")
            self.assertIn(wanted, "\n".join(Checker(self.root).run().problems))
        path.write_text(original, encoding="utf-8")
        script = self.root / "english" / "KeepIsland7.english"
        script.write_text(script.read_text(encoding="utf-8").replace("[Failed]", "[Succeeded]\n[Failed]"), encoding="utf-8", newline="\n")
        self.assertIn("승리 창이 없어야", "\n".join(Checker(self.root).run().problems))

    def test_valid(self):
        """저장소의 자료는 문제가 없다."""
        self.assertEqual(Checker(self.root).run().problems, [])

    def test_broken_path(self):
        """대각선 구간은 끊긴 경로로, 신전에 못 미친 끝점은 별도 문제로 알린다."""
        self.assertIn("경로가 끊깁니다", self.edited(lambda data: data["stages"][0]["paths"][0].pop(2)))

    def test_path_end(self):
        """마지막 점이 신전에서 떨어지면 알린다."""
        self.assertIn("신전에 닿지 않습니다", self.edited(lambda data: data["stages"][0]["paths"][0].pop()))

    def test_wave_count(self):
        """웨이브 수가 계약과 다르면 알린다."""
        self.assertIn("웨이브는 40개여야", self.edited(lambda data: data["stages"][2]["waves"].pop()))

    def test_length_ratio(self):
        """3스테이지 경로를 1스테이지 길이로 줄이면 비율 문제로 알린다."""
        self.assertIn("길이 비율은 3.0", self.edited(lambda data: data["stages"][2]["paths"].__setitem__(0, [[135, 98], [135, 162]])))

    def test_adjusted_values(self):
        """사용자가 조정한 시작 자금·경로 기준 길이·간헐천 거리에서 벗어나면 알린다. (2026-12-29 CM-KYIS-04)"""
        self.assertIn("difficultyMoney 는", self.edited(lambda data: data["rules"]["difficultyMoney"].__setitem__(2, 1000)))
        self.assertIn("hpPerWaveLate 는", self.edited(lambda data: data["rules"]["hpPerWaveLate"].__setitem__("percent", 6)))
        self.assertIn("1스테이지 경로는 128칸", self.edited(lambda data: data["stages"][0]["paths"][0].__setitem__(0, [132, 73])))
        self.assertIn("48칸 이상 떨어져야", self.edited(lambda data: data["stages"][0]["geysers"].__setitem__(0, [118, 181, 3000])))

    def test_upgrade(self):
        """업그레이드 값이 계약과 다르거나 한 언어의 문구가 빠지면 알린다. (2026-12-29 CM-KYIS-07)"""
        self.assertIn("upgrade 는 최대 레벨 10", self.edited(lambda data: data["rules"]["upgrade"].__setitem__("seconds", 5)))
        self.assertIn("공격력 5%씩", self.edited(lambda data: data["rules"]["upgrade"].pop("linearDamage")))
        path = self.root / "french" / "KeepIsland.french"
        path.write_bytes(path.read_bytes().replace(b"textNextWave", b"textNextWavf"))
        self.assertIn("french/KeepIsland.french", "\n".join(Checker(self.root).run().problems))

    def test_enemy_count_and_workshop_level(self):
        """적의 전체 수나 처음 워크샾 레벨이 사용자가 정한 값과 다르면 알린다. (2026-12-29 CM-KYIS-08)"""
        self.assertIn("적은 모두 285마리", self.edited(lambda data: data["stages"][0]["waves"][0][0].__setitem__("count", 5)))
        self.assertIn("hpPerWave 는 6", self.edited(lambda data: data["rules"].__setitem__("hpPerWave", 0)))
        self.assertIn("간헐천은 8개", self.edited(lambda data: data["stages"][0]["geysers"].pop()))
        self.assertIn("spawn 은 1.5배", self.edited(lambda data: data["rules"]["spawn"].__setitem__("restEvery", 5)))
        self.assertIn("bridgeLook 은", self.edited(lambda data: data["rules"]["bridgeLook"].__setitem__("wobble", 1)))
        self.assertIn("썬 워크샾 3레벨", self.edited(lambda data: data["rules"].pop("workshopLevels")))

    def test_pieces(self):
        """길에서 떨어진 곁가지와 긴 직선을 알린다. (2026-12-29 CM-KYIS-12)"""
        self.assertIn("stubs 는 길에 이어지고", self.edited(lambda data: data["stages"][0]["stubs"].append([200, 100])))
        self.assertIn("곧은 구간은 16칸", self.edited(lambda data: data["stages"][0].__setitem__("paths", [[[132, 72], [132, 92], [148, 92], [148, 112], [128, 112], [128, 132], [132, 132], [132, 160]]])))

    def test_unit_name(self):
        """없는 유닛 이름과 쓸 수 없는 유닛을 알린다."""
        self.assertIn("없는 유닛 이름입니다", self.edited(lambda data: data["stages"][0]["waves"][0][0].__setitem__("unit", "sunWalkr")))
        self.assertIn("적으로 쓸 수 없는", self.edited(lambda data: data["units"].__setitem__("priest", data["units"]["bulf"])))

    def test_junction(self):
        """갈래가 신전 앞에서 합쳐지지 않으면 알린다."""
        self.assertIn("한 번만 합쳐져야", self.edited(lambda data: data["stages"][3]["paths"].__setitem__(1, [[167, 89], [167, 100], [139, 100], [139, 161]])))

    def test_overlap(self):
        """겹친 건물을 알린다."""
        self.assertIn("겹칩니다", self.edited(lambda data: data["stages"][0]["workshops"].__setitem__("windFactory", data["stages"][0]["temple"])))

    def test_forbidden(self):
        """AGENTS.md 가 금지한 유닛이 목록에서 빠지면 알린다."""
        self.assertIn("rainWalker", self.edited(lambda data: data["rules"]["forbidden"].remove("rainWalker")))

    def test_text_command(self):
        """번역본의 명령 줄이나 자리표시가 달라지면 알린다."""
        path = self.root / "korean" / "KeepIsland2.korean"
        path.write_bytes(path.read_bytes().replace(b"%KEEP_KILLS%", b""))
        self.assertIn("korean/KeepIsland2.korean", "\n".join(Checker(self.root).run().problems))


if __name__ == "__main__":
    unittest.main()
