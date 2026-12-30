# -*- coding: utf-8 -*-
"""실제 마우스·키보드 입력(Win32 SendInput)을 두 판본의 게임 창에 넣어 반응을 비교한다.

사용: python -X utf8 dotnetpj/tools/exp_real_input.py <결과 폴더> [dn,cp] [검사 이름,...]
  검사: click(짧은 클릭 100회), arrows(방향키 1초), pan(Alt·Shift+Alt·가운데 버튼 이동), edge(전체화면 가장자리), focus(비활성 창과 첫 클릭), tab(Tab 한 번),
        menu(객체 메뉴가 뜬 채 화면 끝, 넷째 인자는 누를 논리 좌표 '가로,세로')
  게임 창을 앞으로 가져와 실제 커서를 움직이므로 실행하는 동안 마우스와 키보드를 쓰지 않는다. 2026-12-27 DN 2.483에서 추가했다.
"""
import ctypes, sys, time
from ctypes import wintypes as w
from exp_mcp import Game
# 실제 입력에 쓰는 Windows user32 라이브러리이다.
U = ctypes.windll.user32
U.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
# 창 핸들을 돌려주는 함수들의 반환 형식을 HWND로 지정한다.
U.GetAncestor.restype = U.GetForegroundWindow.restype = U.WindowFromPoint.restype = w.HWND
# 창 찾기에 쓰는 WindowFromPoint와 GetAncestor의 인자 형식을 지정한다.
U.WindowFromPoint.argtypes = [w.POINT]; U.GetAncestor.argtypes = [w.HWND, w.UINT]


# SendInput에 넘기는 마우스 입력 구조체와 그 필드이다.
class MI(ctypes.Structure): _fields_ = [('dx', w.LONG), ('dy', w.LONG), ('data', w.DWORD), ('flags', w.DWORD), ('time', w.DWORD), ('extra', ctypes.c_size_t)]
# SendInput에 넘기는 키보드 입력 구조체와 그 필드이다.
class KI(ctypes.Structure): _fields_ = [('vk', w.WORD), ('scan', w.WORD), ('flags', w.DWORD), ('time', w.DWORD), ('extra', ctypes.c_size_t)]
# 마우스 입력과 키보드 입력이 자리를 함께 쓰는 공용체이다.
class IU(ctypes.Union): _fields_ = [('mi', MI), ('ki', KI)]
# 입력 종류와 본문을 담는 SendInput용 INPUT 구조체이다.
class IN(ctypes.Structure): _fields_ = [('type', w.DWORD), ('u', IU)]


# 준비한 입력 하나를 운영체제에 보낸다.
def send(item): U.SendInput(1, ctypes.byref(item), ctypes.sizeof(IN))
# 지정 플래그의 마우스 단추 입력을 만들어 보낸다.
def button(flag): item = IN(type=0); item.u.mi = MI(0, 0, 0, flag, 0, 0); send(item)


def key(vk, down=True):
    """가상 키를 누르거나 뗀다. 화살표는 확장 키 표시가 있어야 숫자판으로 읽히지 않는다."""
    flags = (0 if down else 2) | (1 if 0x21 <= vk <= 0x2e else 0)
    item = IN(type=1); item.u.ki = KI(vk, U.MapVirtualKeyW(vk, 0), flags, 0, 0); send(item)


# 키를 30ms 눌렀다가 떼는 함수이다.
def tap(vk): key(vk); time.sleep(.03); key(vk, False)


def cursor():
    """실제 커서의 화면 좌표다. 검사 도중 사람이 마우스를 움직였는지 가려낸다."""
    point = w.POINT(); U.GetCursorPos(ctypes.byref(point)); return point.x, point.y


class Window:
    """게임 창의 핸들과 클라이언트 좌표다."""

    # 프로세스 번호에 속한 보이는 게임 창을 찾아 핸들과 크기를 저장한다.
    def __init__(self, pid):
        found = []
        # 창 목록을 돌며 해당 프로세스의 폭 640 이상인 보이는 창을 모은다.
        def visit(handle, _):
            owner = w.DWORD(); U.GetWindowThreadProcessId(handle, ctypes.byref(owner))
            if owner.value == pid and U.IsWindowVisible(handle):
                rect = w.RECT(); U.GetClientRect(handle, ctypes.byref(rect))
                if rect.right >= 640: found.append((handle, rect.right, rect.bottom))
            return True
        U.EnumWindows(ctypes.WINFUNCTYPE(w.BOOL, w.HWND, w.LPARAM)(visit), 0)
        self.handle, self.width, self.height = found[0]

    # 게임 창을 앞으로 가져오며 성공 여부를 돌려준다.
    def front(self):
        for _ in range(4):  # 다른 창이 앞을 놓지 않을 때가 있어 네 번까지 다시 한다(2026-12-29 DN 2.501).
            tap(0x12)  # 앞 창을 바꿀 권한을 얻는 Alt 한 번이다.
            U.SetForegroundWindow(self.handle); time.sleep(.5)
            if U.GetForegroundWindow() == self.handle: return True
        return False

    def guard(self):
        """게임 창이 앞에 있고 커서 아래에 있을 때만 통과시킨다. 다른 프로그램 창을 누르지 않도록 2026-12-29 DN 2.501에서 추가했다."""
        point = w.POINT(); U.GetCursorPos(ctypes.byref(point))
        if U.GetForegroundWindow() != self.handle or U.GetAncestor(U.WindowFromPoint(point), 2) != self.handle:
            raise RuntimeError('게임 창이 앞에 없어 입력을 멈춤')

    # 창 안 좌표를 화면 좌표로 바꿔 실제 커서를 옮긴다.
    def move(self, x, y):
        point = w.POINT(x, y); U.ClientToScreen(self.handle, ctypes.byref(point)); U.SetCursorPos(point.x, point.y)

    # 커서를 옮기고 창이 앞에 있는지 확인한 뒤 왼쪽 단추를 눌렀다 뗀다.
    def click(self, x, y, hold=.03):
        self.move(x, y); time.sleep(.06); self.guard(); button(2); time.sleep(hold); button(4)

    def context(self, x, y):
        """오른쪽 클릭으로 객체 메뉴를 연다. 2026-12-29 DN 2.501에서 추가했다."""
        self.move(x, y); time.sleep(.1); self.guard(); button(8); time.sleep(.05); button(16)


def pids(game):
    """게임 창을 가진 프로세스 번호다. .NET 실행본도 같은 프로세스가 창을 갖는다."""
    return game.process.pid


# 게임 상태에서 카메라 위치만 돌려주는 함수이다.
def camera(game): return game.state()[0]


def begin(which, out, name, extra=()):
    """Beginning 미션을 열고 실제 클릭으로 시작 대화를 모두 닫는다."""
    g = Game(which, f'{out}/{name}-{which}', mission='Beginning', extra=extra); g.wait(250)
    window = Window(pids(g)); print(which, name, '앞 창', window.front(), window.width, window.height)
    # MCP 클릭을 쓰면 뒤의 물리 폴링이 가려지므로 시작 대화도 실제 마우스로 닫는다. 좌표는 1024x768 화면에서 읽었다.
    window.click(615, 471); g.wait(80)
    # 좌표 목록을 차례로 눌러 이어지는 안내 창을 닫는다.
    for y in (441, 441, 435, 435, 435, 431, 431, 431): window.click(553, y); g.wait(30)
    g.shot('start')
    return g, window


# 고른 검사마다 게임을 새로 띄워 실제 입력의 반응을 재는 함수이다.
def run(which, out, checks):
    # 검사 이름마다 미션을 새로 열어 해당 입력을 시험한다.
    for name in checks:
        g, window = begin(which, out, name)
        with g:
            if name == 'click':
                # 골렘을 10ms씩 100번 누른다. 누름마다 선택음이 난다.
                window.move(679, 336); time.sleep(.3); _, n = g.note('')
                # 짧은 실제 클릭을 100번 반복해 선택음이 빠지지 않는지 본다.
                for _ in range(100): button(2); time.sleep(.010); button(4); time.sleep(.05)
                g.wait(30); print(which, '짧은 클릭 100회의 선택음', sum(r[0] == 'SND' and r[2] == 'select.wav' for r in g.rows(n)))
            if name == 'arrows':
                window.move(500, 400)
                # 네 화살표 키를 한 번씩 눌러 카메라 이동량을 잰다.
                for vk, label in ((0x27, '오른쪽'), (0x28, '아래'), (0x25, '왼쪽'), (0x26, '위')):
                    a = camera(g); tap(vk); g.wait(10); b = camera(g)
                    print(which, label, '한 번', (b[0] - a[0], b[1] - a[1]))
                # 창 메시지의 자동 반복을 흉내 내 33ms마다 누름을 30번 넣는다.
                a = camera(g)
                # 33ms 간격의 누름을 30번 보내 키 자동 반복을 흉내 낸다.
                for _ in range(30): key(0x25); time.sleep(.033)
                key(0x25, False); g.wait(10); b = camera(g); print(which, '왼쪽 누름 30번', (b[0] - a[0], b[1] - a[1]))
            if name == 'pan':
                # Alt, Alt+Shift, 가운데 단추로 화면을 끄는 동작을 각각 잰다.
                for label, down, up in (('Alt', lambda: key(0x12), lambda: key(0x12, False)), ('Alt+Shift', lambda: (key(0x10), key(0x12)), lambda: (key(0x12, False), key(0x10, False))),
                                        ('가운데', lambda: button(0x20), lambda: button(0x40))):
                    window.move(350, 300); time.sleep(.2); g.wait(5); a = camera(g); down(); g.wait(20); b = camera(g); up(); g.wait(20); c = camera(g)
                    print(which, label, '20프레임 이동', (b[0] - a[0], b[1] - a[1]), '뗀 뒤', (c[0] - b[0], c[1] - b[1]))
            if name == 'tab':
                before = camera(g); tap(9); g.wait(10); print(which, 'Tab', before, camera(g))
            if name == 'edge':
                # Alt+Enter로 전체화면에 들어가 화면 끝에서 1초 머문 이동량과 팝업·상단 메뉴 관문을 본다.
                key(0x12); tap(0x0d); key(0x12, False); time.sleep(2); g.wait(30); full = Window(pids(g)); print(which, '전체화면', full.width, full.height)
                spots = {'오른쪽': (full.width - 1, full.height // 2), '위': (full.width // 2, 0), '모서리': (full.width - 1, full.height - 1)}
                middle = (full.width // 2, full.height // 2)
                # 화면 가장자리에 커서를 두었을 때의 스크롤 양을 위치별로 잰다.
                for label, spot in spots.items():
                    full.move(*middle); g.wait(10); a = camera(g); full.move(*spot); g.wait(75); b = camera(g); full.move(*middle); g.wait(5); print(which, label, '75프레임', (b[0] - a[0], b[1] - a[1]))
                key(0x10); a = camera(g); full.move(*spots['모서리']); g.wait(20); b = camera(g); key(0x10, False); full.move(*middle); print(which, 'Shift 모서리', (b[0] - a[0], b[1] - a[1]))
                tap(0x1b); g.wait(20); g.shot('menu'); a = camera(g); full.move(*spots['위']); g.wait(40); b = camera(g); g.shot('menu2'); print(which, '상단 메뉴에서 위', (b[0] - a[0], b[1] - a[1]))
                full.move(*middle); tap(0x1b); g.wait(10); button(8); time.sleep(.05); button(16); g.wait(20); g.shot('popup'); a = camera(g); full.move(0, full.height // 2); g.wait(40); b = camera(g); g.shot('popup2')
                print(which, '오른쪽 클릭 메뉴에서 왼쪽', (b[0] - a[0], b[1] - a[1]))
            if name == 'menu':
                # 우리 편 건물의 객체 메뉴가 떠 있는 동안 화면 끝에 머문다. 이동 0이 원문 동작이다.
                key(0x12); tap(0x0d); key(0x12, False); time.sleep(2); g.wait(30); full = Window(pids(g)); g.shot('before')
                x, y = map(int, (sys.argv[4] if len(sys.argv) > 4 else '408,325').split(','))
                scale = min(full.width / 1024, full.height / 768); scale = max(1, int(scale)) if which == 'dn' else scale; x, y = round((full.width - 1024 * scale) / 2 + x * scale), round((full.height - 768 * scale) / 2 + y * scale)  # 여백을 둔 화면의 물리 좌표다. DN은 정수 배율이다(D8).
                full.move(x, y); g.wait(10); spot = cursor(); button(8); time.sleep(.05); button(16); g.wait(20); print(which, '커서', (x, y), spot, cursor()); g.shot('open'); a = camera(g)
                full.move(0, full.height // 2); g.wait(40); b = camera(g); g.shot('edge'); print(which, '객체 메뉴에서 왼쪽', (b[0] - a[0], b[1] - a[1]))
            if name == 'focus':
                import subprocess
                other = subprocess.Popen(['notepad.exe']); time.sleep(1.5); note = Window(other.pid); U.SetWindowPos(note.handle, 0, 0, 0, 700, 200, 0); U.SetWindowPos(window.handle, 0, 100, 250, 0, 0, 1); note.front()
                window.move(679, 336); time.sleep(.2); _, n = g.note('')
                print(which, '비활성', U.GetForegroundWindow() != window.handle); button(2); time.sleep(.05); button(4); time.sleep(.5); g.wait(20)
                print(which, '활성화 클릭의 선택음', sum(r[0] == 'SND' and r[2] == 'select.wav' for r in g.rows(n)), '활성', U.GetForegroundWindow() == window.handle)
                button(2); time.sleep(.05); button(4); g.wait(20); print(which, '둘째 클릭까지', sum(r[0] == 'SND' and r[2] == 'select.wav' for r in g.rows(n))); other.kill()
        print(which, name, 'exit', g.exit)


if __name__ == '__main__':
    # 시험할 판본 목록으로, 기본값은 DN과 cpppj이다.
    sides = (sys.argv[2] if len(sys.argv) > 2 else 'dn,cp').split(',')
    # 판본마다 지정한 검사들을 실행한다.
    for side in sides: run(side, sys.argv[1], (sys.argv[3] if len(sys.argv) > 3 else 'click,arrows,pan,tab,focus').split(','))
