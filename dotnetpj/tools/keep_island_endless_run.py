# -*- coding: utf-8 -*-
"""21차 캠페인의 무한 모드, 패배 연출, 승패 창의 실적을 dotnetpj나 cpppj의 실제 창에서 본다.

사용: python -X utf8 dotnetpj/tools/keep_island_endless_run.py 결과폴더 [--which dn|cpp] [--lang korean] [--waves 42] [--real]
--real은 고정 프레임 없이 일반 실행처럼 실제 시계로 돌린다.
메뉴의 실제 단추로 캠페인 → Twisted Tide → 일곱째 스테이지에 들어가고, 적은 검사 전용 test-keep-island 명령으로 지운다. 균형을 확인하는 도구가 아니다.
신전을 무너뜨린 뒤 안내가 열릴 때까지의 시간, 안내의 글, 다시 켰을 때의 최고 웨이브를 확인하고 화면을 남긴다. 사용자 폴더는 결과 폴더로 격리한다.
2027-01-01 DN 2.524·CP1612(DN-KYIS-18·19, CP-KYIS-8·9)에서 추가했다.
"""
import argparse, json, re, sys
from pathlib import Path

import exp_mcp

ROOT = Path(__file__).resolve().parents[2]  # 저장소 루트다.
FRAME = 50  # 고정 프레임의 밀리초다.


def texts(language):
    """목록 대본의 문구를 키로 읽는다. 게임이 쓰는 공통 자료 그대로다."""
    script = (ROOT / f'assets/keep-your-island/{language}/KeepIsland.{language}').read_text(encoding='utf-8-sig')
    return dict(re.findall(r'^(\w+) = "(.*)"$', script, re.M))


def dialog(game):
    """떠 있는 맨 위 안내 창이다. 없으면 None이다."""
    windows = json.loads(game.call('netstorm_dialog'))['dialogs']
    return windows[0] if windows else None


def items(game):
    """떠 있는 창의 단추와 행, 창이 없으면 메인 메뉴의 단추다."""
    window = dialog(game)
    return window['buttons'] if window else [item for menu in json.loads(game.call('netstorm_view')).get('menus') or [] for item in menu['items']]


def press(game, label, frames=12):
    """단추나 목록 행을 글자로 찾아 누른다. 앞부분만 맞아도 된다."""
    for _ in range(60):
        found = next((item for item in items(game) if item['label'].strip().startswith(label) and item['enabled']), None)
        if found:
            return game.click(found['x'], found['y'], wait=frames)
        game.wait(5)
    raise RuntimeError(f'단추 없음: {label} / {[item["label"] for item in items(game)]}')


def seconds_now(game):
    """현재 게임 시각(초)이다. 조회하는 동안에도 게임이 돌기 때문에 프레임 수를 세지 않고 이 값으로 잰다."""
    return json.loads(game.call('netstorm_view', limit=1))['gameSeconds']


def status(game):
    """검사 명령이 마지막으로 적은 상태를 이름별 값으로 돌려준다."""
    row = [line for line in (game.out / 'stderr.txt').read_text(encoding='utf-8', errors='replace').split('\n') if line.startswith('keep-island\t')][-1].strip().split('\t')
    return {'phase': row[1], 'wave': row[2], **dict(item.split('=', 1) for item in row[3:])}


def command(game, word, frames=2):
    """검사 명령 하나를 보내고 상태를 읽는다."""
    game.act(('script-command', 'test-keep-island,' + word), wait=frames)
    return status(game)


def open_list(game, words, campaign):
    """메인 메뉴에서 스테이지 목록까지 연다."""
    press(game, campaign, 20)
    press(game, words['title'], 20)


def run(args):
    """확인을 모두 하고 실패 목록을 돌려준다."""
    words, out, failures = texts(args.lang), Path(args.out), []
    if out.exists(): raise SystemExit(f'새 결과 폴더가 필요합니다(앞 실행의 기록이 남아 있습니다): {out}')
    campaign = {'korean': '캠페인', 'english': 'Campaign'}[args.lang]

    def check(name, passed):
        """확인 하나의 결과를 적는다."""
        print('통과' if passed else '실패', args.which, name, flush=True)
        if not passed:
            failures.append(name)

    extra = () if args.real else ('--fixed-frame-ms', str(FRAME))
    with exp_mcp.Game(args.which, out, lang=args.lang, size=(1280, 720), extra=extra) as game:
        game.wait(80); open_list(game, words, campaign); game.shot('locked')
        row = next((item for item in dialog(game)['buttons'] if item['label'].strip() == words['textEndless']), None)
        check('1스테이지를 깨기 전에는 보이지만 고를 수 없다', row is not None and not row['enabled'])
        game.act(('script-command', 'Config,DoneKeepIsland1=1'), wait=10); press(game, {'korean': '뒤로', 'english': 'Back'}[args.lang], 20); press(game, words['title'], 20); game.shot('open'); press(game, words['textEndless'], 60)
        for _ in range(60):  # 미션이 적재되어 첫 안내가 뜰 때까지 기다린다.
            window = dialog(game)
            if window and len(window['buttons']) == 1 and window['text'] and words['title'] not in window['text']: break
            game.wait(10)
        game.shot('briefing'); press(game, dialog(game)['buttons'][0]['label'], 20); game.shot('start')
        state = command(game, 'look'); check('무한 모드로 시작한다', state['wave'] == '1/0' and state['sp'].split('.')[0] == '2000')
        free = {}
        for wave in range(1, args.waves + 1):  # 웨이브마다 적을 모두 지운다.
            game.act(('script-command', 'Tell,Patch1101.KeepIslandNextWave'), wait=2); command(game, 'clear'); game.wait(2)
            if wave in (20, args.waves): game.wait(100); free[wave] = int(command(game, 'look')['sid'])  # 폭발이 사라진 뒤의 빈 객체 번호 수다.
        if len(free) == 2: check(f'웨이브가 쌓여도 객체가 남지 않는다(빈 번호 {free})', free[args.waves] + 30 >= free[20])
        game.act(('script-command', 'Tell,Patch1101.KeepIslandNextWave'), wait=2); game.wait(160); game.shot('wave'); state = command(game, 'look')
        check(f'{args.waves + 1}번째 웨이브가 이어진다', state['phase'] == 'Wave' and state['wave'] == f'{args.waves + 1}/0' and state['best'] == str(args.waves + 1))
        begin = seconds_now(game); money = command(game, 'defeat', 1)['money']; shown = False; check('신전이 무너진 순간의 금액을 적는다', money not in ('', '0'))
        while not dialog(game) and seconds_now(game) < begin + 12:  # 안내가 뜰 때까지 진행한다.
            game.wait(1)
            if not shown and seconds_now(game) > begin + 0.9: game.shot('falling'); shown = True
        seconds = seconds_now(game) - begin; game.wait(5); game.shot('failed'); window = dialog(game)
        check(f'유닛이 부서진 뒤 안내가 뜬다({seconds:.1f}초)', window is not None and 1.5 <= seconds <= 6)
        for key, value in (('textMoney', money), ('textReached', args.waves + 1), ('textBest', args.waves + 1)):
            check(f'안내에 {key}', words[key].replace('%1', str(value)) in window['text'])
        # 다시 시작한 뒤, 이번에는 연출이 끝나기 전에 1스테이지로 옮겨 간다. 앞 판의 연출과 안내가 따라오면 안 된다.
        press(game, window['buttons'][0]['label'], 20); press(game, dialog(game)['buttons'][-1]['label'], 80); press(game, dialog(game)['buttons'][0]['label'], 10); state = command(game, 'look'); check('다시 시작하면 첫 웨이브다', state['wave'] == '1/0' and state['phase'] == 'Countdown' and state['money'] == '')
        command(game, 'defeat', 4); game.act(('script-command', 'MissionBegin,KeepIsland1'), wait=80); window = dialog(game)
        if window: press(game, window['buttons'][0]['label'], 20)
        begin = seconds_now(game)
        while seconds_now(game) < begin + 9: game.wait(20)  # 연출의 한도인 8초를 넘긴다.
        state = command(game, 'look'); game.shot('moved'); check('연출 도중에 다른 스테이지로 옮겨도 이어지지 않는다', state['wave'] == '1/10' and state['phase'] == 'Countdown' and int(state['temple']) > 0 and not dialog(game))
    check('정상 종료', game.exit == 0)
    with exp_mcp.Game(args.which, out, lang=args.lang, size=(1280, 720), extra=extra) as game:
        game.wait(80); open_list(game, words, campaign); game.shot('best'); label = words['textEndlessBest'].replace('%1', str(args.waves + 1))
        check('다시 켜도 최고 웨이브가 남는다', any(item['label'].strip() == label for item in dialog(game)['buttons']))
    check('다시 정상 종료', game.exit == 0)
    return failures


if __name__ == '__main__':
    parser = argparse.ArgumentParser(); parser.add_argument('out'); parser.add_argument('--which', default='dn', choices=('dn', 'cpp')); parser.add_argument('--lang', default='korean', choices=('korean', 'english')); parser.add_argument('--waves', type=int, default=42); parser.add_argument('--real', action='store_true')
    sys.stdout.reconfigure(encoding='utf-8'); raise SystemExit(bool(run(parser.parse_args())))
