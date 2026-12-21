"""고정 시계의 네이티브 스플래시를 소유 창의 클릭으로 통과시키는 검사 경계다."""
import ctypes
from ctypes import wintypes
import subprocess
import time

# 이 검사에서 시작한 PID의 창만 조작하는 Win32 API다.
USER = ctypes.WinDLL('user32', use_last_error=True)
ENUM = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
USER.EnumWindows.argtypes = [ENUM, wintypes.LPARAM]
USER.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
USER.IsWindowVisible.argtypes = [wintypes.HWND]
USER.GetClientRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
USER.PostMessageW.argtypes = [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM]
USER.PostMessageW.restype = wintypes.BOOL
USER.GetForegroundWindow.restype = wintypes.HWND
USER.SetForegroundWindow.argtypes = [wintypes.HWND]
USER.ClientToScreen.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.POINT)]
USER.GetCursorPos.argtypes = [ctypes.POINTER(wintypes.POINT)]
USER.SetCursorPos.argtypes = [ctypes.c_int, ctypes.c_int]
USER.mouse_event.argtypes = [wintypes.DWORD, wintypes.DWORD, wintypes.DWORD, wintypes.DWORD, ctypes.c_size_t]


def click_window(handle, *, physical):
    """자체 창 좌상단을 클릭한다. SDL의 상태 폴링에는 전경 창의 실제 입력을 사용한다."""
    if not physical:
        point = 1 | (1 << 16)  # 메뉴 버튼과 겹치지 않는 클라이언트 좌상단이다.
        USER.PostMessageW(handle, 0x201, 1, point)
        time.sleep(0.1)
        USER.PostMessageW(handle, 0x202, 0, point)
        return True
    USER.SetForegroundWindow(handle)
    if USER.GetForegroundWindow() != handle or USER.GetAsyncKeyState(1) & 0x8000:
        return False
    previous = wintypes.POINT()  # 검사 클릭 전 포인터 위치다.
    target = wintypes.POINT(1, 1)  # 해당 창 내부의 안전한 빈 영역이다.
    if not USER.GetCursorPos(ctypes.byref(previous)) or not USER.ClientToScreen(handle, ctypes.byref(target)):
        raise ctypes.WinError(ctypes.get_last_error())
    USER.SetCursorPos(target.x, target.y)
    try:
        if USER.GetForegroundWindow() != handle:
            return False
        USER.mouse_event(2, 0, 0, 0, 0)
        time.sleep(0.1)
        USER.mouse_event(4, 0, 0, 0, 0)
        return True
    finally:
        current = wintypes.POINT()  # 검사 중 사용자가 이동했다면 포인터를 되돌리지 않는다.
        if USER.GetCursorPos(ctypes.byref(current)) and (current.x, current.y) == (target.x, target.y):
            USER.SetCursorPos(previous.x, previous.y)


def visible_window(pid):
    """같은 PID의 실제 게임 크기 클라이언트 창을 찾는다."""
    found = []  # 다른 앱과 숨긴 보조 창은 제외한다.

    @ENUM
    def visit(handle, _):
        """소유 PID와 가시성/클라이언트 치수를 먼저 확인한다."""
        owner = wintypes.DWORD()  # Win32가 돌려주는 소유 PID다.
        USER.GetWindowThreadProcessId(handle, ctypes.byref(owner))
        rect = wintypes.RECT()  # 게임 창인지 구별할 실제 크기다.
        if owner.value == pid and USER.IsWindowVisible(handle) and USER.GetClientRect(handle, ctypes.byref(rect)) and rect.right >= 320 and rect.bottom >= 240:
            found.append(handle)
        return True

    USER.EnumWindows(visit, 0)
    return found[0] if found else None


def run_menu(command, *, cwd, env, log, ready_file, physical_click=False, timeout=120, on_started=None):
    """첫 메뉴 프레임의 BMP가 생길 때까지 클릭하고 이후에는 일반 입력 경로에 맡긴다.

    고정 시계에서는 동기 스플래시의 시간과 프레임 스크립트가 함께 멈출 수 있다.
    ready_file은 프레임 5의 snapshot 대상으로 지정하고 실제 메뉴 픽셀은 호출자가 판정한다.
    physical_click은 SDL 상태 폴링용이며 검사에서 시작한 PID의 전경 창에만 입력한다.
    on_started는 소유 Popen만 관측자에게 넘긴다. 별도 장애 시험은 이 PID만 정지/재개/종료한다.
    """
    started_wall = time.time_ns()  # 이전 실행의 캡처는 준비 완료로 오인하지 않는다.
    process = subprocess.Popen(command, cwd=cwd, env=env, stdout=log, stderr=subprocess.STDOUT)
    started = time.monotonic()  # 전체 실행의 단일 실제 시간 예산이다.
    clicks = []  # 시작 화면에 보낸 클릭의 실제 경과 시간이다.
    ready = False  # 스크립트가 메뉴 상태에서 전진한 관측이다.
    next_click = started + 1  # 창 생성 직후 준비 시간을 둔다.

    def has_fresh_capture():
        """이번 실행이 실제 메뉴 프레임까지 전진하여 BMP를 썼는지 판정한다."""
        if not ready_file.exists() or ready_file.stat().st_mtime_ns < started_wall or ready_file.stat().st_size <= 122:
            return False
        with ready_file.open('rb') as capture:
            return capture.read(2) == b'BM'

    try:
        if on_started is not None:
            on_started(process)  # 예외가 발생해도 아래 finally가 방금 시작한 자체 프로세스만 정리한다.
        # 메뉴 관측 이후에는 추가 클릭하지 않고 프로그램의 정상 종료만 기다린다.
        while process.poll() is None:
            now = time.monotonic()  # 현재 단조 시각이다.
            if now - started >= timeout:
                raise TimeoutError(f'메뉴 검사 제한시간: ready={ready}, clicks={clicks}')
            if not ready:
                ready = has_fresh_capture()
            if not ready and now >= next_click:
                handle = visible_window(process.pid)  # 자체 검사 창만 찾는다.
                if handle:
                    if click_window(handle, physical=physical_click):
                        clicks.append(round(time.monotonic() - started, 3))
                next_click = now + 0.5
            time.sleep(0.02)
        ready = has_fresh_capture()
        if process.returncode != 0 or not ready:
            raise RuntimeError(f'메뉴 진입/종료 실패: exit={process.returncode}, ready={ready}, clicks={clicks}')
        return {'exit': process.returncode, 'menuReady': ready, 'clickSeconds': clicks, 'seconds': round(time.monotonic() - started, 3)}
    finally:
        if process.poll() is None:
            process.kill()
            process.wait()
