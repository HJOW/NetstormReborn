# -*- coding: utf-8 -*-
"""21차 캠페인의 유닛 업그레이드를 실제 창에서 확인한다. 승리나 패배까지 가지 않는다.

사용: python -X utf8 dotnetpj/tools/dn_keep_island_upgrade.py <새 결과 폴더> [korean|english]. 실행 파일은 EXP_DN_EXE로 고른다.
  1번 스테이지에 아처·캐논·새집·제네레이터·Arc Spire를 검사 명령으로 놓고, 오른쪽 클릭 메뉴에서 레벨 3까지, 그다음은 명령으로 레벨 10까지 올리며 값·시간·HP·사거리·공급 반경과
  메뉴 행을 본다. 첫 적이 보이는 곳까지 나온 뒤 사거리를 잰다. 화면은 before/menu/run/after 이름으로 남는다. 사용자 폴더는 결과 폴더로 격리한다.
  2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했고 2026-12-30 DN 2.511(DN-KYIS-12)에서 10레벨·복리 정책으로 바꿨다. 같은 날 DN 2.514(DN-KYIS-15)에서 시작 자금, Arc Spire의 피해, 회수 금액을 더했다.
"""
import json, re, sys
from pathlib import Path
from exp_mcp import Game
from dn_ally_ai_run import answer

FRAME = 25  # 고정 시각 한 프레임의 밀리초다. 4초는 160프레임이다.
WORDS = {'korean': '업그레이드 비용', 'english': 'Upgrade costs'}  # 워크샾과 같은 업그레이드 행의 앞부분이다.
UNITS = [('sunArcher', 131, 172), ('sunCannon', 124, 200), ('windAviary', 132, 200), ('windBattery', 140, 200), ('thunderFence', 146, 200)]  # 이름과 놓을 칸이다.


def lines(game, name):
    """표준 오류에 적힌 검사 줄을 칸으로 나눠 돌려준다."""
    text = (game.out / 'stderr.txt').read_text(encoding='utf-8', errors='replace')
    return [line.strip().split('\t')[1:] for line in text.split('\n') if line.startswith(name + '\t')]


# test-keep-island 시험 명령을 게임에 보내는 함수이다.
def test(game, words): game.act(('script-command', 'test-keep-island,' + words), wait=2)


def probe(game, sid):
    """유닛의 현재 값을 이름으로 찾는 표로 돌려준다."""
    test(game, f'probe {sid}'); return dict(cell.split('=', 1) for cell in lines(game, 'keep-probe')[-1][1:])


def menu(game, sid, words):
    """유닛을 오른쪽 클릭해 업그레이드 행을 찾는다. 없으면 null이다."""
    unit = next(item for item in json.loads(game.call('netstorm_view', relation='self', limit=1000))['objects'] if item['sid'] == sid)
    game.act(('pointer', f"0,{unit['x']},{unit['y']}"), ('right', f"screen:{unit['x']},{unit['y']}"), wait=8); menus = json.loads(game.call('netstorm_view', type='none'))['menus']
    return next((row for row in (menus[-1]['items'] if menus else []) if words in row['label']), None)


# Escape와 빈 곳 클릭으로 열린 객체 메뉴를 닫는 함수이다.
def close(game): game.act(('key', 'escape'), wait=4); game.click(500, 90, wait=4)


# 두 아크 스파이어 사이에 선 적이 첫 방전에 잃는 HP를 잰다. 6초(240프레임) 안에 없으면 0이다.
def zap(game, enemy):
    read = lambda: (test(game, f'hp {enemy}'), int(lines(game, 'keep-hp')[-1][1]))[1]; start = read()
    # 방전 간격보다 짧게 끊어 읽어 한 번의 피해만 잡는다.
    for _ in range(120):
        now = read()
        if now < start: return start - now
    return 0


def arc(game):
    """이어진 두 기의 레벨이 다르면 낮은 쪽으로 피해를 주고, 회수 금액에는 끝난 업그레이드 값만 드는지 본다. 2026-12-30 DN 2.514(DN-KYIS-15)"""
    problems, units = [], []
    # 가로로 이은 두 기와 그 사이의 적(소유자 2)을 놓는다.
    for name, x, owner in (('thunderFence', 100, 1), ('thunderFence', 112, 1), ('bulf', 106, 2)): test(game, f'place {name} {x} 200 {owner}'); units.append(int(lines(game, 'keep-place')[-1][1]))
    left, right, enemy = units; test(game, f'money {left} 20000'); first = probe(game, left); hits = [zap(game, enemy)]; refunds = [int(first['refund'])]
    # 왼쪽만 올렸을 때와 둘 다 올렸을 때를 견준다. 진행 중에는 새 비용이 회수 금액에 들지 않는다.
    for sid in (left, right):
        game.act(('script-command', f'Tell,Patch1101.KeepIslandUpgrade({sid})'), wait=20); middle = int(probe(game, sid)['refund'])
        if middle != refunds[0]: problems.append(f'진행 중 회수 금액 {middle}')
        game.wait(160); hits.append(zap(game, enemy)); refunds.append(int(probe(game, sid)['refund']))
    print('Arc Spire 피해', hits, '회수', refunds, '시작', first, flush=True)
    if hits != [45, 45, 47]: problems.append(f'Arc Spire 피해 {hits}')
    if refunds != [200, 400, 400]: problems.append(f'Arc Spire 회수 {refunds}')
    test(game, f'hurt {enemy} 1'); return problems


# KeepIsland1에서 유닛 업그레이드의 메뉴·가격·능력치 변화를 검사하고 문제를 돌려준다.
def main(out, language):
    problems = []; check = lambda good, text: good or problems.append(text); words = WORDS[language]
    with Game('dn', out, mission='KeepIsland1', lang=language, extra=('--fixed-frame-ms', str(FRAME))) as game:
        game.wait(200); answer(game, 60); units = {}; test(game, 'look'); state = lines(game, 'keep-island')[-1]; print('시작', state, flush=True); check('sp=2000' in state, f'보통 난이도의 시작 자금 {state}')
        problems += arc(game)  # 다른 포탑이 같은 적을 쏘지 않도록 먼저 잰다.
        # 시험 유닛을 하나씩 배치하고 생성된 객체 번호를 기억한다.
        for name, x, y in UNITS: test(game, f'place {name} {x} {y}'); units[name] = int(lines(game, 'keep-place')[-1][1])
        game.wait(40); game.shot('placed')
        check(menu(game, units['thunderFence'], words) is not None, 'Arc Spire에 업그레이드 행이 없음'); game.shot('menu-thunderFence'); close(game)
        # 앞의 네 유닛에 자금을 주고 업그레이드를 차례로 시험한다.
        for name in list(units)[:4]:
            sid = units[name]; test(game, f'money {sid} 100000'); start = probe(game, sid); game.shot(f'before-{name}')
            # 레벨 2와 3 업그레이드를 메뉴에서 골라 가격과 결과를 확인한다.
            for level in (2, 3):
                test(game, f'hurt {sid} 10'); row = menu(game, sid, words); check(row and row['enabled'], f'{name} 행 {row}')
                if level == 2: game.shot(f'menu-{name}')
                if not row: close(game); continue
                money = float(probe(game, sid)['sp']); price = int(re.search(r'(\d+)', row['label']).group(1)); game.click(row['x'], row['y'], wait=2); now = probe(game, sid)
                check(money - float(now['sp']) == price == int(int(start['cost']) * 1.2 ** (level - 2) + .5), f"{name} 값 {money}→{now['sp']} {price}"); check(now['reason'] == 'Busy' and int(now['extra'], 16) & 0x20 and float(now['supply']) == 0, f'{name} 진행 중 {now}')
                game.pointer(500, 90, wait=30); game.shot(f'run{level}a-{name}'); check(menu(game, sid, words) is None, f'{name} 진행 중에 행이 있음'); close(game)
                game.wait(50); game.shot(f'run{level}b-{name}'); game.wait(110); now = probe(game, sid); scale, reach = 1.2 ** (level - 1), 1 + 0.1 * (level - 1)
                check(int(now['level']) == level and now['hp'] == now['max'] and int(now['max']) == int(int(start['max']) * scale + .5) and int(now['extra'], 16) & 0x20 == 0, f'{name} 완료 {now}')
                if name.endswith('Battery'): check(abs(float(now['supply']) / float(start['supply']) - reach) < .02, f"{name} 공급 {start['supply']}→{now['supply']}"); check(now['frame'] == start['frame'], f'{name} 그림')
            # 4레벨부터는 메뉴와 같은 명령으로 최고 레벨까지 올린다.
            for level in range(4, 11): game.act(('script-command', f'Tell,Patch1101.KeepIslandUpgrade({sid})'), wait=170)
            now = probe(game, sid); check((now['level'], now['reason']) == ('10', 'Max') and now['hp'] == now['max'] and abs(int(now['max']) - int(start['max']) * 1.2 ** 9) <= 1, f'{name} 최고 레벨 {now}')
            spent = int(start['cost']) + sum(int(int(start['cost']) * 1.2 ** step + .5) for step in range(9)); check(int(now['refund']) == spent // 4, f"{name} 회수 {now['refund']} (들어간 돈 {spent})")
            if name.endswith('Battery'): check(abs(float(now['supply']) / float(start['supply']) - 1.2) < .02, f"{name} 최고 레벨 공급 {now['supply']}")
            row = menu(game, sid, words); game.shot(f'max-{name}'); check(row is None, f'{name} 최대 레벨에 행이 있음 {row}'); close(game); game.shot(f'after-{name}'); print(name, start, probe(game, sid), flush=True)
        # 첫 적이 가려진 구역을 벗어나면 같은 종류의 업그레이드하지 않은 유닛과 사거리를 견준다.
        plain = {}
        # 사거리를 견줄 업그레이드하지 않은 궁수와 대포를 배치한다.
        for name, x, y in (('sunArcher', 160, 200), ('sunCannon', 168, 200)): test(game, f'place {name} {x} {y}'); plain[name] = int(lines(game, 'keep-place')[-1][1])
        game.act(('script-command', 'Tell,Patch1101.KeepIslandNextWave'), wait=5)
        # 적이 사거리에 잡힐 때까지 20프레임씩 최대 60번 기다린다.
        for _ in range(60):
            game.wait(20)
            if float(probe(game, plain['sunArcher'])['range']) > 0: break
        # 업그레이드한 유닛의 사거리가 기본 사거리의 20%만큼 늘었는지 종류별로 확인한다.
        for name, sid in plain.items():
            same, now = probe(game, sid), probe(game, units[name]); print(name, '사거리', now['plain'], '→', now['range'], '기본', now['base'], flush=True); grown = float(now['range']) - float(now['plain'])
            check(same['range'] == same['plain'] != '0.0' and abs(grown - float(now['base']) * .2) < .25, f'{name} 사거리 {same} {now}')  # 표적의 크기만큼은 늘지 않으므로 늘어난 칸 수로 본다.
        # 진행 중인 유닛을 잃어도 이어서 돌아간다.
        # 돈을 가격보다 적게 남겨 빨간 숫자를 보고, 골라도 시작하지 않는지 본다.
        sid = plain['sunCannon']; test(game, f'money {sid} 100'); row = menu(game, sid, words); game.shot('poor'); check(row is not None, '돈이 모자랄 때 행 없음'); game.click(row['x'], row['y'], wait=4) if row else None
        now = probe(game, sid); check(now['reason'] == 'Money' and float(now['sp']) < 400, f'돈 부족 {now}'); close(game); test(game, f'money {sid} 5000')
        sid = plain['sunArcher']; row = menu(game, sid, words); game.click(row['x'], row['y'], wait=20) if row else check(False, '마지막 행 없음'); test(game, f'hurt {sid} 1'); close(game); game.wait(300); game.shot('end')
    text = (Path(out) / 'stderr.txt').read_text(encoding='utf-8', errors='replace'); problems += [line for line in text.split('\n') if 'xception' in line or '실행 오류' in line][:3]
    return problems + ([f'종료 코드 {game.exit}'] if game.exit else [])


if __name__ == '__main__':
    # 검사를 실행해 문제 목록을 출력하고 그에 따라 종료한다.
    found = main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else 'korean'); print('문제', found); sys.exit(bool(found))
