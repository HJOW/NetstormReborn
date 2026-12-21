#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리된 튜토리얼 5에서 두 제품 유닛의 생산 자금 경계를 확인한다."""
import argparse
import json
import os
import subprocess
from pathlib import Path

from cpp_deck_reactivation_smoke import protection
from cpp_world_smoke import states

# 실행 파일·보호된 재생 계획과 검사 산출물의 기준 경로다.
ROOT = Path(__file__).resolve().parents[1]
PLAN = ROOT / 'cpppj/tests/fixtures/tutorial-five-production-ui-input.tsv'
EXE = ROOT / 'cpppj/build/bin/Release/Netstorm.exe'


def run_case(directory, amount, thrower, executable, game):
    """실제 UI로 생산을 요청하고 전후 잔액과 부족 안내를 관측한다."""
    directory.mkdir(parents=True)
    steps = []
    # 기존 계획에서 검증하려는 제품을 배치할 때까지만 재생한다.
    for line in PLAN.read_text(encoding='utf-8').splitlines():
        if not line or line.startswith('#'):
            continue
        frame, operation, argument = line.split('\t')
        if int(frame) > (1050 if thrower else 140):
            break
        if operation == 'snapshot':
            continue
        if not thrower and argument.startswith('placement-near:'):
            operation = 'click-if'  # 자금이 부족하면 배치할 커서가 없는 것이 정상이다.
        steps.append((int(frame), operation, argument))
    if thrower:
        steps.extend([(1060, 'report', 'beforeCost'), (1070, 'click', 'production:71'),
                      (1075, 'report', 'afterPick'), (1080, 'click-if', 'placement-near:130,94'),
                      (1090, 'report', 'afterCost')])
    else:
        steps.extend([(20, 'report', 'beforeCost'), (115, 'report', 'afterPick'), (140, 'report', 'afterCost')])
    steps.sort(key=lambda item: item[0])
    script = directory / 'steps.tsv'
    script.write_text(''.join(f'{frame}\t{operation}\t{argument}\n' for frame, operation, argument in steps), encoding='utf-8')
    env = os.environ.copy()
    env['NETSTORM_USER_DATA'] = str(directory / 'user-data')
    env['PYTHONDONTWRITEBYTECODE'] = '1'
    command = [str(executable), '--run', str(game), '--mission', 'tutorial5', '--window', '--mute-audio',
               '--fixed-frame-ms', '25', '--frames', '1110' if thrower else '160', '--test-start-sp', str(amount),
               '--set', 'SCREENW=1024;SCREENH=768;maxFPS=60;autoDemo=0;tellTips=0;intro=1;welcomeGiven=1;currentLanguage=english',
               '--ui-script', str(script), '--ui-report', str(directory / 'report.tsv')]
    run = subprocess.run(command, cwd=ROOT, env=env, capture_output=True, timeout=120)
    (directory / 'stdout.log').write_bytes(run.stdout)
    (directory / 'stderr.log').write_bytes(run.stderr)
    if run.returncode:
        raise RuntimeError(f'게임 종료 코드 {run.returncode}: {directory}')
    observed = states(directory / 'report.tsv')
    before = float(observed['beforeCost']['raw_sp'][1])
    after = float(observed['afterCost']['raw_sp'][1])
    hint = 'Not enough Storm Power' in (directory / 'report.tsv').read_text(encoding='utf-8')
    cost = 200 if thrower else 300
    if before != amount - (1100 if thrower else 0):
        raise AssertionError(f'검사 시작 잔액이 다릅니다: {directory}, {before}')
    affordable = before >= cost
    if before - after != (cost if affordable else 0) or hint == affordable:
        raise AssertionError(f'비용 경계 불일치: {directory}, {before}, {after}, {hint}')
    return {'before': before, 'after': after, 'cost': cost, 'hint': hint}


def main():
    """새 extracted 하위 폴더에서 두 가격의 부족·일치·초과를 확인한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, required=True, help='새 extracted 하위 출력 폴더')
    parser.add_argument('--exe', type=Path, default=EXE, help='검사할 게임 실행 파일, 미지정은 현재 Release')
    parser.add_argument('--game', type=Path, default=ROOT / 'assets/game-data', help='검사할 실행 데이터, 압축 해제한 배포판도 지정 가능')
    args = parser.parse_args()
    out = args.out.resolve()
    if not out.is_relative_to((ROOT / 'extracted').resolve()) or out.exists():
        parser.error('아직 없는 extracted 하위 폴더가 필요합니다')
    out.mkdir(parents=True)
    before = protection()
    results = {}
    # 두 유닛에 대해 부족·정확히 일치·1 SP 초과를 독립 실행한다.
    for name, amounts, thrower in [('stone', (299, 300, 301), False), ('thrower', (1299, 1300, 1301), True)]:
        results[name] = [run_case(out / f'{name}-{amount}', amount, thrower, args.exe.resolve(), args.game.resolve()) for amount in amounts]
    if before != protection():
        raise AssertionError('보호 자료가 변경됐습니다')
    (out / 'summary.json').write_text(json.dumps(results, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(results, ensure_ascii=False))


if __name__ == '__main__':
    main()
