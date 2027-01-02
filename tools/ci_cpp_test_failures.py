#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""cpppj의 ctest 로그에서 실패한 시험만 모아 보여 준다.

사용: python -X utf8 tools/ci_cpp_test_failures.py cpppj/build/Testing/Temporary/LastTest.log
GitHub Actions에서는 같은 내용을 실행 요약 화면(GITHUB_STEP_SUMMARY)에도 적는다.
시험 프로그램이 도중에 죽었으면 마지막으로 끝난 시험을 알려 준다.
로그가 길어 가운데가 잘리면 실패한 시험의 이름을 알 수 없어 2027-01-02 CM-CI-3에서 추가했다.
"""
import os
import re
import sys
from pathlib import Path

RESULT = re.compile(r'\[( OK |FAIL|SKIP)\] (\w+)')  # 시험 하나의 결과 줄이다. 시험이 줄바꿈 없이 쓴 글 뒤에 붙을 수 있어 줄 처음으로 제한하지 않는다.
CHECK = re.compile(r'\S+\(\d+\): CHECK failed: .*')  # 실패한 검사의 위치와 식이다.
TOTAL = re.compile(r'\d+ test\(s\), \d+ failed check\(s\)')  # 시험을 끝까지 돌렸을 때만 나오는 마지막 줄이다.
CHECK_LIMIT = 20  # 시험 하나에서 보여 줄 검사 수다.
TEXT_LIMIT = 500  # 검사 한 줄에서 보여 줄 최대 글자 수다.
TAIL_LINES = 15  # 도중에 죽었을 때 보여 줄 끝부분의 줄 수다.


def report(path):
    """ctest 로그 하나를 읽어 사람이 볼 글 한 덩어리를 만든다."""
    path = Path(path)
    if not path.is_file():
        return f'ctest 로그가 없습니다(시험 전에 실패했을 수 있습니다): {path}'
    output = path.read_text(encoding='utf-8', errors='replace').splitlines()
    failures, checks, last, total = [], [], None, None
    # 실패한 검사는 그 시험의 결과 줄보다 먼저 나온다. 결과 줄을 만날 때마다 모아 둔 검사를 그 시험에 붙인다.
    for line in output:
        if found := CHECK.search(line):
            checks.append(found[0][:TEXT_LIMIT])
        elif found := RESULT.search(line):
            last = found[2]
            if found[1] == 'FAIL':
                failures.append((last, checks))
            checks = []
        elif found := TOTAL.search(line):
            total = found[0]
    lines = [total or f'시험 프로그램이 도중에 끝났습니다. 마지막으로 끝난 시험: {last or "없음"}', f'실패한 시험 {len(failures)}건']
    # 시험마다 이름과 실패한 검사를 적는다.
    for name, found in failures:
        lines += ['', f'[실패] {name}'] + found[:CHECK_LIMIT]
        if len(found) > CHECK_LIMIT:
            lines.append(f'(검사 {len(found) - CHECK_LIMIT}개 더 있음)')
    if checks:
        lines += ['', '결과 줄이 없는 검사 실패'] + checks[:CHECK_LIMIT]
    if not total:
        lines += ['', '로그의 끝부분'] + [line[:TEXT_LIMIT] for line in output[-TAIL_LINES:]]
    return '\n'.join(lines)


if __name__ == '__main__':
    # 출력 인코딩이 UTF-8이 아니어도 한글 결과를 쓴다.
    sys.stdout.reconfigure(encoding='utf-8', errors='backslashreplace')
    text = report(sys.argv[1])
    print(text)
    summary = os.environ.get('GITHUB_STEP_SUMMARY')  # Actions가 정해 주는 요약 파일 경로다. 다른 곳에서는 없다.
    if summary:
        with open(summary, 'a', encoding='utf-8') as stream:
            stream.write('```text\n' + text[:200000] + '\n```\n')
