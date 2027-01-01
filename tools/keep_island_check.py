#!/usr/bin/env python3
"""21차 캠페인 "Twisted Tide" 공통 자료 검사기이다. 게임 화면 없이 몇 초 안에 끝난다.

사용법(저장소 루트 기준):
  python tools/keep_island_check.py              자료를 검사하고 문제가 있으면 종료 코드 1로 끝낸다.
  python tools/keep_island_check.py --table      검사 뒤 스테이지·웨이브별 적 HP 합계와 예상 처치 수입 표(Markdown)를 출력한다.
  python tools/keep_island_check.py --root 폴더   다른 자료 폴더를 검사한다(검사기 시험용).

검사 대상은 stages.json(여섯 스테이지 정의), endless.json(무한 모드 스테이지)과 <언어>/KeepIsland*.<언어>(이름·이야기·안내 문구)이다.
기준은 docs/keep-your-island-sacred-contract-20261229.md 이다. (2026-12-29 CM-KYIS-01 추가)
"""
import argparse
import json
import math
import re
import sys
from pathlib import Path

# 저장소 루트의 절대 경로이다. (2026-12-29 CM-KYIS-01)
REPO_ROOT = Path(__file__).resolve().parent.parent
# 기본 자료 폴더이다. (2026-12-29 CM-KYIS-01)
DEFAULT_ROOT = REPO_ROOT / "assets" / "keep-your-island"
# 게임이 지원하는 여섯 언어 이름(파일 확장자)이다. (2026-12-29 CM-KYIS-03)
LANGUAGES = ("english", "korean", "japanese", "german", "french", "spanish")
# 월드 한 변의 칸 수와 영역 패턴 한 칸(청크)의 칸 수이다. (2026-12-29 CM-KYIS-01)
MAP_SIDE, CHUNK = 256, 16
# 계약 5절의 스테이지별 웨이브 수, 경로 수, 경로 길이 비율이다. 5번은 1보다 약간 짧아야 하므로 범위로 본다. (2026-12-29 CM-KYIS-01)
CONTRACT = {
    "KeepIsland1": (10, 1, 1.0),
    "KeepIsland2": (20, 1, 2.0),
    "KeepIsland3": (40, 1, 3.0),
    "KeepIsland4": (30, 2, 2.0),
    "KeepIsland5": (20, 1, 0.9),
    "KeepIsland6": (40, 4, 2.0),
}
# 무한 모드 스테이지의 이름과, 여섯 스테이지와 같은 뜻의 웨이브 수·경로 수·길이 비율이다. (2027-01-01 CM-KYIS-19)
ENDLESS, ENDLESS_CONTRACT = "KeepIsland7", (40, 2, 2.0)
# 무한 모드의 규칙이다: 자료가 끝나면 31번째부터 되풀이, 웨이브마다 HP 5% 복리, HP 상한. 이 웨이브까지 계산해 본다.
ENDLESS_RULE, ENDLESS_LOOK = {"repeatFrom": 31, "hpPercent": 5, "hpLimit": 1000000000}, 200
# 스테이지마다 나오는 적의 전체 수이다. 사용자 요청으로 처음 값의 3배로 늘렸다. (2026-12-29 CM-KYIS-08)
ENEMIES = {**dict(zip(CONTRACT, [285, 747, 1728, 1290, 501, 2322])), ENDLESS: 1728}
# 1스테이지 경로의 칸 길이와, 신전 가운데에서 간헐천 가운데까지의 최소 거리이다. 사용자 조정 요청으로 정했다. (2026-12-29 CM-KYIS-04)
BASE_LENGTH, GEYSER_DISTANCE = 128, 48
# 스테이지마다 놓는 간헐천의 수이다. (2026-12-30 CM-KYIS-14)
GEYSER_COUNTS = {"KeepIsland1": 8, "KeepIsland2": 10, "KeepIsland3": 14, "KeepIsland4": 12, "KeepIsland5": 10, "KeepIsland6": 16, ENDLESS: 14}
# 다리 조각을 이은 것처럼 보이는 곧은 구간의 최대 칸 수이다. (2026-12-29 CM-KYIS-12)
STRAIGHT = 16
# 길이 비율의 허용 오차이다. (2026-12-29 CM-KYIS-01)
RATIO_TOLERANCE = 0.05
# 계약 2.2절에서 적으로 쓸 수 있는 유닛과 이동 종류이다. HP가 없는 더스트 데빌과 사제는 넣지 않는다. (2026-12-29 CM-KYIS-01)
ENEMY_UNITS = {
    "sunWalker": "ground", "windWalker": "ground", "rainWalker": "ground", "bulf": "ground",
    "sunBalloon": "air", "windBalloon": "air", "rainBalloon": "air", "sunFlyer": "air", "rainFlyer": "air",
}
# 플레이어 섬에 하나씩 두는 워크샾의 유닛 이름이다. (2026-12-29 CM-KYIS-01)
WORKSHOPS = ("sunFactory", "windFactory", "rainFactory", "thunderFactory")
# 이 캠페인에서 반드시 막아야 하는 플레이어 생산 유닛이다. 앞의 둘은 AGENTS.md, 나머지는 계약 3절이 정했다. (2026-12-29 CM-KYIS-01)
FORBIDDEN = ("rainFence", "rainWalker", "sunAviary", "sunBlocker", "windBlocker", "thunderBlocker", "rainBlocker", "sunFence")
# 목록 대본이 가져야 하는 화면 문구 키이다. (2026-12-29 CM-KYIS-03)
TEXT_KEYS = ("title", "textWave", "textCountdown", "textEnemies", "textNextWave", "textPlayTime", "textKills", "textMoney", "textReached", "textBest", "textWaveEndless", "textEndless", "textEndlessBest")
# 승리 창이 바꿔 넣는 자리표시이다. (2026-12-29 CM-KYIS-03)
RESULT_TOKENS = ("%KEEP_TIME%", "%KEEP_KILLS%")


class Checker:
    """문제를 모으며 자료 한 벌을 검사한다. 사용: Checker(폴더).run() 뒤 problems 를 읽는다. (2026-12-29 CM-KYIS-01)"""

    def __init__(self, root):
        # 검사할 자료 폴더, 찾은 문제 설명, 읽은 스테이지 정의이다.
        self.root = Path(root)
        self.problems = []
        self.data = None
        self.endless = None

    def problem(self, where, text):
        """문제 한 건을 위치와 함께 기록한다. (2026-12-29 CM-KYIS-01)"""
        self.problems.append(f"{where}: {text}")

    def number(self, where, value, low, high):
        """값이 low 이상 high 이하의 숫자인지 확인하고 결과를 돌려준다. (2026-12-29 CM-KYIS-01)"""
        good = isinstance(value, (int, float)) and not isinstance(value, bool) and low <= value <= high
        if not good:
            self.problem(where, f"{low}~{high} 범위의 숫자가 아닙니다: {value!r}")
        return good

    def run(self):
        """정의와 여섯 언어 문구를 차례로 검사한다. (2026-12-29 CM-KYIS-01)"""
        try:
            self.data = json.loads((self.root / "stages.json").read_text(encoding="utf-8"))
        except (OSError, ValueError) as error:
            self.problem("stages.json", f"읽을 수 없습니다: {error}")
            return self
        if self.data.get("format") != 1:
            self.problem("stages.json", "형식 번호는 1이어야 합니다.")
        self.rules()
        self.units()
        self.stages()
        self.endless_stage()
        self.texts()
        return self

    def rules(self):
        """공통 규칙 값을 계약 1·3·4절과 대조한다. (2026-12-29 CM-KYIS-01)"""
        rules = self.data.get("rules", {})
        # 사용자가 정한 고정 값이다. 바꾸려면 계약부터 고쳐야 한다.
        for key, value in (("killRewardPercent", 25), ("hpPerWave", 6), ("firstCountdown", 180), ("nextCountdown", 30), ("allowSpells", False)):
            if rules.get(key) != value:
                self.problem("rules", f"{key} 는 {value} 이어야 합니다: {rules.get(key)!r}")
        scale = rules.get("difficultyHp", [])
        if len(scale) != 5 or any(not isinstance(value, (int, float)) for value in scale) or list(scale) != sorted(scale) or scale[2] != 1:
            self.problem("rules", "difficultyHp 는 아주 쉬움부터 아주 어려움까지 커지는 값 5개이고 보통은 1이어야 합니다.")
        # 난이도별 시작 자금과 6번째 웨이브부터의 HP 증가율이다. (2026-12-30 CM-KYIS-16)
        if rules.get("difficultyMoney") != [3000, 2500, 2000, 1500, 1000]:
            self.problem("rules", f"difficultyMoney 는 아주 쉬움부터 3000, 2500, 2000, 1500, 1000 이어야 합니다: {rules.get('difficultyMoney')!r}")
        if rules.get("hpPerWaveLate") != {"after": 5, "percent": 8}:
            self.problem("rules", f"hpPerWaveLate 는 5번째 웨이브까지 그대로, 그 뒤 8% 여야 합니다: {rules.get('hpPerWaveLate')!r}")
        if rules.get("prices", {}).get("thunderFence") != 800:
            self.problem("rules", "thunderFence 가격은 800이어야 합니다.")
        # 유닛 업그레이드의 최대 레벨, 증가율, 시간이다. 공격력이 더해지기만 하는 유닛은 linearDamage 에 있다. (2026-12-29 CM-KYIS-07, 2026-12-30 CM-KYIS-16)
        if rules.get("upgrade") != {"maxLevel": 10, "percent": 20, "costPercent": 20, "rangePercent": 10, "rangeMaxLevel": 3, "seconds": 4, "linearDamage": {"thunderFence": 5}}:
            self.problem("rules", f"upgrade 는 최대 레벨 10, 힘·가격 20% 복리, 사거리 10%씩 3레벨까지, 4초, thunderFence 공격력 5%씩이어야 합니다: {rules.get('upgrade')!r}")
        # 처음부터 레벨이 오른 채 놓이는 워크샾이다. (2026-12-29 CM-KYIS-08)
        if rules.get("workshopLevels") != {"sunFactory": 3}:
            self.problem("rules", f"workshopLevels 는 썬 워크샾 3레벨이어야 합니다: {rules.get('workshopLevels')!r}")
        # 적이 나오는 속도: 1.5배로 늦추고, 같은 갈래는 0.6초 이상 띄우고, 10마리마다 1초를 쉰다. (2026-12-30 CM-KYIS-13)
        # 공중 적은 갈래의 시작점에서 좌우 14칸 안에 흩어져 나온다. (2026-12-30 CM-KYIS-15)
        if rules.get("spawn") != {"pace": 1.5, "minGap": 0.6, "restEvery": 10, "restSeconds": 1, "airSpread": 14}:
            self.problem("rules", f"spawn 은 1.5배, 0.6초, 10마리마다 1초, 공중 적 좌우 14칸이어야 합니다: {rules.get('spawn')!r}")
        # 적이 지나는 최상위 다리의 색이다. 크기와 흔들림을 바꾸면 다리가 어긋나 보인다. (2026-12-29 CM-KYIS-11)
        look = rules.get("bridgeLook", {})
        if not self.number("rules.bridgeLook.mix", look.get("mix"), 0.1, 1) or len(look.get("tint", [])) != 3 or (look.get("scale"), look.get("stretch"), look.get("wobble")) != (1, 1, 0):
            self.problem("rules", f"bridgeLook 은 색 세 값과 mix 를 갖고 scale 1, stretch 1, wobble 0 이어야 합니다: {look!r}")
        # 금지 목록에서 빠진 유닛을 찾는다.
        for name in FORBIDDEN:
            if name not in rules.get("forbidden", []):
                self.problem("rules", f"금지 유닛이 빠졌습니다: {name}")

    def units(self):
        """적 유닛 표와 강화 단계 표를 검사한다. (2026-12-29 CM-KYIS-01)"""
        # 유닛마다 이름, 이동 종류, 수치 범위를 확인한다.
        for name, unit in self.data.get("units", {}).items():
            where = f"units.{name}"
            if name not in ENEMY_UNITS:
                self.problem(where, "적으로 쓸 수 없는 유닛 이름입니다.")
                continue
            if unit.get("kind") != ENEMY_UNITS[name]:
                self.problem(where, f"이동 종류는 {ENEMY_UNITS[name]} 이어야 합니다.")
            # 네 수치의 허용 범위이다.
            for key, low, high in (("hp", 1, 100000), ("speed", 0.5, 8), ("damage", 1, 5000), ("value", 0, 20000)):
                self.number(f"{where}.{key}", unit.get(key), low, high)
        # 단계마다 배율과 모양 값을 확인한다.
        for index, tier in enumerate(self.data.get("tiers", [])):
            where = f"tiers[{index}]"
            # 등급의 체력, 속도, 피해, 가치 배율이 0.1~100 범위인지 검사한다.
            for key in ("hp", "speed", "damage", "value"):
                self.number(f"{where}.{key}", tier.get(key), 0.1, 100)
            look = tier.get("look", {})
            tint = look.get("tint", [])
            if len(tint) != 3 or any(not isinstance(value, int) or not 0 <= value <= 255 for value in tint):
                self.problem(where, "look.tint 는 0~255 정수 3개여야 합니다.")
            # 등급 모양의 섞기, 크기, 늘이기, 흔들림 값 범위를 검사한다.
            for key, low, high in (("mix", 0, 1), ("scale", 0.5, 3), ("stretch", 0.5, 2), ("wobble", 0, 8)):
                self.number(f"{where}.look.{key}", look.get(key), low, high)

    def stages(self):
        """여섯 스테이지의 배치·경로·웨이브를 검사한다. (2026-12-29 CM-KYIS-01)"""
        stages = self.data.get("stages", [])
        if [stage.get("id") for stage in stages] != list(CONTRACT):
            self.problem("stages", f"스테이지는 {', '.join(CONTRACT)} 순서여야 합니다.")
            return
        base = path_length(stages[0]["paths"][0])
        if base != BASE_LENGTH:
            self.problem(stages[0]["id"], f"1스테이지 경로는 {BASE_LENGTH}칸이어야 합니다: {base}칸")
        # 스테이지마다 계약 5절의 값과 대조한다.
        for stage in stages:
            self.stage(stage, CONTRACT[stage["id"]])

    def stage(self, stage, contract):
        """스테이지 하나의 배치·경로·웨이브를 계약 값 (웨이브 수, 경로 수, 길이 비율) 과 대조한다. (2027-01-01 CM-KYIS-19 에서 stages 에서 나눔)"""
        where, (waves, paths, ratio) = stage["id"], contract
        if len(stage["waves"]) != waves:
            self.problem(where, f"웨이브는 {waves}개여야 합니다: {len(stage['waves'])}개")
        if len(stage["paths"]) != paths:
            self.problem(where, f"경로는 {paths}개여야 합니다: {len(stage['paths'])}개")
        if stage.get("ratio") != ratio:
            self.problem(where, f"ratio 는 {ratio} 이어야 합니다: {stage.get('ratio')!r}")
        self.layout(where, stage)
        # 경로마다 이어짐과 길이 비율을 확인한다.
        for index, points in enumerate(stage["paths"]):
            self.path(f"{where}.paths[{index}]", stage, points)
            actual = path_length(points) / BASE_LENGTH
            if abs(actual - ratio) > RATIO_TOLERANCE:
                self.problem(f"{where}.paths[{index}]", f"길이 비율은 {ratio} 이어야 합니다: {actual:.3f}")
        self.junction(where, stage["paths"])
        self.pieces(where, stage)
        # 웨이브마다 묶음을 확인한다.
        total = sum(group.get("count", 0) for groups in stage["waves"] for group in groups if isinstance(group.get("count"), int))
        if total != ENEMIES[where]:
            self.problem(where, f"적은 모두 {ENEMIES[where]}마리여야 합니다: {total}마리")
        # 스테이지의 웨이브를 번호를 붙여 하나씩 검사한다.
        for index, groups in enumerate(stage["waves"]):
            self.wave(f"{where}.waves[{index + 1}]", groups, paths)

    def endless_stage(self):
        """무한 모드 스테이지의 배치와 규칙을 검사하고, 200번째 웨이브까지 HP가 줄지 않고 상한 안에 있는지 계산한다. (2027-01-01 CM-KYIS-19)"""
        try:
            document = json.loads((self.root / "endless.json").read_text(encoding="utf-8"))
            self.endless = document["stage"]
        except (OSError, ValueError, KeyError) as error:
            self.problem("endless.json", f"읽을 수 없습니다: {error}")
            return
        if document.get("format") != 1 or self.endless.get("id") != ENDLESS:
            self.problem("endless.json", f"형식 번호는 1, 스테이지 이름은 {ENDLESS} 여야 합니다.")
            return
        self.stage(self.endless, ENDLESS_CONTRACT)
        if self.endless.get("endless") != ENDLESS_RULE:
            self.problem(ENDLESS, f"endless 는 {ENDLESS_RULE} 여야 합니다: {self.endless.get('endless')!r}")
            return
        previous, hardest = 0, max(self.data["rules"]["difficultyHp"])
        # 웨이브마다 배율이 커지는지와, 가장 어려운 난이도의 가장 튼튼한 적이 상한을 넘지 않는지 본다.
        for wave in range(1, ENDLESS_LOOK + 1):
            scale = stage_hp(self.endless, self.data["rules"], wave)
            strongest = max(self.data["units"][group["unit"]]["hp"] * self.data["tiers"][group["tier"]]["hp"] for group in wave_groups(self.endless, wave)) * scale * hardest
            if scale <= previous:
                self.problem(ENDLESS, f"{wave}번째 웨이브의 HP 배율이 앞보다 크지 않습니다.")
            if strongest > ENDLESS_RULE["hpLimit"]:
                self.problem(ENDLESS, f"{wave}번째 웨이브에서 HP 상한을 넘습니다: {strongest:.0f}")
            previous = scale

    def layout(self, where, stage):
        """섬·신전·워크샾·간헐천이 지도 안에 있고 서로 겹치지 않는지 확인한다. 지면 위인지는 각 게임의 월드 시험이 본다. (2026-12-29 CM-KYIS-01)"""
        self.number(f"{where}.hiddenRows", stage.get("hiddenRows"), 8, MAP_SIDE - 60)
        island = stage["island"]
        # 섬의 모양 번호, 회전, 위치, 시드 값 범위를 검사한다.
        for key, low, high in (("pattern", 0, 63), ("rotation", 0, 3), ("column", 1, 14), ("row", 1, 14), ("seed", 0, 255)):
            self.number(f"{where}.island.{key}", island.get(key), low, high)
        if set(stage["workshops"]) != set(WORKSHOPS):
            self.problem(where, f"워크샾은 {', '.join(WORKSHOPS)} 하나씩이어야 합니다.")
        # 이름, 오른쪽 아래 칸, 폭과 높이로 만든 사각형 목록이다.
        boxes = [("temple", stage["temple"], 8, 8)]
        boxes += [(name, spot, 8, 8) for name, spot in stage["workshops"].items() if name != "sunFactory"]
        boxes += [("sunFactory", stage["workshops"].get("sunFactory", [0, 0]), 7, 8)]
        # 간헐천은 3x3 칸이며 가려진 구역 아래에 있어야 한다.
        for index, geyser in enumerate(stage["geysers"]):
            self.number(f"{where}.geysers[{index}].power", geyser[2], 1, 100000)
            boxes.append((f"geysers[{index}]", geyser[:2], 3, 3))
            away = math.hypot(geyser[0] - 1 - stage["temple"][0] + 3.5, geyser[1] - 1 - stage["temple"][1] + 3.5)
            if away < GEYSER_DISTANCE:
                self.problem(where, f"geysers[{index}] 은(는) 신전에서 {GEYSER_DISTANCE}칸 이상 떨어져야 합니다: {away:.0f}칸")
        # 처음 수의 두 배이다. 뒤 절반은 더 먼 자리에 있다. (2026-12-30 CM-KYIS-14)
        if len(stage["geysers"]) != GEYSER_COUNTS.get(stage["id"]):
            self.problem(where, f"간헐천은 {GEYSER_COUNTS.get(stage['id'])}개여야 합니다: {len(stage['geysers'])}개")
        cells = {}
        # 사각형의 모든 칸을 표시하며 겹침을 찾는다.
        for name, (x, y), width, height in boxes:
            if x - width < 0 or x >= MAP_SIDE or y - height < stage["hiddenRows"] or y >= MAP_SIDE:
                self.problem(where, f"{name} 이(가) 보이는 지도 밖에 있습니다: {x},{y}")
                continue
            # 건물이 차지하는 칸을 돌며 다른 건물과 겹치는지 확인한다.
            for cell in ((column, row) for row in range(y - height + 1, y + 1) for column in range(x - width + 1, x + 1)):
                if cell in cells:
                    self.problem(where, f"{name} 와(과) {cells[cell]} 이(가) 겹칩니다: {cell[0]},{cell[1]}")
                    break
                cells[cell] = name
        # 경로가 간헐천이나 건물을 지나지 않는지 본다.
        for index, points in enumerate(stage["paths"]):
            blocked = next((cell for cell in path_cells(points) if cell in cells), None)
            if blocked:
                self.problem(f"{where}.paths[{index}]", f"{cells[blocked]} 위를 지납니다: {blocked[0]},{blocked[1]}")

    def path(self, where, stage, points):
        """경로가 가려진 구역에서 시작해 끊김 없이 신전 바로 앞에서 끝나는지 확인한다. (2026-12-29 CM-KYIS-01)"""
        if len(points) < 2:
            self.problem(where, "꼭짓점이 두 개 이상이어야 합니다.")
            return
        if any(len(point) != 2 or any(not isinstance(value, int) or not 1 <= value < MAP_SIDE - 1 for value in point) for point in points):
            self.problem(where, "꼭짓점은 지도 안의 정수 칸이어야 합니다.")
            return
        # 이웃 꼭짓점은 가로나 세로 한 방향으로만 이어져야 한다. 대각선이면 다리가 끊긴다.
        for first, second in zip(points, points[1:]):
            if (first[0] == second[0]) == (first[1] == second[1]):
                self.problem(where, f"경로가 끊깁니다: {first} → {second}")
        cells = path_cells(points)
        if len(cells) != len(set(cells)):
            self.problem(where, "경로가 자기 자신과 겹칩니다.")
        if points[0][1] > stage["hiddenRows"] - 4:
            self.problem(where, "시작점이 가려진 구역 안에 있지 않습니다.")
        x, y = points[-1]
        right, bottom = stage["temple"]
        # 신전 사각형의 가장자리와 맞닿은 칸에서 끝나야 한다.
        beside = right - 7 <= x <= right and y in (bottom - 8, bottom + 1) or bottom - 7 <= y <= bottom and x in (right - 8, right + 1)
        if not beside:
            self.problem(where, f"경로 끝이 신전에 닿지 않습니다: {x},{y}")

    def pieces(self, where, stage):
        """경로가 다리 조각을 이은 모양인지 본다: 긴 직선이 없고, 곁가지는 길에 이어지며 다른 것과 겹치지 않는다. (2026-12-29 CM-KYIS-12)"""
        road = {cell for points in stage["paths"] for cell in path_cells(points)}
        # 끝의 섬과 신전 앞을 뺀 곧은 구간의 길이이다.
        for index, points in enumerate(stage["paths"]):
            longest = max((abs(a[0] - b[0]) + abs(a[1] - b[1]) for a, b in zip(points, points[1:-1])), default=0)
            if longest > STRAIGHT:
                self.problem(f"{where}.paths[{index}]", f"곧은 구간은 {STRAIGHT}칸을 넘지 않아야 합니다: {longest}칸")
        arms = [tuple(cell) for cell in stage.get("stubs", [])]
        if not arms or len(arms) != len(set(arms)):
            self.problem(where, "stubs 가 없거나 같은 칸이 두 번 있습니다.")
        linked, waiting = set(road), set(arms)
        # 길에서 시작해 이어지는 곁가지를 차례로 지운다.
        while grown := {(x, y) for x, y in waiting if {(x, y - 1), (x + 1, y), (x, y + 1), (x - 1, y)} & linked}:
            linked |= grown
            waiting -= grown
        if waiting or road & set(arms):
            self.problem(where, f"stubs 는 길에 이어지고 길과 겹치지 않아야 합니다: {sorted(waiting or road & set(arms))[:3]}")

    def junction(self, where, paths):
        """갈래 경로가 신전 앞에서 한 번 합쳐진 뒤 다시 갈라지지 않는지 확인한다. (2026-12-29 CM-KYIS-01)"""
        if len(paths) < 2:
            return
        routes = [path_cells(points) for points in paths]
        # 첫 경로와 나머지를 하나씩 비교해 같은 칸이 모두 끝쪽에 이어져 있는지 본다.
        for index, route in enumerate(routes[1:], 1):
            shared = 0
            # 경로 끝에서부터 첫 경로와 같은 칸이 몇 개인지 센다.
            while shared < min(len(route), len(routes[0])) and route[-1 - shared] == routes[0][-1 - shared]:
                shared += 1
            if shared < 4 or len(set(route) & set(routes[0])) != shared:
                self.problem(f"{where}.paths[{index}]", "신전 근처에서 첫 경로와 한 번만 합쳐져야 합니다.")

    def wave(self, where, groups, paths):
        """웨이브 하나의 적 묶음을 확인한다. (2026-12-29 CM-KYIS-01)"""
        if not groups:
            self.problem(where, "적이 없습니다.")
        # 묶음마다 유닛 이름, 단계, 수, 시간, 경로 번호를 본다.
        for index, group in enumerate(groups):
            spot = f"{where}[{index}]"
            if group.get("unit") not in self.data.get("units", {}):
                self.problem(spot, f"없는 유닛 이름입니다: {group.get('unit')!r}")
            # 웨이브 묶음의 등급, 수, 경로 번호가 범위 안의 정수인지 검사한다.
            for key, low, high in (("tier", 0, len(self.data.get("tiers", [])) - 1), ("count", 1, 60), ("path", 0, paths - 1)):
                if self.number(f"{spot}.{key}", group.get(key), low, high) and not isinstance(group[key], int):
                    self.problem(f"{spot}.{key}", "정수여야 합니다.")
            # 묶음의 등장 간격(gap)과 지연(delay) 범위를 검사한다.
            for key, low, high in (("gap", 0.2, 30), ("delay", 0, 120)):
                self.number(f"{spot}.{key}", group.get(key), low, high)

    def texts(self):
        """여섯 언어 대본의 파일·키·섹션·명령 줄이 영어와 같은지 확인한다. (2026-12-29 CM-KYIS-03)"""
        names = ["KeepIsland"] + list(CONTRACT) + [ENDLESS]
        # 영어 원문의 구조를 기준으로 나머지 다섯 언어를 대조한다.
        for name in names:
            base = None
            # 언어마다 대본 파일을 읽어 영어본과 구조가 같은지 확인한다.
            for language in LANGUAGES:
                path = self.root / language / f"{name}.{language}"
                where = f"{language}/{path.name}"
                try:
                    raw = path.read_bytes()
                    text = raw.decode("utf-8-sig")
                except (OSError, UnicodeDecodeError) as error:
                    self.problem(where, f"읽을 수 없습니다: {error}")
                    continue
                if (language == "english") == raw.startswith(b"\xef\xbb\xbf"):
                    self.problem(where, "영어는 BOM 없이, 나머지 언어는 UTF-8 BOM 으로 저장해야 합니다.")
                shape = structure(text)
                if base is None:
                    base = shape
                    self.required(where, name, text)
                elif shape != base:
                    self.problem(where, "섹션·키·명령 줄이 영어 원문과 다릅니다.")

    def required(self, where, name, text):
        """영어 원문에 꼭 있어야 하는 키와 섹션을 확인한다. (2026-12-29 CM-KYIS-03)"""
        if name == "KeepIsland":
            wanted = [f"{key} = " for key in TEXT_KEYS] + ["[Overview]"] + [f",MissionBegin,{stage},{{Done{stage}}}," for stage in CONTRACT]
        elif name == ENDLESS:
            wanted = ["title = ", "[A.]", "[Failed]", ",Tell,TryAgain"]
            if "[Succeeded]" in text:
                self.problem(where, "무한 모드에는 승리 창이 없어야 합니다.")
        else:
            wanted = ["title = ", "[A.]", "[Succeeded]", "[Failed]", "<$Config,Done{mission.fileName}=1>", *RESULT_TOKENS]
        # 빠진 항목을 하나씩 알린다.
        for item in wanted:
            if item not in text:
                self.problem(where, f"필수 항목이 없습니다: {item}")


def path_length(points):
    """꼭짓점 목록의 칸 길이를 구한다. (2026-12-29 CM-KYIS-01)"""
    return sum(abs(a[0] - b[0]) + abs(a[1] - b[1]) for a, b in zip(points, points[1:]))


def path_cells(points):
    """꼭짓점 사이를 채운 모든 칸을 시작부터 순서대로 돌려준다. 가로나 세로가 아닌 구간은 세로를 먼저 채운다. (2026-12-29 CM-KYIS-01)"""
    cells = [tuple(points[0])]
    # 다음 꼭짓점까지 한 칸씩 움직인다.
    for x, y in points[1:]:
        # 다음 꼭짓점에 닿을 때까지 세로, 가로 순으로 한 칸씩 더한다.
        while cells[-1] != (x, y):
            column, row = cells[-1]
            cells.append((column, row + (y > row) - (y < row)) if row != y else (column + (x > column) - (x < column), row))
    return cells


def structure(text):
    """번역되지 않는 뼈대만 뽑는다: 섹션 머리, 키 이름, 버튼·목록 줄의 명령, 태그, 자리표시. (2026-12-29 CM-KYIS-03)"""
    shape = []
    # 줄마다 번역 대상 글을 뺀 명령 부분만 남긴다.
    for line in text.splitlines():
        line = line.strip()
        if line.startswith("["):
            shape.append(line)
        elif line.startswith("$"):
            shape.append(line.split("=", 1)[0] + "=" + line.split("=", 1)[1].split(",", 1)[-1])
        elif re.match(r"[A-Za-z]\w* = ", line):
            shape.append(line.split(" = ")[0] + "".join(sorted(re.findall(r"%\d", line))))
        else:
            shape.extend(re.findall(r"<[^>]*>|%[A-Z_]+%", line))
    return shape


def wave_hp(rules, wave):
    """1부터 센 웨이브의 적 HP 배율이다. after 번째까지는 hpPerWave %, 그 뒤로는 percent %를 웨이브마다 더한다. (2026-12-30 CM-KYIS-16)"""
    late = rules["hpPerWaveLate"]
    return 1 + (rules["hpPerWave"] * (wave - 1) + max(0, wave - late["after"]) * (late["percent"] - rules["hpPerWave"])) / 100


def wave_groups(stage, wave):
    """1부터 센 웨이브의 적 묶음이다. 무한 모드는 자료가 끝나면 repeatFrom 번째부터 되풀이한다. (2027-01-01 CM-KYIS-19)"""
    waves = stage["waves"]
    if wave <= len(waves):
        return waves[wave - 1]
    first = stage["endless"]["repeatFrom"] - 1
    return waves[first + (wave - 1 - len(waves)) % (len(waves) - first)]


def stage_hp(stage, rules, wave):
    """1부터 센 웨이브의 적 HP 배율이다. 무한 모드는 자료를 넘은 뒤 웨이브마다 hpPercent %씩 복리로 늘린다. (2027-01-01 CM-KYIS-19)"""
    length = len(stage["waves"])
    scale = wave_hp(rules, min(wave, length) if "endless" in stage else wave)
    # 자료를 넘은 웨이브 수만큼 곱한다.
    for _ in range(max(0, wave - length) if "endless" in stage else 0):
        scale *= (100 + stage["endless"]["hpPercent"]) / 100
    return scale


def tables(data):
    """웨이브별 적 수·HP 합계·처치 수입 표를 Markdown 문자열로 만든다. 보통 난이도 기준이다. (2026-12-29 CM-KYIS-02)"""
    units, tiers, percent = data["units"], data["tiers"], data["rules"]["killRewardPercent"]
    lines = []
    # 스테이지마다 표 하나를 만든다.
    for stage in data["stages"]:
        speeds = [units[group["unit"]]["speed"] * tiers[group["tier"]]["speed"] for groups in stage["waves"] for group in groups if units[group["unit"]]["kind"] == "ground"]
        lines += [f"### {stage['id']} (경로 {path_length(stage['paths'][0])}칸 × {len(stage['paths'])}, 간헐천 {len(stage['geysers'])}개·{sum(geyser[2] for geyser in stage['geysers'])} SP, 지상 속도 {min(speeds):.1f}~{max(speeds):.1f})", "",
                  "| 웨이브 | 적 구성 | 수 | HP 합계 | 신전 피해 합계 | 처치 수입 | 누적 수입 |", "| ---: | --- | ---: | ---: | ---: | ---: | ---: |"]
        total = 0
        # 웨이브마다 한 줄을 쓴다.
        for index, groups in enumerate(stage["waves"], 1):
            merged = {}
            # 웨이브 안의 같은 유닛·등급 묶음의 수를 합친다.
            for group in groups:
                merged[(group["unit"], group["tier"])] = merged.get((group["unit"], group["tier"]), 0) + group["count"]
            hp = sum(round(units[unit]["hp"] * tiers[tier]["hp"] * wave_hp(data["rules"], index)) * count for (unit, tier), count in merged.items())
            damage = sum(units[unit]["damage"] * tiers[tier]["damage"] * count for (unit, tier), count in merged.items())
            income = sum(int(units[unit]["value"] * tiers[tier]["value"] * percent / 100) * count for (unit, tier), count in merged.items())
            total += income
            names = ", ".join(f"{unit}+{tier}×{count}" if tier else f"{unit}×{count}" for (unit, tier), count in merged.items())
            lines.append(f"| {index} | {names} | {sum(merged.values())} | {hp:.0f} | {damage:.0f} | {income} | {total} |")
        lines.append("")
    return "\n".join(lines)


def main():
    """명령행 진입점이다. 문제가 없으면 0, 있으면 1을 돌려준다. (2026-12-29 CM-KYIS-01)"""
    parser = argparse.ArgumentParser(description="Twisted Tide 자료 검사")
    parser.add_argument("--root", default=DEFAULT_ROOT)
    parser.add_argument("--table", action="store_true")
    options = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    checker = Checker(options.root).run()
    # 찾은 문제를 한 줄씩 알린다.
    for problem in checker.problems:
        print(f"[keep-island] {problem}")
    if checker.problems:
        return 1
    if options.table:
        print(tables(checker.data))
    else:
        print("[keep-island] 스테이지 6개, 무한 모드와 여섯 언어 문구가 계약과 맞습니다.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
