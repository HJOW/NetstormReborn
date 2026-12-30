#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""dotnet test가 남긴 TRX에서 실패한 시험만 모아 보여 준다.

사용: python -X utf8 tools/ci_test_failures.py <TRX가 있는 폴더>
GitHub Actions에서는 같은 내용을 실행 요약 화면(GITHUB_STEP_SUMMARY)에도 적는다.
긴 로그 속에서 실패한 시험의 이름을 찾기 어려워 2026-12-27 CM-CI-2에서 추가했다.
"""
import collections
import os
import sys
import xml.etree.ElementTree as ElementTree
from pathlib import Path

NS = '{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'  # TRX 문서의 XML 이름 공간이다.
DETAIL_LIMIT = 40  # 오류와 호출 위치까지 보여 줄 시험 수다. 나머지는 이름만 적는다.
TEXT_LIMIT = 1500  # 시험 하나의 오류와 호출 위치에서 각각 보여 줄 최대 글자 수다.


def read_failures(path):
    """TRX 파일 하나에서 (시험 이름, 오류, 호출 위치) 목록과 전체 시험 수를 돌려준다."""
    results = list(ElementTree.parse(path).getroot().iter(NS + 'UnitTestResult'))
    failures = []
    # 통과나 건너뜀이 아닌 결과만 남긴다.
    for item in results:
        if item.get('outcome') in ('Passed', 'NotExecuted'):
            continue
        message = (item.findtext(f'.//{NS}Message') or '').strip()
        stack = (item.findtext(f'.//{NS}StackTrace') or '').strip()
        failures.append((item.get('testName'), message, stack))
    return failures, len(results)


def report(folder):
    """폴더의 모든 TRX를 읽어 사람이 볼 글 한 덩어리를 만든다."""
    lines = []
    files = sorted(Path(folder).rglob('*.trx'))
    if not files:
        return f'TRX 파일이 없습니다: {folder}'
    # 시험 프로젝트마다 파일이 하나씩 생긴다.
    for path in files:
        try:
            failures, total = read_failures(path)
        except ElementTree.ParseError as error:
            # 시험 프로세스가 도중에 죽으면 파일이 잘릴 수 있다.
            lines.append(f'{path.name}: 읽지 못했습니다({error})')
            continue
        lines.append(f'{path.name}: 결과 {total}건, 실패 {len(failures)}건')
        # 앞쪽 실패는 원인을 바로 볼 수 있게 오류와 호출 위치를 함께 적는다.
        for name, message, stack in failures[:DETAIL_LIMIT]:
            lines += ['', f'[실패] {name}', message[:TEXT_LIMIT], stack[:TEXT_LIMIT]]
        # 많을 때는 같은 오류끼리 묶어 원인별 건수를 적는다.
        if len(failures) > DETAIL_LIMIT:
            groups = collections.Counter(message.splitlines()[0][:200] if message else '(오류 글 없음)' for _, message, _ in failures)
            lines += ['', '원인별 건수'] + [f'{count}건: {text}' for text, count in groups.most_common(20)]
            lines += ['', '나머지 실패 시험'] + [name for name, _, _ in failures[DETAIL_LIMIT:]]
        lines.append('')
    return '\n'.join(lines)


if __name__ == '__main__':
    # 출력 인코딩이 UTF-8이 아니어도 한글 결과를 쓴다.
    sys.stdout.reconfigure(encoding='utf-8', errors='backslashreplace')
    # 인수로 받은 TRX에서 실패 시험 보고 문자열을 만든다.
    text = report(sys.argv[1])
    print(text)
    summary = os.environ.get('GITHUB_STEP_SUMMARY')  # Actions가 정해 주는 요약 파일 경로다. 다른 곳에서는 없다.
    if summary:
        with open(summary, 'a', encoding='utf-8') as stream:
            stream.write('```text\n' + text[:200000] + '\n```\n')
