#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""공통 세 언어의 본문/번역표를 보호 원문과 비교하며 게임을 실행하지 않는다."""
from pathlib import Path
from collections import Counter
import hashlib
import json
import re
from taff import TaffArchive
from audit_cpp_japanese_bodies import signatures, unencodable_characters
from build_european_languages import xlat_entries

# 공통 번들/원본 입력이며 검사 중에는 어느 자료도 수정하지 않는다.
ROOT = Path(__file__).resolve().parents[1]


def main():
    """129본문의 동작 구조와 번역표 키/치환자·표시 인코딩을 독립 대조한다."""
    archive = TaffArchive(ROOT / 'originals/netstorm.tarc')
    english = {Path(entry.name.replace('\\', '/')).stem.lower(): archive.read(entry).decode('cp1252')
               for entry in archive.entries if entry.name.endswith('.english')}
    keys = xlat_entries((ROOT / 'assets/lang/japanese/xlat.japanese').read_text(encoding='utf-8-sig'))
    results = []
    for language in ('german', 'french', 'spanish'):
        # 파일별 본문/명령/그림/링크/수치/치환자 검사를 모두 수행한다.
        files = sorted((ROOT / 'assets/lang' / language / 'd').glob('*.' + language))
        provenance = json.loads((ROOT / 'assets/lang' / language / 'provenance.json').read_text(encoding='utf-8'))
        hashes = {item['file']: item['sha256'] for item in provenance['files']}
        assert len(files) == 43, language
        # 언어 파일마다 명령 구조, 인코딩 가능 여부, 출처 해시를 확인한다.
        for path in files:
            body = path.read_text(encoding='utf-8-sig')
            assert signatures(body, path.stem) == signatures(english[path.stem], path.stem), str(path)
            assert not unencodable_characters(body), str(path)
            assert hashes[path.name] == hashlib.sha256(path.read_bytes()).hexdigest(), str(path)
        table = xlat_entries((ROOT / 'assets/lang' / language / ('xlat.' + language)).read_text(encoding='utf-8-sig'))
        assert set(table) == set(keys), language
        for key, value in table.items():
            # 번역문에 있던 동작 치환자와 서식 코드는 원문 키와 동일해야 한다.
            tokens = r'\{[^{}]*\}|%(?:[-+0-9.*]*[a-zA-Z%])|~(?:\[[^\]]*\]|.)'
            assert Counter(re.findall(tokens, key)) == Counter(re.findall(tokens, value)), (language, key)
            assert not unencodable_characters(value), (language, key)
        results.append(dict(language=language, bodies=len(files), xlatKeys=len(table), errors=0))
    print(json.dumps(results, ensure_ascii=False, indent=2))


if __name__ == '__main__':
    main()
