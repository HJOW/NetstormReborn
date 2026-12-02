#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리 사용자 루트에서 최초 Edit 이관/재진입·표시·보호 원본을 기록한다."""
import argparse
import hashlib
import json
import os
import re
from pathlib import Path
import subprocess
import threading
import time

from cpp_deck_reactivation_smoke import protection
from cpp_world_smoke import states

ROOT = Path(__file__).resolve().parents[1]  # 게임/검사 도구가 속한 저장소의 고정 루트다.
EXE = ROOT / 'cpppj/build/bin/Release/Netstorm.exe'  # 검증할 Release 제품이며 원본 실행 파일을 시작하지 않는다.


def save(path, value):
    """검증 수치와 실행 조건을 UTF-8 JSON으로 보관한다."""
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def manifest(root):
    """이관 작업본과 장부의 이름·크기·전체 바이트 해시를 함께 읽는다."""
    return {path.relative_to(root).as_posix(): [path.stat().st_size, hashlib.sha256(path.read_bytes()).hexdigest()]
            for path in sorted(root.rglob('*')) if path.is_file()}


def report_blocks(path):
    """즉시 Present와 정상 Present를 같은 프레임에서도 구별하고 실제 목록 행 순서를 보존한다."""
    result, current = [], None
    for line in path.read_text('utf-8').splitlines():  # 동일 프레임의 여러 관측을 사전 덮어쓰기로 잃지 않는다.
        fields = line.split('\t')
        if fields[0] == 'frame':
            current = dict(frame=int(fields[1]), label=fields[2], rows=[])
            result.append(current)
        elif current is not None:
            current['rows'].append(fields)
    return result


def preserve_first_image(source, target, report, stopped):
    """첫 유효 BMP와 마지막 100% 표시를 이후 일반 프레임의 덮어쓰기 전에 보관한다."""
    from PIL import Image
    while not stopped.is_set():  # 제품에 지연이나 상태 주입 없이 별도 관찰 스레드에서 출력 파일만 읽는다.
        try:
            raw = source.read_bytes()
            if len(raw) >= 54 and int.from_bytes(raw[2:6], 'little') == len(raw):
                from io import BytesIO
                Image.open(BytesIO(raw)).load()
                if not target.exists():
                    target.write_bytes(raw)
                # 100% 직후 분류가 이어지는 동안 실제 HTML 보고와 같은 캡처를 한 번만 보관한다.
                complete = target.with_name('complete-progress.bmp')
                if not complete.exists() and report.exists() and re.search(r'raw_html_body[^\n]*\(100%\)', report.read_text('utf-8')):
                    complete.write_bytes(raw)
        except (OSError, ValueError):
            pass
        stopped.wait(0.01)


def main():
    """첫/두 번째 실제 메뉴 클릭 뒤 이관 결과와 첫 화면을 저장하고 실행 실패도 원시 로그로 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--user-root', required=True, type=Path)
    parser.add_argument('--language', default='english')
    parser.add_argument('--cancel-label', default='Cancel')
    parser.add_argument('--expect-failure', action='store_true')
    parser.add_argument('--expect-loading', choices=('yes', 'no'))
    parser.add_argument('--compare', type=Path)
    args = parser.parse_args()
    out, user = args.output.resolve(), args.user_root.resolve()
    out.mkdir(parents=True, exist_ok=False)
    user.mkdir(parents=True, exist_ok=True)
    script, report = out / 'steps.tsv', out / 'states.tsv'
    steps = [(20, 'report', 'main'), (24, 'click', 'Edit'),
             (24, 'snapshot-presented', str(out / 'first.bmp')), (24, 'report-presented', 'first-presentation'), (30, 'report', 'first'),
             (32, 'click', args.cancel_label), (38, 'report', 'returned'), (42, 'click', 'Edit'),
             (42, 'snapshot-presented', str(out / 'second.bmp')), (42, 'report-presented', 'second-presentation'), (48, 'report', 'second'),
             (50, 'click', args.cancel_label), (56, 'report', 'returnedAgain')]
    script.write_text(''.join(f'{frame}\t{operation}\t{argument}\n' for frame, operation, argument in steps), encoding='utf-8')
    settings = ('SCREENW=1024;SCREENH=768;autoDemo=0;tellTips=0;sleepPerLoop=10;intro=1;WelcomeGiven=1;'
                'frameQuality=0;currentLanguage=' + args.language)
    command = [str(EXE), '--run', str(ROOT / 'originals'), '--window', '--no-audio', '--frames', '60',
               '--set', settings, '--ui-script', str(script), '--ui-report', str(report)]
    before = protection()
    save(out / 'protection-before.json', before)
    stopped = threading.Event()
    watcher = threading.Thread(target=preserve_first_image, args=(out / 'first.bmp', out / 'first-present.bmp', report, stopped), daemon=True)
    watcher.start()
    started = time.perf_counter()
    try:
        result = subprocess.run(command, cwd=ROOT, env={**os.environ, 'NETSTORM_USER_DATA': str(user)}, capture_output=True, timeout=240)
    finally:
        stopped.set()
        watcher.join(2)
        after = protection()
        save(out / 'protection-after.json', after)
    (out / 'stdout.log').write_bytes(result.stdout)
    (out / 'stderr.log').write_bytes(result.stderr)
    workspace = {name: manifest(user / name) for name in ('CustomMaps', 'Editor')}
    save(out / 'workspace.json', workspace)
    observed = states(report) if report.exists() else {}
    blocks = report_blocks(report) if report.exists() else []
    loading = [block['label'] for block in blocks if any(row[0] == 'raw_mission_loading' for row in block['rows'])]
    progress = [[int(value) for value in match] for match in re.findall(r'Edit catalog progress: completed=(\d+) total=(\d+) percent=(\d+)', result.stderr.decode('utf-8', errors='replace'))]
    menus = {block['label']: [row for row in block['rows'] if row[0] == 'raw_menu_item'] for block in blocks if block['label'] in ('first', 'second')}
    save(out / 'menu-order.json', menus)
    summary = dict(command=command, userRoot=str(user), exit=result.returncode, seconds=time.perf_counter()-started,
                   protectedUnchanged=before == after, exeSha256=hashlib.sha256(EXE.read_bytes()).hexdigest(),
                   first=observed.get('first'), second=observed.get('second'), firstPresent=(out / 'first-present.bmp').exists(), loadingPresentations=loading, progress=progress)
    save(out / 'summary.json', summary)
    if args.expect_failure:
        assert result.returncode == 1 and before == after and loading, (result.returncode, loading)
        assert b'Edit catalog loading: closed' in result.stderr and result.stderr.index(b'Edit catalog loading: closed') > result.stderr.index(b'Edit catalog loading: presented'), '오류 전 로딩창 정리 기록 없음'
        print(json.dumps(dict(exit=result.returncode, expectedFailure=True, protectedUnchanged=True), ensure_ascii=False))
        return
    assert result.returncode == 0 and before == after, (result.returncode, before == after)
    assert observed['first']['map_menu'] == observed['second']['map_menu'], (observed['first']['map_menu'], observed['second']['map_menu'])
    assert observed['returnedAgain']['page'] == ['main'], observed['returnedAgain']['page']
    if args.expect_loading is not None:
        assert set(loading) == ({'first-presentation'} if args.expect_loading == 'yes' else set()), loading
        if args.expect_loading == 'yes':
            assert progress, '실제 파일 복사 진행 알림 없음'
            total = progress[0][1]
            expected = list(range(4, total + 1, 4))
            if total % 4:
                expected.append(total)
            assert progress == [[count, total, count * 100 // total] for count in expected], progress
            bodies = [row[-1] for block in blocks if any(row[0] == 'raw_mission_loading' for row in block['rows']) for row in block['rows'] if row[0] == 'raw_html_body']
            assert [int(re.search(r'\((\d+)%\)', body).group(1)) for body in bodies] == [0] + [row[2] for row in progress], bodies
    if args.compare:
        assert workspace == json.loads((args.compare / 'workspace.json').read_text('utf-8')), '이관 파일/장부 바이트 차이'
        baseline = report_blocks(args.compare / 'states.tsv')
        # 실제 메뉴 명령·선택 토큰·라벨의 원래 순서를 비교하고 새 로딩창의 Gump 번호는 비교하지 않는다.
        for label in ('first', 'second'):
            expected = [[row[3], row[4], row[5], row[-1]] for block in baseline if block['label'] == label for row in block['rows'] if row[0] == 'raw_menu_item']
            actual = [[row[3], row[4], row[5], row[-1]] for row in menus[label]]
            assert actual == expected, (label, actual[:2], expected[:2])
    print(json.dumps({key: summary[key] for key in ('exit', 'seconds', 'protectedUnchanged', 'firstPresent')}, ensure_ascii=False))


if __name__ == '__main__':
    main()
