# -*- coding: utf-8 -*-
"""적 사제를 든 내 운반체를 고른 뒤 제단을 눌러, 사람의 희생 명령이 오류 없이 처리되는지 확인한다(R6-02).

사용: python -X utf8 dotnetpj/tools/dn_captive_altar_click.py <새 결과 폴더> [최대 프레임=60000]. 배포본은 EXP_DN_EXE로 고른다.
  1-1을 검사 전용 아군 AI로 돌려 포획을 기다린다. 포획한 운반체와 제단이 함께 보이면 실제 입력과 같은 클릭으로 운반체를 고르고 제단을 누른다.
  포획·희생을 재현하므로 사용자가 허락한 1-1에만 쓴다. 2026-12-29 DN 2.508에서 추가했다.
"""
import json, sys
from pathlib import Path
from exp_mcp import Game
from dn_ally_ai_run import answer

ALTARS = ('dais', 'altar')  # 제단 받침과 제단의 유닛 이름이다.


# 게임의 현재 화면 객체 정보를 MCP로 받아 JSON으로 돌려주는 함수이다.
def view(game, **args): return json.loads(game.call('netstorm_view', limit=1000, **args))


def center(game, x, y):
    """미니맵을 눌러 지도 칸 (x, y)를 화면 가운데로 옮긴다. 1024×768 창의 왼쪽 아래 80×78픽셀이 256칸 지도다."""
    game.click(max(2, min(77, round(x * 80 / 256))), max(692, min(765, 690 + round(y * 78 / 256))), wait=4); game.pointer(560, 380, wait=2)


# 아군 AI로 미션을 진행하며 잡은 사제의 제단 희생 명령을 시험하고 문제 목록을 돌려준다.
def main(out, limit):
    problems, clicks, frame, ready = [], [], 0, False
    with Game('dn', out, mission='TheWarBegins', lang='korean', extra=('--test-ally-ai', '--fixed-frame-ms', '25')) as game:
        game.wait(200); answer(game, 60)
        while frame < limit:
            # 제단이 완성될 무렵에는 사제를 넘기기 전의 짧은 순간을 놓치지 않게 촘촘히 본다.
            step = 8 if ready else 40; game.wait(step); frame += step; shown = answer(game)
            if shown: print(frame, '창', shown, flush=True); break
            mine = view(game, relation='self')['objects']; altars = [item for item in mine if item['type'] in ALTARS]
            holders = [item for item in mine if 'priest' in item.get('carrying', '').lower()]
            if altars and not ready: ready = True; print(frame, '제단을 짓기 시작함', flush=True)
            if clicks:
                # 누른 운반체가 제단까지 가는지 위치로 따라가고, 짐이 없어지면 그 뒤를 찍는다. 미니맵을 다시 누르면 화면이 제단에서 벗어나므로 카메라는 그대로 둔다.
                carrier = next((item for item in mine if item['sid'] == target[0]), None); place = target[1]
                if not carrier or not carrier.get('carrying') or frame % 80 == 0: print(frame, '운반체', (round(carrier['cellX'], 1), round(carrier['cellY'], 1), carrier.get('carrying', '')) if carrier else '없음', '제단', place, flush=True)
                if carrier and carrier.get('carrying'): continue
                # 넘긴 직후부터 의식이 진행되는 동안을 네 번 찍는다.
                for wait in (4, 100, 300, 900): game.wait(wait); shown = answer(game); game.shot(f'after-{wait:03}'); print('넘긴 뒤', wait, '창', shown, flush=True)
                break
            # 짓는 중인 제단은 추가 상태의 첫 비트가 켜져 있다. 완성된 것만 누른다.
            slots = game.state()[1] if holders and altars else {}; altars = [item for item in altars if item['type'] == 'dais' and not slots[item['sid']][40] & 1]
            if not holders or not altars: continue
            holder, altar = holders[0], altars[0]; center(game, (holder['cellX'] + altar['cellX']) / 2, (holder['cellY'] + altar['cellY']) / 2)
            now = {item['sid']: item for item in view(game, relation='self')['objects']}; holder, altar = now.get(holder['sid']), now.get(altar['sid'])
            if not holder or not altar or 'x' not in holder or 'x' not in altar: continue
            # 운반체를 고르고 제단을 누른다. 사람의 왼쪽 클릭과 같은 입력이다.
            game.shot(f'{len(clicks)}-before'); game.click(holder['x'], holder['y'], wait=3); game.shot(f'{len(clicks)}-selected'); game.click(altar['x'], altar['y'], wait=6); game.shot(f'{len(clicks)}-ordered')
            target = (holder['sid'], (round(altar['cellX'], 1), round(altar['cellY'], 1))); clicks.append((frame, holder['type'], holder['carrying'], altar['type'], round(abs(holder['cellX'] - altar['cellX']) + abs(holder['cellY'] - altar['cellY'])))); print('누름', clicks[-1], flush=True)
        if not clicks: problems.append('적 사제를 든 운반체와 완성된 제단이 함께 보인 때가 없음')
    text = (Path(out) / 'stderr.txt').read_text(encoding='utf-8', errors='replace'); problems += [line for line in text.split('\n') if 'xception' in line or '실행 오류' in line][:3]
    return problems + ([f'종료 코드 {game.exit}'] if game.exit else [])


if __name__ == '__main__':
    # 검사를 실행해 문제를 출력하고 있으면 실패 코드로 끝낸다.
    found = main(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 60000); print('문제', found); sys.exit(bool(found))
