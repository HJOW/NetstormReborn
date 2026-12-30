# -*- coding: utf-8 -*-
"""dotnetpj 4차 MCP 배치 가능 좌표 조회(netstorm_placement_candidates, DN-MCP-04) 실제 확인 도구다(2026-12-24 DN 2.425 추가).

사용: python -X utf8 dotnetpj/tools/dn_mcp_placement_check.py <새 결과 폴더>
  DN Release를 --mission TheWarBegins --mcp로 띄워 Play Mission → 덱 첫 다리(20,42) 집기 → 커서를 (560,330)으로 옮긴 뒤
  같은 프레임 배치 [보고, 후보, 보고]로 조회 전후 session-dump가 같은지 보고, 첫 후보 좌표를 클릭해 그 칸에 다리(TYPE 82)가 생겼는지 확인한다.
  실제 창을 띄우는 검사다(AGENTS 실행 확인 규칙).
"""
import base64, json, os, subprocess, sys, threading, time
from pathlib import Path
# 결과와 사용자 데이터를 담을 새 출력 디렉터리이다.
out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=False)
steps = [["netstorm_wait_frames", {"frames": 400}],
 ["netstorm_input", {"actions": [{"op": "click-if", "arg": "Play Mission"}], "wait_frames": 200}],
 ["netstorm_input", {"actions": [{"op": "click", "arg": "screen:20,42"}], "wait_frames": 20}],
 ["netstorm_input", {"actions": [{"op": "pointer", "arg": "0,560,330"}, {"op": "pointer", "arg": "0,562,332"}], "wait_frames": 5, "screenshot": False}],
 ["__batch__", [["netstorm_report", {}], ["netstorm_placement_candidates", {"radius": 8, "limit": 40}], ["netstorm_report", {}]]]]  # 같은 프레임에서 조회 전후를 비교한다.
# 시험할 Release 빌드 게임 실행 파일 경로이다.
exe = r'H:\Workspace\git\NetstormReborn\dotnetpj\src\Netstorm.Game\bin\Release\net10.0\Netstorm.exe'
extra = ['--mission', 'TheWarBegins']  # 1-1에서 덱 다리를 쓴다.
p = subprocess.Popen([exe, '--window', '--mcp', '--mute-audio', '--set', 'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1'] + extra, cwd=str(Path(exe).parent), env=dict(os.environ, NETSTORM_USER_DATA=str(out / 'user')), stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=open(out / 'stderr.log', 'wb'))
resp = {}; cv = threading.Condition()
# 게임의 표준 출력에서 응답 줄을 읽어 id별로 저장하는 함수이다.
def rd():
    # 게임의 표준 출력 줄을 읽어 응답을 저장하고 대기자를 깨운다.
    for line in p.stdout:
        m = json.loads(line)
        with cv: resp[m.get('id')] = m; cv.notify_all()
threading.Thread(target=rd, daemon=True).start()
# 마지막으로 쓴 요청 번호를 담는 칸이다.
n = [0]
# JSON-RPC 요청을 보내고 같은 번호의 응답을 돌려주는 함수이다.
def call(method, params=None):
    n[0] += 1; i = n[0]
    p.stdin.write((json.dumps({'jsonrpc': '2.0', 'id': i, 'method': method, 'params': params or {}}) + '\n').encode()); p.stdin.flush()
    with cv:
        # 해당 번호의 응답이 올 때까지 조건 변수에서 기다린다.
        while i not in resp: cv.wait(120)
        return resp[i]
call('initialize', {'protocolVersion': '2025-06-18'})
# 단계별 도구 호출과 결과를 담는 기록 목록이다.
log = []
# 도구 호출 여러 개를 한 묶음으로 보내고 응답을 순서대로 돌려주는 함수이다.
def batch(items):
    ids = []
    msgs = []
    # 도구마다 새 번호를 붙여 요청 묶음을 만든다.
    for nm, ar in items:
        n[0] += 1; ids.append(n[0]); msgs.append({'jsonrpc': '2.0', 'id': n[0], 'method': 'tools/call', 'params': {'name': nm, 'arguments': ar}})
    p.stdin.write((json.dumps(msgs) + '\n').encode()); p.stdin.flush()
    with cv:
        # 묶음의 모든 응답이 도착할 때까지 기다린다.
        while not all(i in resp for i in ids): cv.wait(120)
    return [resp[i] for i in ids]
# 정해진 단계를 순서대로 실행하고 결과를 파일에 남긴다.
for k, (name, args) in enumerate(steps):
    if name == '__batch__':
        # 묶음 호출의 각 응답 글을 파일로 저장한다.
        for j, rr in enumerate(batch(args)):
            # 묶음 응답에서 첫 번째 글 본문이다.
            t = [c['text'] for c in rr['result']['content'] if c['type'] == 'text'][0]
            (out / f'{k:02d}-batch-{j}.txt').write_text(t, encoding='utf-8')
        print(k, 'batch', len(args)); continue
    # 단일 도구 호출의 응답이다.
    r = call('tools/call', {'name': name, 'arguments': args})
    # 응답에서 결과 부분을 꺼내며 없으면 응답 전체를 쓴다.
    res = r.get('result', r)
    # 응답 내용 가운데 글 항목의 본문만 모은다.
    texts = [c['text'] for c in res.get('content', []) if c['type'] == 'text']
    # 이미지 항목은 PNG 파일로 풀어 저장한다.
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
# 배치 좌표에서 새로 발견된 다리 객체 번호 목록이다.
placed = []
for line in report.split('\n'):  # 새 다리 슬롯을 찾는다.
    # 보고 행을 탭으로 나눈 칸들이다.
    c = line.split('\t')
    if c[0] == 'slot' and len(c) > 2:
        # 객체 슬롯의 바이트 값이다.
        b = bytes.fromhex(c[2])
        if b[10] == 82 and (round(struct.unpack_from('<f', b, 14)[0]), round(struct.unpack_from('<f', b, 18)[0])) == (first['cellX'], first['cellY']): placed.append(int(c[1]))
# 든 유닛, 후보 수, 상태 불변 여부, 배치된 객체를 묶은 요약이다.
summary = {'holding': found['holding'], 'type': found.get('typeName'), 'candidates': len(found['candidates']), 'unchanged': before == after, 'first': first, 'placed_sids': placed}
(out / 'summary.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1), encoding='utf-8'); print(json.dumps(summary, ensure_ascii=False))
# 게임을 끝내고 종료 코드를 출력한다.
call('tools/call', {'name': 'netstorm_quit', 'arguments': {}}); code = p.wait(60); print('exit', code)
sys.exit(0 if summary['unchanged'] and placed and code == 0 else 1)
