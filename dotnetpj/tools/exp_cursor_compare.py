# -*- coding: utf-8 -*-
"""같은 미션·같은 마우스 입력을 두 판본에 넣어 커서·선택·소리 기록을 단계별로 비교한다.

사용: python -X utf8 dotnetpj/tools/exp_cursor_compare.py <결과 폴더> [dn,cp]
  Beginning 미션(내 골렘 3·사제 1이 처음부터 있음)을 일반 실행으로 열고, 대상 위에 커서를 올리고 누르는 단계를 차례로 실행한다.
  각 단계에서 바뀐 커서 번호·선택·소리 이름(결과 포함)을 표로 찍는다. 실제 창이 뜬다. 2026-12-27 DN 2.482에서 추가했다.
"""
import json, sys
from exp_mcp import Game
# 결과를 둘 폴더와 비교할 판본 목록이다.
out = sys.argv[1]; sides = (sys.argv[2] if len(sys.argv) > 2 else 'dn,cp').split(',')
# 이름 → 1024x768 화면 좌표다. Beginning의 처음 카메라가 두 판본에서 같으므로 화면에서 읽은 값을 그대로 쓴다.
points = {'골렘': (679, 336), '사제': (520, 383), '신전': (592, 380), '워크샾': (352, 297), '제네레이터': (358, 175), '간헐천': (410, 200),
          '먼간헐천': (730, 350), '포대': (407, 330), '땅': (460, 380), '땅2': (780, 410), '하늘': (650, 600)}


def run(which):
    """한 판본에서 모든 단계를 실행하고 단계별 사건 목록을 돌려준다."""
    result = []
    with Game(which, f'{out}/{which}', mission='Beginning') as g:
        g.wait(250); g.act(('click-if', 'Play Mission'), wait=80)
        for _ in range(8): g.act(('click-if', '확인'), wait=30)  # 시작 대화를 모두 닫는다.
        g.wait(100)
        g.shot('start')
        # 단계는 (설명, 동작, 대상)이다. hover는 올리기만, click은 올린 뒤 누르기다.
        steps = [('빈 상태 땅', 'hover', '땅'), ('골렘 위', 'hover', '골렘'), ('골렘 선택', 'click', '골렘')]
        steps += [(f'골렘→{t}', 'hover', t) for t in ('땅2', '하늘', '먼간헐천', '사제', '신전', '포대', '워크샾', '제네레이터', '골렘')]
        steps += [('골렘 채취 명령', 'click', '먼간헐천'), ('땅', 'hover', '땅'), ('골렘 이동 명령', 'click', '땅2')]
        steps += [('사제 선택', 'click', '사제')] + [(f'사제→{t}', 'hover', t) for t in ('땅', '하늘', '간헐천', '신전', '포대', '워크샾', '제네레이터')] + [('사제 이동 명령', 'click', '땅')]
        # 단계마다 대상 자리를 누르거나 올려 본 뒤 그때의 기록을 모은다.
        for label, kind, target in steps:
            if target not in points: continue
            _, start = g.note(label); x, y = points[target]
            (g.click if kind == 'click' else g.pointer)(x, y, 20)
            result.append((label, [r[:1] + r[2:] for r in g.rows(start)]))
        g.shot('end')
    print(which, 'exit', g.exit); return result


# 판본마다 시나리오를 실행해 얻은 기록이다.
both = {side: run(side) for side in sides}
json.dump(both, open(f'{out}/result.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
# 단계별로 두 판본의 기록이 같은지 비교해 출력한다.
for index, (label, _) in enumerate(both[sides[0]]):
    # 한 단계의 판본별 기록을 비교용 문자열로 만든다.
    cells = [' '.join('/'.join(r) for r in both[s][index][1]) for s in sides]
    print(('같음 ' if len(set(cells)) == 1 else '다름 ') + label); [print('   ', s, c) for s, c in zip(sides, cells)]
