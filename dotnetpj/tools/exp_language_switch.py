# -*- coding: utf-8 -*-
"""미션 목록을 영어로 연 뒤 옵션에서 한국어로 바꾸고 같은 목록을 다시 여는 확인 도구다.

사용: python -X utf8 dotnetpj/tools/exp_language_switch.py <결과폴더>
1.png(영어 목록)·2.png(언어 메뉴)·3.png(바꾼 직후)·4.png(다시 연 목록)를 남기고 종료 코드를 찍는다. 창 크기는 1024x768이다.
언어를 바꾸면 게임이 종료되던 결함을 확인하려고 2026-12-27 DN 2.485(DN-EXP-H-05)에서 추가했다.
"""
import sys
from exp_mcp import Game


def main():
    """목록 열기 → 언어 변경 → 다시 열기를 차례로 한다."""
    with Game('dn', sys.argv[1], lang='english') as game:
        game.wait(60)
        game.act(('click-if', 'Campaign'), wait=20); game.click(487, 355, wait=30); game.shot('1')
        game.act(('esc', ''), wait=20); game.act(('esc', ''), wait=20)
        game.act(('click-if', 'Options'), wait=20); game.click(630, 354, wait=30); game.shot('2')
        game.click(790, 370, wait=40); game.shot('3')
        game.act(('esc', ''), wait=20); game.click(394, 320, wait=30); game.click(487, 355, wait=30); game.shot('4')
    print('종료 코드', game.exit)


if __name__ == '__main__': main()
