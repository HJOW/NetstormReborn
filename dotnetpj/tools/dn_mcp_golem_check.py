# -*- coding: utf-8 -*-
"""dotnetpj 골렘 좌클릭 채집 지시 실제 확인 도구다(2026-12-24 DN 2.432, R6-02 추가).

사용: python -X utf8 dotnetpj/tools/dn_mcp_golem_check.py <새 결과 폴더> [진행 프레임=5000]
  DN Release를 --mission TheWarBegins --test-ally-ai --mcp로 띄워 아군 AI가 신전·골렘(sunWalker 133)·다리를 만들게 둔 뒤,
  MCP 사람 입력으로 내 골렘을 좌클릭하고 가장 가까운 간헐천(122)을 눌러, 이후 골렘의 간헐천 거리·운반 내용물·SP를 표본으로 남긴다.
  아군 AI도 같은 골렘을 지휘할 수 있으므로 결과는 "사람 입력이 오류 없이 받아들여져 골렘이 움직였는가"로 읽는다. 실제 창을 띄우는 검사다.
"""
import json, math, os, struct, subprocess, sys, threading
from pathlib import Path
# 결과와 사용자 데이터를 담을 새 출력 디렉터리이다.
out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=False)
# 골렘을 지시하기 전에 진행할 프레임 수로, 기본값은 5000이다.
frames = int(sys.argv[2]) if len(sys.argv) > 2 else 5000
# 시험할 Release 빌드 게임 실행 파일 경로이다.
exe = r'H:\Workspace\git\NetstormReborn\dotnetpj\src\Netstorm.Game\bin\Release\net10.0\Netstorm.exe'
# 실제 사용자 설정을 건드리지 않게 분리한 사용자 데이터 폴더이다.
user = out / 'user'; user.mkdir()
# MCP와 아군 AI를 켠 게임 프로세스이다.
p = subprocess.Popen([exe, '--window', '--mcp', '--mute-audio', '--mission', 'TheWarBegins', '--test-ally-ai', '--set', 'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1'],
                     cwd=str(Path(exe).parent), env=dict(os.environ, NETSTORM_USER_DATA=str(user)), stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=open(out / 'stderr.txt', 'wb'))
# id별 응답 저장소와 도착을 알리는 조건 변수이다.
resp = {}; cv = threading.Condition()
def rd():
    """MCP 응답 줄을 id별로 모은다."""
    # 게임의 표준 출력 줄을 읽어 응답을 저장하고 대기자를 깨운다.
    for line in p.stdout:
        m = json.loads(line)
        with cv: resp[m.get('id')] = m; cv.notify_all()
threading.Thread(target=rd, daemon=True).start()
# 마지막으로 쓴 요청 번호를 담는 칸이다.
n = [0]
def call(name, args=None):
    """MCP 도구 하나를 부르고 첫 글 본문을 돌려준다."""
    n[0] += 1; i = n[0]
    p.stdin.write((json.dumps({'jsonrpc': '2.0', 'id': i, 'method': 'tools/call' if name != 'initialize' else 'initialize', 'params': {'name': name, 'arguments': args or {}} if name != 'initialize' else {'protocolVersion': '2025-06-18'}}) + '\n').encode()); p.stdin.flush()
    with cv:
        # 요청한 번호의 응답이 올 때까지 기다린다.
        while i not in resp: cv.wait(600)
        r = resp[i]
    if name == 'initialize': return r
    return r['result']['content'][0].get('text', '')
def state():
    """보고에서 카메라·슬롯·SP를 읽는다."""
    text = call('netstorm_report'); cam = None; slots = {}; sp = None
    # 보고의 행을 읽어 카메라·객체 슬롯·SP 값을 모은다.
    for line in text.split('\n'):
        c = line.split('\t')
        if c[0] == 'camera': cam = (int(c[1]), int(c[2]))
        elif c[0] == 'slot' and len(c) > 2: slots[int(c[1])] = bytes.fromhex(c[2])
        elif c[0] == 'sp' and len(c) > 4: sp = struct.unpack('<f', struct.pack('<I', int(c[4]) & 0xffffffff))[0]
    return cam, slots, sp
# 객체 슬롯 바이트에서 월드 좌표를 읽는 함수이다.
def xy(b): return struct.unpack_from('<f', b, 14)[0], struct.unpack_from('<f', b, 18)[0]
# 객체 슬롯이 유효하게 살아 있는지 판정하는 함수이다.
def live(b): return len(b) > 34 and not (b[11] & 3)
call('initialize')
# 진행 프레임 수부터 담기 시작하는 결과 표이다.
result = {'frames': frames}
call('netstorm_wait_frames', {'frames': 300}); call('netstorm_input', {'actions': [{'op': 'click-if', 'arg': 'Play Mission'}], 'wait_frames': 100})
call('netstorm_wait_frames', {'frames': frames})
# 지정 프레임 뒤의 카메라, 객체 슬롯, SP이다.
cam, slots, sp = state()
# 소유자 1의 살아 있는 골렘 객체 번호 목록이다.
golems = [s for s, b in slots.items() if live(b) and b[10] == 133 and b[34] == 1]
# 살아 있는 간헐천 객체 번호 목록이다.
geysers = [s for s, b in slots.items() if live(b) and b[10] == 122]
result.update(golems=golems, geysers=len(geysers), spBefore=sp)
if not golems or not geysers:
    # 골렘이나 간헐천이 없어 시험할 수 없음을 결과에 남긴다.
    result['error'] = '골렘 또는 간헐천 없음'
else:
    # 첫 번째 골렘의 번호와 위치이다.
    g = golems[0]; gx, gy = xy(slots[g])
    # 골렘에서 가장 가까운 간헐천과 그 위치이다.
    r = min(geysers, key=lambda s: math.dist(xy(slots[s]), (gx, gy))); rx, ry = xy(slots[r])
    # 미니맵(왼쪽 아래 80×80이 256칸)을 눌러 골렘 쪽으로 화면을 옮긴다.
    call('netstorm_input', {'actions': [{'op': 'click', 'arg': f'screen:{int(gx * 80 / 256)},{520 + int(gy * 80 / 256)}'}], 'wait_frames': 20, 'screenshot': False})
    # 미니맵으로 화면을 옮긴 뒤 상태와 골렘 위치를 다시 읽는다.
    cam, slots, sp = state(); gx, gy = xy(slots[g])
    # 화면(지도 영역 x 90..790, y 20..515) 안에 보이는 간헐천 가운데 골렘에 가장 가까운 것을 고른다.
    seen = [s for s in geysers if s in slots and 90 <= xy(slots[s])[0] * 16 - cam[0] <= 790 and 20 <= xy(slots[s])[1] * 11 - cam[1] <= 515]
    if seen: r = min(seen, key=lambda s: math.dist(xy(slots[s]), (gx, gy))); rx, ry = xy(slots[r])
    result['visibleGeysers'] = len(seen)
    ux, uy = round(gx * 16 - cam[0]), round(gy * 11 - cam[1] - 10); vx, vy = round(rx * 16 - cam[0]), round(ry * 11 - cam[1])
    result.update(golem=g, geyser=r, golemAt=(gx, gy), geyserAt=(rx, ry), camera=cam, clickUnit=(ux, uy), clickGeyser=(vx, vy))
    # 골렘을 클릭해 선택하는 입력의 응답이다.
    txt = call('netstorm_input', {'actions': [{'op': 'pointer', 'arg': f'0,{ux},{uy}'}, {'op': 'click', 'arg': f'screen:{ux},{uy}'}], 'wait_frames': 10, 'screenshot': False})
    # 간헐천을 클릭해 채취를 지시하고 화면을 찍은 입력의 응답이다.
    txt2 = call('netstorm_input', {'actions': [{'op': 'pointer', 'arg': f'0,{vx},{vy}'}, {'op': 'click', 'arg': f'screen:{vx},{vy}'}], 'wait_frames': 5, 'screenshot': True})
    # 두 입력 응답의 앞부분을 결과에 남긴다.
    result['inputReplies'] = [txt[:200], txt2[:200]]
    # 주기적으로 관찰한 골렘 상태를 담는 목록이다.
    samples = []
    for k in range(12):  # 100프레임마다 골렘 위치·내용물·SP를 남긴다.
        # 현재 상태를 읽고 대상 골렘의 슬롯을 꺼낸다.
        cam, slots, sp = state(); b = slots.get(g)
        if b is None: samples.append({'k': k, 'gone': True}); break
        # 간헐천까지 거리, 골렘의 내용물, SP를 표본에 더한다.
        x, y = xy(b); samples.append({'k': k, 'dist': round(math.dist((x, y), (rx, ry)), 2), 'content': int.from_bytes(b[6:8], 'little'), 'sp': sp})
        call('netstorm_wait_frames', {'frames': 100})
    # 관찰 표본을 결과에 담는다.
    result['samples'] = samples
# 조건이 거짓이라 항상 None이 되며 뒤에서 쓰지 않는 값이다.
status = json.loads(call('netstorm_status') or '{}') if False else None
# 게임을 끝내고 종료 코드를 결과에 남긴다.
call('netstorm_quit'); code = p.wait(60); result['exit'] = code
# 시험 중 생긴 게임 로그 파일 목록이다.
logs = list((user / 'logs').glob('*.log')) if (user / 'logs').exists() else []
# 로그에 FATAL이 있는지 확인해 결과에 남긴다.
result['fatal'] = any('FATAL' in l.read_text(encoding='utf-8', errors='replace') for l in logs)
(out / 'result.json').write_text(json.dumps(result, ensure_ascii=False, indent=1), encoding='utf-8'); print(json.dumps(result, ensure_ascii=False))
sys.exit(0 if code == 0 and not result['fatal'] and 'error' not in result else 1)
