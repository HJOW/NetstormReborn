#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리된 DN 튜토리얼 5에서 두 유닛 생산 비용의 부족·일치·초과 경계를 확인한다.

2026-12-22 2.365 DN-COST-1에서 추가했다. cpppj의 tools/cpp_unit_cost_runtime_smoke.py와 같은 목적이며,
DN의 실제 제품 경로인 `--mission tutorial5`, 실제 UI 입력, `--test-start-sp`(시험 전용),
`session-dump`의 실제 복호 SP를 사용한다. 일반 실행 경로·메뉴는 건드리지 않는다.
"""
from __future__ import annotations

import argparse
import json
import os
import struct
import subprocess
from pathlib import Path

from PIL import Image, ImageChops

# 이 저장소(도구 기준 두 단계 위)와 기본 실행 파일·자료 경로다.
ROOT = Path(__file__).resolve().parents[2]
DEFAULT_EXE = ROOT / 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe'
DEFAULT_GAME = ROOT / 'assets/game-data'
# 두 단위 TYPE의 생산 비용(SP)과 메뉴에서 해당 행을 누를 화면 좌표다.
UNITS = {
    'stone': {'cost': 300, 'menu_y': 390, 'amounts': (299, 300, 301), 'name': 'Stone Tower'},
    'thrower': {'cost': 200, 'menu_y': 372, 'amounts': (199, 200, 201), 'name': 'Sun Disc Thrower'},
}
# 후보지 영역: 왼쪽 생산 덱 메뉴 행과 함수 안내 문구가 나타나는 화면 영역이다.
HINT_REGION = (100, 245, 220, 270)


def snapshots(base: Path) -> dict[str, tuple[int, int]]:
    """보호 대상 디렉토리의 파일별 (크기, 수정 시각) 표를 만든다."""
    result: dict[str, tuple[int, int]] = {}
    # 디렉토리마다 하위 파일을 정렬해 경로·메타데이터를 기록한다.
    for dp, _, names in os.walk(base):
        # 파일 이름 순서대로 경로와 파일 정보를 모은다.
        for name in sorted(names):
            path = Path(dp) / name
            try:
                stat = path.stat()
            except OSError:
                continue
            result[str(path.relative_to(ROOT)).replace('\\', '/')] = (stat.st_size, stat.st_mtime_ns)
    return result


def protection(game: Path) -> dict[str, object]:
    """원본·CD·AGENTS와 실제 실행 자료가 이 시험에서 바뀌지 않았는지 비교할 기준을 모은다."""
    return {
        'originals': snapshots(ROOT / 'originals'),
        'originalCD': snapshots(ROOT / 'originalCD'),
        'AGENTS.md': (ROOT / 'AGENTS.md').stat().st_size,
        'game': snapshots(game),
    }


def sp_from_dump(path: Path) -> float:
    """session-dump의 sp 행에서 로컬 플레이어(1번) SP를 복호해 실수로 돌려준다."""
    # 덤프 줄을 읽어 sp 행의 owner 1 비트를 확인한다.
    for line in path.read_text(encoding='utf-8').splitlines():
        if not line.startswith('sp\t'):
            continue
        fields = line.split('\t')
        # sp, 초기화, 비트 위치, owner0..8 순서이므로 owner1은 4번째 뒤 값이다.
        bits = int(fields[4])
        return struct.unpack('<f', struct.pack('<I', bits))[0]
    raise AssertionError(f'sp 행이 없습니다: {path}')


def changed_pixels(first: Path, second: Path, box: tuple[int, int, int, int]) -> int:
    """두 화면 BMP의 지정 영역에서 픽셀이 다른 개수를 센다."""
    with Image.open(first) as a, Image.open(second) as b:
        diff = ImageChops.difference(a.convert('RGB').crop(box), b.convert('RGB').crop(box))
        raw = diff.tobytes()
        return sum(1 for index in range(0, len(raw), 3) if raw[index] or raw[index + 1] or raw[index + 2])


def run_case(directory: Path, amount: int, unit: str, executable: Path, game: Path) -> dict[str, object]:
    """한 자금 경계를 실제 창에서 실행하고 전후 SP·안내 문구·종료 코드를 기록한다."""
    spec = UNITS[unit]
    cost = int(spec['cost'])
    directory.mkdir(parents=True, exist_ok=False)
    before_dump = directory / 'before.tsv'
    after_dump = directory / 'after.tsv'
    pre_snap = directory / 'pre.bmp'
    hint_snap = directory / 'hint.bmp'
    after_snap = directory / 'after.bmp'
    # 실제 UI 좌표: MORE·OK, Sun Workshop 우클릭, Put Knowledge into Production, 유닛 행, 생산 슬롯, 지면 배치.
    steps = [
        (21, 'click', 'screen:555,508'),
        (45, 'click', 'screen:578,510'),
        (80, 'right', 'screen:550,310'),
        (110, 'click', 'screen:640,335'),
        (140, 'click', f'screen:800,{spec["menu_y"]}'),
        (165, 'session-dump', str(before_dump)),
        (166, 'snapshot', str(pre_snap)),
        (170, 'click', 'screen:40,270'),
        (180, 'snapshot', str(hint_snap)),
        (185, 'click', 'screen:450,430'),
        (200, 'snapshot', str(after_snap)),
        (210, 'session-dump', str(after_dump)),
    ]
    script = directory / 'steps.tsv'
    script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame, op, arg in steps), encoding='utf-8')
    env = os.environ.copy()
    # 사용자 데이터는 사례별로 격리하고 실행 자료는 인자로 받은 배포판/개발 자료를 명시한다.
    env['NETSTORM_USER_DATA'] = str(directory / 'user-data')
    env['NETSTORM_DATA'] = str(game)
    env['PYTHONDONTWRITEBYTECODE'] = '1'
    command = [
        str(executable), '--window', '--mute-audio', '--fixed-frame-ms', '25', '--frames', '225',
        '--mission', 'tutorial5', '--test-start-sp', str(amount),
        '--set', 'SCREENW=1024;SCREENH=768;autoDemo=0;tellTips=0;intro=1;welcomeGiven=1;currentLanguage=english',
        '--ui-script', str(script), '--ui-report', str(directory / 'report.tsv'),
    ]
    run = subprocess.run(command, cwd=ROOT, env=env, capture_output=True, timeout=120)
    (directory / 'stdout.log').write_bytes(run.stdout)
    (directory / 'stderr.log').write_bytes(run.stderr)
    if run.returncode != 0:
        raise RuntimeError(f'게임 종료 코드 {run.returncode}: {directory}')
    before = sp_from_dump(before_dump)
    after = sp_from_dump(after_dump)
    hint_pixels = changed_pixels(pre_snap, hint_snap, HINT_REGION)
    affordable = before >= cost
    # 부족하면 잔액이 그대로이고 안내 문구가 나타나며, 충분하면 정확히 비용만큼 차감되어야 한다.
    if before != amount:
        raise AssertionError(f'시작 잔액이 다릅니다: {directory}, {before}')
    if affordable:
        if before - after != cost or hint_pixels > 50:
            raise AssertionError(f'충분 경계 불일치: {directory}, {before}, {after}, {hint_pixels}')
    else:
        if before != after or hint_pixels < 300:
            raise AssertionError(f'부족 경계 불일치: {directory}, {before}, {after}, {hint_pixels}')
    return {
        'requested': amount, 'before': before, 'after': after, 'spent': before - after,
        'cost': cost, 'affordable': affordable, 'hint_pixels': hint_pixels, 'exit': run.returncode,
    }


def main() -> None:
    """두 유닛의 세 자금 경계를 독립 실행하고 요약 JSON을 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, required=True, help='새 extracted 하위 출력 폴더')
    parser.add_argument('--exe', type=Path, default=DEFAULT_EXE, help='검사할 Netstorm.exe')
    parser.add_argument('--game', type=Path, default=DEFAULT_GAME, help='검사할 game-data 폴더(압축 해제 배포판 포함)')
    args = parser.parse_args()
    out = args.out.resolve()
    if not out.is_relative_to((ROOT / 'extracted').resolve()) or out.exists():
        parser.error('아직 없는 extracted 하위 폴더가 필요합니다')
    out.mkdir(parents=True)
    executable = args.exe.resolve()
    game = args.game.resolve()
    before = protection(game)
    results: dict[str, object] = {}
    # 두 유닛에 대해 부족·정확히 일치·1 SP 초과를 각각 새 사례로 실행한다.
    for unit, spec in UNITS.items():
        cases = []
        # 지정한 세 금액을 그대로 각각 독립 실행한다.
        for amount in spec['amounts']:
            cases.append(run_case(out / f'{unit}-{amount}', amount, unit, executable, game))
        results[unit] = cases
    if protection(game) != before:
        raise AssertionError('보호 자료 또는 실행 자료가 변경됐습니다')
    summary = {
        'executable': str(executable), 'game': str(game),
        'protectedUnchanged': True, 'results': results,
    }
    (out / 'summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(summary, ensure_ascii=False))


if __name__ == '__main__':
    main()
