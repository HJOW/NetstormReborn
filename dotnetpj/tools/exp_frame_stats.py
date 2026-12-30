# -*- coding: utf-8 -*-
"""NETSTORM_EXP_TRACE 기록의 게임 시계 전진 분포를 요약한다.

사용: python exp_frame_stats.py <trace.tsv> [...]  각 파일의 프레임 수, 평균·표준편차, 0ms 프레임 수, 5·50·95·99백분위와 많은 값 8개를 찍는다.
2026-12-27 DN 2.482(DN-EXP-T-04)에서 추가했다.
"""
import collections, statistics, sys
# 파일마다 FRM 줄의 밀리초 차이를 모은다. 앞 200프레임(시작 적재)은 뺀다.
for path in sys.argv[1:]:
    # 기록의 FRM 줄에서 앞 200프레임을 뺀 시각(ms) 목록이다.
    times = [int(l.split('\t')[2]) for l in open(path, encoding='utf-8', errors='replace') if l.startswith('FRM')][200:]
    # 이웃 프레임 사이 시간 차이를 작은 순서로 정렬한 목록이다.
    d = sorted(b - a for a, b in zip(times, times[1:])); n = len(d)
    if not n: print(path, '기록 없음'); continue
    print(f'{path}: {n}프레임 평균 {statistics.mean(d):.2f} 표준편차 {statistics.pstdev(d):.2f} 0ms {d.count(0)}',
          '백분위', [d[int(n * q)] for q in (.05, .5, .95, .99)], '분포', collections.Counter(d).most_common(8))
