# -*- coding: utf-8 -*-
"""dotnetpj 4차 MCP 배치 가능 좌표 조회(netstorm_placement_candidates, DN-MCP-04) 실제 확인 도구다(2026-12-24 DN 2.425 추가).

사용: python -X utf8 dotnetpj/tools/dn_mcp_placement_check.py <새 결과 폴더>
  DN Release를 --mission TheWarBegins --mcp로 띄워 Play Mission → 덱 첫 다리(20,42) 집기 → 커서를 (560,330)으로 옮긴 뒤
  같은 프레임 배치 [보고, 후보, 보고]로 조회 전후 session-dump가 같은지 보고, 첫 후보 좌표를 클릭해 그 칸에 다리(TYPE 82)가 생겼는지 확인한다.
  실제 창을 띄우는 검사다(AGENTS 실행 확인 규칙).
"""
import base64, json, os, subprocess, sys, threading, time
from pathlib import Path
out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=False)
steps = [["netstorm_wait_frames", {"frames": 400}],
 ["netstorm_input", {"actions": [{"op": "click-if", "arg": "Play Mission"}], "wait_frames": 200}],
 ["netstorm_input", {"actions": [{"op": "click", "arg": "screen:20,42"}], "wait_frames": 20}],
 ["netstorm_input", {"actions": [{"op": "pointer", "arg": "0,560,330"}, {"op": "pointer", "arg": "0,562,332"}], "wait_frames": 5, "screenshot": False}],
 ["__batch__", [["netstorm_report", {}], ["netstorm_placement_candidates", {"radius": 8, "limit": 40}], ["netstorm_report", {}]]]]  # 같은 프레임에서 조회 전후를 비교한다.
exe = r'H:\Workspace\git\NetstormReborn\dotnetpj\src\Netstorm.Game\bin\Release\net10.0\Netstorm.exe'
extra = ['--mission', 'TheWarBegins']  # 1-1에서 덱 다리를 쓴다.
p = subprocess.Popen([exe, '--window', '--mcp', '--mute-audio', '--set', 'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1'] + extra, cwd=str(Path(exe).parent), env=dict(os.environ, NETSTORM_USER_DATA=str(out / 'user')), stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=open(out / 'stderr.log', 'wb'))
resp = {}; cv = threading.Condition()
def rd():
    for line in p.stdout:
        m = json.loads(line)
        with cv: resp[m.get('id')] = m; cv.notify_all()
threading.Thread(target=rd, daemon=True).start()
n = [0]
def call(method, params=None):
    n[0] += 1; i = n[0]
    p.stdin.write((json.dumps({'jsonrpc': '2.0', 'id': i, 'method': method, 'params': params or {}}) + '\n').encode()); p.stdin.flush()
    with cv:
        while i not in resp: cv.wait(120)
        return resp[i]
call('initialize', {'protocolVersion': '2025-06-18'})
log = []
def batch(items):
    ids = []
    msgs = []
    for nm, ar in items:
        n[0] += 1; ids.append(n[0]); msgs.append({'jsonrpc': '2.0', 'id': n[0], 'method': 'tools/call', 'params': {'name': nm, 'arguments': ar}})
    p.stdin.write((json.dumps(msgs) + '\n').encode()); p.stdin.flush()
    with cv:
        while not all(i in resp for i in ids): cv.wait(120)
    return [resp[i] for i in ids]
for k, (name, args) in enumerate(steps):
    if name == '__batch__':
        for j, rr in enumerate(batch(args)):
            t = [c['text'] for c in rr['result']['content'] if c['type'] == 'text'][0]
            (out / f'{k:02d}-batch-{j}.txt').write_text(t, encoding='utf-8')
        print(k, 'batch', len(args)); continue
    r = call('tools/call', {'name': name, 'arguments': args})
    res = r.get('result', r)
    texts = [c['text'] for c in res.get('content', []) if c['type'] == 'text']
    for c in res.get('content', []):
        if c['type'] == 'image': (out / f'{k:02d}-{name}.png').write_bytes(base64.b64decode(c['data']))
    (out / f'{k:02d}-{name}.txt').write_text(texts[0] if texts else json.dumps(r), encoding='utf-8')
    log.append({'step': k, 'name': name, 'args': args, 'isError': res.get('isError'), 'text': texts[0][:1500] if texts else r})
    print(k, name, res.get('isError'), (texts[0][:300] if texts else str(r)[:300]).replace('\n', ' | '))
(out / 'log.json').write_text(json.dumps(log, ensure_ascii=False, indent=1), encoding='utf-8')
# 같은 프레임 보고 비교와 첫 후보 실제 배치를 확인한다.
before = (out / '04-batch-0.txt').read_text(encoding='utf-8'); after = (out / '04-batch-2.txt').read_text(encoding='utf-8')
found = json.loads((out / '04-batch-1.txt').read_text(encoding='utf-8')); first = found['candidates'][0]
r = call('tools/call', {'name': 'netstorm_input', 'arguments': {'actions': [{'op': 'pointer', 'arg': f"0,{first['x']},{first['y']}"}, {'op': 'click', 'arg': f"screen:{first['x']},{first['y']}"}], 'wait_frames': 60, 'screenshot': False}})
report = call('tools/call', {'name': 'netstorm_report', 'arguments': {}})['result']['content'][0]['text']
import struct
placed = []
for line in report.split('\n'):  # 새 다리 슬롯을 찾는다.
    c = line.split('\t')
    if c[0] == 'slot' and len(c) > 2:
        b = bytes.fromhex(c[2])
        if b[10] == 82 and (round(struct.unpack_from('<f', b, 14)[0]), round(struct.unpack_from('<f', b, 18)[0])) == (first['cellX'], first['cellY']): placed.append(int(c[1]))
summary = {'holding': found['holding'], 'type': found.get('typeName'), 'candidates': len(found['candidates']), 'unchanged': before == after, 'first': first, 'placed_sids': placed}
(out / 'summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1), encoding='utf-8'); print(json.dumps(summary, ensure_ascii=False))
call('tools/call', {'name': 'netstorm_quit', 'arguments': {}}); code = p.wait(60); print('exit', code)
sys.exit(0 if summary['unchanged'] and placed and code == 0 else 1)
