#!/usr/bin/env python3
"""실제 CPP 창에서 메인 메뉴 → 미션 → 메인 메뉴로 다녀오며 두 지식 창을 확인한다.

메인 메뉴의 지식 창은 모든 유닛이 밝고, 미션 안 F6은 보유하지 않은 유닛이 흐려야 한다. 창 조회 도구의 응답도 함께 본다.
사용: python tools/mcp_cpp_main_menu_knowledge_smoke.py --output extracted/<새 폴더> [--exe Netstorm.exe] [--game 게임 폴더]
2026-12-30 CP1593(CP-KNOW-1) 확인용으로 추가했다.
"""
import argparse
import base64
import json
import os
from pathlib import Path
import threading

from mcp_cpp_smoke import McpClient

# 저장소 최상위 폴더 경로이다.
ROOT = Path(__file__).resolve().parents[1]
# 미션 시작 안내만 닫는 단추다. 승패나 다음 미션 단추는 고르지 않는다.
SAFE_BUTTONS = ('MORE', 'More', 'OK', 'Ok', 'ok', 'Play Mission')


def main():
    """한 프로세스에서 순서대로 실행하고 관측만으로 판정한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--exe', type=Path, default=ROOT/'cpppj/build/bin/Release/Netstorm.exe')
    parser.add_argument('--game', type=Path, default=ROOT/'assets/game-data')
    args = parser.parse_args()
    output = args.output.resolve(); output.mkdir(parents=True, exist_ok=False)
    settings = 'currentLanguage=english;WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;maxFPS=40'
    client = McpClient([str(args.exe.resolve()), '--run', str(args.game.resolve()), '--mcp', '--window', '--no-audio', '--set', settings], dict(os.environ, NETSTORM_USER_DATA=str(output/'user')))
    watchdog = threading.Timer(100, client.process.kill)  # 응답이 멈추면 이번에 연 게임만 끝낸다.
    watchdog.start()

    def call(name, **arguments):
        """도구 오류를 성공으로 세지 않는다."""
        reply = client.call(name, **arguments)
        if reply.get('isError'):
            raise RuntimeError(str(reply))
        return reply

    def rows():
        """현재 보고의 행을 이름별로 모은다."""
        result = {}
        # 보고 텍스트의 줄을 탭으로 나눠 첫 열 이름별로 쌓는다.
        for line in call('netstorm_report')['content'][0]['text'].splitlines():
            fields = line.split('\t'); result.setdefault(fields[0], []).append(fields[1:])
        return result

    def act(op, argument='', frames=10):
        """앱 입력 경로로 한 동작을 보내고 몇 프레임 기다린다."""
        call('netstorm_input', actions=[dict(op=op, arg=argument)], wait_frames=frames, screenshot=False)

    def units():
        """보이는 유닛 카드를 {번호: 흐림 여부}로 돌려준다."""
        result = {}
        # 메뉴 항목 중 보이는 유닛 생산 명령만 골라 흐림 여부를 합친다.
        for _, _, flags, command, parameter, visible, *_ in rows().get('raw_menu_item', []):
            if visible == '1' and int(command) == 0x02000017 and 0 < int(parameter) < 256:
                result[int(parameter)] = result.get(int(parameter), False) or bool(int(flags) & 0x200)
        return result

    def picture(name):
        """논리 화면을 결과 폴더에 저장한다."""
        block = next(item for item in call('netstorm_screenshot')['content'] if item['type'] == 'image')
        (output/f'{name}.png').write_bytes(base64.b64decode(block['data']))

    def dialog():
        """창 조회 도구의 구조화 응답이다."""
        reply = call('netstorm_dialog')
        return reply.get('structuredContent') or json.loads(reply['content'][0]['text'])

    def open_menu():
        """도움말 메뉴에서 지식을 눌러 연다."""
        act('click', 'Help'); act('click', 'Knowledge')

    result = {}
    try:
        client.request('initialize', {'protocolVersion': '2024-11-05', 'capabilities': {}, 'clientInfo': {'name': 'knowledge1593', 'version': '1'}})
        client.notify('notifications/initialized')
        for _ in range(60):  # 시작 그림이 끝나 메인 메뉴가 될 때까지 기다린다.
            call('netstorm_wait_frames', frames=10, screenshot=False)
            if rows().get('page') == [['main']]:
                break
        open_menu(); before = units(); picture('main-before'); result['dialog'] = dialog(); act('esc'); result['escClosed'] = not units()
        act('script-command', 'MissionBegin,thewarbegins')
        for _ in range(60):  # 시작 안내를 닫고 실제 미션 단계가 될 때까지 기다린다.
            call('netstorm_wait_frames', frames=10, screenshot=False); state = rows()
            if state.get('phase') == [['4']] and 'raw_session' in state and state.get('paused') == [['0']]:
                break
            labels = {row[-1] for row in state.get('raw_html_button', []) if row} | {row[0] for row in state.get('control', []) if row}
            selected = next((item for item in SAFE_BUTTONS if item in labels), None)
            if selected:
                act('click', selected, 5)
        act('key', 'f6'); mission = units(); picture('mission-f6'); act('click', 'screen:780,300')  # 카드 밖을 눌러 닫는다.
        result['missionClosed'] = not units(); act('esc'); act('click', 'Game'); act('click', 'Leave Mission'); act('click', 'Main Menu', 30)
        for _ in range(20):  # 월드가 정리되고 메인 메뉴로 돌아올 때까지 기다린다.
            state = rows()
            if state.get('page') == [['main']] and 'raw_session' not in state:
                break
            call('netstorm_wait_frames', frames=10, screenshot=False)
        open_menu(); after = units(); picture('main-after'); act('click', 'screen:10,590'); result['outsideClosed'] = not units() and rows().get('page') == [['main']]
        call('netstorm_quit'); result['exit'] = client.process.wait(timeout=30)
        result.update(units=len(before), missionDim=sum(mission.values()), missionUnits=len(mission))
        result['checks'] = dict(allBright=len(before) > 20 and not any(before.values()), sameAfterMission=after == before, missionKeepsDim=set(mission) == set(before) and any(mission.values()),
                                escClosed=result['escClosed'], missionClosed=result['missionClosed'], outsideClosed=result['outsideClosed'], dialogKind=[item['kind'] for item in result['dialog'].get('dialogs', [])] == ['knowledge'], exit=result['exit'] == 0)
    finally:
        watchdog.cancel()
        if client.process.poll() is None:
            client.process.kill(); client.process.wait(timeout=10)
        (output/'result.json').write_text(json.dumps(result, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
        (output/'stderr.log').write_text('\n'.join(client.stderr_lines), encoding='utf-8')
    print(json.dumps({key: result[key] for key in ('checks', 'units', 'missionUnits', 'missionDim')}, ensure_ascii=False))
    return int(not all(result['checks'].values()))


if __name__ == '__main__':
    raise SystemExit(main())
