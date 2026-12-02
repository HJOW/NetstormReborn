#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리 사용자 루트에서 최초 Edit 이관/재진입·표시·보호 원본을 기록한다."""
import argparse
import hashlib
import json
import os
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


def preserve_first_image(source, target, stopped):
    """동기 이관 전 즉시 Present가 만든 첫 유효 BMP를 이후 일반 프레임의 덮어쓰기 전에 보관한다."""
    from PIL import Image
    while not stopped.is_set():  # 제품에 지연이나 상태 주입 없이 별도 관찰 스레드에서 출력 파일만 읽는다.
        try:
            raw = source.read_bytes()
            if len(raw) >= 54 and int.from_bytes(raw[2:6], 'little') == len(raw):
                from io import BytesIO
                Image.open(BytesIO(raw)).load()
                target.write_bytes(raw)
                return
        except (OSError, ValueError):
            pass
        stopped.wait(0.002)


def main():
    """첫/두 번째 실제 메뉴 클릭 뒤 이관 결과와 첫 화면을 저장하고 실행 실패도 원시 로그로 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--user-root', required=True, type=Path)
    parser.add_argument('--language', default='english')
    args = parser.parse_args()
    out, user = args.output.resolve(), args.user_root.resolve()
    out.mkdir(parents=True, exist_ok=False)
    user.mkdir(parents=True, exist_ok=True)
    script, report = out / 'steps.tsv', out / 'states.tsv'
    steps = [(20, 'report', 'main'), (24, 'click', 'Edit'),
             (24, 'snapshot-presented', str(out / 'first.bmp')), (30, 'report', 'first'),
             (32, 'click', 'Cancel'), (38, 'report', 'returned'), (42, 'click', 'Edit'),
             (42, 'snapshot-presented', str(out / 'second.bmp')), (48, 'report', 'second'),
             (50, 'click', 'Cancel'), (56, 'report', 'returnedAgain')]
    script.write_text(''.join(f'{frame}\t{operation}\t{argument}\n' for frame, operation, argument in steps), encoding='utf-8')
    settings = ('SCREENW=1024;SCREENH=768;autoDemo=0;tellTips=0;sleepPerLoop=10;intro=1;WelcomeGiven=1;'
                'frameQuality=0;currentLanguage=' + args.language)
    command = [str(EXE), '--run', str(ROOT / 'originals'), '--window', '--no-audio', '--frames', '60',
               '--set', settings, '--ui-script', str(script), '--ui-report', str(report)]
    before = protection()
    save(out / 'protection-before.json', before)
    stopped = threading.Event()
    watcher = threading.Thread(target=preserve_first_image, args=(out / 'first.bmp', out / 'first-present.bmp', stopped), daemon=True)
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
    save(out / 'workspace.json', {name: manifest(user / name) for name in ('CustomMaps', 'Editor')})
    observed = states(report) if report.exists() else {}
    summary = dict(command=command, userRoot=str(user), exit=result.returncode, seconds=time.perf_counter()-started,
                   protectedUnchanged=before == after, exeSha256=hashlib.sha256(EXE.read_bytes()).hexdigest(),
                   first=observed.get('first'), second=observed.get('second'), firstPresent=(out / 'first-present.bmp').exists())
    save(out / 'summary.json', summary)
    assert result.returncode == 0 and before == after, (result.returncode, before == after)
    assert observed['first']['map_menu'] == observed['second']['map_menu'], (observed['first']['map_menu'], observed['second']['map_menu'])
    assert observed['returnedAgain']['page'] == ['main'], observed['returnedAgain']['page']
    print(json.dumps({key: summary[key] for key in ('exit', 'seconds', 'protectedUnchanged', 'firstPresent')}, ensure_ascii=False))


if __name__ == '__main__':
    main()
