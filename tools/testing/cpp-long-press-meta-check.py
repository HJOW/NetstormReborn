"""실제 로컬 R.exe/TCP 메타맵에서 물리 우클릭과 길게 누르기를 대조한다.

CLI 전용 Native 검색 경로를 사용하며 마우스 성공/ACK·월드 상태를 주입하지 않는다.
게임 자료는 격리 사본을 사용하고 사용자 폴더/기록은 매번 새로 만든다.
"""
import argparse
import ctypes
import importlib.util
import json
import os
from pathlib import Path
import re
import shutil
import socket
import subprocess
import time
import psutil

HERE = Path(__file__).resolve().parent  # 공통 물리 입력 검사 도구의 위치다.
spec = importlib.util.spec_from_file_location('lprc', HERE / 'cpp-long-press-check.py')  # 하이픈 파일명의 공통 검사 모듈 로딩 정보다.
lprc = importlib.util.module_from_spec(spec)  # 실제 Win32 입력과 보고 파서를 공유하는 모듈이다.
spec.loader.exec_module(lprc)
from native_menu_start import USER, visible_window, click_window
from cpp_root_discovery import listeners


def meta_signature(text):
    """메타 메뉴의 실제 대상 SID와 명령 인자도 비교해 같은 제목의 다른 목적지를 구별한다."""
    result = lprc.ui_signature(text)
    result['targets'] = [int(row[1]) for row in lprc.rows(text, 'raw_menu_object')]
    result['parameters'] = [int(row[4]) for row in lprc.rows(text, 'raw_menu_item') if row[5] == '1']
    return result


class MetaGame(lprc.NativeGame):
    """공통 물리 입력은 사용하되 보고/키/종료는 유한 CLI와 자체 창에 연결한다."""

    def __init__(self, out, data, port):
        """자체 서버와 Client가 실제로 연결되는 환경을 만든다."""
        self.folder = out  # 원시 보고와 프로세스 기록의 새 경로다.
        self.data = data  # 실행에 쓰는 격리 게임 자료 경로다.
        self.last_frame = -1  # 이전 보고를 최신 입력 결과로 오인하지 않을 프레임 번호다.
        self.log_handles = []  # 예외에서도 닫을 자체 출력 파일이다.
        (data / 'd/user.cfg').write_text(f'rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={port}\nrootServerBroadcastPort={port+1}\nrootServerThrowExceptionOnAssert=1\n', encoding='utf-8')
        for name in ('server.stdout.log', 'server.stderr.log', 'client.stdout.log', 'client.stderr.log'):  # 자체 두 프로세스의 표준 출력을 따로 보존한다.
            self.log_handles.append((out / name).open('wb'))
        self.server = subprocess.Popen([str(data / 'R.exe'), 'lan'], cwd=data, env={**os.environ, 'NETSTORM_USER_DATA': str(out / 'server-user')}, stdout=self.log_handles[0], stderr=self.log_handles[1], creationflags=subprocess.CREATE_NO_WINDOW)  # 이 검사만 소유하고 정리할 실제 LAN 서버다.
        self.process = None  # 서버 준비 실패에서도 다른 게임 PID를 정리하지 않는다.
        deadline = time.monotonic() + 15
        while time.monotonic() < deadline:  # 실제 서버의 UDP 열기까지 기다리며 준비 성공을 합성하지 않는다.
            assert self.server.poll() is None, '자체 R.exe가 준비 전에 종료됨'
            if any(row['type'] == socket.SOCK_DGRAM and row['local'][1] == port + 1 for row in listeners(psutil.Process(self.server.pid))):
                break
            time.sleep(.1)
        else:
            raise TimeoutError('자체 서버 UDP 준비 시간 초과')
        steps = [(5, 'report', 'boot'), (20, 'click', 'Multiplayer'), (40, 'text', 'LongPressBot'), (55, 'click', 'screen:480,420'), (90, 'report', 'fort'), (100, 'test-local-server-search', 'local'), (101, 'test-physical-pointer', '')]
        for frame in range(110, 3600, 15):  # 실제 입력 도중의 같은 UI/모달/메뉴를 지속적으로 관측한다.
            steps.append((frame, 'report', 'live-' + str(frame)))
            if frame % 30 == 20:
                steps.append((frame, 'snapshot', str(out / 'latest.bmp')))
        script = out / 'steps.tsv'
        script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame, op, arg in steps), encoding='utf-8')
        settings = f'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;edgeScroll=0;SCREENW=1024;SCREENH=768;currentLanguage=english;registeredSubId=6357002;rootServerBasePort={port};rootServerBroadcastPort={port+1};rootServerExe=R.exe;lastMultiplayerFort=LongPressBot;tracelevel=29'
        command = [str(lprc.BINARY), '--run', str(data), '--window', '--no-audio', '--set', settings, '--frames', '3600', '--ui-script', str(script), '--ui-report', str(out / 'report.tsv')]
        self.process = subprocess.Popen(command, cwd=data, env={**os.environ, 'NETSTORM_USER_DATA': str(out / 'client-user')}, stdout=self.log_handles[2], stderr=self.log_handles[3], creationflags=subprocess.CREATE_NO_WINDOW)  # 유한 CLI와 실제 표시/입력을 실행하는 검사 소유 Client다.
        deadline = time.monotonic() + 45
        while time.monotonic() < deadline:  # 실제 UI 루프 첫 보고 이전의 시작 그림만 넘긴다.
            handle = visible_window(self.process.pid)
            if (out / 'report.tsv').exists():
                break
            if handle:
                click_window(handle, physical=False)
            time.sleep(.3)
        self.handle = visible_window(self.process.pid)  # 다른 앱에 입력하지 않도록 자체 표시 창의 현재 핸들만 보관한다.
        assert self.handle
        self.foreground()

    def foreground(self):
        """현재 자체 창을 재조회하고 전경화 실패의 실제 핸들/PID를 남긴다."""
        self.handle = visible_window(self.process.pid)
        assert self.handle, '현재 자체 게임 창 없음'
        USER.SetForegroundWindow(self.handle);time.sleep(.2)
        current = USER.GetForegroundWindow()
        if current != self.handle:
            owner = lprc.wintypes.DWORD()
            if current:
                USER.GetWindowThreadProcessId(current, ctypes.byref(owner))
            lprc.save(self.folder / 'foreground-failure.json', {'target': self.handle, 'foreground': current, 'foregroundPid': owner.value, 'clientPid': self.process.pid})
            raise AssertionError('자체 게임 창의 현재 전경 확보 실패')

    def report(self, name):
        """CLI의 완성된 다음 보고 블록을 읽어 물리 입력 뒤 새 프레임임을 보장한다."""
        path = self.folder / 'report.tsv'
        before = path.read_text(encoding='utf-8', errors='replace') if path.exists() else ''
        frames = re.findall(r'(?m)^frame\t(\d+)\t', before)
        after_frame = max(self.last_frame, int(frames[-1]) if frames else -1)  # 호출 전 생성된 보고를 입력 뒤 결과로 사용하지 않는다.
        deadline = time.monotonic() + 15
        while time.monotonic() < deadline:  # 호출 뒤 새 프레임의 완성된 보고만 읽는다.
            assert self.process.poll() is None, '메타 검사 Client가 먼저 종료됨'
            text = path.read_text(encoding='utf-8', errors='replace') if path.exists() else ''
            blocks = list(re.finditer(r'(?m)^frame\t(\d+)\t[^\n]+\n', text))
            if blocks:
                block = blocks[-1]
                frame = int(block.group(1))
                body = text[block.end():]
                if frame > after_frame and lprc.rows(body, 'phase') and lprc.rows(body, 'raw_menus') and lprc.rows(body, 'current_dialog'):
                    self.last_frame = frame
                    (self.folder / (name + '.tsv')).write_text(body, encoding='utf-8')
                    return body
            time.sleep(.05)
        raise TimeoutError('메타 검사 최신 보고 시간 초과')

    def screenshot(self, name):
        """다음 논리 캡처를 기다린 뒤 자체 게임 BMP를 사례별로 보존한다."""
        path = self.folder / 'latest.bmp'
        before = path.stat().st_mtime_ns if path.exists() else 0
        deadline = time.monotonic() + 5
        while time.monotonic() < deadline:  # 아직 쓰는 중인 BMP를 사례 캡처로 오인하지 않도록 다음 기록을 기다린다.
            if path.exists() and path.stat().st_mtime_ns > before and path.stat().st_size > 1000:
                shutil.copyfile(path, self.folder / (name + '.bmp'))
                return
            time.sleep(.05)
        raise TimeoutError('메타 BMP 캡처 시간 초과')

    def keys(self, key, count=1):
        """정상 창 문자 ESC만 자체 창에 보내고 원래 입력 루프가 소비하게 한다."""
        assert key == 'esc'
        USER.PostMessageW(self.handle, 0x102, 27, 0)
        time.sleep(.15)

    def close(self, failed=False):
        """성공 Client는 유한 CLI의 자연 종료를 기다리고 서버는 자기 PID만 강제 정리한다."""
        if getattr(self, 'process', None) and self.process.poll() is None:
            if failed:
                self.process.kill()
            try:
                self.process.wait(timeout=55)
            except subprocess.TimeoutExpired:
                self.process.kill();self.process.wait()
        if getattr(self, 'server', None) and self.server.poll() is None:
            self.server.kill();self.server.wait(timeout=10)
        for handle in self.log_handles:  # 프로세스 정리 뒤 자체 출력 핸들을 빠짐없이 반납한다.
            handle.close()


def main():
    """새 사본에서 실제 TCP 연결과 메타 메뉴의 두 입력 결과를 기록한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--data-root', type=Path, required=True)
    parser.add_argument('--port', type=int, default=18784)
    parser.add_argument('--reuse-data', action='store_true', help='이미 준비한 격리 자료와 같은 R.exe 경로를 재사용한다.')
    args = parser.parse_args()
    out = args.output.resolve();out.mkdir(parents=True, exist_ok=False)
    if args.reuse_data:
        data = args.data_root.resolve()
        assert (lprc.ROOT / 'extracted').resolve() in data.parents and (data / 'R.exe').is_file(), '재사용은 기존 격리 검사 자료만 허용'
    else:
        data = out / 'game'
        shutil.copytree(args.data_root.resolve(), data)
        shutil.copyfile(lprc.ROOT / 'cpppj/build/bin/Release/R.exe', data / 'R.exe')
    (out / 'tool-at-launch.py').write_bytes(Path(__file__).read_bytes())
    result = {'passed': False, 'cases': []}  # 부분 관측을 전체 성공으로 세지 않는다.
    game = None
    try:
        game = MetaGame.__new__(MetaGame)  # 부분 생성 실패에서도 소유 PID를 마지막에 정리한다.
        game.__init__(out, data, args.port)
        for index in range(100):  # 실제 Native 로그인/메타 진입과 표시된 안내의 OK만 처리한다.
            text = game.report('entry-' + str(index))
            if lprc.value(text, 'page') == ['meta']:
                buttons = [row for row in lprc.rows(text, 'raw_html_button') if row[-2] == '1' and row[-1] == 'OK']
                if buttons:
                    row = buttons[0];game.click((int(row[6]) + int(row[8])) / 2, (int(row[7]) + int(row[9])) / 2)
                elif lprc.value(text, 'current_dialog') == ['0']:
                    break
        else:
            raise AssertionError('실제 Native 메타 진입 실패')
        client_sockets = listeners(psutil.Process(game.process.pid))
        server_sockets = listeners(psutil.Process(game.server.pid))
        result['clientSockets'] = client_sockets;result['serverSockets'] = server_sockets
        assert any(a['status'] == b['status'] == 'ESTABLISHED' and a['local'] == b['remote'] and a['remote'] == b['local'] for a in client_sockets for b in server_sockets), '실제 TCP 양끝 연결 없음'
        time.sleep(8)  # Native 링 등장 배율 전환 중에는 원문 입력 관문이 닫히므로 실제 애니메이션 완료를 기다린다.
        game.screenshot('meta-ready')
        cases = (('sea-sail', ((900, 100), (600, 40), (350, 110)), 'Sail to here'),
                 ('challenge-ring', ((350, 110), (270, 150), (350, 190), (920, 40), (840, 80), (1000, 80), (466, 269), (420, 269), (766, 232), (720, 232)), 'Challenge Ring'),
                 ('player-island', ((474, 470), (510, 450), (520, 460), (600, 480)), 'LongPressBot'))  # 바다 항해·링·현재 참가자 메뉴를 구별한다.
        for name, points, expected in cases:  # 정상 우클릭으로 식별한 같은 지점의 길게 누르기를 순서대로 대조한다.
            selected = None
            for index, point in enumerate(points):  # 화면에 실제 존재하는 메뉴가 나오는 점만 검사 대상으로 선택한다.
                game.click(*point, right=True)
                text = game.report(name + '-right-' + str(index))
                if lprc.rows(text, 'raw_menu_item'):
                    direct = meta_signature(text)
                    actual_text = ' '.join(direct['headings'] + [item[1] for item in direct['items']])
                    game.keys('esc')
                    is_ring = name != 'challenge-ring' or all(item[1] != 'Sail to here' for item in direct['items'])  # 바다 메뉴도 같은 제목을 쓰므로 항해 명령을 가진 결과는 링으로 세지 않는다.
                    if expected in actual_text and is_ring:
                        selected = point, direct
                        break
            assert selected, ('메타 실제 우클릭 대상 없음', name)
            point, direct = selected
            game.click(*point, seconds=1.7)
            held = meta_signature(game.report(name + '-held'))
            game.screenshot(name + '-held')
            assert direct == held, (name, direct, held)
            result['cases'].append({'name': name, 'point': point, 'direct': direct, 'held': held})
            print(json.dumps(result['cases'][-1], ensure_ascii=False), flush=True)
            game.keys('esc')
        result['passed'] = True
    except Exception as error:
        result['error'] = repr(error)
        raise
    finally:
        if game:
            game.close(failed=not result['passed']);result['clientExit'] = game.process.returncode if game.process else None;result['serverForcedCleanup'] = True
            result['passed'] = result['passed'] and result['clientExit'] == 0  # 자연 종료 실패도 최종 성공으로 기록하지 않는다.
        lprc.save(out / 'summary.json', result)
    assert result['clientExit'] == 0
    print(json.dumps(result, ensure_ascii=False), flush=True)


if __name__ == '__main__':
    main()
