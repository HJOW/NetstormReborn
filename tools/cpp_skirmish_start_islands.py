# -*- coding: utf-8 -*-
"""스커미시 시작 섬 후보 표(.inc)를 만든다: 사제 1명만 있는 단일 소유자 영역 중 3x3 이하 패턴.

사용법: python tools/cpp_skirmish_start_islands.py <--dump-forts 출력 파일> <원본 d 디렉터리> <CanonDecoderTables.inc> <출력 .inc>
예: Netstorm.exe --dump-forts originals > forts.txt 뒤 python tools/cpp_skirmish_start_islands.py forts.txt originals/d cpppj/src/o/CanonDecoderTables.inc cpppj/src/client/SkirmishStartIslands.inc
12차 스커미시를 MP 규칙 월드로 바꾸면서(1300) 추가했다.
"""
import os, re, struct, sys

# 신전 하나와 워크샾 세 기가 들어가지 않는 영역이다. 실제 배치 검사로 섬 20곳을 재어 정했다(2027-01-02, docs/ai-cadence-1615-20270102.md).
TOO_SMALL = {('FWOS9', 3), ('Imp3', 5), ('Thundere', 1), ('Thundere', 2), ('school5', 0), ('school5', 1), ('school5', 2), ('sw_m2', 2), ('tnron42', 5)}

# 명령줄에서 덤프, Fort 폴더, 패턴 표, 출력 경로를 받는다.
dump, root, tables, out = sys.argv[1:5]
# 패턴 표 소스에서 패턴별 가로·세로 크기를 읽는다.
dims = [(int(m.group(1)), int(m.group(2))) for m in re.finditer(r'\{1, (\d+), (\d+), \{\{', open(tables, encoding='utf-8').read())]
print('patterns', len(dims))


# Fort 파일을 길이 접두어에 따라 섹션 바이트 목록으로 나눠 돌려준다.
def sections_of(path):
    d = open(path, 'rb').read()
    pos, secs = 2, []
    # 파일 끝이나 35개까지 섹션 길이를 읽어 본문을 모은다.
    while pos + 2 <= len(d) and len(secs) < 35:
        n = struct.unpack_from('<H', d, pos)[0]
        if n < 2:
            break
        secs.append(d[pos + 2:pos + n])
        pos += n
    return secs


# 덤프를 읽는 동안의 현재 Fort 이름과 섹션 이름이다.
fort = sec = None
# Fort별, 섹션별 객체 줄을 담는 사전이다.
data = {}
# 덤프 줄을 돌며 Fort와 섹션별로 객체 줄을 묶는다.
for ln in open(dump, encoding='utf-8', errors='replace').read().splitlines():
    if ln.startswith('FORT '):
        # FORT 줄의 파일 이름을 현재 Fort로 삼는다.
        fort = ln.split()[1]
        # 이 Fort의 섹션 사전을 새로 만든다.
        data[fort] = {}
    elif ln.startswith('SEC '):
        # SEC 줄의 섹션 이름을 현재 섹션으로 삼는다.
        sec = ln.split()[1]
        # 이 섹션의 객체 줄 목록을 새로 만든다.
        data[fort][sec] = []
    elif ln.startswith('O ') and fort and sec:
        data[fort][sec].append(ln)

# 시작 섬 후보 (Fort 이름, 영역 번호, 가로, 세로) 목록이다.
rows = []
# 이미 처리한 Fort 이름을 담으려는 집합이다.
seen_names = set()
# Fort를 이름순으로 돌며 사제 한 명만 있는 작은 영역을 찾는다.
for fort, secs in sorted(data.items()):
    # 파일 이름에서 .fort 확장자를 뗀 이름이다.
    base = fort[:-5]
    # Imp1a/b/c 처럼 같은 틀을 되풀이한 파일은 한 개만 쓴다.
    if re.match(r'^Imp1[abc]$', base):
        continue
    # 지형 섹션마다 사제만 있는 영역인지 확인해 후보로 고른다.
    for sec, objs in secs.items():
        if not sec.startswith('Terr'):
            continue
        # noIsland 표시가 없는 객체만 남긴다.
        live = [o for o in objs if 'noIsland' not in o]
        if len(live) != 1 or ' priest ' not in live[0]:
            continue
        # 섹션 이름 뒤의 숫자를 영역 번호로 읽는다.
        index = int(sec[4:])
        if base.lower() in ('sh3_n_2', 'tnron51') and index == 4:  # 사제가 시작 지면 밖에 놓여 이동하지 못하는 영역이다.
            continue
        if (base, index) in TOO_SMALL:  # 신전과 워크샾 세 기를 놓을 자리가 없는 영역이다.
            continue
        # 원본 Fort 파일을 섹션으로 나눠 영역 표를 읽을 준비를 한다.
        s = sections_of(os.path.join(root, fort))
        if len(s) < 7 or len(s[6]) != 120:
            continue
        # 일곱째 섹션에서 이 영역의 6바이트 기록을 꺼낸다.
        rec = s[6][index * 6:index * 6 + 6]
        if not (rec[1] & 1) or (rec[1] & 2):
            continue
        # 영역 기록의 패턴 번호로 가로·세로 크기를 얻는다.
        w, h = dims[rec[0] & 63]
        if w > 3 or h > 3 or w * h < 4:
            continue
        rows.append((base, index, w, h))
print(len(rows))
# 고른 후보를 하나씩 출력한다.
for r in rows:
    print(r)
with open(out, 'w', encoding='utf-8', newline='\n') as f:
    f.write('// 12차 스커미시 시작 섬 후보 표(자동 생성: 사제 1명만 있는 단일 소유자 영역 중 3x3 이하 패턴, 원본 d/*.fort 그대로).\n')
    f.write('// 각 항목 = {fort 이름, 영역 번호}. MP 전투섬 규칙처럼 참가자 수만큼 뽑아 소유자 1..N+1의 시작 섬으로 쓴다.\n')
    # 후보마다 Fort 이름과 영역 번호를 표 항목으로 써 넣는다.
    for base, index, w, h in rows:
        f.write('{"%s",%d},\n' % (base, index))
