"""지정한 배포 검사 자식의 X11 창 아이콘을 원본과 비교한다.

사용: python3 elecpj/tools/linux-window-icon.py <부모 PID> <게임 실행 파일> <새 결과 폴더>
xprop, Spectacle, Pillow가 필요하다. 실제 데스크톱 창 검사의 한 부분으로만 호출한다.
"""

import json
from pathlib import Path
import re
import subprocess
import sys
import time

from PIL import Image


def xprop(*arguments):
    """현재 DISPLAY의 창 속성만 읽고 조회 실패를 보고한다."""
    return subprocess.check_output(['xprop', *arguments], text=True, timeout=5)


def belongs_to(pid, parent):
    """창의 실제 PID가 이번 검사 부모의 자손인지 /proc에서 확인한다."""
    # 상위 프로세스를 따라가며 다른 세션의 게임 창을 제외한다.
    while pid > 1:
        if pid == parent:
            return True
        status = Path(f'/proc/{pid}/status').read_text()
        pid = int(re.search(r'^PPid:\s+(\d+)', status, re.M).group(1))
    return False


def main():
    """실제 창의 ARGB 픽셀·장식 화면과 비교 결과를 새 폴더에 보존한다."""
    # 호출자가 소유한 프로세스와 출력만 받아 별도 게임은 실행하지 않는다.
    parent, executable, output = int(sys.argv[1]), Path(sys.argv[2]).resolve(), Path(sys.argv[3])
    output.mkdir(parents=True, exist_ok=False)
    source = Path(__file__).resolve().parents[1] / 'app' / 'favicon.ico'
    expected = Image.open(source).convert('RGBA')
    selected = None
    candidates = []  # 실패해도 실제로 조회한 창과 실행 파일을 결과 폴더에 남긴다.
    deadline = time.monotonic() + 10
    # 첫 그리기 뒤 창 관리자의 등록까지 기다리며 PID와 실행 파일을 함께 확인한다.
    while selected is None and time.monotonic() < deadline:
        windows = re.findall(r'0x[0-9a-f]+', xprop('-root', '_NET_CLIENT_LIST'))
        # 다른 세션의 창은 PID 계보 검사에서 제외한다.
        for window in windows:
            value = re.search(r'=\s*(\d+)', xprop('-id', window, '_NET_WM_PID'))
            if not value:
                continue
            pid = int(value.group(1))
            related = belongs_to(pid, parent)
            command = str(Path(f'/proc/{pid}/exe').resolve())  # Chromium이 다시 쓰는 argv 대신 커널의 실제 실행 파일을 읽는다.
            candidates.append({'window': window, 'pid': pid, 'related': related, 'command': command})
            if not related:
                continue
            if Path(command).resolve() == executable:
                selected = (window, pid)
                break
        if selected is None:
            time.sleep(0.1)
    (output / 'candidates.json').write_text(json.dumps(candidates, ensure_ascii=False, indent=2), encoding='utf-8')
    assert selected, '이번 배포 게임의 실제 X11 창이 없습니다.'
    window, pid = selected
    raw = xprop('-id', window, '-notype', '-f', '_NET_WM_ICON', '32c', '_NET_WM_ICON')
    (output / 'net-wm-icon.txt').write_text(raw, encoding='utf-8')
    values = [int(value) for value in re.findall(r'\d+', raw.split('=', 1)[1])]
    frames, offset = [], 0
    # EWMH의 폭·높이·ARGB 배열을 각 아이콘 프레임으로 분리한다.
    while offset < len(values):
        width, height = values[offset:offset + 2]
        assert width > 0 and height > 0 and offset + 2 + width * height <= len(values)
        pixels = values[offset + 2:offset + 2 + width * height]
        rgba = bytes(channel for pixel in pixels for channel in ((pixel >> 16) & 255, (pixel >> 8) & 255, pixel & 255, (pixel >> 24) & 255))
        actual = Image.frombytes('RGBA', (width, height), rgba)
        actual.save(output / f'window-icon-{width}x{height}.png')
        differences = None
        if actual.size == expected.size:
            differences = sum(a != b for a, b in zip(actual.getdata(), expected.getdata()))
        frames.append({'width': width, 'height': height, 'differentPixels': differences})
        offset += 2 + width * height
    assert any(frame['differentPixels'] == 0 for frame in frames), '원본 ICO와 같은 실제 창 아이콘이 없습니다.'
    subprocess.run(['spectacle', '-b', '-n', '-a', '-o', str((output / 'decorated-window.png').resolve())], check=True, capture_output=True, timeout=15)
    report = {'window': window, 'pid': pid, 'source': str(source), 'frames': frames, 'screenshot': str(output / 'decorated-window.png')}
    (output / 'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(report, ensure_ascii=False))


if __name__ == '__main__':
    main()
