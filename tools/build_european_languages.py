#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""독/불/서 공통 번역을 생성한다. --translate만 번역 서비스에 누락 표시 문구를 보내며 게임에는 네트워크를 추가하지 않는다."""
import argparse
from concurrent.futures import ThreadPoolExecutor, as_completed
import hashlib
import json
from pathlib import Path
import re
import time
import unicodedata
import urllib.parse
import urllib.request
from taff import TaffArchive
from audit_cpp_japanese_bodies import signatures

# 공통 경로와 언어 코드이며 엔진 내부 번호와 독립적으로 사용한다.
ROOT = Path(__file__).resolve().parents[1]
LANGUAGES = {'german': 'de', 'french': 'fr', 'spanish': 'es'}
CACHE = ROOT / 'extracted/language-expansion'
# 태그·치환·스타일·C 서식·설정 이스케이프·주소는 번역할 수 없는 원문 토큰이다.
PROTECTED = re.compile(r'<[^>]*>|\{[^{}]*\}|~(?:\[[^\]]*\]|.)|%(?:[-+0-9.*]*[a-zA-Z%])|`["nrt`]|https?://[^\s<>"`]+|[\w.+-]+@[\w.-]+\.[a-zA-Z]+|Copyright 2026 HJOW|OpenAI Codex|ChatGPT|Anthropic Claude Code|Net[Ss]torm')
# 라벨 뒤의 명령 인자는 화면 문구와 구분하여 보존한다.
LABELS = {'Button', 'ButtonInstant', 'Checked', 'Menu', 'Input'}


def xlat_entries(text):
    """원문과 공통 xlat 형식의 키/값을 마지막 정의 우선으로 읽는다."""
    return dict((m[0][:-1] if m[0].endswith('\n') else m[0], m[1][:-1] if m[1].endswith('\n') else m[1]) for m in
                re.findall(r'^\*\*\*[^\S\n]*\n(.*?)^---[^\S\n]*\n(.*?)^===[^\S\n]*$', text.replace('\r', ''), re.M | re.S))


def latin(text):
    """출력용 Windows-1252에 없는 서비스의 조판 문자만 동등한 라틴 표기로 바꾼다."""
    text = unicodedata.normalize('NFC', text).translate(str.maketrans({'\u202f': ' ', '\u2009': ' ', '\u2011': '-', '\u2212': '-', '\u200b': '', '\u2192': '->', '\u2264': '<=', '\u2265': '>='}))
    return ''.join(c if c.encode('cp1252', errors='ignore') else unicodedata.normalize('NFKD', c).encode('cp1252', errors='ignore').decode('cp1252') for c in text)


def text_parts(text):
    """표시 문자열을 보호 토큰과 번역 가능한 문장으로 나눈다."""
    result = []
    at = 0
    for token in PROTECTED.finditer(text):
        # 태그 자체는 번역기에 보내지 않아 링크/그림/치환의 바이트를 보존한다.
        result.append((True, text[at:token.start()]))
        if token[0].lower().startswith('<$warning,'):
            result.append((False, token[0][:10]))
            result.extend(text_parts(token[0][10:-1]))
            result.append((False, '>'))
        else:
            result.append((False, token[0]))
        at = token.end()
    result.append((True, text[at:]))
    return result


def source_parts(text, kind):
    """시나리오의 명령·초기값·주석을 불변 조각으로, 본문/라벨만 표시 조각으로 만든다."""
    output = []
    logical_lines = []
    pending = ''
    for line in text.splitlines(keepends=True):
        # 본문 줄바꿈으로 끊긴 문장은 문단 단위로 번역하고 문법 줄은 별도로 유지한다.
        special = not line.strip() or line.lstrip().startswith('//') or re.match(r'^\s*\[|^\s*[\w ]+?\s*=', line) or re.search(r'\$\w+=', line)
        if special:
            if pending:
                logical_lines.append(pending)
                pending = ''
            logical_lines.append(line)
        else:
            pending += line
    if pending:
        logical_lines.append(pending)
    for line in logical_lines:
        # 줄 명령과 설정 값은 표시 본문과 다른 문법으로 읽는다.
        stripped = line.strip()
        if stripped.startswith('//') or re.fullmatch(r'\[[^\n]*\]', stripped):
            output.append((False, line))
            continue
        command = re.match(r'^(.*?\$)(\w+)=(.*?)(\n?)$', line)
        if command:
            if command[2] in LABELS and ',' in command[3]:
                label, tail = command[3].split(',', 1)
                output.append((False, command[1] + command[2] + '='))
                output.extend(('label' if display else False, value) for display, value in text_parts(label))
                output.append((False, ',' + tail + command[4]))
            else:
                output.append((False, line))
            continue
        assignment = re.match(r'^(\s*([\w ]+?)\s*=\s*)(.*?)(\n?)$', line)
        if assignment:
            key, value = assignment[2], assignment[3]
            display = key == 'title' or (kind == 'tell' and re.fullmatch(r'tip\d+', key)) or kind == 'config'
            # 설치 바로가기와 파일 이름은 게임 설정 경로이므로 번역하지 않는다.
            display = display and not re.match(r'(?:Rel|Demo|Inet)Shortcut\d+|newFort|progName|copyright', key)
            if display and value.startswith('"') and value.endswith('"'):
                output.append((False, assignment[1] + '"'))
                output.extend(source_parts(value[1:-1], 'tell') if key == 'OkButton' else text_parts(value[1:-1]))
                output.append((False, '"' + assignment[4]))
            else:
                output.append((False, line))
            continue
        output.extend(text_parts(line))
    return output


def blocks(text):
    """같은 섹션/도움말 앵커를 독일어 원문과 대응할 수 있게 나눈다."""
    parts = re.split(r'(?=^\[[^\n]+\]\s*$|^<a name=")', text, flags=re.M)
    return [(re.search(r'^\[[^\n]+\]|^<a name="[^"\n]*', part, re.M)[0] if re.search(r'^\[[^\n]+\]|^<a name="[^"\n]*', part, re.M) else '@preamble', part) for part in parts if part]


def phrase_key(text):
    """줄 경계 공백은 렌더러가 다시 배치하므로 문장 캐시에서는 하나의 공백으로 합친다."""
    return re.sub(r'\s+', ' ', text).strip()


def translated_parts(parts, table, collect=None):
    """불변 조각을 그대로 두고 표시 조각만 캐시의 번역으로 바꾼다."""
    result = []
    for display, raw in parts:
        # 숫자·구두점·공백뿐인 조각에는 번역이 필요 없다.
        key = phrase_key(raw)
        if display and re.search(r'[A-Za-z]{2}', key):
            if collect is not None:
                collect.add(key)
            value = table.get(key, key)
            if display == 'label':
                value = value.replace(',', ';')
            lead = raw[:len(raw) - len(raw.lstrip())]
            tail = raw[len(raw.rstrip()):]
            result.append(lead + value + tail)
        else:
            result.append(raw)
    return ''.join(result)


def request_batch(items, code):
    """숫자 경계표가 보존된 응답만 받아 단어가 다른 문장으로 섞이는 것을 막는다."""
    query = ''.join(f'\n987654321{i:05d}\n{text}\n' for i, text in enumerate(items))
    url = 'https://translate.googleapis.com/translate_a/single?' + urllib.parse.urlencode(dict(client='gtx', sl='en', tl=code, dt='t', q=query))
    error = None
    for attempt in range(5):
        # 일시적인 서비스 실패만 재시도하고 실패한 문구를 영어 완료본으로 쓰지 않는다.
        try:
            with urllib.request.urlopen(url, timeout=40) as response:
                data = json.load(response)
            text = ''.join(piece[0] for piece in data[0] if piece[0])
            chunks = re.split(r'987654321\s*(\d{5})\s*', text)
            found = {int(chunks[i]): latin(chunks[i + 1].strip()) for i in range(1, len(chunks), 2)}
            if set(found) != set(range(len(items))):
                raise ValueError('번역 응답의 문장 경계 누락')
            return {item: found[i] for i, item in enumerate(items)}
        except Exception as caught:
            error = caught
            time.sleep(min(2 ** attempt, 12))
    raise RuntimeError(f'{code} 번역 실패: {error}')


def ui_translate(value, table, collect=None, markup=False):
    """공통 UI 객체를 같은 표시 문자열 규칙으로 번역하며 키/치환자를 보존한다."""
    if isinstance(value, dict):
        return {key: ui_translate(item, table, collect, key.startswith('product')) for key, item in value.items()}
    parts = source_parts(value, 'tell') if markup else text_parts(value)
    return translated_parts(parts, table, collect)


def write_generated_source(path, content):
    """동일한 생성 코드는 다시 쓰지 않아 번역 본문만 바꿀 때 불필요한 재컴파일을 막는다."""
    if not path.exists() or path.read_text(encoding='utf-8') != content:
        path.write_text(content, encoding='utf-8')


def main():
    """조사 뒤에만 번역을 수집하고 UTF-8 공통 자산과 파일별 재사용 근거를 생성한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--translate', action='store_true')
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    if not (ROOT / 'docs/language-source-audit-20261129.json').exists():
        raise RuntimeError('CP-LANG-1 원천 조사를 먼저 실행해야 합니다.')
    archive = TaffArchive(ROOT / 'originals/netstorm.tarc')
    originals = {Path(entry.name.replace('\\', '/')).name.lower(): archive.read(entry).decode('cp1252').replace('\r', '')
                 for entry in archive.entries if entry.name.endswith(('.english', '.german'))}
    stems = sorted(path.stem for path in (ROOT / 'assets/lang/japanese/d').glob('*.japanese'))
    english_xlat = xlat_entries((ROOT / 'assets/lang/japanese/xlat.japanese').read_text(encoding='utf-8-sig'))
    german_xlat = xlat_entries(originals['xlat.german'])
    ui_source = json.loads((ROOT / 'assets/lang/european-ui-source.json').read_text(encoding='utf-8'))
    ui_results = {}
    overrides = json.loads((ROOT / 'assets/lang/european-overrides.json').read_text(encoding='utf-8'))
    CACHE.mkdir(parents=True, exist_ok=True)
    for language, code in LANGUAGES.items():
        # 독일어는 검증 가능한 같은 섹션/명령 구조의 원문을 우선 사용한다.
        cache_path = CACHE / (language + '.json')
        published_phrases = ROOT / 'assets/lang' / language / 'phrases.json'
        table = json.loads(cache_path.read_text(encoding='utf-8')) if cache_path.exists() else json.loads(published_phrases.read_text(encoding='utf-8')) if published_phrases.exists() else {}
        table.update(overrides[language])
        plans = {}
        reused_sections = {}
        missing = set()
        # 영어 원문 파일마다 재사용할 번역과 새로 번역할 계획을 세운다.
        for stem in stems:
            source = originals[stem + '.english']
            german = dict(blocks(originals.get(stem + '.german', ''))) if language == 'german' else {}
            plan = []
            reused_sections[stem] = []
            # 섹션별로 기존 독일어를 구조가 같으면 재사용하고 아니면 번역 대상으로 둔다.
            for name, block in blocks(source):
                reused = german.get(name)
                if reused and signatures(block, stem) == signatures(reused, stem):
                    plan.append((False, reused))
                    reused_sections[stem].append(dict(section=name, source='originals/netstorm.tarc:d/' + stem + '.german',
                        englishSha256=hashlib.sha256(block.encode('utf-8')).hexdigest(), translationSha256=hashlib.sha256(reused.encode('utf-8')).hexdigest()))
                else:
                    pieces = source_parts(block, stem)
                    translated_parts(pieces, table, missing)
                    plan.extend(pieces)
            plans[stem] = plan
        for key in english_xlat:
            # 원문 독일어 UI도 기존 영어 키와 정확히 일치할 때만 재사용한다.
            if key in overrides[language]:
                # 문장 전체를 재정의한 키는 조각 번역이 쓰이지 않으므로, 이미 공개한 조각만 모으고 없는 조각은 요구하지 않는다. (2026-12-29 E3062)
                pieces = set()
                translated_parts(text_parts(key), table, pieces)
                missing |= pieces & table.keys()
            elif language != 'german' or key not in german_xlat:
                translated_parts(text_parts(key), table, missing)
        ui_translate(ui_source, table, missing)
        pending = sorted(missing - table.keys())
        print(language, '문장', len(missing), '미번역', len(pending), flush=True)
        if args.translate and pending:
            batches = []
            current = []
            size = 0
            for phrase in pending:
                # GET URL과 번역기의 입력 한도를 고려한 작은 묶음이다.
                if size + len(phrase) > 2000 and current:
                    batches.append(current)
                    current, size = [], 0
                current.append(phrase)
                size += len(phrase) + 25
            if current:
                batches.append(current)
            with ThreadPoolExecutor(max_workers=3) as pool:
                futures = [pool.submit(request_batch, batch, code) for batch in batches]
                for index, future in enumerate(as_completed(futures), 1):
                    # 각 성공 응답을 즉시 저장해 중단 후 이미 받은 번역을 재사용한다.
                    table.update(future.result())
                    cache_path.write_text(json.dumps(table, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
                    if index % 20 == 0 or index == len(batches):
                        print(language, index, '/', len(batches), flush=True)
        if args.write:
            if missing - table.keys():
                raise RuntimeError(f'{language}: 번역 누락 {len(missing - table.keys())}')
            destination = ROOT / 'assets/lang' / language
            (destination / 'd').mkdir(parents=True, exist_ok=True)
            records = []
            for stem, parts in plans.items():
                # 게임 동작 서명을 다시 대조한 뒤 번역 파일을 쓴다.
                output = translated_parts(parts, table)
                # 낱말 단위 번역을 이어 붙여 어색해진 곳만 완성 본문에서 고친다(스페인어 `Salir de NetStorm`). 2026-12-19에 추가했다.
                for before, after in overrides.get('bodyFixes', {}).get(language, {}).items():
                    output = output.replace(before, after)
                expected = signatures(originals[stem + '.english'], stem)
                if signatures(output, stem) != expected:
                    actual = signatures(output, stem)
                    (CACHE / (language + '-' + stem + '-failed.txt')).write_text(output, encoding='utf-8')
                    # 명령·치환 구조가 달라진 항목의 기대값과 실제값을 출력한다.
                    for key in expected:
                        if expected[key] != actual[key]:
                            print(key, 'expected', str(expected[key])[:2000], 'actual', str(actual[key])[:2000])
                    raise RuntimeError(f'{language}/{stem}: 게임 명령/치환 구조 변경 ' + str([key for key in expected if expected[key] != actual[key]]))
                path = destination / 'd' / (stem + '.' + language)
                path.write_text(output, encoding='utf-8-sig')
                records.append(dict(file=path.name, sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                                    originalReusedBlocks=len(reused_sections[stem]), reusedSections=reused_sections[stem],
                                    source='originals/netstorm.tarc:d/' + stem + '.english'))
            xlat = '// 공통 번역표. 원문 독일어 우선 재사용, 누락 문구는 영어 기준 기계 번역 후 구조 검증.\n'
            # 영어 번역표의 키마다 우선순위에 따라 번역문을 골라 xlat을 만든다.
            for key in english_xlat:
                value = overrides[language].get(key, german_xlat[key] if language == 'german' and key in german_xlat else translated_parts(text_parts(key), table))
                xlat += '\n***\n' + key + '\n---\n' + value + '\n===\n'
            (destination / ('xlat.' + language)).write_text(xlat, encoding='utf-8-sig')
            # 실제 사용 문구만 공개해 새 체크아웃에서도 --write가 네트워크 없이 같은 자산을 만든다.
            published_phrases.write_text(json.dumps({key: table[key] for key in sorted(missing)}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
            ui = ui_translate(ui_source, table)
            # 명령 라벨에 추가 쉼표가 들어가도 게임 명령의 인자로 해석되지 않게 한다.
            ui['skirmish'] = {key: value.replace(',', ';') for key, value in ui['skirmish'].items()}
            (destination / 'ui.json').write_text(json.dumps(ui, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
            ui_results[language] = ui
            (destination / 'provenance.json').write_text(json.dumps(dict(language=language,
                translation='기존 독일어 우선 재사용; 누락은 Google Translate en_' + code + ' 표시 문구 번역, 사람 교정 별도',
                sourceAudit='docs/language-source-audit-20261129.json', files=records,
                xlatKeys=len(english_xlat), originalXlatKeys=[key for key in english_xlat if language=='german' and key in german_xlat and key not in overrides[language]],
                correctedXlatKeys=[key for key in english_xlat if key in overrides[language]],
                machineXlatKeys=[key for key in english_xlat if key not in overrides[language] and (language!='german' or key not in german_xlat)],
                englishFallbackKeys=[]), ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    if args.write:
        # 웹과 CP는 같은 공통 번역 JSON에서 만들어지며 외부 글꼴 바이트는 포함하지 않는다.
        write_generated_source(ROOT / 'webpj/www/assets/european-ui.js', '// 공통 ui.json에서 생성한 11.01 표시 문구다. 수정 후 생성 도구를 다시 실행한다.\nexport const EUROPEAN_UI = Object.freeze(' + json.dumps(ui_results, ensure_ascii=False, indent=2) + ');\n')
        native = '// 공통 ui.json의 CP 제품 본문·스커미시 문구다. 글꼴은 외부 파일을 사용한다.\n'
        for language, ui in ui_results.items():
            # raw 문자열의 종료 표식은 고정 자료에 존재하지 않는지 확인한다.
            if ')NS"' in ui['productNative']:
                raise ValueError('생성 raw 문자열 종료 표식 충돌')
            native += f'constexpr std::string_view k{language.title()}Product=R"NS({ui["productNative"]})NS"; // {language} 추가 제품 본문이다.\n'
            native += f'constexpr std::string_view k{language.title()}CreditsLabel=' + json.dumps(ui['creditsLabel'], ensure_ascii=False) + '; // 세 번째 Credits 행이다.\n'
            native += f'constexpr std::string_view k{language.title()}AboutPatch=' + json.dumps(ui['aboutPatch'], ensure_ascii=False) + '; // 버전 창 패치 줄이다.\n'
            native += f'constexpr std::string_view k{language.title()}SkirmishLabel=' + json.dumps(ui['skirmish']['title'], ensure_ascii=False) + '; // 스커미시 메뉴 이름이다.\n'
        write_generated_source(ROOT / 'cpppj/src/client/EuropeanProductCatalog.inc', native)
        words = '// 공통 ui.json의 스커미시 문구이며 Words 필드 순서를 보존한다.\n'
        # 언어별 스커미시 화면 문구를 C++ 상수 선언 줄로 만든다.
        for language, ui in ui_results.items():
            words += f'constexpr Words k{language.title()}' + '{' + ','.join(json.dumps(value, ensure_ascii=False) for value in ui['skirmish'].values()) + '}; // ' + language + ' 표시 문구다.\n'
        write_generated_source(ROOT / 'cpppj/src/client/EuropeanSkirmishCatalog.inc', words)


if __name__ == '__main__':
    main()
