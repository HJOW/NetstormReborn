# -*- coding: utf-8 -*-
"""dotnetpj 골렘 좌클릭 채집 지시 실제 확인 도구다(2026-12-24 DN 2.432, R6-02 추가).

사용: python -X utf8 dotnetpj/tools/dn_mcp_golem_check.py <새 결과 폴더> [진행 프레임=5000]
  DN Release를 --mission TheWarBegins --test-ally-ai --mcp로 띄워 아군 AI가 신전·골렘(sunWalker 133)·다리를 만들게 둔 뒤,
  MCP 사람 입력으로 내 골렘을 좌클릭하고 가장 가까운 간헐천(122)을 눌러, 이후 골렘의 간헐천 거리·운반 내용물·SP를 표본으로 남긴다.
  아군 AI도 같은 골렘을 지휘할 수 있으므로 결과는 "사람 입력이 오류 없이 받아들여져 골렘이 움직였는가"로 읽는다. 실제 창을 띄우는 검사다.
"""
import json, math, os, struct, subprocess, sys, threading
from pathlib import Path
out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=False)
frames = int(sys.argv[2]) if len(sys.argv) > 2 else 5000
exe = r'H:\Workspace\git\NetstormReborn\dotnetpj\src\Netstorm.Game\bin\Release\net10.0\Netstorm.exe'
user = out / 'user'; user.mkdir()
p = subprocess.Popen([exe, '--window', '--mcp', '--mute-audio', '--mission', 'TheWarBegins', '--test-ally-ai', '--set', 'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1'],
                     cwd=str(Path(exe).parent), env=dict(os.environ, NETSTORM_USER_DATA=str(user)), stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=open(out / 'stderr.txt', 'wb'))
resp = {}; cv = threading.Condition()
def rd():
    """MCP 응답 줄을 id별로 모은다."""
    for line in p.stdout:
        m = json.loads(line)
        with cv: resp[m.get('id')] = m; cv.notify_all()
threading.Thread(target=rd, daemon=True).start()
n = [0]
def call(name, args=None):
    """MCP 도구 하나를 부르고 첫 글 본문을 돌려준다."""
    n[0] += 1; i = n[0]
    p.stdin.write((json.dumps({'jsonrpc': '2.0', 'id': i, 'method': 'tools/call' if name != 'initialize' else 'initialize', 'params': {'name': name, 'arguments': args or {}} if name != 'initialize' else {'protocolVersion': '2025-06-18'}}) + '\n').encode()); p.stdin.flush()
    with cv:
        while i not in resp: cv.wait(600)
        r = resp[i]
    if name == 'initialize': return r
    return r['result']['content'][0].get('text', '')
def state():
    """보고에서 카메라·슬롯·SP를 읽는다."""
    text = call('netstorm_report'); cam = None; slots = {}; sp = None
    for line in text.split('\n'):
        c = line.split('\t')
        if c[0] == 'camera': cam = (int(c[1]), int(c[2]))
        elif c[0] == 'slot' and len(c) > 2: slots[int(c[1])] = bytes.fromhex(c[2])
        elif c[0] == 'sp' and len(c) > 4: sp = struct.unpack('<f', struct.pack('<I', int(c[4]) & 0xffffffff))[0]
    return cam, slots, sp
def xy(b): return struct.unpack_from('<f', b, 14)[0], struct.unpack_from('<f', b, 18)[0]
def live(b): return len(b) > 34 and not (b[11] & 3)
call('initialize')
result = {'frames': frames}
call('netstorm_wait_frames', {'frames': 300}); call('netstorm_input', {'actions': [{'op': 'click-if', 'arg': 'Play Mission'}], 'wait_frames': 100})
call('netstorm_wait_frames', {'frames': frames})
cam, slots, sp = state()
golems = [s for s, b in slots.items() if live(b) and b[10] == 133 and b[34] == 1]
geysers = [s for s, b in slots.items() if live(b) and b[10] == 122]
result.update(golems=golems, geysers=len(geysers), spBefore=sp)
if not golems or not geysers:
    result['error'] = '골렘 또는 간헐천 없음'
else:
    g = golems[0]; gx, gy = xy(slots[g])
    r = min(geysers, key=lambda s: math.dist(xy(slots[s]), (gx, gy))); rx, ry = xy(slots[r])
    # 미니맵(왼쪽 아래 80×80이 256칸)을 눌러 골렘 쪽으로 화면을 옮긴다.
    call('netstorm_input', {'actions': [{'op': 'click', 'arg': f'screen:{int(gx * 80 / 256)},{520 + int(gy * 80 / 256)}'}], 'wait_frames': 20, 'screenshot': False})
    cam, slots, sp = state(); gx, gy = xy(slots[g])
    # 화면(지도 영역 x 90..790, y 20..515) 안에 보이는 간헐천 가운데 골렘에 가장 가까운 것을 고른다.
    seen = [s for s in geysers if s in slots and 90 <= xy(slots[s])[0] * 16 - cam[0] <= 790 and 20 <= xy(slots[s])[1] * 11 - cam[1] <= 515]
    if seen: r = min(seen, key=lambda s: math.dist(xy(slots[s]), (gx, gy))); rx, ry = xy(slots[r])
    result['visibleGeysers'] = len(seen)
    ux, uy = round(gx * 16 - cam[0]), round(gy * 11 - cam[1] - 10); vx, vy = round(rx * 16 - cam[0]), round(ry * 11 - cam[1])
    result.update(golem=g, geyser=r, golemAt=(gx, gy), geyserAt=(rx, ry), camera=cam, clickUnit=(ux, uy), clickGeyser=(vx, vy))
    txt = call('netstorm_input', {'actions': [{'op': 'pointer', 'arg': f'0,{ux},{uy}'}, {'op': 'click', 'arg': f'screen:{ux},{uy}'}], 'wait_frames': 10, 'screenshot': False})
    txt2 = call('netstorm_input', {'actions': [{'op': 'pointer', 'arg': f'0,{vx},{vy}'}, {'op': 'click', 'arg': f'screen:{vx},{vy}'}], 'wait_frames': 5, 'screenshot': True})
    result['inputReplies'] = [txt[:200], txt2[:200]]
    samples = []
    for k in range(12):  # 100프레임마다 골렘 위치·내용물·SP를 남긴다.
        cam, slots, sp = state(); b = slots.get(g)
        if b is None: samples.append({'k': k, 'gone': True}); break
        x, y = xy(b); samples.append({'k': k, 'dist': round(math.dist((x, y), (rx, ry)), 2), 'content': int.from_bytes(b[6:8], 'little'), 'sp': sp})
        call('netstorm_wait_frames', {'frames': 100})
    result['samples'] = samples
status = json.loads(call('netstorm_status') or '{}') if False else None
call('netstorm_quit'); code = p.wait(60); result['exit'] = code
logs = list((user / 'logs').glob('*.log')) if (user / 'logs').exists() else []
result['fatal'] = any('FATAL' in l.read_text(encoding='utf-8', errors='replace') for l in logs)
(out / 'result.json').write_text(json.dumps(result, ensure_ascii=False, indent=1), encoding='utf-8'); print(json.dumps(result, ensure_ascii=False))
sys.exit(0 if code == 0 and not result['fatal'] and 'error' not in result else 1)
