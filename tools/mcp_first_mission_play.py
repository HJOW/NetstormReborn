# -*- coding: utf-8 -*-
"""네 판본 공통 MCP 도구만으로 1-1(전쟁의 시작)을 조작해 본다. 화면 그림·내부 보고·고정 좌표를 쓰지 않는다.

사용: python -X utf8 tools/mcp_first_mission_play.py <cp|dn> <새 결과 폴더> [korean|english]
  쓰는 도구는 netstorm_dialog, netstorm_dialog_click, netstorm_view, netstorm_placement_candidates, netstorm_input, netstorm_wait_frames다.
  차례: 지식 화면 열고 닫기, 시작 창 닫기, 워크샾 건설, 골렘 생산, 간헐천 채집, 다리 놓기, 골렘 회수. 승리·포획·희생은 하지 않는다.
  실제 창을 띄우는 검사이며 사용자 폴더는 결과 폴더 안으로 격리한다. 마우스·키보드는 게임 안의 입력 큐로만 넣는다.
  단계마다 결과를 적고 기대와 다르면 종료 코드 1을 준다. 2026-12-29 CP1591(CP-MCP-1~4)에서 추가했다.
"""
import json, sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'dotnetpj/tools'))
from exp_mcp import Game


class Agent:
    """공통 도구만 부르는 조작기다. check()가 단계 결과를 적고 실패를 모은다."""

    # 조작할 게임 연결과 실패 단계 목록을 준비한다.
    def __init__(self, game): self.game, self.failed = game, []

    def ask(self, name, **args):
        """도구를 부르고 JSON 응답을 값으로 돌려준다."""
        return json.loads(self.game.call(name, **args))

    # netstorm_view 도구를 호출해 현재 화면 상태를 받는다.
    def view(self, **args): return self.ask('netstorm_view', **args)

    def check(self, name, good, detail=''):
        """단계 이름과 결과를 적는다."""
        self.game.shot(name); print('통과' if good else '실패', name, detail, flush=True)
        if not good: self.failed.append(name)

    def mine(self, kind):
        """화면에 있는 내 객체 가운데 종류가 kind인 것의 목록이다."""
        return self.view(relation='self', type=kind)['objects']

    def menu(self, target, *rows):
        """객체를 오른쪽으로 눌러 메뉴를 열고 줄 번호를 차례로 고른다. 줄마다 지금 열린 마지막 메뉴의 좌표를 읽는다."""
        # 걷는 유닛은 조회와 클릭 사이에 움직이므로, 그 객체의 메뉴가 열릴 때까지 자리를 다시 읽고 누른다. 2026-12-29 DN 2.502
        for attempt in range(8):
            now = next((item for item in self.mine(target['type']) if item['sid'] == target['sid'] and 'x' in item), None)
            if now: self.game.act(('right', f"screen:{now['x']},{now['y']}"), wait=20)
            if any(menu['object'] == target['sid'] for menu in self.view(type='none')['menus']): break
            print('  메뉴가 열리지 않아 다시 누름', attempt + 1, now and (now['x'], now['y']), flush=True); self.game.wait(10)
        # 지정한 순번의 활성 메뉴 항목을 차례로 클릭한다.
        for row in rows:
            items = [item for item in self.view(type='none')['menus'][-1]['items'] if item['enabled']]
            print('  메뉴', [item['label'] for item in items], '→', row, flush=True); self.game.click(items[row]['x'], items[row]['y'], 20)

    def put(self, x, y):
        """들고 있는 것을 (x, y)에서 가장 가까운 놓을 수 있는 칸에 놓는다. 놓은 후보를 돌려주고 없으면 None이다."""
        self.game.pointer(x, y, 15); found = self.ask('netstorm_placement_candidates', radius=16, limit=20); spots = found['candidates']
        if not spots: print('  후보 없음', found, flush=True); return None
        self.game.click(spots[0]['x'], spots[0]['y'], 15); return found['typeName'], spots[0]

    def unchanged(self):
        """보고 → 새 조회 네 번 → 보고를 같은 프레임에 처리시켜 앞뒤 보고가 한 글자도 다르지 않은지 본다."""
        names = [('netstorm_report', {}), ('netstorm_dialog', {}), ('netstorm_view', {'terrain': True, 'limit': 1000}), ('netstorm_placement_candidates', {'radius': 24, 'limit': 200}), ('netstorm_view', {}), ('netstorm_report', {})]
        frame = lambda text: next(line for line in text.split('\n') if line.startswith('time\t') or line.startswith('frame\t'))
        # 요청이 두 프레임에 나뉘어 처리되면 비교할 수 없으므로 다시 보낸다.
        for _ in range(20):
            texts = self.game.batch(names)
            if frame(texts[0]) == frame(texts[-1]): break
        else: return False, '같은 프레임에 처리되지 않음'
        found = json.loads(texts[3]); return texts[0] == texts[-1] and len(found['candidates']) > 0, (len(texts[0]), len(found['candidates']))

    def until(self, test, frames=4000):
        """test()가 참이 될 때까지 200프레임씩 기다린다."""
        # 전체 프레임을 200씩 나눠 조건이 참이 되는지 확인하며 기다린다.
        for _ in range(frames // 200):
            if test(): return True
            self.game.wait(200)
        return bool(test())


def run(which, out, lang):
    """1-1을 시작해 일곱 단계를 하고 실패한 단계 이름과 종료 코드를 돌려준다."""
    with Game(which, out, mission='thewarbegins', lang=lang) as game:
        agent = Agent(game); game.wait(200)
        first = agent.ask('netstorm_dialog'); buttons = first['dialogs'][0]['buttons'] if first['open'] else []
        agent.check('1 시작 창 조회', first['open'] and first['pausesGame'] and len(buttons) == 2, [button['label'] for button in buttons])
        wrong = agent.ask('netstorm_dialog_click', label='없는 단추'); agent.check('2 틀린 단추 거부', 'error' in wrong and wrong['dialog']['open'], wrong.get('error'))
        agent.ask('netstorm_dialog_click', key='0x02000089', wait_frames=60); after = agent.ask('netstorm_dialog')
        agent.check('3 시작 창 닫기', not after['open'] and not after['gamePaused'], after)
        start = agent.view(); sp = start['stormPower']; temple = agent.mine('rainVortex')[0]; priest = agent.mine('priest')[0]
        geysers = agent.view(type='geyser', on_screen=True)['objects']
        agent.menu(priest, 0, 0, 0); held = agent.view(type='none')['holding']; spot = agent.put(priest['x'] + 100, priest['y'] - 90)
        built = agent.until(lambda: agent.mine('sunFactory') or agent.mine('sunWorkshop') or agent.view(type='none')['stormPower'] <= sp - 800); game.wait(900); now = agent.view(relation='self')
        agent.check('4 워크샾 건설', built and now['stormPower'] == sp - 800, (held, spot, sorted({item['type'] for item in now['objects']})))
        deck = {item['type']: item for item in agent.view(type='none')['deck']}; golem = deck['sunWalker']; before = agent.view(type='none')['stormPower']
        game.click(golem['x'], golem['y'], 15); game.pointer(temple['x'] + 130, temple['y'] - 70, 15); agent.check('4b 조회가 게임을 바꾸지 않음', *agent.unchanged()); spot = agent.put(temple['x'] + 130, temple['y'] - 70); made = agent.until(lambda: agent.mine('sunWalker')); after = agent.view(type='none')['stormPower']
        agent.check('5 골렘 생산', made and before - after == golem['cost'], (golem['name'], golem['cost'], spot, before, after))
        game.wait(600); unit = agent.mine('sunWalker')[0]
        near = min((item for item in agent.view(type='geyser', on_screen=True)['objects'] if 'x' in item), key=lambda item: (item['cellX'] - unit['cellX']) ** 2 + (item['cellY'] - unit['cellY']) ** 2)
        before = agent.view(type='none')['stormPower']; game.click(unit['x'], unit['y'], 15); chosen = agent.view(type='none')['selected']; game.click(near['x'], near['y'], 15)
        paid = agent.until(lambda: agent.view(type='none')['stormPower'] > before, 8000); left = next(item for item in agent.view(type='geyser')['objects'] if item['sid'] == near['sid'])
        agent.check('6 간헐천 채집', paid and chosen == unit['sid'] and left['resource'] < near['resource'], (before, agent.view(type='none')['stormPower'], near['resource'], left['resource']))
        count = lambda: len(agent.view(relation='self', terrain=True, type='bridge', limit=1000)['objects'])
        before = count(); game.click(deck['bridge']['x'], deck['bridge']['y'], 15); spot = agent.put(temple['x'] + 150, temple['y'] + 10); game.wait(300); agent.check('7 다리 놓기', count() > before, (before, count(), spot))
        unit = agent.mine('sunWalker')[0]; before = agent.view(type='none')['stormPower']; agent.menu(unit, -3); game.wait(200)  # 크리스탈을 들고 있으면 맨 앞에 「내려놓기」가 더 있으므로 뒤에서 센다(회수, 정보, 플레이어).
        agent.check('8 골렘 회수', not agent.mine('sunWalker') and agent.view(type='none')['stormPower'] > before, (before, agent.view(type='none')['stormPower']))
    return agent.failed, game.exit


if __name__ == '__main__':
    # 명령행 인자로 첫 미션을 실행해 실패 단계와 종료 코드를 받는다.
    failed, code = run(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else 'korean')
    print('실패한 단계', failed, '종료 코드', code); sys.exit(1 if failed or code else 0)
