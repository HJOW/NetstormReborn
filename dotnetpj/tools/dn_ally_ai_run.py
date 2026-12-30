# -*- coding: utf-8 -*-
"""캠페인 1-1~1-5를 검사 전용 아군 AI(--test-ally-ai)로 돌려 자연 승리·완료 저장·다음 미션 이동을 확인한다.

사용: python -X utf8 dotnetpj/tools/dn_ally_ai_run.py <새 결과 폴더> [미션 목록] [최대 프레임=60000] [추가 옵션...]
  미션 목록은 쉼표로 나눈 번호(1,2,5)다. 고정 시각 25ms로 실제 창을 돌리며 초당 약 250프레임이다. 배포본은 EXP_DN_EXE로 고른다.
  저장 파일(options.cfg)이 바뀌면 승패가 난 것이다. 「다음 미션」이 눌려 섬이 바뀌면 승리로 본다.
  이어서 같은 사용자 폴더로 다시 켜 캠페인 메뉴의 완료 표시를 찍는다(menu.png). 최종 판단은 result.png·next.png·menu.png를 눈으로 본다.
  포획·희생·승리를 재현하므로 사용자가 허락한 1-1~1-5에만 쓴다(LEFT_JOBS.dotnetpj.md의 사용자 검사 범위). 2026-12-29 DN 2.501에서 추가하고, 2.502에서 창 처리를 netstorm_dialog·netstorm_dialog_click으로 바꿨다(언어와 무관).
"""
import json, sys, time
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from exp_mcp import Game

# 1-1부터 1-5까지의 미션 파일 이름이다.
MISSIONS = {1: 'TheWarBegins', 2: 'MasterOfWhirligigs', 3: 'SaveTheIsland', 4: 'FragileFortune', 5: 'ThunderingPower'}

# 전투 중 편지 창에서 누르지 않는 단추 이름의 조각이다. 항복이나 임무 포기로 이어진다. 언어와 무관하다.
GIVE_UP = ('Surrender', 'KillSoldier', 'MissionAbort')
# 창을 닫고 전투를 잇는 단추(DoNothing)의 이름이다.
CLOSE = '0x02000089'


def saved(out):
    """격리한 사용자 폴더의 설정 파일 바이트다. 내용은 암호화되어 있어 바뀌었는지만 본다."""
    return b''.join(path.read_bytes() for path in (out / 'user').rglob('options.cfg'))


def look(game):
    """창과 상태를 새 조회 도구로 읽어 (창, 스톰파워, 내 객체의 종류별 개수)를 돌려준다."""
    view = json.loads(game.call('netstorm_view', relation='self', limit=1000)); return json.loads(game.call('netstorm_dialog')), view.get('stormPower'), Counter(item['type'] for item in view['objects'])


def answer(game, wait=5):
    """떠 있는 창을 전투를 잇는 단추로 닫는다. 승패 창이면 누르지 않고 그 섹션 이름(Succeeded, Failed)을 돌려준다."""
    # 브리핑은 여러 장이고 편지는 창이 이어질 수 있어 닫힐 때까지 누른다.
    for _ in range(12):
        dialog = json.loads(game.call('netstorm_dialog'))
        if not dialog['open']: return ''
        if dialog['section'] in ('Succeeded', 'Failed'): return dialog['section']
        buttons = [button for button in dialog['dialogs'][0]['buttons'] if button['enabled'] and not any(word in button['key'] for word in GIVE_UP)]
        if not buttons: return dialog['section'] or '닫을 단추 없음'
        chosen = next((button for button in buttons if button['key'] == CLOSE), buttons[0]); game.call('netstorm_dialog_click', index=chosen['index'], wait_frames=wait)
    return '닫히지 않는 창'


def run(number, out, limit, extra):
    """미션 하나를 승리하거나 limit 프레임이 될 때까지 돌리고 (승리 프레임 또는 None, 종료 코드 둘)을 돌려준다."""
    out = Path(out) / f'1-{number}'; begin = time.time(); won = None; name = MISSIONS[number]
    with Game('dn', out, mission=name, extra=('--test-ally-ai', '--fixed-frame-ms', '25', *extra)) as game:
        game.wait(200); game.shot('00000'); answer(game, 60); game.shot('00260'); before = saved(out); most = 0
        # 500프레임마다 저장 표시를 보고 5,000프레임마다 화면과 상태를 남긴다.
        for frame in range(500, limit + 1, 500):
            game.wait(500); shown = answer(game)  # 적의 편지 창은 단추를 기다린다.
            if shown == 'Succeeded' or saved(out) != before: won = frame; break
            if shown: game.shot('stopped'); print(f'  1-{number} {frame}프레임에 창 {shown}', flush=True); break
            # 전투 중 가장 많았던 내 객체의 수다. 편지 창을 닫는 동작이 승리 창까지 넘겨 이미 다음 미션일 수 있어 끝난 뒤에 세지 않는다(2026-12-29 2.508에서 고침).
            if frame % 1000 == 0: _, sp, count = look(game); most = max(most, sum(count.values()))
            if frame % 5000 == 0: print(f'  1-{number} {frame} SP {sp} 객체 {sum(count.values())} ({time.time() - begin:.0f}초)', flush=True); game.shot(f'{frame:05}')
        game.wait(200); game.shot('result')
        if won:
            # 승리 창은 두 장이다(보고 → 편지). 마지막 장의 「다음 미션」까지 누른다. 지었던 객체가 사라지면 다음 미션으로 넘어간 것이다.
            for _ in range(4):
                dialog = json.loads(game.call('netstorm_dialog'))
                if not dialog['open'] or dialog['section'] in ('A.', 'A1.'): break
                buttons = [button for button in dialog['dialogs'][0]['buttons'] if not any(word in button['key'] for word in GIVE_UP) and button['kind'] == 'button']; game.call('netstorm_dialog_click', index=buttons[-1]['index'], wait_frames=200)
            game.wait(200); game.shot('next')
            if sum(look(game)[2].values()) >= most / 2: won = None
    with Game('dn', out, extra=('--fixed-frame-ms', '25')) as again:
        again.wait(500); again.click(380, 319, 60); again.click(500, 387, 60); again.shot('menu')  # 주 메뉴의 「캠페인」과 「자유를 위한 투쟁」이다.
    return won, game.exit, again.exit


if __name__ == '__main__':
    # 실행할 미션 번호 목록과 실패 수의 초기값이다.
    numbers = [int(value) for value in (sys.argv[2] if len(sys.argv) > 2 else '1,2,3,4,5').split(',')]; failed = 0
    # 고른 미션을 차례로 돌린다.
    for number in numbers:
        # 미션 한 개를 실행해 승리 프레임과 종료 코드를 받고 실패를 센다.
        won, code, again = run(number, sys.argv[1], int(sys.argv[3]) if len(sys.argv) > 3 else 60000, sys.argv[4:]); failed += not won or code != 0 or again != 0
        print(f'1-{number} {MISSIONS[number]}:', f'{won}프레임에 승리' if won else '승리하지 못함', '종료 코드', code, again, flush=True)
    sys.exit(failed != 0)
