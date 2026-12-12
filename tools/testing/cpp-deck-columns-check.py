#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리 사용자 홈에서 편집 덱의 배치·실제 클릭을 화면 높이별로 기록한다."""
import argparse
import json
import os
from pathlib import Path
import shutil
import sys

# 기존 실행·보호 해시·보고 해석기를 재사용한다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
from cpp_bridge_ritual_runtime import GAME, execute, save
from cpp_deck_reactivation_smoke import protection
from cpp_production_panel_smoke import repeated
from cpp_world_smoke import states


def check(folder, source, game, width, height):
    """기존 맵의 사본을 실제 Edit 메뉴로 열고 유닛·다리 클릭 전후를 관측한다."""
    folder.mkdir(parents=True, exist_ok=False)
    user = folder / 'user'
    # 편집 장부의 root identity와 로그는 새 홈에서 다시 만들고 맵·설정만 복사한다.
    shutil.copytree(source, user, ignore=shutil.ignore_patterns('Editor', 'logs'))
    steps = [(3, 'click-if', 'OK'), (5, 'click-if', 'OK'),
             (7, 'click-if', 'Main Menu'), (10, 'click', 'Edit'),
             (40, 'click', 'grid'),
             (80, 'click', f'screen:{width // 2 - 1},{height // 2 + 178}'),
             (900, 'report', 'editor'),
             (900, 'snapshot', str(folder / 'editor.bmp')),
             (905, 'click', 'production:128'), (910, 'report', 'unitTaken'),
             (915, 'esc', ''), (925, 'click', 'production:82'),
             (930, 'report', 'bridgeTaken'), (935, 'esc', ''),
             (950, 'report', 'after')]
    script, report = folder / 'steps.tsv', folder / 'states.tsv'
    script.write_text(''.join(f'{f}\t{op}\t{arg}\n' for f, op, arg in steps),
                      encoding='utf-8', newline='\n')
    command = [str(GAME), '--run', str(game), '--window', '--no-audio',
               '--frames', '955', '--set',
               f'SCREENW={width};SCREENH={height};WelcomeGiven=1;autoDemo=0;'
               'tellTips=0;sleepPerLoop=8;currentLanguage=english',
               '--ui-script', str(script), '--ui-report', str(report)]
    env = os.environ.copy()
    os.environ['NETSTORM_USER_DATA'] = str(user)
    try:
        result = execute(command, folder, GAME, 120)
    finally:
        if 'NETSTORM_USER_DATA' in env:
            os.environ['NETSTORM_USER_DATA'] = env['NETSTORM_USER_DATA']
        else:
            os.environ.pop('NETSTORM_USER_DATA', None)
    save(folder / 'process.json', result)
    assert result['returnCode'] == 0 and not result['timedOut'], result
    data = states(report)
    items = repeated(report, 'raw_production_item')['editor']
    units = [row for row in items if row[2] != '82']
    bridges = [row for row in items if row[2] == '82']
    assert data['editor']['page'] == ['editor'] and len(units) == 48
    assert len(bridges) == 6
    assert data['unitTaken']['raw_cursor'][2] == '128'
    assert data['bridgeTaken']['raw_cursor'][2] == '82'
    result.update(screen=[width, height], units=len(units), bridges=len(bridges),
                  unitXs=sorted({float(row[3]) for row in units}),
                  unitBounds=[[float(value) for value in row[3:7]] for row in units],
                  bridgeBounds=[[float(value) for value in row[3:7]] for row in bridges],
                  unitCursor=data['unitTaken']['raw_cursor'],
                  bridgeCursor=data['bridgeTaken']['raw_cursor'])
    save(folder / 'summary.json', result)
    return result


def main():
    """원본·기존 fixture·AGENTS 불변을 확인하고 새 출력 경로만 사용한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--source-user', type=Path, required=True)
    parser.add_argument('--game', type=Path, required=True)
    parser.add_argument('--minimum-two-columns', action='store_true')
    parser.add_argument('--screen', action='append',
                        choices=('800x600', '1024x768', '1280x720', '1280x800', '1280x960', '1280x1024'))
    args = parser.parse_args()
    # 추가 와이드 회귀만 선택할 수 있으며 생략하면 원본 비교의 기존3화면을 사용한다.
    screens = [tuple(map(int, value.split('x'))) for value in args.screen] if args.screen else [(1024, 768), (800, 600), (1280, 1024)]
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    before = protection()
    save(output / 'protection-before.json', before)
    results = []
    try:
        # 원본 최대4:3·작은4:3·추가 와이드 최대높이에서 같은 맵과 덱을 연다.
        for width, height in screens:
            result = check(output / f'{width}x{height}',
                           args.source_user.resolve(), args.game.resolve(), width, height)
            results.append(result)
            if args.minimum_two_columns:
                assert result['unitXs'] == [0.0, 40.0], result['unitXs']
    finally:
        after = protection()
        save(output / 'protection-after.json', after)
        save(output / 'summary.json', dict(results=results, protectionUnchanged=before == after))
    assert before == after
    print(json.dumps(dict(passed=True, cases=len(results)), ensure_ascii=False))


# 명시 CLI 호출만 실제 게임 창을 띄운다.
if __name__ == '__main__':
    main()
