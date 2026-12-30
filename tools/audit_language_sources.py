#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""보호 원본을 읽기만 하여 6개 언어의 CD/10.78 원천과 재사용 판정을 기록한다."""
from pathlib import Path
import hashlib
import json
import re
import pefile
from taff import TaffArchive

# 저장소와 조사 대상 언어이며 원본 번호 순서와 독립적인 보고 순서다.
ROOT = Path(__file__).resolve().parents[1]
LANGUAGES = ('english', 'korean', 'japanese', 'german', 'french', 'spanish')


def inspect_archive(relative):
    """아카이브의 실제 복호화 본문·인코딩·해시를 확인해 파일별 근거를 만든다."""
    archive = TaffArchive(ROOT / relative)
    result = {}
    for language in LANGUAGES:
        # 파일명만 세지 않고 본문 예시와 번역 키 개수를 함께 남긴다.
        files = []
        # 아카이브에서 확장자가 해당 언어인 항목만 읽어 조사한다.
        for entry in archive.entries:
            if not entry.name.lower().endswith('.' + language):
                continue
            raw = archive.read(entry)
            body = raw.decode('cp1252')
            files.append(dict(path=entry.name, bytes=len(raw), sha256=hashlib.sha256(raw).hexdigest(),
                              encoding='Windows-1252', sections=len(re.findall(r'^\[.*\]', body, re.M)),
                              keys=len(re.findall(r'^\*\*\*\s*$', body, re.M)), sample=body[:650]))
        result[language] = files
    return dict(path=relative, sha256=hashlib.sha256(archive.raw).hexdigest(),
                entries=len(archive.entries), languages=result)


def main():
    """언어 확장 조사 JSON을 갱신하며 추출본이나 원본 게임 파일에는 쓰지 않는다."""
    sources = [inspect_archive(path) for path in ('originalCD/NETSTORM.TARC', 'originals/netstorm.tarc')]
    resources = []
    for path in sorted((ROOT / 'originalCD').rglob('*')):
        # PE의 리소스 언어와 실제 문자열을 읽고 설치 파일은 실행하지 않는다.
        if path.suffix.lower() not in ('.exe', '.dll'):
            continue
        try:
            pe = pefile.PE(str(path))
        except pefile.PEFormatError as error:
            # 16비트 NE 설치 DLL은 PE 언어표로 오인하지 않고 원시 문자열 조사로 구별한다.
            raw = path.read_bytes()
            strings = [value.decode('cp1252') for value in re.findall(rb'[\x20-\x7e\xa0-\xff]{12,}', raw)]
            resources.append(dict(path=path.relative_to(ROOT).as_posix(), format=str(error),
                                  strings=strings[:120], scope='NE/비PE 원시 문자열, PE 언어 리소스 없음'))
            continue
        languages = set()
        strings = []
        if hasattr(pe, 'DIRECTORY_ENTRY_RESOURCE'):
            # PE 리소스 종류를 모두 돌며 언어 ID와 문자열 표를 모은다.
            for kind in pe.DIRECTORY_ENTRY_RESOURCE.entries:
                # 리소스 종류 아래의 이름/ID 항목을 모두 돈다.
                for item in kind.directory.entries:
                    # 언어별 항목의 ID를 모으고 문자열 표면 4자 이상 문자열을 뽑는다.
                    for entry in item.directory.entries:
                        languages.add(entry.id)
                        if kind.id == 6:
                            raw = pe.get_data(entry.data.struct.OffsetToData, entry.data.struct.Size)
                            strings.extend(re.findall(r'[\x20-\uffff]{4,}', raw.decode('utf-16le', errors='replace')))
        resources.append(dict(path=path.relative_to(ROOT).as_posix(), languageIds=sorted(languages), strings=strings))
        pe.close()
    loose = [path.relative_to(ROOT).as_posix() for path in (ROOT / 'originalCD').rglob('*')
             if path.is_file() and path.suffix.lower()[1:] in LANGUAGES]
    report = dict(encoding='UTF-8', sources=sources, peResources=resources, looseLanguageFiles=loose,
                  decisions={
                      'german': 'CD/10.78의 실제 독일어 번역을 우선 재사용. 현행 영어의 명령/초기값은 유지하고 표시 문구만 대응한다.',
                      'french': 'CD/10.78 config/xlat는 성서 문장 조각의 시험 자료. Loading→les, Please Wait→sépare les 등 의미 불일치로 재사용 거부.',
                      'spanish': 'CD/10.78 config/xlat는 성서 문장 조각의 시험 자료. Loading→los, Please Wait→que separe 등 의미 불일치로 재사용 거부.',
                      'korean': '두 원본 아카이브에 없음. 현행 공통 assets/lang/korean 유지.',
                      'japanese': '두 원본 아카이브에 없음. 현행 공통 assets/lang/japanese 유지.'})
    destination = ROOT / 'docs/language-source-audit-20261129.json'
    destination.write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(destination)
    for source in sources:
        # 조사 범위별 실제 파일 수를 짧게 표시한다.
        print(source['path'], {key: len(value) for key, value in source['languages'].items()})


if __name__ == '__main__':
    main()
