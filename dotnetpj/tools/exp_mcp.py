# -*- coding: utf-8 -*-
"""두 판본(dotnetpj·cpppj)을 같은 MCP 입력으로 몰며 경험 기록(NETSTORM_EXP_TRACE)을 남기는 공용 모듈이다.

사용: 다른 도구에서 `from exp_mcp import Game`으로 가져온다. `Game('dn'|'cp', 결과폴더, 추가인자)`는 실제 창을 띄우고
일반 실행(실제 시계)으로 돌린다. cpppj는 exp-trace-cpppj.patch를 붙여 만든 검사용 실행본이 있어야 기록이 남으며
그 경로는 환경 변수 EXP_CPP_EXE로 준다(없으면 제품 실행본). 2026-12-27 DN 2.482(DN-EXP-T)에서 추가했다.
"""
import json, os, struct, subprocess, threading
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DN = Path(os.environ.get('EXP_DN_EXE', ROOT / 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe'))  # 압축을 푼 배포본을 볼 때는 EXP_DN_EXE로 바꾼다(2026-12-29 DN 2.496).
CP = Path(os.environ.get('EXP_CPP_EXE', ROOT / 'cpppj/build/bin/Release/Netstorm.exe'))
CP_GAME = Path(os.environ.get('EXP_CPP_GAME', ROOT / 'assets/game-data'))  # cpppj 배포본을 볼 때는 그 안의 game 폴더로 바꾼다(2026-12-30 DN 2.510).


class Game:
    """MCP로 조종하는 게임 창 하나다. with 문으로 쓰면 끝에서 정상 종료한다."""

    def __init__(self, which, out, mission=None, lang='korean', extra=(), size=(1024, 768), mute=True):
        self.which, self.out = which, Path(out).resolve(); self.out.mkdir(parents=True, exist_ok=True)
        user = self.out / 'user'; user.mkdir(exist_ok=True)
        self.trace = self.out / 'trace.tsv'
        config = f'SCREENW={size[0]};SCREENH={size[1]};WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;currentLanguage={lang}'
        args = [str(DN)] if which == 'dn' else [str(CP), '--run', str(CP_GAME)]
        args += ['--window', '--mcp', '--set', config] + (['--mute-audio'] if mute else [])
        if mission: args += ['--mission', mission] + (['--handle', 'Youpson'] if which == 'dn' else [])
        args += list(extra)
        env = dict(os.environ, NETSTORM_USER_DATA=str(user), NETSTORM_EXP_TRACE=str(self.trace))
        self.process = subprocess.Popen(args, cwd=str(Path(args[0]).parent), env=env, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                        stderr=open(self.out / 'stderr.txt', 'wb'))
        self._answers, self._ready, self._id = {}, threading.Condition(), 0
        threading.Thread(target=self._read, daemon=True).start()
        self._request('initialize', {'protocolVersion': '2025-06-18'})

    def _read(self):
        """응답 줄을 번호별로 모은다. 창이 닫히면 기다리는 쪽을 깨운다."""
        for line in self.process.stdout:
            try: message = json.loads(line)
            except ValueError: continue
            with self._ready: self._answers[message.get('id')] = message; self._ready.notify_all()
        with self._ready: self._answers[None] = {}; self._ready.notify_all()

    def _request(self, method, params):
        """요청 하나를 보내고 같은 번호의 응답을 기다린다."""
        self._id += 1; number = self._id
        self.process.stdin.write((json.dumps({'jsonrpc': '2.0', 'id': number, 'method': method, 'params': params}) + '\n').encode()); self.process.stdin.flush()
        with self._ready:
            while number not in self._answers:
                if None in self._answers: raise RuntimeError(f'{self.which} 게임이 먼저 닫혔다: {self.out}')
                self._ready.wait(300)
            return self._answers.pop(number)

    def call(self, name, **args):
        """MCP 도구를 부르고 글 본문을 돌려준다. 그림이 있으면 self.image에 둔다."""
        answer = self._request('tools/call', {'name': name, 'arguments': args}); content = answer.get('result', {}).get('content', [])
        self.image = next((c['data'] for c in content if c.get('type') == 'image'), None)
        return next((c['text'] for c in content if c.get('type') == 'text'), json.dumps(answer, ensure_ascii=False))

    def batch(self, calls):
        """(도구, 인자) 목록을 한 묶음으로 보내고 글 본문을 차례로 돌려준다. 같은 프레임에 처리시키려는 비교용이다. 2026-12-29 CP1591에서 추가했다."""
        numbers = []; items = []
        for name, args in calls: self._id += 1; numbers.append(self._id); items.append({'jsonrpc': '2.0', 'id': self._id, 'method': 'tools/call', 'params': {'name': name, 'arguments': args}})
        self.process.stdin.write((json.dumps(items) + '\n').encode()); self.process.stdin.flush(); texts = []
        with self._ready:
            for number in numbers:
                while number not in self._answers:
                    if None in self._answers: raise RuntimeError(f'{self.which} 게임이 먼저 닫혔다: {self.out}')
                    self._ready.wait(300)
                texts.append(next(c['text'] for c in self._answers.pop(number)['result']['content'] if c['type'] == 'text'))
        return texts

    def wait(self, frames): return self.call('netstorm_wait_frames', frames=frames)

    def act(self, *actions, wait=5):
        """(동작, 인자) 목록을 순서대로 넣는다."""
        return self.call('netstorm_input', actions=[{'op': op, 'arg': arg} for op, arg in actions], wait_frames=wait, screenshot=False)

    def pointer(self, x, y, wait=10): return self.act(('pointer', f'0,{x},{y}'), wait=wait)

    def click(self, x, y, wait=10): return self.act(('pointer', f'0,{x},{y}'), ('click', f'screen:{x},{y}'), wait=wait)

    def shot(self, name):
        """현재 화면을 PNG로 저장한다."""
        import base64
        self.call('netstorm_screenshot')
        if self.image: (self.out / f'{name}.png').write_bytes(base64.b64decode(self.image))

    def state(self):
        """보고에서 카메라와 객체 슬롯(번호→바이트)을 읽는다."""
        camera, slots = None, {}
        for line in self.call('netstorm_report').split('\n'):
            cell = line.split('\t')
            if cell[0] == 'camera': camera = (int(cell[1]), int(cell[2]))
            elif cell[0] == 'slot' and len(cell) > 2: slots[int(cell[1])] = bytes.fromhex(cell[2])
        return camera, slots

    def note(self, text):
        """기록 파일을 단계별로 나눠 읽도록 현재 줄 수를 표시와 함께 돌려준다."""
        rows = self.trace.read_text(encoding='utf-8', errors='replace').split('\n') if self.trace.exists() else []
        return text, len(rows) - 1

    def rows(self, start=0):
        """start줄 뒤의 기록 가운데 FRM이 아닌 줄을 칸 목록으로 돌려준다."""
        lines = self.trace.read_text(encoding='utf-8', errors='replace').split('\n')[start:]
        return [line.split('\t') for line in lines if line and not line.startswith('FRM')]

    def close(self):
        """정상 종료하고 종료 코드를 돌려준다."""
        try: self.call('netstorm_quit')
        except (RuntimeError, OSError): pass
        return self.process.wait(60)

    def __enter__(self): return self

    def __exit__(self, *_): self.exit = self.close()


def position(slot):
    """객체 바이트에서 월드 칸 좌표를 읽는다."""
    return struct.unpack_from('<f', slot, 14)[0], struct.unpack_from('<f', slot, 18)[0]


def alive(slot): return len(slot) > 34 and not (slot[11] & 3)
