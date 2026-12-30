"""CPP 실제 창에서 물리 오른쪽 클릭과 왼쪽 길게 누르기의 결과를 대조한다.

Windows 대화형 세션과 Release 제품이 필요하다. AGENTS.md 실행 확인 규칙을 적용한다.
MCP는 보고/캡처/ESC·카메라 키에만 쓰며 마우스 사건은 자체 전경 창에 물리 입력으로 보낸다.
--prepare-only는 게임 실행 없이 원본 TEST02 맵을 격리 사본에 준비한다.
"""
import argparse
import base64
from contextlib import nullcontext
import ctypes
import hashlib
import json
import math
import os
from pathlib import Path
import shutil
import sys
import threading
import time
from ctypes import wintypes

ROOT = Path(__file__).resolve().parents[2]  # 보호 원본과 검사 산출물을 구별하는 저장소 루트다.
sys.path[:0] = [str(ROOT / 'tools'), str(ROOT / 'tools/testing')]
from mcp_cpp_smoke import McpClient
from native_menu_start import USER, visible_window, click_window
from cpp_solo_entry_smoke import BUTTONS  # 기존 진입 검사와 같은 실제 안내 버튼 목록이다.
from cpp_carrier_hover_smoke import variant  # 크리스탈 검사는 격리 사본의 명시 타입 교환을 재사용한다.

BINARY = ROOT / 'cpppj/build/bin/Release/Netstorm.exe'  # 복원 제품만 실행한다.
WORLD_CASES = (  # TEST02 원래 배치의 일반 월드 대상이다. 공중 공격3종은 포함하지 않는다.
    ('priest', 'priest', None), ('unit', 'windWalker', None),
    ('temple', 'thunderVortex', None), ('workshop', 'windFactory', None),
    ('generator', 'windBattery', None), ('residence', 'residence', None),
    ('bridge', 'bridge', (119, 146)), ('edge-farm', 'edgeFarm', (123, 160)),
    ('geyser', 'geyser', (144, 185)),
)


def save(path, value):
    """사례 요약과 실패 원시의 메타데이터를 UTF-8로 보존한다."""
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def rows(text, name):
    """같은 보고서의 반복 행을 순서대로 읽으며 다른 프레임과 섞지 않는다."""
    return [line.split('\t')[1:] for line in text.splitlines() if line.startswith(name + '\t')]


def value(text, name):
    """단일 행을 읽고 없는 필드는 명시적으로 거부한다."""
    found = rows(text, name)
    assert len(found) == 1, (name, found)
    return found[0]


def menu_signature(text):
    """메뉴의 실제 대상 SID/타입·제목·표시 명령/라벨을 읽는다. 매번 새 Form/노드 번호는 비교하지 않는다."""
    objects = {int(row[0]): row[1:] for row in rows(text, 'object')}
    roots = [row for row in rows(text, 'raw_menu_object') if int(row[1])]
    assert len(roots) == 1, ('객체 메뉴 수', roots)
    token, sid = roots[0][:2]
    headings = [row[-1] for row in rows(text, 'raw_menu_heading') if row[0] == token]
    entries = [(int(row[3]), row[6], bool(int(row[2]) & 0x200)) for row in rows(text, 'raw_menu_item') if row[0] == token and row[5] == '1']
    assert entries and headings
    return {'sid': int(sid), 'kind': objects[int(sid)][0], 'title': headings[0], 'items': entries}


def prepare_data(folder):
    """배포 자산 사본에 보호 원본의 현재 TEST02 두 파일만 덮어써 실제 사용자 테스트 맵을 사용한다."""
    data = folder / 'data'
    shutil.copytree(ROOT / 'assets/game-data', data)
    sources = {}  # 자산 준비본의 옛 TEST02와 현재 원본 맵을 혼동하지 않을 해시다.
    # TEST02 맵과 대본을 원본에서 복사하고 SHA를 기록한다.
    for name in ('TEST02.fort', 'TEST02.english'):
        source = ROOT / 'originals/d' / name
        shutil.copyfile(source, data / 'd' / name)
        sources[name] = hashlib.sha256(source.read_bytes()).hexdigest()
    save(folder / 'data-sources.json', sources)
    return data


class NativeGame:
    """검사 한 개가 만든 게임/PID·마우스·MCP 수명만 관리한다."""

    def __init__(self, folder, data, mission='TEST02', settings=''):
        """자체 사용자 폴더와 유한 감시 시간을 사용하며 실제 Saved Games를 열지 않는다."""
        self.folder = folder  # 이번 프로세스의 보고/화면 경로다.
        folder.mkdir(parents=True)
        self.done = threading.Event()  # 시작 화면 통과 뒤 보조 클릭을 멈추는 신호다.
        self.previous_pointer = wintypes.POINT()  # 종료 시 검사 전 포인터 위치로 복원한다.
        USER.GetCursorPos(ctypes.byref(self.previous_pointer))
        command = [str(BINARY), '--run', str(data), '--window', '--no-audio', '--mcp', '--set',
                   'SCREENW=1024;SCREENH=768;WelcomeGiven=1;autoDemo=0;tellTips=0;language=1;' + settings]
        if mission:
            command += ['--mission', mission]
        self.client = McpClient(command, {**os.environ, 'NETSTORM_USER_DATA': str(folder / 'user')})  # 기존 프로토콜을 그대로 쓴다.
        self.timer = threading.Timer(300, self.kill)  # 프로토콜 무응답도 자체 PID만 정리한다.
        self.timer.start()
        threading.Thread(target=self.bootstrap, daemon=True).start()
        try:
            self.client.request('initialize', {'protocolVersion': '2024-11-05', 'capabilities': {}, 'clientInfo': {'name': 'physical-long-press-check', 'version': '1'}})
            self.client.notify('notifications/initialized')
            self.report('boot')
            self.done.set()
            self.handle = visible_window(self.client.process.pid)  # 관측된 자체 게임 창만 입력 대상으로 쓴다.
            assert self.handle
            self.foreground()
        except Exception:
            self.done.set();self.timer.cancel();self.kill();self.client.process.wait()
            (self.folder / 'stderr.log').write_text('\n'.join(self.client.stderr_lines), encoding='utf-8')
            raise

    def kill(self):
        """살아 있는 자체 프로세스만 강제로 정리한다. 정상 종료로 세지 않는다."""
        if self.client.process.poll() is None:
            self.client.process.kill()

    def bootstrap(self):
        """검사 PID의 시작 스플래시만 기존 전용 도구로 넘긴다."""
        # 검사가 끝나지 않은 동안 게임 창을 찾아 클릭해 시작 화면을 넘긴다.
        while not self.done.wait(1):
            handle = visible_window(self.client.process.pid)
            if handle:
                click_window(handle, physical=False)

    def foreground(self):
        """전경 창을 확인하고 확보 실패 시 다른 앱에 입력하지 않는다."""
        USER.SetForegroundWindow(self.handle)
        time.sleep(.15)
        assert USER.GetForegroundWindow() == self.handle, '자체 게임 창의 전경 확보 실패'

    def report(self, name):
        """현재 실제 프레임의 보고를 원시 TSV로 보존한다."""
        reply = self.client.call('netstorm_report')
        assert not reply.get('isError'), reply
        text = reply['content'][0]['text']
        (self.folder / (name + '.tsv')).write_text(text, encoding='utf-8')
        return text

    def screenshot(self, name):
        """MCP의 설명 텍스트와 이미지 블록을 구별해 실제 게임 PNG를 저장한다."""
        result = self.client.call('netstorm_screenshot')
        block = next(item for item in result['content'] if item['type'] == 'image')
        (self.folder / (name + '.png')).write_bytes(base64.b64decode(block['data']))

    def click(self, x, y, seconds=.08, right=False):
        """논리1:1 점에서 실제 WM 버튼 누름/뗌이 생기도록 자체 전경 창만 조작한다."""
        USER.SetThreadDpiAwarenessContext.argtypes = [ctypes.c_void_p]
        USER.SetThreadDpiAwarenessContext.restype = ctypes.c_void_p
        USER.SetThreadDpiAwarenessContext(ctypes.c_void_p(-4))  # 검사 스레드만 Per-Monitor V2로 맞춰 RDP DPI 좌표 가상화를 피한다.
        self.foreground()
        assert 0 <= x < 1024 and 0 <= y < 768, (x, y)
        rect = wintypes.RECT()
        assert USER.GetClientRect(self.handle, ctypes.byref(rect)) and (rect.right, rect.bottom) == (1024, 768), '실제 클라이언트와 논리 입력 크기가 다름'
        point = wintypes.POINT(round(x), round(y))
        USER.ClientToScreen(self.handle, ctypes.byref(point))
        USER.SetCursorPos(point.x, point.y)
        time.sleep(.06)
        USER.WindowFromPoint.argtypes = [wintypes.POINT];USER.WindowFromPoint.restype = wintypes.HWND
        USER.GetAncestor.argtypes = [wintypes.HWND, wintypes.UINT];USER.GetAncestor.restype = wintypes.HWND
        hit = USER.GetAncestor(USER.WindowFromPoint(point), 2)  # GA_ROOT의 실제 점 소유자다.
        if hit != self.handle:
            USER.GetWindowRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
            bounds = wintypes.RECT();USER.GetWindowRect(self.handle, ctypes.byref(bounds))
            cursor = wintypes.POINT();USER.GetCursorPos(ctypes.byref(cursor))
            owner = wintypes.DWORD();USER.GetWindowThreadProcessId(hit, ctypes.byref(owner))
            target_owner = wintypes.DWORD();USER.GetWindowThreadProcessId(self.handle, ctypes.byref(target_owner))
            USER.GetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
            USER.GetClassNameW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
            title = ctypes.create_unicode_buffer(512);kind = ctypes.create_unicode_buffer(128)
            USER.GetWindowTextW(hit,title,len(title));USER.GetClassNameW(hit,kind,len(kind))
            save(self.folder / 'input-point-failure.json', {'logical': [x, y], 'screen': [point.x, point.y], 'cursor': [cursor.x, cursor.y], 'window': [bounds.left, bounds.top, bounds.right, bounds.bottom], 'target': self.handle, 'clientPid': target_owner.value, 'hit': hit, 'hitPid': owner.value, 'hitTitle': title.value, 'hitClass': kind.value, 'foreground': USER.GetForegroundWindow(), 'client': [rect.right, rect.bottom]})
            raise AssertionError('물리 입력점이 자체 창 밖임')
        USER.mouse_event(8 if right else 2, 0, 0, 0, 0)
        try:
            time.sleep(seconds)
        finally:
            USER.mouse_event(16 if right else 4, 0, 0, 0, 0)
        time.sleep(.15)

    def keys(self, key, count=1):
        """일반 게임 키만 MCP FIFO에 넣는다. 마우스 검사 폴링 공급자는 설정하지 않는다."""
        actions = [{'op': 'esc', 'arg': ''}] if key == 'esc' else [{'op': 'key', 'arg': key}, {'op': 'keyup', 'arg': key}]
        self.client.call('netstorm_input', actions=actions * count, wait_frames=3, screenshot=False)

    def enter(self):
        """표시된 브리핑의 실제 버튼을 누르고 정상 미션 상태까지 기다린다."""
        # 최대 20번 보고를 읽어 미션이 시작될 때까지 브리핑 버튼을 누른다.
        for index in range(20):
            text = self.report('entry-' + str(index))
            if value(text, 'phase') == ['4'] and value(text, 'paused') == ['0']:
                return text
            buttons = [row for row in rows(text, 'raw_html_button') if row[-2] == '1' and row[-1] in set(BUTTONS) | {'OK', 'Ok', 'Continue', 'Go!'}]
            if buttons:
                button = buttons[-1]
                self.click((int(button[6]) + int(button[8])) / 2, (int(button[7]) + int(button[9])) / 2)
            time.sleep(.2)
        raise AssertionError('브리핑 뒤 정상 미션 진입 실패')

    def camera_point(self, kind, cell=None):
        """현재 보고의 실제 월드/카메라 좌표로 후보를 계산하고 화면 밖 대상은 일반 방향키로 가져온다."""
        # 대상이 화면에 보일 때까지 최대 4번 위치를 계산하고 카메라를 옮긴다.
        for index in range(4):
            text = self.report('locate-' + kind + '-' + str(index))
            camera = [int(item) for item in value(text, 'camera')]
            objects = [row for row in rows(text, 'object') if row[1] == kind]
            assert objects, ('맵에 대상 없음', kind)
            own = [row for row in objects if row[2] == '1']
            target = own[0] if own else objects[0]
            x = (cell[0] - .5) * 16 if cell else float(target[6]) * 16 - 16
            y = (cell[1] - .5) * 11 if cell else float(target[7]) * 11 - 11
            x -= camera[0]
            y -= camera[1]
            if 85 < x < 980 and 10 < y < 640:
                return x, y
            if x <= 85 or x >= 980:
                self.keys('left' if x <= 85 else 'right', min(40, max(1, math.ceil(abs(x - 520) / 32))))
            if y <= 10 or y >= 640:
                self.keys('up' if y <= 10 else 'down', min(30, max(1, math.ceil(abs(y - 340) / 32))))
        raise AssertionError(('방향키로 대상을 화면 안으로 가져오지 못함', kind, x, y))

    def find_object(self, name, kind, cell=None):
        """실제 오른쪽 메뉴에서 종류가 확인된 불투명 점과 대상 SID를 반환한다."""
        point = self.camera_point(kind, cell)
        signature = None
        candidates = [(0, 0), (0, -16), (16, 0), (-16, 0), (0, 16), (16, -16), (-16, -16), (0, -32)]  # 투명 중심인 그림도 실제 불투명 점을 찾는다.
        # 후보 좌표를 차례로 오른쪽 클릭해 객체 메뉴가 열리는 점을 찾는다.
        for index, (dx, dy) in enumerate(candidates):
            x, y = point[0] + dx, point[1] + dy
            self.click(x, y, right=True)
            text = self.report(name + '-right-' + str(index))
            roots = [row for row in rows(text, 'raw_menu_object') if int(row[1])]
            if roots:
                observed = menu_signature(text)
                self.keys('esc')
                if observed['kind'] == kind:
                    signature = observed
                    point = x, y
                    break
        assert signature is not None, ('오른쪽 클릭의 실제 대상 선택 실패', name)
        return point, signature

    def compare_object(self, name, kind, cell=None):
        """원래 오른쪽 클릭의 실제 대상/메뉴와 같은 자리의 물리 길게 누르기를 비교한다."""
        point, signature = self.find_object(name, kind, cell)
        self.click(*point, seconds=1.7)
        held = self.report(name + '-held')
        actual = menu_signature(held)
        assert actual == signature, (name, signature, actual)
        assert value(held, 'paused') == ['0'] and value(held, 'mouse_cursor')[1] == '1'
        self.screenshot(name + '-held')
        self.keys('esc')
        result = {'name': name, 'point': point, 'signature': actual, 'holdSeconds': 1.7, 'route': 'physical mouse'}
        save(self.folder / (name + '.json'), result)
        print(json.dumps(result, ensure_ascii=False), flush=True)
        return result

    def close(self):
        """정상 종료 코드와 stderr를 보존하고 예외에서도 물리 버튼과 자체 PID를 반납한다."""
        self.done.set()
        try:
            if self.client.process.poll() is None:
                self.client.call('netstorm_quit')
                self.client.process.wait(timeout=20)
            assert self.client.process.returncode == 0, self.client.stderr_lines[-10:]
        finally:
            self.timer.cancel()
            USER.mouse_event(4, 0, 0, 0, 0)
            self.kill()
            self.client.process.wait()
            USER.SetCursorPos(self.previous_pointer.x, self.previous_pointer.y)
            (self.folder / 'stderr.log').write_text('\n'.join(self.client.stderr_lines), encoding='utf-8')
            save(self.folder / 'process.json', {'pid': self.client.process.pid, 'exit': self.client.process.returncode})


def ui_signature(text):
    """UI 도움말/생산 정보의 현재 표시 명령·문구를 읽고 할당 토큰은 비교하지 않는다."""
    entries = [(int(row[3]), row[6], bool(int(row[2]) & 0x200)) for row in rows(text, 'raw_menu_item') if row[5] == '1']
    assert entries, '표시된 UI 메뉴 없음'
    return {'headings': [row[-1] for row in rows(text, 'raw_menu_heading')], 'items': entries}


def compare_ui(game, name, point, expected):
    """현재 UI의 물리 우클릭과 길게 누르기를 같은 표시 결과로 비교한다."""
    game.click(*point, right=True)
    direct = ui_signature(game.report(name + '-right'))
    assert any(expected in item[1] for item in direct['items']) or expected in direct['headings'], direct
    game.keys('esc')
    game.click(*point, seconds=1.7)
    held = ui_signature(game.report(name + '-held'))
    assert direct == held, (name, direct, held)
    game.screenshot(name + '-held')
    game.keys('esc')
    result = {'name': name, 'point': point, 'signature': held}
    save(game.folder / (name + '.json'), result)
    print(json.dumps(result, ensure_ascii=False), flush=True)
    return result


def observe_hold(game, name, point, move=False):
    """왼쪽 버튼을 실제로 누른 동안 초기·이동 후·기한 후 상태를 관측한다."""
    game.foreground()
    target = wintypes.POINT(round(point[0]), round(point[1]))
    USER.ClientToScreen(game.handle, ctypes.byref(target));USER.SetCursorPos(target.x, target.y)
    time.sleep(.06)
    USER.mouse_event(2, 0, 0, 0, 0)
    try:
        time.sleep(.25)
        early = game.report(name + '-early')
        if move:
            USER.SetCursorPos(target.x + 12, target.y)
            time.sleep(.15)
        moved = game.report(name + '-moved')
        time.sleep(1.5)
        late = game.report(name + '-late')
    finally:
        USER.mouse_event(4, 0, 0, 0, 0)
    time.sleep(.15)
    game.screenshot(name + '-late')
    return early, moved, late


def run_ui(out, data, disabled=False):
    """UI 도움말/생산 항목·짧은 클릭·이동 취소와 기능 끔을 실제 입력으로 검증한다."""
    game = NativeGame(out / 'run', data, settings='longPressRightClick=0;' if disabled else '')
    results = []  # 부분 완료와 전체 완료를 구별할 관측이다.
    error = None
    try:
        game.enter()
        if not disabled:
            results.append(compare_ui(game, 'budget-help', (40, 10), 'Storm Power Available'))
        point, priest = game.find_object('regression-priest', 'priest')
        assert value(game.report('before-short'), 'selected') == ['0']
        if disabled:
            early, _, late = observe_hold(game, 'disabled', point)
            assert value(early, 'selected') == [str(priest['sid'])], '꺼짐에서 누름 즉시 선택되지 않음'
            assert value(late, 'selected') == [str(priest['sid'])] and value(late, 'raw_menus')[:3] == ['0', '0', '0']
            results.append({'name': 'disabled-immediate', 'sid': priest['sid'], 'earlySelected': True, 'noLongPressMenu': True})
        else:
            game.click(*point)
            short = game.report('short-click')
            assert value(short, 'selected') == [str(priest['sid'])] and value(short, 'raw_menus')[:3] == ['0', '0', '0']
            results.append({'name': 'short-click', 'sid': priest['sid']})
            game.click(*point, right=True)  # 선택 모드의 원래 오른쪽 누름으로 해제한다.
            assert value(game.report('selection-cleared'), 'selected') == ['0']
            early, moved, late = observe_hold(game, 'movement-cancel', point, move=True)
            assert value(early, 'selected') == ['0'], '기한 전에 왼쪽 누름이 전달됨'
            assert value(moved, 'selected') == [str(priest['sid'])], '이동 허용치 초과 뒤 원래 누름 누락'
            assert value(late, 'raw_menus')[:3] == ['0', '0', '0'] and value(late, 'selected') == [str(priest['sid'])]
            results.append({'name': 'movement-cancel', 'earlyPending': True, 'movedSelected': True, 'noLateMenu': True})
            game.click(*point, right=True)
            text = game.report('production-ready')
            items = [row for row in rows(text, 'raw_production_item') if row[2] == '133']
            assert len(items) == 1, items
            item = items[0]
            icon = ((int(item[3]) + int(item[5])) / 2, (int(item[4]) + int(item[6])) / 2)
            results.append(compare_ui(game, 'production-icon', icon, 'Golem Level I'))
            game.keys('f3');game.keys('enter')  # 원래 Chat 표시/입력줄 경로로 실제 도움말 버튼을 연다.
            results.append(compare_ui(game, 'chat-helper-button', (90, 760), 'Chat Helper'))
    except Exception as failure:
        error = repr(failure)
        raise
    finally:
        game.close()
        save(out / 'summary.json', {'results': results, 'error': error, 'passed': error is None, 'exit': game.client.process.returncode, 'binarySha256': hashlib.sha256(BINARY.read_bytes()).hexdigest()})


def run_cases(out, data, mission, cases, editor=False):
    """각 사례를 같은 실제 Session에서 검사하고 실패해도 정상 종료와 부분 원시를 보존한다."""
    game = NativeGame(out / 'run', data, mission, settings='mayEditMissions=1;' if editor else '')
    results = []  # 정상 종료 뒤에도 사례별 결과를 확인할 수 있는 관측이다.
    error = None  # 부분 성공을 전체 성공으로 세지 않을 실패 원인이다.
    try:
        if editor:
            for command in ('AskEditFort,0', 'ReadFort,TEST02'):  # 메인 Edit와 맵 행이 쓰는 정상 명령만 실행한다.
                reply = game.client.call('netstorm_input', actions=[{'op': 'script-command', 'arg': command}], wait_frames=10, screenshot=False)
                assert not reply.get('isError'), reply
            text = game.report('editor-entered')
            assert value(text, 'raw_world_modes') == ['1', '1'] and value(text, 'page') == ['editor']
        else:
            game.enter()
        # 사례마다 대상 객체의 두 조작 결과를 비교해 모은다.
        for case in cases:
            results.append(game.compare_object(*case))
    except Exception as failure:
        error = repr(failure)
        raise
    finally:
        game.close()
        save(out / 'summary.json', {'mission': mission, 'results': results, 'error': error, 'passed': error is None and len(results) == len(cases), 'exit': game.client.process.returncode, 'binarySha256': hashlib.sha256(BINARY.read_bytes()).hexdigest()})


def main():
    """새 출력 경로에 준비·실행·실패를 구별해 기록한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--data-root', type=Path)
    parser.add_argument('--prepare-only', action='store_true')
    parser.add_argument('--mode', choices=('world', 'altar', 'obelisk', 'crystal', 'ui', 'off', 'editor'), default='world')
    parser.add_argument('--only', help='선택한 사례 이름만 쉼표로 지정해 미확인 범위만 실행한다.')
    args = parser.parse_args()
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=False)
    (out / 'tool-at-launch.py').write_bytes(Path(__file__).read_bytes())
    data = args.data_root.resolve() if args.data_root else prepare_data(out)
    assert all(data != (ROOT / name).resolve() and (ROOT / name).resolve() not in data.parents for name in ('originals', 'originalCD'))
    if args.prepare_only:
        print(str(data))
        return
    if args.mode in ('ui', 'off'):
        run_ui(out, data, disabled=args.mode == 'off')
        return
    mission = {'world': 'TEST02', 'altar': 'breakingthrough', 'obelisk': 'dissolvedalliance', 'crystal': 'TEST02', 'editor': ''}[args.mode]
    groups = {'world': WORLD_CASES, 'altar': (('altar', 'altar', (163, 123)),), 'obelisk': (('obelisk', 'buried', (88, 119)),), 'crystal': (('crystal', 'nugget', (144, 185)),), 'editor': (('editor-priest', 'priest', None), ('editor-workshop', 'windFactory', None), ('editor-bridge', 'bridge', (119, 146)))}  # 원본 배치와 명시 변형의 검사 목록이다.
    cases = groups[args.mode]
    if args.only:
        requested = set(args.only.split(','))
        cases = tuple(case for case in cases if case[0] in requested)
        assert {case[0] for case in cases} == requested, requested
    with variant(data, {'geyser': 'nugget'}, out / 'variant') if args.mode == 'crystal' else nullcontext():
        run_cases(out, data, mission, cases, editor=args.mode == 'editor')


if __name__ == '__main__':
    main()
