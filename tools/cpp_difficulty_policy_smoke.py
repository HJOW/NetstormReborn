#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""cpppj의 일반 미션·스커미시 시작에서 난이도별 자금·채취 목표·전략을 실제 창으로 확인한다.

사용법: python -X utf8 tools/cpp_difficulty_policy_smoke.py --out extracted/cp1589-live
사용자 데이터는 출력 폴더 아래로 격리한다. GuardMyBack은 진입 직후만 관찰하며 전투 목표를 수행하지 않는다.
"""
import argparse
import json
import os
from pathlib import Path
import subprocess

from cpp_campaign_autoplay import build_steps, parse_dump

# 저장소 루트이며 실행 파일과 읽기 전용 게임 자료의 기본 위치를 정한다.
ROOT = Path(__file__).resolve().parents[1]


def run_case(exe, game, output, name, level, skirmish=False, mission="GuardMyBack", required_owners=(2, 3)):
    """일반 게임 경로를 시작하고 첫 AI 생성 직후의 덤프와 종료 코드를 보존한다."""
    folder = output / name
    folder.mkdir(parents=True, exist_ok=False)
    user_data = folder / 'user-data'
    user_data.mkdir()
    steps = build_steps(360, 360, 10, 0, skirmish, folder)
    # 안내 버튼 처리 바로 다음 프레임을 포함해 첫 AI 생성 시점의 원시 상태를 놓치지 않는다.
    for frame in range(6, 340, 10):
        steps.append((frame, 'session-dump', str(folder / f'dump-{frame:06d}.tsv')))
        steps.append((frame, 'report', ''))
    steps.sort(key=lambda step: (step[0], step[1] != 'click-if'))
    script = folder / 'steps.tsv'
    script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame, op, arg in steps), encoding='utf-8')
    settings = f'SCREENW=1024;SCREENH=768;WelcomeGiven=1;autoDemo=0;tellTips=0;intro=1;currentLanguage=english;difficulty={level};difficultyVeryEasyUnlocked=1;difficultyVeryHardUnlocked=1'
    if skirmish:
        settings += ';skirmishAiCount=2;skirmishAi2Diff=5;skirmishAi2Ally=0;skirmishAi3Diff=3;skirmishAi3Ally=1'
    # 관전 카메라 옵션만으로 진단 행을 켠다. 로컬 AI·자금·난이도·전략의 시험용 강제 지정은 사용하지 않는다.
    command = [str(exe), '--run', str(game), '--window', '--mute-audio', '--frames', '360', '--fixed-frame-ms', '25', '--test-follow-battle', '--set', settings, '--ui-script', str(script), '--ui-report', str(folder / 'report.tsv')]
    if not skirmish:
        command += ['--mission', mission]
    (folder / 'run.json').write_text(json.dumps(command, ensure_ascii=False, indent=2), encoding='utf-8')
    environment = dict(os.environ, NETSTORM_USER_DATA=str(user_data))
    with (folder / 'console.txt').open('w', encoding='utf-8') as log:
        result = subprocess.run(command, cwd=ROOT, env=environment, stdout=log, stderr=subprocess.STDOUT, timeout=180)
    assert result.returncode == 0, (name, result.returncode)
    # 참가 AI 전체가 생성된 최초 관측을 선택한다. 사전 브리핑의 빈 덤프는 성공으로 세지 않는다.
    for path in sorted(folder.glob('dump-*.tsv')):
        sample = parse_dump(path)
        if all(owner in sample.get('ai_state', {}) for owner in required_owners):
            sample['source'] = str(path)
            return sample
    raise AssertionError(f'{name}: 필요한 AI {required_owners}의 실제 초기 상태가 없다')


def main():
    """다섯 단계와 개별 적 난이도가 다른 스커미시 두 조합을 확인해 JSON으로 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--exe', type=Path, default=ROOT / 'cpppj/build/bin/Release/Netstorm.exe')
    parser.add_argument('--game', type=Path, default=ROOT / 'assets/game-data')
    parser.add_argument('--out', type=Path, required=True)
    args = parser.parse_args()
    output = args.out.resolve()
    output.mkdir(parents=True, exist_ok=True)
    cases = {}
    # 보통 기준선을 먼저 저장하고 나머지 난이도를 각각 격리 실행한다.
    for level in (2, 4, 1, 3, 5):
        sample = run_case(args.exe.resolve(), args.game.resolve(), output, f'campaign-{level}', level)
        cases[str(level)] = sample
        (output / 'results.json').write_text(json.dumps(cases, ensure_ascii=False, indent=2), encoding='utf-8')
    # 일반 미션의 로컬 자금과 적 채취 목표·전략을 독립된 보통 관측과 비교한다.
    for level, bonus in ((2, 0), (4, 2000), (1, 1000), (3, 0), (5, 0)):
        sample = cases[str(level)]
        assert sample['sp'][1] == cases['2']['sp'][1] + bonus, (level, 'local funds', sample)
        assert sample['ai_state'][2]['wallet'] == cases['2']['ai_state'][2]['wallet'] + bonus, (level, 'ally funds', sample)
        base_count = cases['2']['ai_state'][3]['desired_collectors']
        count = max(1, base_count // 2) if level == 4 else max(1, base_count * 2 // 3) if level == 1 else base_count + (1 if level == 3 else 2 if level == 5 else 0)
        assert sample['ai_state'][3]['desired_collectors'] == count, (level, 'collectors', sample)
        assert sample['ai_state'][3]['wallet'] == cases['2']['ai_state'][3]['wallet'] + (1000 if level == 3 else 2000 if level == 5 else 0), (level, 'enemy funds', sample)
        assert sample['ai_plan'][2]['policy'] == ('improved' if level == 4 else 'legacy'), (level, 'ally policy', sample)
        assert sample['ai_plan'][3]['policy'] == ('improved' if level in (3, 5) else 'legacy'), (level, 'enemy policy', sample)
    # 스커미시는 적 AI2 아주 어려움·동맹 AI3 어려움이며 메인 난이도만 달리한다.
    for level in (2, 4):
        cases[f'skirmish-{level}'] = run_case(args.exe.resolve(), args.game.resolve(), output, f'skirmish-{level}', level, True)
        (output / 'results.json').write_text(json.dumps(cases, ensure_ascii=False, indent=2), encoding='utf-8')
    normal, easy = cases['skirmish-2'], cases['skirmish-4']
    assert easy['sp'][1] == normal['sp'][1] + 2000
    assert easy['ai_state'][3]['wallet'] == normal['ai_state'][3]['wallet'] + 2000
    assert easy['ai_state'][2]['wallet'] == normal['ai_state'][2]['wallet']
    assert normal['ai_plan'][3]['policy'] == 'legacy' and easy['ai_plan'][3]['policy'] == 'improved'
    assert all(cases[f'skirmish-{level}']['ai_plan'][2]['policy'] == 'improved' for level in (2, 4))
    # Tutorial6은 진입 직후만 관찰한다. 어려움 계열에서도 적 AI의 시작 지갑은 보통 대본값이어야 한다.
    for level in (2, 3, 5):
        cases[f'tutorial-{level}'] = run_case(args.exe.resolve(), args.game.resolve(), output, f'tutorial-{level}', level, mission='Tutorial6', required_owners=(2,))
        (output / 'results.json').write_text(json.dumps(cases, ensure_ascii=False, indent=2), encoding='utf-8')
        sample = cases[f'tutorial-{level}']
        assert sample['sp'][1] == 7500, (level, 'tutorial local', sample)
        # 생성된 모든 AI의 지갑을 같은 튜토리얼 보통 시작 관측과 비교한다.
        for owner, ai in sample['ai_state'].items():
            assert ai['wallet'] == cases['tutorial-2']['ai_state'][owner]['wallet'], (level, owner, 'tutorial AI money', sample)
    print('실제 미션 5단계·혼합 스커미시 2조합·Tutorial6 자금 3단계 통과')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
