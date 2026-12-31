# -*- coding: utf-8 -*-
"""커스텀 맵 목록 창의 거르기·페이지 계산 표본을 만들고 검사한다. cpppj·elecpj·dotnetpj의 시험이 같은 표본을 읽는다.

사용(저장소 루트): python -X utf8 tools/editor_map_list_cases.py          표본을 다시 쓴다.
                 python -X utf8 tools/editor_map_list_cases.py --check  저장된 표본이 이 계산과 같은지 본다.
규칙은 docs/editor-map-list-contract-20270101.md의 4절이다. 게임 코드와 따로 짠 계산이라 서로를 검산한다. 2027-01-01 CM-MAPLIST에서 추가했다.
"""
import argparse
import json
import sys
from pathlib import Path

# 표본 파일의 경로다.
PATH = Path(__file__).resolve().parents[1] / 'shared/editor-map-list/cases.json'


def rows(height):
    """논리 화면 높이에서 한 페이지에 보일 줄 수다."""
    return min(25, max(10, (height - 200) // 17))


def fold(text):
    """영문 대소문자를 접고 밑줄을 공백으로 바꾼다."""
    return ''.join(chr(ord(c) + 32) if 'A' <= c <= 'Z' else ' ' if c == '_' else c for c in text)


def view(names, query, page, count):
    """걸러진 목록의 한 페이지다. 페이지 번호는 0부터이며 범위를 벗어나면 가까운 끝으로 맞춘다."""
    key = fold(query).strip(' ')
    found = [index for index, name in enumerate(names) if key in fold(name)]
    pages = max(1, -(-len(found) // count)); page = min(max(page, 0), pages - 1)
    return {'page': page, 'pages': pages, 'found': len(found), 'rows': found[page * count:(page + 1) * count]}


def build():
    """경계 줄 수와 검색 규칙을 고루 담은 표본을 만든다."""
    named = ['Alerted', 'battle1', 'Battle2', 'BC4Bow_Rush', 'BC5 Walkers', 'My Battle Map 001', 'my_battle_map_2', 'x', 'Over_battle_', 'Zed']
    lists = {'named': named}
    # 0·1·한 페이지·한 페이지+1·두 페이지·긴 목록이다.
    for size in (0, 1, 16, 17, 25, 26, 50, 552): lists[f'n{size}'] = [f'Map {index:03d}' for index in range(size)]
    cases = []
    # 검색 규칙이다. 앞뒤 공백, 밑줄과 공백, 대소문자, 결과 없음, 한글을 본다.
    for query in ('', '  ', 'battle', 'BATTLE', 'bow rush', 'BOW_RUSH', ' map ', 'battle_map', 'battle  map', 'e', 'z', '_', 'none', '전투', '.', '*'):
        cases.append(('named', query, 0, 16))
    # 페이지 경계다. 음수와 너무 큰 번호는 맞춰진다.
    for name in ('n0', 'n1', 'n16', 'n17', 'n25', 'n26', 'n50', 'n552'):
        for count in (16, 25):
            for page in (-1, 0, 1, 2, 22, 34, 99): cases.append((name, '', page, count))
    # 거른 뒤의 페이지다.
    for page in (0, 1, 3, 9): cases.append(('n552', '5', page, 16))
    return {'heights': [[height, rows(height)] for height in (0, 200, 370, 387, 480, 600, 624, 625, 642, 720, 768, 800, 960, 1024)], 'lists': lists,
            'cases': [{'list': name, 'query': query, 'page': page, 'rows': count, 'expect': view(lists[name], query, page, count)} for name, query, page, count in cases]}


def main():
    """표본을 쓰거나 저장된 것과 견준다."""
    parser = argparse.ArgumentParser(description=__doc__); parser.add_argument('--check', action='store_true'); args = parser.parse_args()
    data = build(); text = json.dumps(data, ensure_ascii=False, separators=(',', ':')).replace('{"list"', '\n{"list"') + '\n'
    if args.check: sys.exit(0 if PATH.read_text(encoding='utf-8') == text else '표본이 계산과 다릅니다')
    PATH.write_text(text, encoding='utf-8', newline='\n'); print(len(data['cases']), '건')


if __name__ == '__main__': main()
