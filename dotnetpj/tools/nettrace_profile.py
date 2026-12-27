# -*- coding: utf-8 -*-
""".NET 실행의 표본 프로파일(nettrace)을 읽어 메서드별 자기/포함 시간을 요약한다. 외부 도구를 받지 않고 쓴다.

기록: 게임을 다음 환경 변수로 실행하고 정상 종료한다.
  DOTNET_EnableEventPipe=1  DOTNET_EventPipeOutputPath=<파일.nettrace>  DOTNET_EventPipeCircularMB=512
  DOTNET_EventPipeConfig=Microsoft-DotNETCore-SampleProfiler:0:5,Microsoft-Windows-DotNETRuntime:0x4c14fccbd:5
사용: python nettrace_profile.py <파일.nettrace> [행 수=40] [뿌리 메서드 이름 조각]  2026-12-27 DN 2.482에서 추가했다.
"""
import bisect, collections, struct, sys

data = open(sys.argv[1], 'rb').read(); rows = int(sys.argv[2]) if len(sys.argv) > 2 else 40; root = sys.argv[3] if len(sys.argv) > 3 else None
at = 8; n = struct.unpack_from('<i', data, at)[0]; at += 4 + n
meta, stacks, samples, methods = {}, {}, [], []


def varint(p):
    """7비트씩 이은 부호 없는 정수를 읽는다."""
    value = shift = 0
    while True:
        b = data[p]; p += 1; value |= (b & 127) << shift; shift += 7
        if b < 128: return value, p


def text(p):
    """0으로 끝나는 UTF-16 글자를 읽는다."""
    e = p
    while data[e:e + 2] != b'\0\0': e += 2
    return data[p:e].decode('utf-16le', 'replace'), e + 2


def events(p, end):
    """압축 머리의 사건을 (메타 번호, 스레드, 스택, 내용 위치, 길이)로 하나씩 돌려준다."""
    header = struct.unpack_from('<h', data, p)[0]; flags = struct.unpack_from('<h', data, p + 2)[0]; p += header
    if not flags & 1: raise SystemExit('압축되지 않은 nettrace 블록은 지원하지 않는다')
    mid = tid = sid = size = 0
    while p < end:
        f = data[p]; p += 1
        if f & 1: mid, p = varint(p)
        if f & 2: _, p = varint(p); _, p = varint(p); _, p = varint(p)
        if f & 4: tid, p = varint(p)
        if f & 8: sid, p = varint(p)
        _, p = varint(p)
        if f & 16: p += 16
        if f & 32: p += 16
        if f & 128: size, p = varint(p)
        yield mid & 0x7fffffff, tid, sid, p, size
        p += size


blockset = []
# 파일의 객체를 차례로 읽는다. Trace 객체만 고정 길이이고 나머지는 길이가 앞에 있는 블록이다.
while at < len(data) and data[at] == 5:
    at += 1; assert data[at] == 5; at += 2 + 8
    n = struct.unpack_from('<i', data, at)[0]; name = data[at + 4:at + 4 + n].decode(); at += 4 + n + 1
    if name == 'Trace': at += 48
    else:
        size = struct.unpack_from('<i', data, at)[0]; at += 4; at += -at % 4; blockset.append((name, at, at + size)); at += size
    assert data[at] == 6; at += 1
for name, a, e in blockset:
    if name == 'MetadataBlock':
        for _, _, _, p, size in events(a, e):
            number = struct.unpack_from('<i', data, p)[0]; provider, q = text(p + 4); meta[number] = (provider, struct.unpack_from('<i', data, q)[0])
    elif name == 'StackBlock':
        first, count = struct.unpack_from('<ii', data, a); p = a + 8
        for i in range(count):
            size = struct.unpack_from('<i', data, p)[0]; stacks[first + i] = struct.unpack_from(f'<{size // 8}Q', data, p + 4); p += 4 + size
current = dict(stacks)
for name, a, e in blockset:
    if name == 'StackBlock':
        first, count = struct.unpack_from('<ii', data, a); p = a + 8
        for i in range(count):
            size = struct.unpack_from('<i', data, p)[0]; current[first + i] = struct.unpack_from(f'<{size // 8}Q', data, p + 4); p += 4 + size
    if name != 'EventBlock': continue
    for mid, tid, sid, p, size in events(a, e):
        provider, event = meta.get(mid, ('', 0))
        if provider.endswith('SampleProfiler'): samples.append((tid, current.get(sid, ()), struct.unpack_from('<i', data, p)[0] if size >= 4 else 0))
        elif event in (143, 144) and size > 40:
            start, length = struct.unpack_from('<Qi', data, p + 16); space, q = text(p + 36); method, q = text(q); methods.append((start, length, f'{space}.{method}'))
methods.sort(); starts = [m[0] for m in methods]


def resolve(address):
    """주소가 들어 있는 메서드 이름을 찾는다."""
    i = bisect.bisect_right(starts, address) - 1
    return methods[i][2] if i >= 0 and address < methods[i][0] + methods[i][1] else '?'


threads = collections.Counter(t for t, s, k in samples); busiest = None
own, total, used = collections.Counter(), collections.Counter(), 0
cache = {}
for tid, stack, kind in samples:
    names = [cache.setdefault(a, resolve(a)) for a in stack]
    if not any('ClientHostGame' in x for x in names): continue
    if root:
        hit = [i for i, x in enumerate(names) if root in x]
        if not hit: continue
        names = names[:hit[-1] + 1]
    used += 1
    if names: own[next((x for x in names if x != '?'), '?')] += 1
    for x in set(names): total[x] += 1
print(f'표본 {len(samples)} 중 게임 {used}, 메서드 {len(methods)}')
print('== 자기'); [print(f'{100 * c / used:6.2f}% {x[:170]}') for x, c in own.most_common(rows)]
print('== 포함'); [print(f'{100 * c / used:6.2f}% {x[:170]}') for x, c in total.most_common(rows * 2)]
# 넷째 인자를 주면 그 이름이 자기 시간인 표본의 부른 쪽(여섯 단계)을 모아 찍는다.
if len(sys.argv) > 4:
    chains = collections.Counter()
    for tid, stack, kind in samples:
        names = [cache.get(a, '?') for a in stack]; top = next((i for i, x in enumerate(names) if x != '?'), None)
        if top is not None and sys.argv[4] in names[top]: chains[' < '.join(x.split('.')[-2] + '.' + x.split('.')[-1] if '.' in x else x for x in names[top:top + 7])] += 1
    print('== 부른 쪽'); [print(f'{100 * c / used:6.2f}% {x}') for x, c in chains.most_common(25)]
