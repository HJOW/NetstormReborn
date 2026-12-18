#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""격리된 실제 창에서 멀티플레이어 취소·하위창·LAN 대기실·메뉴 재진입을 검사한다."""
import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import sys
import threading

ROOT = Path(__file__).resolve().parents[2]  # 저장소의 읽기 전용 게임 자산과 제품 위치다.
sys.path.insert(0, str(ROOT / 'tools'))
from mcp_cpp_smoke import McpClient
from nscfg import decode_file


def main():
    """각 언어의 프로필을 한 번 만든 뒤 같은 프로세스에서 세 번 왕복한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--language', choices=['english', 'korean'], default='english')
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    korean = args.language == 'korean'
    labels = dict(multiplayer='멀티플레이어', cancel='취소', ok='확인', campaign='캠페인', options='옵션', back='뒤로', host='로컬 전투 열기') if korean else dict(multiplayer='Multiplayer', cancel='Cancel', ok='OK', campaign='Campaign', options='Options', back='Back', host='Host Local Battle')
    command = [str(ROOT / 'cpppj/build/bin/Release/Netstorm.exe'), '--run', str(ROOT / 'assets/game-data'), '--mcp', '--window', '--no-audio', '--set',
               f'currentLanguage={args.language};SCREENW=1024;SCREENH=768;WelcomeGiven=1;tellTips=0;autoDemo=0;lastMultiplayerFort=CancelRegression;registeredSubId=6357101;lanServerAddress=127.0.0.1;lanLobbyPort={28792 if korean else 28791};gameServerPort={28892 if korean else 28891}']
    client = McpClient(command, dict(os.environ, NETSTORM_USER_DATA=str(output / 'user')))
    watchdog = threading.Timer(180, client.process.kill)  # 이번에 연 자식만 제한 시간 뒤 닫는다.
    watchdog.start()
    history = []  # 모든 실제 입력과 단계별 보고를 순서대로 보존한다.

    def call(name, **arguments):
        """도구 오류는 검증 실패로 전파한다."""
        result = client.call(name, **arguments)
        if result.get('isError'):
            raise RuntimeError(result)
        return result

    def report(label):
        """입력과 같은 실제 월드/UI 상태를 원문으로 보관한다."""
        text = call('netstorm_report')['content'][0]['text']
        (output / (label + '.tsv')).write_text(text, encoding='utf-8')
        rows = {}
        for line in text.splitlines():  # 반복 버튼·본문은 목록으로 유지한다.
            fields = line.split('\t')
            rows.setdefault(fields[0], []).append(fields[1:])
        history.append(dict(label=label, page=rows.get('page'), world=bool(rows.get('raw_session')), dialog=rows.get('current_dialog')))
        return rows

    def action(op, arg, frames=10):
        """기존 MCP 입력을 사용하며 취소 상태를 직접 바꾸지 않는다."""
        history.append(dict(op=op, arg=arg))
        call('netstorm_input', actions=[dict(op=op, arg=arg)], wait_frames=frames, screenshot=False)

    def capture(label):
        """앱이 내보낸 실제 논리 화면을 보관한다."""
        image = next(block for block in call('netstorm_screenshot')['content'] if block['type'] == 'image')
        (output / (label + '.png')).write_bytes(base64.b64decode(image['data']))

    def main_menu(label):
        """ESC 우회 없이 입력 가능한 메인 메뉴와 월드/대여 반납을 확인한다."""
        rows = report(label)
        assert rows.get('page') == [['main']] and not rows.get('raw_session') and not rows.get('mission'), history[-1]
        assert rows.get('shared_gameplay_globals') is None and rows.get('state_hud', [[]])[0][0] == '0', history[-1]
        if label != 'startup':
            forts = list((output / 'user').rglob('CancelRegression.fort'))
            assert len(forts) == 1 and b'CancelTester' in forts[0].read_bytes() and b'DiscardedName' not in forts[0].read_bytes(), '프로필 이름 보존 실패'
        capture(label)

    try:
        client.request('initialize', dict(protocolVersion='2024-11-05', capabilities={}, clientInfo=dict(name='multiplayer-cancel-check', version='1')))
        client.notify('notifications/initialized')
        call('netstorm_wait_frames', frames=20, screenshot=False)
        main_menu('startup')
        action('click', labels['multiplayer'], 25)
        assert report('initial-name').get('raw_save_fort_name')
        action('click', labels['cancel'])
        child = report('initial-name-cancelled')
        assert child.get('raw_session') and not child.get('raw_save_fort_name') and child.get('page') != [['main']]
        action('click', 'screen:228,678')
        action('text', 'CancelTester')
        action('click', labels['ok'])
        capture('profile-ready')
        for cycle in range(3):  # 동일 Fort/프로필로 반복하며 재진입 때 이름 입력이 다시 뜨지 않아야 한다.
            if cycle:
                action('click', labels['multiplayer'], 20)
                assert not report(f'reentry-{cycle}').get('raw_save_fort_name')
            action('click', 'screen:228,678')
            action('text', 'DiscardedName')
            action('click', labels['cancel'])
            assert not report(f'name-cancel-{cycle}').get('raw_save_fort_name')
            action('click', 'screen:228,698')
            action('text', '192.0.2.9')
            action('click', labels['cancel'])
            assert not report(f'address-cancel-{cycle}').get('raw_save_fort_name')
            action('click', 'screen:228,658')
            assert report(f'profile-select-{cycle}').get('page') == [['LoadMultiplayer']]
            action('click', labels['cancel'])
            assert report(f'profile-select-cancel-{cycle}').get('raw_session')
            # 표시된 프로토콜/프로필 창 하단의 실제 Cancel 영역이다(두 언어에서 동일하게 포함되는 x=95).
            action('click', 'screen:95,746', 15)
            main_menu(f'cancel-main-{cycle}')
            action('click', labels['campaign'])
            assert report(f'campaign-{cycle}').get('page') == [['UCampaign']]
            action('click', labels['back'])
            main_menu(f'campaign-back-{cycle}')
            action('click', labels['options'])
            assert len(report(f'options-{cycle}').get('raw_menu_item', [])) >= 5  # 실제 Native 옵션 항목이 열린 것을 확인한다.
            action('outside', '')
            main_menu(f'options-back-{cycle}')
        action('click', labels['multiplayer'], 20)
        action('click', 'screen:30,746')
        choice = report('connect-choice')
        assert choice.get('page') == [['lan']]
        # 번역표의 실제 생성 라벨을 읽어 호스트 버튼을 선택한다.
        buttons = [row[-1] for row in choice.get('raw_html_button', [])]
        host = next((label for label in buttons if label in ('Host Local Battle', '로컬 전투 열기', '로컬 전투 호스트')), None)
        if host is None:
            host = buttons[0]
        action('click', host)
        lobby = report('host-lobby')
        assert lobby.get('page') == [['lan']] and lobby.get('raw_session')
        capture('host-lobby')
        action('click', labels['cancel'])
        assert report('lobby-cancel').get('raw_session')
        action('click', 'screen:95,746', 15)
        main_menu('lobby-options-cancel-main')
        config = decode_file(str(output / 'user/Saves/options.cfg'))
        assert '192.0.2.9' not in config  # 명령줄 기본 주소는 영구 설정에 기록되지 않을 수 있다.
        call('netstorm_quit')
        code = client.process.wait(timeout=20)
        assert code == 0, code
        result = dict(passed=True, language=args.language, cycles=3, exitCode=code, profile='CancelTester', exeSha256=hashlib.sha256(Path(command[0]).read_bytes()).hexdigest())
        (output / 'summary.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
        print(json.dumps(result), flush=True)
    finally:
        watchdog.cancel()
        if client.process.poll() is None:
            client.process.kill()
            client.process.wait(timeout=10)
        (output / 'history.json').write_text(json.dumps(history, ensure_ascii=False, indent=2), encoding='utf-8')
        (output / 'stderr.log').write_text('\n'.join(client.stderr_lines), encoding='utf-8')


if __name__ == '__main__':
    main()
