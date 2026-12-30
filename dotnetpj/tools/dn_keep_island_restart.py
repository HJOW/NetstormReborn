# -*- coding: utf-8 -*-
"""21차 캠페인을 다시 시작할 때 그때의 난이도를 쓰는지 실제 창에서 확인한다. 두 판본을 같은 명령으로 본다.

사용: python -X utf8 dotnetpj/tools/dn_keep_island_restart.py <dn|cp> <새 결과 폴더>. 실행 파일은 EXP_DN_EXE나 EXP_CPP_EXE로 고른다.
  보통으로 1번 스테이지를 시작해 시작 자금과 첫 적의 HP를 읽고, 설정의 난이도를 어려움과 쉬움으로 바꾸며 다시 시작해 견준다.
  전에는 처음 시작할 때의 난이도가 남았다. 2026-12-30 DN 2.514(DN-KYIS-15)·CP1601에서 추가했다.
"""
import sys
from pathlib import Path
from exp_mcp import Game
from dn_ally_ai_run import answer
from dn_keep_island_upgrade import lines, probe, test

# 설정에 적는 난이도 값마다 기대하는 시작 자금과 보통에 대한 적 HP 배율이다(0 보통, 3 어려움, 1 쉬움).
LEVELS = {0: (2000, 1.0), 3: (1500, 1.25), 1: (2500, 0.8)}


def read(game):
    """시작 자금과 첫 웨이브 첫 적의 HP를 읽는다. 적이 가려진 구역에서 나올 때까지 기다린다."""
    game.wait(120); answer(game, 40); test(game, 'look'); money = next(cell for cell in lines(game, 'keep-island')[-1] if cell.startswith('sp='))
    test(game, 'place windBattery 140 200'); sid = int(lines(game, 'keep-place')[-1][1]); game.act(('script-command', 'Tell,Patch1101.KeepIslandNextWave'), wait=5)
    # 20프레임씩 최대 80번 본다. 플레이어의 공격 시설이 없어 HP는 처음 값 그대로다.
    for _ in range(80):
        enemy, hp = probe(game, sid)['enemy'].split(':')
        if enemy != '0': return float(money[3:]), int(hp)
        game.wait(20)
    return float(money[3:]), 0


# 난이도마다 다시 시작한 값을 모아 기대와 견주고 문제를 돌려준다.
def main(which, out):
    found = {}
    with Game(which, out, mission='KeepIsland1', extra=('--fixed-frame-ms', '40')) as game:
        game.wait(80)
        # 첫 판은 보통이고, 그 뒤로는 설정을 바꾼 다음 다시 시작한다.
        for value in LEVELS:
            if value: game.act(('script-command', f'Config,difficulty={value}'), wait=5); game.act(('script-command', 'MissionRestart,0'), wait=60)
            found[value] = read(game); print(value, found[value], flush=True)
    problems = [f'난이도 {value}: {found[value]}' for value, (money, scale) in LEVELS.items() if found[value][0] != money or not found[value][1] or abs(found[value][1] - found[0][1] * scale) > 1]
    text = (Path(out) / 'stderr.txt').read_text(encoding='utf-8', errors='replace'); problems += [line for line in text.split('\n') if 'xception' in line or '실행 오류' in line][:3]
    return problems + ([f'종료 코드 {game.exit}'] if game.exit else [])


if __name__ == '__main__':
    # 검사를 실행해 문제 목록을 출력하고 그에 따라 종료한다.
    result = main(sys.argv[1], sys.argv[2]); print('문제', result); sys.exit(bool(result))
