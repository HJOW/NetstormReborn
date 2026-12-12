#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""생산 덱의 화면 높이·다리 수·항목 수 경계를 실제 10.78 x86으로 관측한다."""
import argparse
import json
import socket
import struct
from pathlib import Path
from decomp_inventory_grid import Oracle, ROOT, fbits, digest

# 기존 170행 근거와 분리한 신규 경계 자료이며 기존 fixture는 수정하지 않는다.
FIXTURE = ROOT / 'cpppj/tests/fixtures/inventory-deck-columns-1464-x86.tsv'
# 호스트·원본 출처·개별 격자의 입력과 출력 크기를 보관한다.
REPORT = ROOT / 'cpppj/inventory-deck-columns-1464.json'
# 4:3과 와이드 논리 화면에서 사용하는 생산 패널의 높이 범위다.
SCREENS = ((640, 480), (800, 600), (1280, 720), (1024, 768),
           (1280, 800), (1280, 960), (1280, 1024))


def cases():
    """생산 패널 폭80·하단80 예약과 옵션별 다리 영역을 명시 입력으로 공급한다."""
    result = []
    # 화면별 다리 후보2/4/6/8개를 각각 관측한다.
    for screen_width, screen_height in SCREENS:
        # UI의 2/4/6개와, 선택 불가능한 raw BYTE3의 8개 계산 경계를 구별한다.
        for slots in (2, 4, 6, 8):
            # 빈 목록·최소6행·일반 생산량·편집 전체48개를 나눈다.
            for count in (0, 1, 6, 12, 24, 48):
                height = screen_height - 80 - 26 - slots * 18
                fields = (1, 6, 8, 0, 0, 1, fbits(80), fbits(height),
                          fbits(80), fbits(height), 0)
                contents = ';'.join(f'8:{slot}' for slot in range(count)) or '-'
                result.append((screen_width, screen_height, slots, count, 'unit',
                               ('Attach', ','.join(map(str, fields)) + '|' + contents)))
            height = slots * 18
            fields = (2, slots // 2, 64, 1, fbits(0.63), 1, fbits(80),
                      fbits(height), fbits(80), fbits(height), 0)
            contents = ';'.join(f'64:{slot}' for slot in range(slots))
            result.append((screen_width, screen_height, slots, slots, 'bridge',
                           ('Attach', ','.join(map(str, fields)) + '|' + contents)))
    return result


def observe():
    """실제 x86의 두 x87 정밀도에서 전체 노드·항목·호출 순서가 같은지 확인한다."""
    oracle, rows, summaries = Oracle(), [], []
    # 같은 원본 명령에 독립 입력만 넣고 C++ 계산 결과를 기대값으로 쓰지 않는다.
    for width, height, slots, count, kind, row in cases():
        first, second = oracle.run(row, 0x27f), oracle.run(row, 0x37f)
        assert first == second, (width, height, slots, count, kind)
        rows.append([*row, *first])
        raw = bytes.fromhex(first[1])
        cell_width, cell_height = struct.unpack_from('<ff', raw, 168)
        summaries.append(dict(screen=[width, height], slots=slots, count=count,
                              kind=kind, uiSelectable=slots <= 6, columns=round(80 / cell_width),
                              cell=[cell_width, cell_height]))
    return rows, summaries


def main():
    """--generate에서만 새 자료를 쓰고 기본 실행은 기존 원문과 다시 비교한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--generate', action='store_true')
    args = parser.parse_args()
    rows, summaries = observe()
    content = '# 연산 명시입력 반환 전체노드 전체생성항목 호출순서\n' + '\n'.join('\t'.join(row) for row in rows) + '\n'
    if args.generate:
        if FIXTURE.exists() or REPORT.exists():
            raise RuntimeError('이미 있는 독립 근거는 덮어쓰지 않는다')
        FIXTURE.write_text(content, encoding='utf-8', newline='\n')
        paths = (Path(__file__), ROOT / 'tools/decomp_inventory_grid.py',
                 ROOT / 'originals/Netstorm.exe',
                 ROOT / 'extracted/refined/originals/functions.tsv', FIXTURE)
        report = dict(host=socket.gethostname(), date='2026-12-12', unit=1464,
                      rows=len(rows), cases=summaries,
                      sha256={path.relative_to(ROOT).as_posix(): digest(path) for path in paths},
                      limits=['실제 격자 계산·항목 생성 명령 관측이다. 목록 조회·기본 부착·최종 자식 부착은 기존 명시 경계다.',
                              '게임 창/자연 플레이/원본 GUI 재실행 근거가 아니며 원본·기존 fixture·디컴파일 파일은 변경하지 않는다.'])
        REPORT.write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8', newline='\n')
    else:
        assert FIXTURE.read_text('utf-8') == content
        report = json.loads(REPORT.read_text('utf-8'))
        # 생성 시 기록한 출처와 새 관측 결과를 각각 검증한다.
        for path, expected in report['sha256'].items():
            assert digest(ROOT / path) == expected, path
        assert report['cases'] == summaries
    print(json.dumps(dict(passed=True, rows=len(rows), host=socket.gethostname()), ensure_ascii=False))


# 가져올 때는 실행하지 않으며 CLI 호출만 관측을 수행한다.
if __name__ == '__main__':
    main()
