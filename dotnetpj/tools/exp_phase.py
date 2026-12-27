# -*- coding: utf-8 -*-
"""DN 한 프레임의 구간별 시간(대기·준비·입력·주변·월드·그리기·출력)과 프레임 간격을 잰다.

사용: python -X utf8 dotnetpj/tools/exp_phase.py <결과 폴더> <미션> [게임 인자...]   (환경 변수 W = 재는 프레임 수, 기본 600)
  예: exp_phase.py extracted/phase Beginning --test-ally-ai normal
  마지막 500프레임의 평균·중앙·95%를 찍는다. 실제 창이 뜬다. 2026-12-27 DN 2.482에서 추가했다.
"""
import collections, os, statistics as st, sys
from exp_mcp import Game
extra=sys.argv[3:]
with Game('dn',sys.argv[1],mission=sys.argv[2],extra=extra) as g:
    g.wait(250); g.act(('click-if','Play Mission'),wait=80)
    for _ in range(8): g.act(('click-if','확인'),wait=30)
    g.wait(int(os.environ.get('W', '600')))
d=collections.defaultdict(list); f=[]
for l in open(g.trace,encoding='utf-8'):
    c=l.rstrip().split('\t')
    if c[0]=='TIM': d[c[2]].append((int(c[1]),int(c[3])))
    if c[0]=='FRM': f.append(int(c[2]))
last=max(x[0] for x in d['출력'])
for k,v in d.items():
    x=sorted(t for n,t in v if n>last-500); print(k,'평균 %.2fms 중앙 %.2f 95%% %.2f'%(st.mean(x)/1000,x[len(x)//2]/1000,x[int(len(x)*.95)]/1000))
z=[b-a for a,b in zip(f[-500:],f[-499:])]; print('프레임',st.mean(z))
