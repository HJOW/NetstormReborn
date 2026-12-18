#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리 자료의 동맹 입력으로 실제 승패 부모→안내→11.01 엔딩을 검사한다. 자연 완주 검사가 아니다."""
import argparse
import base64
import hashlib
import json
import os
import re
from pathlib import Path
import shutil
import sys
import threading
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]  # 원본을 수정하지 않는 저장소 기준 경로다.
sys.path.insert(0, str(ROOT / 'tools'))
from mcp_cpp_smoke import McpClient
from taff import TaffArchive
from nscfg import decode_file


def run(language, width, height, output, data, restart=False, audio=False):
    """하나의 실제 창을 열고 단계별 보고·화면·종료 결과를 보관한다."""
    output.mkdir(parents=True, exist_ok=True)
    user = output / 'user'
    command = [str(ROOT / 'cpppj/build/bin/Release/Netstorm.exe'), '--run', str(data), '--mcp', '--window', '--mute-audio' if audio else '--no-audio', '--set',
               f'currentLanguage={language};SCREENW={width};SCREENH={height};WelcomeGiven=1;tellTips=0;autoDemo=0;sleepPerLoop=1']
    client = McpClient(command, dict(os.environ, NETSTORM_USER_DATA=str(user)))
    watchdog = threading.Timer(150, client.process.kill)  # 이번에 시작한 창만 제한 시간 뒤 종료한다.
    watchdog.start()
    history = []  # 관측과 실제 입력을 원문 순서로 보존한다.

    def call(name, **args):
        """MCP 오류를 성공으로 세지 않는다."""
        result = client.call(name, **args)
        if result.get('isError'):
            raise RuntimeError(result)
        return result

    def report(label):
        """같은 프레임의 원시 보고를 저장하고 단일 필드를 조회한다."""
        text = call('netstorm_report')['content'][0]['text']
        (output / (('restart-' if restart else '') + label + '.tsv')).write_text(text, encoding='utf-8')
        rows = {}
        for line in text.splitlines():  # 반복 UI 행도 목록에 남긴다.
            fields = line.split('\t')
            rows.setdefault(fields[0], []).append(fields[1:])
        history.append(dict(label=label, phase=rows.get('phase'), page=rows.get('page'), ending=rows.get('final_ending')))
        return rows

    def action(op, arg):
        """앱의 기존 입력 경로로만 버튼/키를 전달한다."""
        history.append(dict(op=op, arg=arg))
        call('netstorm_input', actions=[dict(op=op, arg=arg)], wait_frames=5, screenshot=False)

    def screenshot(label):
        """실제 논리 화면과 표시 화면을 함께 보관한다."""
        for presented in (False, True):  # 두 캡처의 의미를 파일명으로 구별한다.
            result = call('netstorm_screenshot', presented=presented)
            block = next(block for block in result['content'] if block['type'] == 'image')
            (output / (label + ('-presented' if presented else '') + '.png')).write_bytes(base64.b64decode(block['data']))

    try:
        client.request('initialize', {'protocolVersion': '2024-11-05', 'capabilities': {}, 'clientInfo': {'name': 'final-ending-check', 'version': '1'}})
        client.notify('notifications/initialized')
        call('netstorm_wait_frames', frames=20, screenshot=False)
        initial = report('startup')
        assert initial.get('page') == [['main']], history[-1]
        if restart:
            config = decode_file(str(user / 'Saves/options.cfg')).lower()
            assert re.search(r'(?m)^\s*donefinalconfrontation\s*=\s*"1"\s*$', config) and initial.get('final_ending') == [['0', '0', '0']]
            screenshot('restart-main')
        else:
            action('script-command', 'MissionBegin,finalconfrontation')
            for attempt in range(35):  # 안내를 닫은 뒤 실제 승패 검사가 성공 안내를 열 때까지 기다린다.
                rows = report('entry-' + str(attempt))
                if rows.get('final_ending') == [['1', '0', '0']]:
                    break
                labels = {row[-1] for row in rows.get('raw_html_button', []) if row}
                play = '미션 시작' if language == 'korean' else 'Play Mission'
                if play in labels:
                    action('click', play)
                else:
                    call('netstorm_wait_frames', frames=10, screenshot=False)
            else:
                raise AssertionError('실제 성공 안내가 엔딩을 무장하지 않음')
            assert rows.get('mission_progress') == [['1']], rows.get('mission_progress')
            screenshot('success-message')
            action('click', '확인' if language == 'korean' else 'OK')
            ending = report('ending')
            assert ending.get('page') == [['final-ending']] and ending.get('final_ending') == [['0', '1', '1']], history[-1]
            assert not ending.get('control'), ending.get('control')
            if audio:
                assert ending.get('musicName') == [['fanfare.mus']], ending.get('musicName')
                history.append(dict(musicName=ending.get('musicName'), deviceReady=ending.get('deviceReady'), musicActive=ending.get('musicActive')))  # 장치 부재는 표시/종료 실패로 취급하지 않는다.
            screenshot('ending')
            source = np.asarray(Image.open(data / 'd/victory.gif'))  # 원본 색 번호와 게임 팔레트의 독립 기대 화면이다.
            palette = np.frombuffer((data / 'd/GIFCLOUD.COL').read_bytes()[8:], dtype=np.uint8).reshape(256, 3)
            actual = np.asarray(Image.open(output / 'ending.png').convert('RGB'))
            expected = palette[source[np.arange(height)[:, None] * source.shape[0] // height, np.arange(width)[None, :] * source.shape[1] // width]]
            assert np.array_equal(actual, expected), '게임 팔레트/전체 화면 엔딩 픽셀 불일치'
            (output / 'pixels.json').write_text(json.dumps(dict(mismatchedPixels=0, pixels=width * height)), encoding='utf-8')
            action('script-command', 'MissionAbort,1')
            assert report('duplicate-confirm').get('final_ending') == [['0', '1', '1']]
            action('esc' if width == 1024 else 'key' if height == 720 else 'click', '' if width == 1024 else 'enter' if height == 720 else f'screen:{width//2},{height//2}')
            call('netstorm_wait_frames', frames=15, screenshot=False)
            final = report('final-main')
            assert final.get('page') == [['main']] and not final.get('mission') and not final.get('raw_session'), history[-1]
            assert final.get('final_ending') == [['0', '0', '0']]
            screenshot('final-main')
        call('netstorm_quit')
        code = client.process.wait(timeout=20)
        assert code == 0, code
        result = dict(passed=True, language=language, width=width, height=height, restart=restart, exitCode=code, exeSha256=hashlib.sha256(Path(command[0]).read_bytes()).hexdigest())
        (output / ('restart-summary.json' if restart else 'summary.json')).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
        print(json.dumps(result), flush=True)
    finally:
        watchdog.cancel()
        if client.process.poll() is None:
            client.process.kill()
            client.process.wait(timeout=10)
        (output / ('restart-history.json' if restart else 'history.json')).write_text(json.dumps(history, ensure_ascii=False, indent=2), encoding='utf-8')
        (output / ('restart-stderr.log' if restart else 'stderr.log')).write_text('\n'.join(client.stderr_lines), encoding='utf-8')


def main():
    """원본과 구별한 자료 사본에서 동맹만 바꾸고 성공 대본/버튼은 보존한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--language', choices=['english', 'korean'], default='english')
    parser.add_argument('--width', type=int, default=1024)
    parser.add_argument('--height', type=int, default=768)
    parser.add_argument('--audio', action='store_true', help='장치를 열고 게임 내부 음소거로 실제 fanfare 선택을 확인한다')
    args = parser.parse_args()
    output = args.output.resolve()
    data = output / 'data'
    if not data.exists():
        shutil.copytree(ROOT / 'assets/game-data', data)
        archive = TaffArchive(str(data / 'netstorm.tarc'))
        entry = next(entry for entry in archive.entries if entry.name.replace('\\', '/').lower().strip('/') == 'd/finalconfrontation.english')
        source = archive.read(entry).decode('latin-1')
        source = source.replace('aiAllyList = "2;3;4;5"', 'aiAllyList = "1;2;3;4;5"\nmyAllyList = "2;3;4;5"')
        assert 'myAllyList' in source
        (data / 'd/finalconfrontation.english').write_bytes(source.encode('latin-1'))
    # 한국어는 영어 대체보다 외부 번들이 우선하므로 번역 대본도 사본에 명시한다.
    text = (ROOT / 'assets/lang/korean/d/finalconfrontation.korean').read_text(encoding='utf-8')
    text = text.replace('aiAllyList = "2;3;4;5"', 'aiAllyList = "1;2;3;4;5"\nmyAllyList = "2;3;4;5"')
    (data / 'd/finalconfrontation.korean').write_text(text, encoding='utf-8')
    run(args.language, args.width, args.height, output / 'live', data, audio=args.audio)
    run(args.language, args.width, args.height, output / 'live', data, restart=True, audio=args.audio)


if __name__ == '__main__':
    main()
