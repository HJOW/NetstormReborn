# -*- coding: utf-8 -*-
"""21차 캠페인 "Twisted Tide"를 cpppj의 실제 창에서 확인한다.

사용: python -X utf8 cpppj/tools/cpp_keep_island_run.py 결과폴더 [--mode win|lose|upgrade] [--stages 1,2] [--lang korean] [--jobs 2] [--frame-ms 100]
  win은 가려진 구역을 벗어난 적을 검사 명령으로 없애며 마지막 웨이브까지 돌려 승리와 처치 수를, lose는 적을 그대로 두어 패배를 확인한다.
  upgrade는 dotnetpj/tools/dn_keep_island_upgrade.py의 확인을 같은 순서로 cpppj에서 한다. 균형을 확인하는 도구가 아니다.
  실행 파일은 EXP_CPP_EXE, 게임 자료는 EXP_CPP_GAME으로 바꾼다. 사용자 폴더는 결과 폴더로 격리한다. 2026-12-30 CP1595에서 추가했다.
"""
import argparse, shutil, sys, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / 'dotnetpj/tools'))
import exp_mcp
from dn_ally_ai_run import answer

KILLS = {1: 285, 2: 747, 3: 1728, 4: 1290, 5: 501, 6: 2322}  # 스테이지마다의 적 전체 수다. 다른 판본과 같다.


def status(out):
    """표준 오류에 마지막으로 적힌 진행 상태를 칸으로 나눠 돌려준다."""
    rows = [line for line in (out / 'stderr.txt').read_text(encoding='utf-8', errors='replace').split('\n') if line.startswith('keep-island\t')]
    return rows[-1].strip().split('\t')[1:] if rows else ['없음', '']


def run(stage, args):
    """스테이지 하나를 승패가 날 때까지 돌리고 (통과, 상태, 초, 오류 줄)을 돌려준다."""
    out = Path(args.out).resolve() / f'{args.mode}{stage}'; shutil.rmtree(out, ignore_errors=True); begin = time.time(); lose = args.mode == 'lose'; free = []
    with exp_mcp.Game('cpp', out, mission=f'KeepIsland{stage}', lang=args.lang, size=(1280, 720), extra=('--fixed-frame-ms', str(args.frame_ms))) as game:
        game.wait(60); game.shot('briefing'); answer(game, 10); game.shot('begin'); state = ['없음', '']
        # 승패가 날 때까지 카운트다운을 건너뛰고 적을 없앤다(지는 쪽은 그대로 둔다).
        for turn in range(6000):
            game.act(('script-command', 'Tell,Patch1101.KeepIslandNextWave'), ('script-command', 'test-keep-island,' + ('look' if lose else 'kill')), wait=5)
            state = status(out); free.append(next((int(item[4:]) for item in state if item.startswith('sid=')), 0))
            if state[0] in ('Won', 'Lost', '없음'): break
            if turn in (30, 90, 200): game.shot(f'turn{turn:04}')
        game.wait(70); game.shot('result')  # 패배는 남은 유닛이 부서진 뒤에 안내가 뜬다. 2027-01-01 CP1612
    text = (out / 'stderr.txt').read_text(encoding='utf-8', errors='replace')
    good = state[0] == ('Lost' if lose else 'Won') and game.exit == 0 and (lose or f'kills={KILLS[stage]}' in state)
    return good, state, round(time.time() - begin), f'남은 SID 시작 {free[0]} 최소 {min(free)} 끝 {free[-1]}', [line for line in text.split('\n') if 'error' in line.lower() or '오류' in line][:3]


def upgrade(args):
    """dotnetpj의 업그레이드 확인을 같은 순서로 cpppj에서 돌린다."""
    import dn_keep_island_upgrade as tool
    original = exp_mcp.Game; tool.Game = lambda _which, *rest, **named: original('cpp', *rest, size=(1280, 960), **named)  # 시작 카메라가 신전 가운데라 아래쪽 유닛까지 보이게 화면을 넓힌다.
    out = Path(args.out).resolve() / 'upgrade'; shutil.rmtree(out, ignore_errors=True)
    problems = tool.main(str(out), args.lang); print('업그레이드 문제', problems, flush=True); return not problems


if __name__ == '__main__':
    # 출력 폴더, 확인 방식(승리·패배·업그레이드), 대상 스테이지 등 실행 인수를 정의하는 해석기다.
    parser = argparse.ArgumentParser(); parser.add_argument('out'); parser.add_argument('--mode', default='win', choices=('win', 'lose', 'upgrade')); parser.add_argument('--stages', default='1,2,3,4,5,6')
    parser.add_argument('--lang', default='korean'); parser.add_argument('--jobs', type=int, default=2); parser.add_argument('--frame-ms', type=int, default=100)
    # 명령줄에서 해석한 실행 인수다.
    options = parser.parse_args(); sys.stdout.reconfigure(encoding='utf-8')
    if options.mode == 'upgrade': raise SystemExit(not upgrade(options))
    # 확인할 스테이지 번호 목록과 실패한 스테이지 수다.
    numbers = [int(item) for item in options.stages.split(',')]; failed = 0
    # 게임을 셋 이상 한꺼번에 열면 색 캐시 파일을 두고 부딪칠 수 있어 기본은 두 개씩이다.
    with ThreadPoolExecutor(options.jobs) as pool:
        # 스테이지들을 병렬로 실행하며 결과를 한 줄씩 출력하고 실패 수를 센다.
        for number, (good, state, seconds, free, errors) in zip(numbers, pool.map(lambda item: run(item, options), numbers)):
            failed += not good; print(f'{"통과" if good else "실패"} KeepIsland{number} {" ".join(state)} ({seconds}초) {free} {errors or ""}', flush=True)
    raise SystemExit(failed != 0)
