# -*- coding: utf-8 -*-
"""21차 캠페인의 여섯 스테이지를 실제 창에서 빠르게 끝까지 돌려 웨이브 진행과 승패를 확인한다.

사용: python dotnetpj/tools/dn_keep_island_run.py 결과폴더 [--lose] [--lang korean] [--stages 1,2] [--frame-ms 100]
고정 시각(--fixed-frame-ms)으로 돌리고 MCP 입력을 쓴다. 가려진 구역을 벗어난 적은 검사 전용 test-keep-island 명령이 전투 피해로 없앤다.
--lose는 적을 그대로 두어 신전이 무너지는 쪽을 본다. 균형을 확인하는 도구가 아니다.
승패를 재현하므로 사용자가 요청할 때만 쓴다(LEFT_JOBS.dotnetpj.md의 사용자 검사 범위). 2026-12-29 DN 2.495(DN-KYIS-06)에서 추가했다.
"""
import argparse, shutil, sys, time
from pathlib import Path
from exp_mcp import Game

# 스테이지마다 기대하는 처치 수(적 전체 수)다. webpj 검사와 같은 값이다.
KILLS = {1: 285, 2: 747, 3: 1728, 4: 1290, 5: 501, 6: 2322}


def status(out):
    """표준 오류에 마지막으로 적힌 상태 줄을 칸으로 나눠 돌려준다."""
    rows = [line for line in (out / 'stderr.txt').read_text(encoding='utf-8', errors='replace').split('\n') if line.startswith('keep-island\t')]
    return rows[-1].strip().split('\t')[1:] if rows else ['없음']


def run(stage, args):
    """스테이지 하나를 끝까지 돌리고 (통과, 마지막 상태, 걸린 초)를 돌려준다."""
    out = Path(args.out) / f'stage{stage}'; shutil.rmtree(out, ignore_errors=True); begin = time.time()
    want = 'Lost' if args.lose else 'Won'
    with Game('dn', out, mission=f'KeepIsland{stage}', lang=args.lang, size=(1280, 720), extra=('--fixed-frame-ms', str(args.frame_ms))) as game:
        game.wait(200); game.shot('briefing'); game.act(('key', 'enter'), wait=20); game.act(('click-if', args.button), wait=20); game.shot('begin')
        last, shots = None, 0
        # 승패가 날 때까지 카운트다운을 건너뛰고 적을 없앤다(지는 쪽은 그대로 둔다).
        for turn in range(4000):
            game.act(('script-command', 'Tell,Patch1101.KeepIslandNextWave'), ('script-command', 'test-keep-island,' + ('look' if args.lose else 'kill')), wait=5)
            state = status(out)
            if state[0] in ('Won', 'Lost', '없음'): break
            if state[1] != last: last = state[1]; shots += 1
            if turn % 40 == 20 and turn < 400: game.shot(f'turn{turn:04}')
        game.wait(60); game.shot('result')
    text = (out / 'stderr.txt').read_text(encoding='utf-8', errors='replace')
    good = state[0] == want and game.exit == 0 and (args.lose or f'kills={KILLS[stage]}' in state)
    return good, state, round(time.time() - begin), [line for line in text.split('\n') if 'xception' in line or '실행 오류' in line][:3]


# 출력 폴더와 패배 확인 여부, 언어, 스테이지, 프레임 시간을 받는 인자 해석기이다.
parser = argparse.ArgumentParser(); parser.add_argument('out'); parser.add_argument('--lose', action='store_true'); parser.add_argument('--lang', default='korean')
parser.add_argument('--button', default='미션 시작'); parser.add_argument('--stages', default='1,2,3,4,5,6'); parser.add_argument('--frame-ms', type=int, default=100)
# 인자를 해석하고 실패 수를 0으로 두며 출력을 UTF-8로 바꾼다.
args = parser.parse_args(); failed = 0; sys.stdout.reconfigure(encoding='utf-8')
# 고른 스테이지를 차례로 돌린다.
for number in map(int, args.stages.split(',')):
    # 스테이지 하나를 실행해 통과 여부와 상태, 걸린 시간, 오류를 받고 실패를 센다.
    good, state, seconds, errors = run(number, args); failed += not good
    print(f'{"통과" if good else "실패"} KeepIsland{number} {" ".join(state)} ({seconds}초) {errors or ""}', flush=True)
raise SystemExit(failed != 0)
