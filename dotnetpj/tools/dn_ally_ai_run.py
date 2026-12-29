# -*- coding: utf-8 -*-
"""캠페인 1-1~1-5를 검사 전용 아군 AI(--test-ally-ai)로 돌려 자연 승리·완료 저장·다음 미션 이동을 확인한다.

사용: python -X utf8 dotnetpj/tools/dn_ally_ai_run.py <새 결과 폴더> [미션 목록] [최대 프레임=60000] [추가 옵션...]
  미션 목록은 쉼표로 나눈 번호(1,2,5)다. 고정 시각 25ms로 실제 창을 돌리며 초당 약 250프레임이다. 배포본은 EXP_DN_EXE로 고른다.
  저장 파일(options.cfg)이 바뀌면 승패가 난 것이다. 「다음 미션」이 눌려 섬이 바뀌면 승리로 본다.
  이어서 같은 사용자 폴더로 다시 켜 캠페인 메뉴의 완료 표시를 찍는다(menu.png). 최종 판단은 result.png·next.png·menu.png를 눈으로 본다.
  포획·희생·승리를 재현하므로 사용자가 허락한 1-1~1-5에만 쓴다(LEFT_JOBS.dotnetpj.md의 사용자 검사 범위). 2026-12-29 DN 2.501에서 추가했다.
"""
import sys, time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from exp_first_mission import Play
from exp_mcp import Game

# 1-1부터 1-5까지의 미션 파일 이름이다.
MISSIONS = {1: 'TheWarBegins', 2: 'MasterOfWhirligigs', 3: 'SaveTheIsland', 4: 'FragileFortune', 5: 'ThunderingPower'}

# 전투 중 편지·안내 창에서 전투를 이어 가는 단추다. 승패 창의 단추는 넣지 않는다.
KEEP_GOING = ('계속 싸운다', '계속 싸운다!', '지옥에나 가라', '무시', '싸운다')


def saved(out):
    """격리한 사용자 폴더의 설정 파일 바이트다. 내용은 암호화되어 있어 바뀌었는지만 본다."""
    return b''.join(path.read_bytes() for path in (out / 'user').rglob('options.cfg'))


def run(number, out, limit, extra):
    """미션 하나를 승리하거나 limit 프레임이 될 때까지 돌리고 (승리 프레임 또는 None, 종료 코드 둘)을 돌려준다."""
    out = Path(out) / f'1-{number}'; begin = time.time(); won = None; name = MISSIONS[number]
    with Game('dn', out, mission=name, extra=('--test-ally-ai', '--fixed-frame-ms', '25', *extra)) as game:
        game.wait(200); game.shot('00000'); game.act(('click-if', '다음'), wait=60); game.act(('click-if', '미션 시작'), wait=60); game.shot('00260'); play = Play(game); before = saved(out); held, still = None, 0
        # 500프레임마다 저장 표시를 보고 5,000프레임마다 화면과 상태를 남긴다.
        for frame in range(500, limit + 1, 500):
            game.wait(500); game.act(*(('click-if', label) for label in KEEP_GOING), wait=1)  # 적의 편지 창은 게임을 멈추고 단추를 기다린다.
            if saved(out) != before: won = frame; break
            # 같은 상태가 1,500프레임 이어지면 창이 떠 멈춘 것이다. 패배 창의 「계속」을 눌러 「다시 하기」 창까지 본다.
            now = play.look(); still = still + 1 if now == held else 0; held = now
            if still == 3: game.shot('stopped'); game.act(('click-if', '계속'), wait=60); game.shot('after'); print(f'  1-{number} {frame}프레임에 멈춤(패배 창이면 정상, stopped.png·after.png 확인)', flush=True); break
            if frame % 5000 == 0: sp, count = play.look(); print(f'  1-{number} {frame} SP {sp} 객체 {sum(count.values())} ({time.time() - begin:.0f}초)', flush=True); game.shot(f'{frame:05}')
        game.wait(200); game.shot('result')
        if won:
            # 승리 창에만 있는 단추다. 지었던 객체가 사라지고 새 섬이 나오면 다음 미션으로 넘어간 것이다.
            count = sum(play.look()[1].values()); game.act(('click-if', '다음 미션'), wait=400); game.shot('next')
            if sum(play.look()[1].values()) >= count / 2: won = None
    with Game('dn', out, extra=('--fixed-frame-ms', '25')) as again:
        again.wait(500); again.click(380, 319, 60); again.click(500, 387, 60); again.shot('menu')  # 주 메뉴의 「캠페인」과 「자유를 위한 투쟁」이다.
    return won, game.exit, again.exit


if __name__ == '__main__':
    numbers = [int(value) for value in (sys.argv[2] if len(sys.argv) > 2 else '1,2,3,4,5').split(',')]; failed = 0
    # 고른 미션을 차례로 돌린다.
    for number in numbers:
        won, code, again = run(number, sys.argv[1], int(sys.argv[3]) if len(sys.argv) > 3 else 60000, sys.argv[4:]); failed += not won or code != 0 or again != 0
        print(f'1-{number} {MISSIONS[number]}:', f'{won}프레임에 승리' if won else '승리하지 못함', '종료 코드', code, again, flush=True)
    sys.exit(failed != 0)
