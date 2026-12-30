#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Electron 저장 Fort를 격리한 실제 cpppj 편집기에서 열고 저장·재열기한다."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import time

# 저장소 자료는 읽기만 하고 게임/사용자 사본과 실행 결과를 출력 경로에 분리한다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
from cpp_world_smoke import states


def digest(path):
    """원본과 교차 전달 파일을 전체 SHA256으로 식별한다."""
    return hashlib.sha256(path.read_bytes()).hexdigest()


def snapshot(directory):
    """읽기 전용 입력 경로의 모든 파일 바이트를 비교한다."""
    return {str(p.relative_to(directory)): digest(p) for p in directory.rglob('*') if p.is_file()}


def write_json(path, data):
    """실패 결과도 UTF-8/LF로 보존한다."""
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8', newline='\n')


def main():
    """원본 exe를 복사/실행하지 않고 현행 cpppj와 자체 데이터 사본만 사용한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--fort', type=Path, required=True)
    parser.add_argument('--expected-bridges', type=int, default=896, help='입력 Electron 맵에서 관측한 실제 다리 수')
    args = parser.parse_args()
    output, source = args.output.resolve(), args.fort.resolve()
    assert args.expected_bridges >= 0, args.expected_bridges  # 음수는 관측값으로 허용하지 않는다.
    assert ROOT in output.parents and not output.exists(), output
    assert not any(ROOT / part == source or ROOT / part in output.parents for part in ('originals', 'originalCD'))
    output.mkdir(parents=True)
    game, user = output / 'Game', output / 'UserData'
    game.mkdir()
    before = snapshot(ROOT / 'originals')
    # 느슨한 옛 Fort/실행 파일을 제외한 원본 자료를 실제 복사해 원본 변경 가능성을 없앤다.
    for item in (ROOT / 'originals').rglob('*'):
        if item.is_file() and item.suffix.lower() not in ('.fort', '.exe'):
            target = game / item.relative_to(ROOT / 'originals')
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(item, target)
    fort = game / 'd' / 'crossfort.fort'
    shutil.copyfile(source, fort)
    shutil.copyfile(source.with_suffix('.english'), fort.with_suffix('.english'))
    executable = ROOT / 'cpppj/build/bin/Release/Netstorm.exe'
    steps = [(3, 'click-if', 'OK'), (5, 'click-if', 'OK'), (10, 'click', 'Edit'),
             (18, 'click', 'crossfort'), (55, 'report', 'opened'), (55, 'snapshot', str(output / 'opened.bmp')),
             (65, 'esc', ''), (70, 'click', 'Game'), (75, 'click', 'Main Menu'), (83, 'report', 'save-question'),
             (88, 'click', 'Yes'), (115, 'report', 'saved-main'), (125, 'click', 'Edit'),
             (135, 'click', 'crossfort'), (175, 'report', 'reopened'), (175, 'snapshot', str(output / 'reopened.bmp'))]
    plan, report = output / 'steps.tsv', output / 'states.tsv'
    plan.write_text(''.join(f'{frame}\t{operation}\t{argument}\n' for frame, operation, argument in steps), encoding='utf-8', newline='\n')
    command = [str(executable), '--run', str(game), '--window', '--no-audio', '--frames', '185', '--set',
               'SCREENW=1024;SCREENH=768;maxFPS=60;autoDemo=0;tellTips=0;welcomeGiven=1;sleepPerLoop=8;useProductTimers=0;currentLanguage=english',
               '--ui-script', str(plan), '--ui-report', str(report)]
    metadata = dict(command=command, executableSha256=digest(executable), source=str(source), sourceSha256=digest(source), userData=str(user))
    write_json(output / 'running.json', metadata)
    start = time.monotonic()
    try:
        with (output / 'stdout.log').open('wb') as stdout, (output / 'stderr.log').open('wb') as stderr:
            result = subprocess.run(command, cwd=ROOT, env={**os.environ, 'NETSTORM_USER_DATA': str(user)}, stdout=stdout, stderr=stderr,
                                    timeout=120, creationflags=subprocess.CREATE_NO_WINDOW)
        metadata.update(returnCode=result.returncode, seconds=time.monotonic() - start)
        assert result.returncode == 0, metadata
        observed = states(report)
        worlds = {}  # 실제 cpppj reader가 설치한 객체를 두 설치에서 독립 관측한다.
        # 첫 열기와 재열기 두 상태를 돌며 편집 실행 상태와 다리 수를 확인한다.
        for label in ('opened', 'reopened'):
            state = observed[label]
            assert state['editor_runtime'][:3] == ['1', '1', '1'], state.get('editor_runtime')
            bridges = [row for row in state['objects'].values() if row[0] == 'bridge']
            assert len(bridges) == args.expected_bridges, (label, len(bridges), args.expected_bridges)
            worlds[label] = dict(bridges=len(bridges), frame=state['frame'], objects=state['objects'], rawObjects=state['raw_objects'])
        saved = list((user / 'CustomMaps').rglob('*.fort'))
        assert len(saved) == 1, saved
        metadata.update(worlds=worlds, saved=str(saved[0]), savedSha256=digest(saved[0]))
    finally:
        metadata.update(originalsUnchanged=before == snapshot(ROOT / 'originals'), inputUnchanged=digest(source) == metadata['sourceSha256'])
        write_json(output / 'report.json', metadata)
    assert metadata['originalsUnchanged'] and metadata['inputUnchanged']
    print(json.dumps({k: v for k, v in metadata.items() if k not in ('worlds', 'command')}, ensure_ascii=False))


if __name__ == '__main__':
    main()
