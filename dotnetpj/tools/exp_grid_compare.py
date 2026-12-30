# -*- coding: utf-8 -*-
"""전체화면에서 덱의 유닛을 막힌 자리에 올려 거부 격자(체크무늬)를 두 판본에서 비교한다.

사용: python -X utf8 dotnetpj/tools/exp_grid_compare.py <결과 폴더> [dn,cp]
  Beginning 미션에서 덱의 유닛을 집고 여러 자리에 올린 화면을 저장한다. 다리 조각은 판본마다 무작위라 두 판본에 같이 있는 유닛을 쓴다.
  2026-12-27 DN 2.485(DN-EXP-H-03)에서 추가했다.
"""
import sys, time
from exp_mcp import Game
from exp_real_input import Window, key, tap

# 조각을 올려 볼 화면 좌표다. 섬 위·섬 가장자리·건물 위·하늘을 고루 고른다.
SPOTS = [(300, 300), (450, 400), (600, 380), (700, 500), (850, 300), (500, 650)]


# 전체화면에서 덱 유닛을 막힌 자리에 올린 화면을 판본별로 찍는 함수이다.
def main():
    # 판본마다 편집기에서 지도를 열어 시험한다.
    for which in (sys.argv[2] if len(sys.argv) > 2 else 'dn,cp').split(','):
        with Game(which, f'{sys.argv[1]}/{which}', mission='Beginning') as g:
            g.wait(250); Window(g.process.pid).front()
            # 두 판본에 공통인 전체화면 전환 키다. cpppj에는 --fullscreen 옵션이 없다.
            key(0x12); tap(0x0d); key(0x12, False); time.sleep(2); g.wait(60); g.shot('start')
            g.click(662, 471, wait=60); g.wait(60); g.click(553, 442, wait=60) # 시작 창과 이어지는 안내 창을 닫는다.
            g.click(42, 181, wait=30); g.shot('taken')
            # 정해 둔 자리마다 커서를 올리고 화면을 저장한다.
            for index, (x, y) in enumerate(SPOTS): g.pointer(x, y); g.wait(10); g.shot(f'spot{index}')


if __name__ == '__main__': main()
