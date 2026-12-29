# -*- coding: utf-8 -*-
"""1-1(전쟁의 시작)에서 대화 닫기·워크샾 건설·골렘 생산·채집·다리·회수를 사람과 같은 순서로 한 번씩 하고 결과를 확인한다.

사용: python -X utf8 dotnetpj/tools/exp_first_mission.py <새 결과 폴더>
  한국어, 1024x768, 일반 실행(실제 시계)이다. 압축을 푼 배포본은 환경 변수 EXP_DN_EXE로 고른다. 승리·포획·희생은 하지 않는다.
  입력은 게임의 MCP로 넣으므로 실제 마우스·키보드를 건드리지 않는다. 물리 입력 경로는 이 도구로 확인하지 못한다. 실제 창을 띄우는 검사다.
  단계마다 스톰파워, 소유자 1의 종류별 개수 변화, 화면을 남기고 기대와 다르면 종료 코드 1을 준다.
  cpppj의 보고는 형식이 달라 읽지 못하므로 dotnetpj만 본다. 2026-12-29 DN 2.501(DN-ZIP-03·DN-EXP-T-01)에서 추가했다.
"""
import json, struct, sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from exp_mcp import Game, alive, position

LAND = 97      # 섬 지면 종류 번호다. 개수를 셀 때 뺀다.
WORKSHOP = 85  # 썬 워크샾이다.
GOLEM = 133    # 골렘이다.
GEYSER = 122   # 간헐천이다.


class Play:
    """한 게임 창에서 단계를 차례로 하고 결과 줄을 모은다. step()이 상태를 견주고 기대를 확인한다."""

    def __init__(self, game):
        self.game, self.failed = game, []; self.last = self.look()

    def look(self):
        """스톰파워와 소유자 1이 가진 객체의 종류별 개수를 읽는다."""
        sp = None
        for line in self.game.call('netstorm_report').split('\n'):
            cell = line.split('\t')
            if cell[0] == 'sp' and cell[1] == '1': sp = round(struct.unpack('<f', struct.pack('<I', int(cell[4]) & 0xffffffff))[0])
        return sp, Counter(slot[10] for slot in self.mine().values())

    def mine(self):
        """지면을 뺀 내 객체의 번호와 바이트다."""
        return {number: slot for number, slot in self.game.state()[1].items() if alive(slot) and slot[34] == 1 and slot[10] != LAND}

    def screen(self, slot, left=8, lift=12):
        """객체 몸통의 화면 좌표다. 기준점이 오른쪽 아래 모서리라서 left·lift만큼 왼쪽 위로 옮긴다."""
        camera = self.game.state()[0]; x, y = position(slot); return round(x * 16 - camera[0] - left), round(y * 11 - camera[1] - lift)

    def place(self, x, y, pick=0):
        """들고 있는 물건을 (x, y) 근처의 놓을 수 있는 자리에 놓고 그 자리를 돌려준다. 자리가 없으면 None이다."""
        self.game.pointer(x, y, 15); found = json.loads(self.game.call('netstorm_placement_candidates', radius=16, limit=20))
        if not found.get('candidates'): return None
        spot = found['candidates'][min(pick, len(found['candidates']) - 1)]; self.game.click(spot['x'], spot['y'], 15); return found.get('typeName'), spot['x'], spot['y']

    def step(self, name, expected, detail=''):
        """앞 단계와 견준 변화를 적는다. expected(전, 후, 개수 변화)가 거짓이면 실패로 남긴다."""
        now = self.look(); changed = {kind: now[1][kind] - self.last[1][kind] for kind in now[1] | self.last[1] if now[1][kind] != self.last[1][kind]}
        good = bool(expected(self.last[0], now[0], changed)); self.game.shot(f'{name}')
        print('통과' if good else '실패', name, 'SP', self.last[0], '→', now[0], '개수 변화', changed, detail, flush=True)
        if not good: self.failed.append(name)
        self.last = now


def run(out):
    """1-1을 시작해 여섯 단계를 하고 실패한 단계 이름 목록과 종료 코드를 돌려준다."""
    with Game('dn', out, mission='thewarbegins') as game:
        game.wait(200); play = Play(game)
        game.click(592, 485, 60); play.step('1 시작 대화 닫기', lambda before, after, changed: before == after)
        # 사제 메뉴에서 건설 → 워크샾 → 썬 워크샾을 고른다. 줄 번호는 0부터이며 신전 줄 다음이 워크샾이다.
        priest = next(slot for slot in play.mine().values() if slot[10] == 158); x, y = play.screen(priest)
        game.act(('right', f'screen:{x},{y}'), wait=20)
        for row in (0, 1, 0): game.act(('click', f'#row:{row}'), wait=20)
        spot = play.place(620, 300); game.wait(900)
        play.step('2 워크샾 건설', lambda before, after, changed: changed.get(WORKSHOP) == 1 and before - after == 800, spot)
        # 왼쪽 목록의 골렘을 집어 신전과 워크샾 사이 트인 자리에 놓는다.
        game.click(42, 181, 15); spot = play.place(530, 360); game.wait(900)
        play.step('3 골렘 생산', lambda before, after, changed: changed.get(GOLEM) == 1 and after < before, spot)
        golems = [number for number, slot in play.mine().items() if slot[10] == GOLEM]
        if golems:
            slots = game.state()[1]; golem = slots[golems[0]]; at = position(golem)
            # 골렘에서 가장 가까운 간헐천을 눌러 채집을 시킨다.
            geyser = min((slot for slot in slots.values() if alive(slot) and slot[10] == GEYSER), key=lambda slot: (position(slot)[0] - at[0]) ** 2 + (position(slot)[1] - at[1]) ** 2)
            game.click(*play.screen(golem), 15); game.shot('골렘 선택'); game.click(*play.screen(geyser, 20, 20), 15); best = 0
            # 한 번 다녀올 때까지 최대 4,000프레임을 기다린다.
            for _ in range(20):
                game.wait(200); best = play.look()[0] - play.last[0]
                if best > 0: break
            play.step('4 간헐천 채집', lambda before, after, changed: after > before)
        # 다리 목록의 첫 조각을 집어 골렘 근처 섬 가장자리에 놓는다.
        game.click(60, 43, 15); spot = play.place(540, 435); game.wait(400)
        play.step('5 다리 놓기', lambda before, after, changed: sum(count for kind, count in changed.items() if kind != GOLEM) > 0, spot)
        if golems:
            # 걷는 골렘의 메뉴를 열어 첫 줄(회수)을 누른다.
            x, y = play.screen(play.mine()[golems[0]]); game.act(('right', f'screen:{x},{y}'), wait=20); game.shot('골렘 메뉴'); game.act(('click', '#row:0'), wait=20); game.wait(200)
            play.step('6 골렘 회수', lambda before, after, changed: changed.get(GOLEM) == -1 and after > before)
    return play.failed, game.exit


if __name__ == '__main__':
    failed, code = run(sys.argv[1]); print('실패한 단계', failed, '종료 코드', code); sys.exit(1 if failed or code else 0)
