#!/usr/bin/env python3
"""커스텀 맵 새 포맷 `nsmap`(22차)의 검사 도구이다. 게임을 실행하지 않는다.

사용법(저장소 루트 기준):
  python tools/nsmap_check.py check 파일.nsmap [...]        파일을 검사한다. 오류가 있으면 종료 코드 1이다.
  python tools/nsmap_check.py expand 파일.nsmap 언어         그 언어의 대본을 풀어 표준 출력에 쓴다(확인용).
  python tools/nsmap_check.py convert 이름.fort 출력.nsmap   옆에 있는 이름.<언어> 파일과 합쳐 새 파일을 만든다.
  python tools/nsmap_check.py originals [폴더] [--write]    원본 맵 전체를 메모리에서 변환했다가 풀어 비교한다. --write는 지문 목록을 다시 만든다.
  python tools/nsmap_check.py samples [--write]             shared/nsmap 표본을 검사한다. --write는 기대 결과를 다시 만든다.

규칙은 docs/nsmap-contract-20261231.md 를 따른다. 세 판본(cpppj, dotnetpj, elecpj)의 구현과 결과가 같아야 하는 기준 구현이다.
기존 포맷으로 저장하는 기능은 없다. (2026-12-31 CM-NSMAP-1 추가)
"""
import argparse
import base64
import binascii
import hashlib
import json
import re
import sys
from pathlib import Path

# 저장소 루트의 절대 경로이다. (2026-12-31 CM-NSMAP-1)
REPO_ROOT = Path(__file__).resolve().parent.parent
# 세 판본이 함께 쓰는 표본 폴더이다. (2026-12-31 CM-NSMAP-1)
SAMPLES = REPO_ROOT / "shared" / "nsmap"
# 원본 맵이 있는 기본 폴더이다. 저장소에 포함된 사본이라 원본 폴더가 없어도 검사할 수 있다. (2026-12-31 CM-NSMAP-1)
ORIGINALS = REPO_ROOT / "assets" / "game-data" / "d"
# 게임이 지원하는 여섯 언어이다. 파일을 쓰는 순서와 변환할 때 찾는 순서로도 쓴다. (2026-12-31 CM-NSMAP-1)
LANGUAGES = ("english", "korean", "japanese", "german", "french", "spanish")
# 파일 식별자와 지금 쓰는 형식 번호이다. (2026-12-31 CM-NSMAP-1)
FORMAT, VERSION = "netstorm-map", 1
# 받아들이는 파일의 최대 바이트 수와 최대 중첩 깊이이다. (2026-12-31 CM-NSMAP-1)
MAX_BYTES, MAX_DEPTH = 4 * 1024 * 1024, 64
# 원본 대본 해석기의 버튼 문구 버퍼와 메시지 본문 버퍼 크기이다. 끝의 NUL까지 포함한다. (2026-12-31 CM-NSMAP-1)
LABEL_BYTES, SECTION_BYTES = 80, 8192
# `.fort`가 이름을 붙여 쓰는 구역의 수이다. (2026-12-31 CM-NSMAP-1)
FORT_SECTIONS = 35
# 문구 ID와 언어 이름의 문법이다. (2026-12-31 CM-NSMAP-1)
ID_PATTERN = re.compile(r"[a-z0-9][a-z0-9._-]{0,63}\Z")
LANGUAGE_PATTERN = re.compile(r"[a-z]{2,20}\Z")
# 대본 안의 문구 표시이다. (2026-12-31 CM-NSMAP-1)
MARK = re.compile(r"\{t:([a-z0-9][a-z0-9._-]{0,63})\}")
# 원본 대본 해석기가 찾는 아홉 명령이다. 줄 중간에 있어도 명령이고 대소문자를 구별한다. (2026-12-31 CM-NSMAP-1)
COMMAND = re.compile(r"\$(ButtonInstant|Button|Menu|Checked|Timeout|OnExit|Key|Input|Zsend)[ \t]*=[ \t]*")
# 첫 인자가 화면 문구인 명령과, 문구 ID에 쓰는 이름이다. (2026-12-31 CM-NSMAP-1)
LABELLED = {"Button": "button", "ButtonInstant": "button", "Menu": "menu", "Checked": "checked", "Input": "input"}
# 화면에 이름으로 나오는 설정 키이다. (2026-12-31 CM-NSMAP-1)
NAME_KEY = re.compile(r"[ \t]*(title|ai[1-8]?name)[ \t]*=", re.IGNORECASE)
# 들여 쓴 줄을 구역 머리로 볼 때의 모양이다. (2026-12-31 CM-NSMAP-1)
FULL_SECTION = re.compile(r"[ \t]*(\[[^\]\n]*\][ \t]*)+(//[^\n]*)?\Z")


def ascii_lower(text):
    """ASCII 글자만 소문자로 바꾼다. 다른 글자의 규칙은 언어마다 달라 쓰지 않는다. (2026-12-31 CP-NSMAP-1)"""
    return "".join(chr(ord(char) + 32) if "A" <= char <= "Z" else char for char in text)


class NsmapError(Exception):
    """파일을 열 수 없는 오류이다. code는 세 판본이 함께 쓰는 짧은 이름이다. (2026-12-31 CM-NSMAP-1)"""

    def __init__(self, code, message):
        super().__init__(f"{code}: {message}")
        self.code = code


class Nsmap:
    """읽은 파일 하나이다. extra·map_extra는 모르는 항목을 저장할 때까지 보존한다. (2026-12-31 CM-NSMAP-1)"""

    def __init__(self, default, fort, scenario, texts, extra=None, map_extra=None):
        self.default = default          # 번역이 없을 때 쓰는 언어이다.
        self.fort = fort                # `.fort` 전체 바이트이다.
        self.scenario = scenario        # LF로 이은 공통 대본이다.
        self.texts = texts              # 언어 → ID → 문구이다.
        self.extra = extra or {}        # 최상위의 모르는 항목이다.
        self.map_extra = map_extra or {}  # map 안의 모르는 항목이다.


def check_fort(data):
    """`.fort`로 읽을 수 있는 바이트인지 확인한다. 구역의 내용은 해석하지 않는다. (2026-12-31 CM-NSMAP-1)"""
    if len(data) < 4 or data[0] != 0x46:
        raise NsmapError("badMap", "지도의 첫 바이트가 다르거나 너무 짧습니다")
    at = 2
    # 이름이 있는 구역만 길이를 따라간다. 원본 일부에는 그 뒤에 남는 바이트가 있다.
    for index in range(FORT_SECTIONS):
        if at == len(data) and index:
            break
        length = int.from_bytes(data[at:at + 2], "little") if at + 2 <= len(data) else 0
        if length < 2 or at + length > len(data):
            raise NsmapError("badMap", f"지도 구역 {index}의 길이가 잘못되었습니다")
        at += length


def depth_of(value):
    """JSON 값의 중첩 깊이를 센다. (2026-12-31 CM-NSMAP-1)"""
    deepest, pending = 0, [(value, 0)]
    # 재귀 없이 모든 하위 값을 훑는다.
    while pending:
        item, level = pending.pop()
        deepest = max(deepest, level)
        if isinstance(item, (dict, list)):
            pending.extend((child, level + 1) for child in (item.values() if isinstance(item, dict) else item))
    return deepest


def clean_text(value, where):
    """문구의 문자와 줄바꿈을 확인하고 LF로 맞춘다. (2026-12-31 CM-NSMAP-1)"""
    if not isinstance(value, str):
        raise NsmapError("badField", f"{where}가 문자열이 아닙니다")
    if "\0" in value or any(0xD800 <= ord(char) <= 0xDFFF for char in value):
        raise NsmapError("badField", f"{where}에 쓸 수 없는 문자가 있습니다")
    return value.replace("\r\n", "\n").replace("\r", "\n")


def check_marks(text, where):
    """`{t:`로 시작하는 것이 모두 올바른 표시인지 확인한다. (2026-12-31 CM-NSMAP-1)"""
    if "{t:" in MARK.sub("", text):
        raise NsmapError("badId", f"{where}의 문구 표시가 잘못되었습니다")


def parse(data):
    """바이트를 읽어 Nsmap을 만든다. 구조가 잘못되면 NsmapError이다. (2026-12-31 CM-NSMAP-1)"""
    if len(data) > MAX_BYTES:
        raise NsmapError("tooLarge", "파일이 4MB를 넘습니다")
    try:
        root = json.loads(data.decode("utf-8-sig"), parse_constant=lambda name: (_ for _ in ()).throw(ValueError(name)))
    except (UnicodeDecodeError, ValueError, RecursionError) as error:
        raise NsmapError("badJson", str(error)) from error
    if not isinstance(root, dict) or depth_of(root) > MAX_DEPTH:
        raise NsmapError("badJson", "최상위가 객체가 아니거나 너무 깊습니다")
    if root.get("format") != FORMAT:
        raise NsmapError("badFormat", "nsmap 파일이 아닙니다")
    version = root.get("formatVersion")
    if isinstance(version, bool) or not isinstance(version, (int, float)) or version != int(version) or version < 1:
        raise NsmapError("badFormat", "형식 번호가 없습니다")
    if version > VERSION:
        raise NsmapError("newerVersion", "새 버전에서 만든 맵입니다")
    default, box, lines, tables = (root.get(key) for key in ("defaultLanguage", "map", "scenario", "texts"))
    if not isinstance(default, str) or not LANGUAGE_PATTERN.match(default):
        raise NsmapError("badField", "defaultLanguage가 없습니다")
    if not isinstance(box, dict) or box.get("encoding") != "base64" or not isinstance(box.get("data"), str):
        raise NsmapError("badField", "map이 없거나 모르는 방식입니다")
    try:
        fort = base64.b64decode(box["data"].encode("ascii"), validate=True)
        if base64.b64encode(fort).decode("ascii") != box["data"]:
            raise ValueError("정규 Base64가 아닙니다")
    except (UnicodeEncodeError, binascii.Error, ValueError) as error:
        raise NsmapError("badMap", f"지도 Base64 오류: {error}") from error
    check_fort(fort)
    if not isinstance(lines, list) or not lines:
        raise NsmapError("badField", "scenario가 없습니다")
    # 한 항목이 한 줄이어야 줄 번호와 구역 판정이 판본마다 같다.
    for index, line in enumerate(lines):
        if not isinstance(line, str) or "\n" in line or "\r" in line:
            raise NsmapError("badField", f"scenario {index + 1}번째 줄이 잘못되었습니다")
        clean_text(line, f"scenario {index + 1}번째 줄")
    scenario = "\n".join(lines)
    check_marks(scenario, "scenario")
    if not isinstance(tables, dict) or default not in tables:
        raise NsmapError("badField", "texts에 기본 언어가 없습니다")
    texts = {}
    # 모르는 언어도 그대로 보존한다.
    for language, table in tables.items():
        if not LANGUAGE_PATTERN.match(language) or not isinstance(table, dict):
            raise NsmapError("badField", f"texts의 언어 {language}가 잘못되었습니다")
        texts[language] = {}
        # 문구마다 ID와 내용을 확인한다.
        for key, value in table.items():
            if not ID_PATTERN.match(key):
                raise NsmapError("badId", f"문구 ID {key}가 잘못되었습니다")
            texts[language][key] = clean_text(value, f"{language}/{key}")
            if "{t:" in texts[language][key]:
                raise NsmapError("badId", f"{language}/{key} 안에 문구 표시가 있습니다")
    known = {"format", "formatVersion", "defaultLanguage", "map", "scenario", "texts"}
    return Nsmap(default, fort, scenario, texts, {key: value for key, value in root.items() if key not in known},
                 {key: value for key, value in box.items() if key not in ("encoding", "data")})


def serialize(document):
    """세 판본이 같은 바이트를 쓰도록 항목 순서와 서식을 고정해 저장 바이트를 만든다. (2026-12-31 CM-NSMAP-1)"""
    order = lambda key: key.encode("utf-8")
    root = {"format": FORMAT, "formatVersion": VERSION, "defaultLanguage": document.default,
            "map": {"encoding": "base64", "data": base64.b64encode(document.fort).decode("ascii")}}
    # 모르는 항목은 이름의 UTF-8 바이트 순서로 뒤에 둔다.
    for key in sorted(document.map_extra, key=order):
        root["map"][key] = sort_value(document.map_extra[key])
    root["scenario"] = document.scenario.split("\n")
    used = list(dict.fromkeys(MARK.findall(document.scenario)))
    first = [document.default] + [name for name in LANGUAGES if name != document.default]
    languages = [name for name in first if name in document.texts] + sorted(name for name in document.texts if name not in first)
    root["texts"] = {}
    # 문구는 대본에 나오는 순서로 쓰고, 쓰지 않는 문구는 뒤에 둔다.
    for name in languages:
        table = document.texts[name]
        keys = [key for key in used if key in table] + sorted(key for key in table if key not in used)
        root["texts"][name] = {key: table[key] for key in keys}
    for key in sorted(document.extra, key=order):
        root[key] = sort_value(document.extra[key])
    return (json.dumps(root, ensure_ascii=False, indent=2) + "\n").encode("utf-8")


def sort_value(value):
    """모르는 항목 안의 객체도 키 순서를 고정한다. (2026-12-31 CM-NSMAP-1)"""
    if isinstance(value, dict):
        return {key: sort_value(value[key]) for key in sorted(value, key=lambda item: item.encode("utf-8"))}
    return [sort_value(item) for item in value] if isinstance(value, list) else value


def expand(document, language):
    """대본의 문구 표시를 그 언어의 문구로 한 번만 바꾼다. 번역이 없으면 기본 언어, 그것도 없으면 ID이다. (2026-12-31 CM-NSMAP-1)"""
    tables = [document.texts.get(language, {}), document.texts.get(document.default, {})]
    return MARK.sub(lambda match: next((table[match[1]] for table in tables if match[1] in table), match[1]), document.scenario)


def section_names(line, first_column):
    """줄이 구역 머리면 이름 목록을, 아니면 None을 준다. first_column은 줄의 첫 글자가 '['인지이다. (2026-12-31 CM-NSMAP-1)"""
    if not first_column and not FULL_SECTION.match(line):
        return None
    return re.findall(r"\[([^\]\n]*)", line)


def name_span(line, start):
    """설정 줄에서 값의 글자 범위를 구한다. 따옴표가 섞여 안전하게 나눌 수 없거나 값이 없으면 None이다. (2026-12-31 CM-NSMAP-1)"""
    begin = start
    # 원본처럼 이어진 '='와 공백을 건너뛴다.
    while begin < len(line) and line[begin] in "= \t":
        begin += 1
    end, quoted, previous = begin, False, ""
    # 따옴표 밖의 주석 앞까지가 값이다.
    while end < len(line):
        char = line[end]
        if not quoted and line.startswith("//", end):
            break
        if char == '"' and previous != "`":
            quoted = not quoted
        previous, end = char, end + 1
    if quoted:
        return None
    # 뒤쪽 공백은 값이 아니다.
    while end > begin and line[end - 1] in " \t":
        end -= 1
    value = line[begin:end]
    if len(value) >= 2 and value[0] == '"' and value[-1] == '"':
        begin, end, value = begin + 1, end - 1, value[1:-1]
    return (begin, end) if value and '"' not in value.replace('`"', "") and value[-1] != "`" else None


def tokenize(text):
    """대본을 순서대로 나눈다. 모두 이으면 입력과 같다. (2026-12-31 CM-NSMAP-1)

    항목은 (종류, 글자, 부가)이다. section=구역 머리(이름 목록), raw=설정과 여백, name=이름 값(키),
    body=본문 덩어리, command=명령의 앞부분(명령 이름), label=명령의 문구(명령 이름), tail=명령의 나머지이다.
    """
    items, body, settings = [], [], True

    def flush():
        # 모은 본문 줄을 명령과 문구로 나눈다. 명령은 다음 '$'나 줄 끝까지이다.
        block, at = "".join(body), 0
        body.clear()
        while at < len(block):
            found = COMMAND.search(block, at)
            stop = found.start() if found else len(block)
            piece = block[at:stop]
            core = piece.strip(" \t\n")
            if core:
                left = piece.index(core)
                items.extend([("raw", piece[:left], None), ("body", core, None), ("raw", piece[left + len(core):], None)])
            else:
                items.append(("raw", piece, None))
            if not found:
                break
            end = found.end()
            while end < len(block) and block[end] not in "\n$":
                end += 1
            span, name = block[found.end():end], found[1]
            comma = span.find(",")
            label = span[:comma].rstrip(" \t") if comma >= 0 else ""
            items.append(("command", found[0], name))
            if name in LABELLED and label and label[0] not in "*@#%":
                items.extend([("label", label, name), ("tail", span[len(label):], name)])
            else:
                items.append(("tail", span, name))
            at = end

    # 줄 단위로 구역 머리와 설정 줄을 가른다. 줄바꿈은 그 줄에 붙여 둔다.
    for line in re.findall(r"[^\n]*\n|[^\n]+\Z", text):
        plain = line.rstrip("\n")
        names = section_names(plain, plain.startswith("["))
        if names is not None:
            flush()
            items.append(("section", line, names))
            settings = [ascii_lower(name.strip(" \t")) for name in names] in (["header"], ["options"])
        elif settings:
            key = NAME_KEY.match(plain)
            span = name_span(plain, key.end()) if key else None
            if span:
                items.extend([("raw", line[:span[0]], None), ("name", line[span[0]:span[1]], ascii_lower(key[1])), ("raw", line[span[1]:], None)])
            else:
                items.append(("raw", line, None))
        else:
            body.append(line)
    flush()
    return [item for item in items if item[1]]


def slug(names):
    """구역 이름으로 ID 앞부분을 만든다. (2026-12-31 CM-NSMAP-1)"""
    parts = []
    # `[@300]`은 at300, 글자·숫자·밑줄이 아닌 것은 '-'로 쓴다.
    for name in names:
        name = ascii_lower(name.strip(" \t"))
        name = "at" + name[1:] if name.startswith("@") else name
        name = re.sub(r"[^a-z0-9_]+", "-", name).strip("-_")
        if name:
            parts.append(name)
    return "-".join(parts)[:40].rstrip("-_") or "s"


def split(text):
    """대본을 공통 뼈대와 문구로 나눈다. 돌려주는 값은 (뼈대, {ID: 문구}, 구역별 비교 자료)이다. (2026-12-31 CM-NSMAP-1)

    비교 자료는 {(구역 이름, 몇 번째): [모양 목록, ID 목록]}이다. 언어끼리 같은 구역인지 볼 때만 쓴다.
    """
    if "{t:" in text:
        raise NsmapError("badId", "대본에 이미 문구 표시와 같은 글자가 있습니다")
    output, texts, shapes, seen, slugs, counts = [], {}, {}, {}, set(), {}
    key, prefix, settings = ("", 0), "s", True
    shapes[key] = [[], []]

    def add(identity, value):
        # 이미 쓴 ID면 뒤에 번호를 붙인다. 같은 이름의 설정이 두 번 나올 때만 생긴다.
        final, number = identity, 2
        while final in texts:
            final, number = f"{identity}-{number}", number + 1
        texts[final] = value
        shapes[key][1].append(final)
        output.append("{t:" + final + "}")

    # 나눈 항목을 차례로 이어 뼈대를 만든다.
    for kind, value, extra in tokenize(text):
        if kind == "section":
            name = "".join("[" + ascii_lower(re.sub(r"[ \t]+", "", item)) + "]" for item in extra)
            seen[name] = seen.get(name, 0) + 1
            key = (name, seen[name])
            shapes[key] = [[], []]
            settings = name in ("[header]", "[options]")
            base = slug(extra)
            prefix, number = base, 2
            # 같은 이름의 구역이 또 나오면 번호를 붙인다.
            while prefix in slugs:
                prefix, number = f"{base}-{number}", number + 1
            slugs.add(prefix)
            counts = {}
            output.append(value)
        elif kind == "name":
            add("title" if extra == "title" else extra[:-4] + ".name", value)
            shapes[key][0].append(extra + "=T")
        elif kind in ("body", "label"):
            noun = "body" if kind == "body" else LABELLED[extra]
            counts[noun] = counts.get(noun, 0) + 1
            add(f"{prefix}.{noun}{counts[noun]}", value)
            shapes[key][0].append("T")
        else:
            output.append(value)
            shape = ascii_lower(re.sub(r"[ \t\n]+", "", value))
            if kind == "raw" and settings:
                # 이름 값의 앞뒤 조각과 주석은 비교하지 않는다.
                shape = ascii_lower(re.sub(r"[ \t\n\f\v]+", "", re.sub(r"//[^\n]*", "", value)))
                if shape.strip('"') == "" or re.fullmatch(r'(title|ai[1-8]?name)=+"?', shape):
                    shape = ""
            if shape:
                shapes[key][0].append(shape)
    # 설정은 순서가 달라도 같은 것으로 본다.
    for (name, _), shape in shapes.items():
        if name in ("", "[header]", "[options]"):
            shape[0].sort()
    return "".join(output), texts, shapes


def decode_script(data):
    """기존 언어별 파일을 글자로 바꾼다. BOM이 있으면 UTF-8, 없으면 원본의 Windows-1252이다. (2026-12-31 CM-NSMAP-1)"""
    if len(data) >= 3 and data[0] == 0 and data[2] == 0:
        raise NsmapError("badScript", "암호화된 대본은 이 도구로 읽지 않습니다")
    if data.startswith(b"\xef\xbb\xbf"):
        text = data[3:].decode("utf-8")
    else:
        # 1252에 없는 다섯 바이트는 원본 해독기처럼 같은 번호의 제어 문자로 둔다.
        text = "".join(bytes([byte]).decode("cp1252") if byte not in (0x81, 0x8D, 0x8F, 0x90, 0x9D) else chr(byte) for byte in data)
    return clean_text(text, "대본")


def convert(fort, scripts, current="english"):
    """지도와 언어별 대본을 합친다. scripts는 {언어: LF 대본}, current는 영어가 없을 때 기준이 될 현재 언어이다. 결과는 (Nsmap, 합치지 못한 목록)이다. (2026-12-31 CM-NSMAP-1)"""
    check_fort(fort)
    order = [name for name in dict.fromkeys(("english", current) + LANGUAGES) if name in scripts]
    default, issues = order[0], []
    scenario, base, shapes = split(scripts[default])
    texts = {default: base}
    # 다른 언어는 모양이 같은 구역의 문구만 가져온다.
    for language in order[1:]:
        _, other, mine = split(scripts[language])
        table = {}
        for key in list(shapes) + [key for key in mine if key not in shapes]:
            name = key[0] or "[]"
            settings = key[0] in ("", "[header]", "[options]")
            if key not in mine or key not in shapes:
                if (shapes.get(key) or mine.get(key))[0]:
                    issues.append((language, name, key[1], "extra" if key in mine else "missing"))
                continue
            if shapes[key][0] != mine[key][0]:
                issues.append((language, name, key[1], "settings" if settings else "layout"))
                if not settings:
                    continue
            # 설정 구역의 이름은 값이 달라도 키가 같으면 옮긴다. 메시지는 순서로 짝을 짓는다.
            pairs = [(item, item) for item in mine[key][1] if item in shapes[key][1]] if settings else zip(shapes[key][1], mine[key][1])
            table.update((target, other[source]) for target, source in pairs)
        # 기본 언어와 모두 같은 사본은 넣지 않는다. 넣지 않아도 결과가 같다.
        if any(base[key] != value for key, value in table.items()):
            texts[language] = table
    return Nsmap(default, fort, scenario, texts), issues


def display_bytes(text):
    """게임 글꼴 바이트 수를 센다. 1252에 없는 글자는 네 바이트이다. (2026-12-31 CM-NSMAP-1)"""
    total = 0
    # 한 글자씩 원본 부호로 쓸 수 있는지 본다.
    for char in text:
        try:
            total += len(char.encode("cp1252"))
        except UnicodeEncodeError:
            total += 1 if ord(char) in (0x81, 0x8D, 0x8F, 0x90, 0x9D) else 4
    return total


def inspect(document):
    """저장하기 전의 검사이다. (심한 정도, 코드, 언어, ID 또는 구역) 목록을 준다. (2026-12-31 CM-NSMAP-1)"""
    issues, kinds = [], {}
    # 대본에서 문구 표시가 놓인 자리를 모은다.
    for kind, value, extra in tokenize(document.scenario):
        for identity in MARK.findall(value):
            place = {"section": "section", "body": "body", "label": "label", "command": "label", "tail": "label"}.get(kind, "name")
            kinds.setdefault(identity, set()).add(place)
    base = document.texts[document.default]
    # 대본에 있는 문구마다 자리의 규칙을 모든 언어에서 확인한다.
    for identity, places in kinds.items():
        if "section" in places:
            issues.append(("error", "badPlace", "", identity))
        if identity not in base:
            issues.append(("error", "missingText", document.default, identity))
        for language, table in document.texts.items():
            if identity not in table:
                if language != document.default:
                    issues.append(("warning", "untranslated", language, identity))
                continue
            text = table[identity]
            if "label" in places and ("," in text or "\n" in text or "$" in text or not text.strip(" \t")):
                issues.append(("error", "badLabel", language, identity))
            if "label" in places and display_bytes(text) >= LABEL_BYTES:
                issues.append(("warning", "longLabel", language, identity))
            if "name" in places and ("\n" in text or '"' in text.replace('`"', "") or text.endswith("`")):
                issues.append(("error", "badName", language, identity))
            if "body" in places:
                if COMMAND.search(text) or re.search(r"(?m)^\[", text) or any(FULL_SECTION.match(line) for line in text.split("\n")):
                    issues.append(("error", "badBody", language, identity))
                inline = lambda value: re.findall(r"<\$[^>]*>|(?i:href)[ \t]*=[^>]*", value)
                if identity in base and inline(text) != inline(base[identity]):
                    issues.append(("warning", "inlineCommand", language, identity))
    # 쓰지 않는 문구는 지워도 된다는 안내만 한다.
    for language, table in document.texts.items():
        issues.extend(("warning", "unusedText", language, identity) for identity in table if identity not in kinds)
        name, size = "", 0
        # 풀어 쓴 메시지 구역이 원본 버퍼를 넘는지 센다.
        for kind, value, extra in tokenize(expand(document, language)) + [("section", "", [])]:
            if kind == "section":
                if size >= SECTION_BYTES and name not in ("[header]", "[options]"):
                    issues.append(("warning", "longSection", language, name))
                name, size = "".join("[" + ascii_lower(re.sub(r"[ \t]+", "", item)) + "]" for item in extra), 0
            else:
                size += display_bytes(value)
    return sorted(issues)


def read_folder(folder):
    """폴더의 파일을 {소문자 이름: {소문자 확장자: 경로}}로 모은다. (2026-12-31 CM-NSMAP-1)"""
    result = {}
    # 확장자가 없는 파일은 맵과 관계없다.
    for path in sorted(folder.iterdir()):
        if path.is_file() and path.suffix:
            result.setdefault(path.name[:-len(path.suffix)].lower(), {})[path.suffix[1:].lower()] = path
    return result


def load_scripts(files):
    """이름 하나의 언어별 대본을 읽는다. (2026-12-31 CM-NSMAP-1)"""
    return {name: decode_script(files[name].read_bytes()) for name in LANGUAGES if name in files}


def verify_originals(folder, write=False):
    """원본 맵을 모두 변환했다가 풀어 비교하고 요약을 출력한다. 다른 것이 있으면 1을 준다. (2026-12-31 CM-NSMAP-1)

    변환한 파일의 지문은 shared/nsmap/originals.json과 같아야 한다. write면 그 목록을 다시 만든다.
    """
    maps = {name: files for name, files in read_folder(folder).items() if "fort" in files}
    failures, scripted, pairs, whole, parted, prints = [], 0, 0, 0, [], {}
    # 맵마다 지도 바이트, 기준 언어 대본, 두 번째 언어의 결과를 본다.
    for name, files in maps.items():
        scripts, fort = load_scripts(files), files["fort"].read_bytes()
        if not scripts:
            check_fort(fort)
            continue
        scripted += 1
        document, issues = convert(fort, scripts)
        again = parse(serialize(document))
        prints[name] = hashlib.sha256(serialize(document)).hexdigest()[:16]
        if again.fort != fort or serialize(again) != serialize(document):
            failures.append((name, "round trip"))
        for language in scripts:
            clean = not [item for item in issues if item[0] == language]
            if (language == document.default or clean) and loose(expand(again, language)) != loose(scripts[language]):
                failures.append((name, language))
            if language == document.default and expand(again, language) != scripts[language]:
                failures.append((name, language + " exact"))
        if len(scripts) > 1:
            pairs += 1
            whole += not issues
            if issues:
                parted.append((name, sorted({item[1] + ":" + item[3] for item in issues})))
        errors = [item for item in inspect(again) if item[0] == "error"]
        if errors:
            print("  저장 검사 오류", name, errors[:4])
    target = SAMPLES / "originals.json"
    if write:
        target.write_bytes((json.dumps(prints, indent=2, sort_keys=True) + "\n").encode("ascii"))
    elif folder == ORIGINALS and json.loads(target.read_text(encoding="ascii")) != prints:
        failures.append(("originals.json", "지문이 다릅니다"))
    print(f"맵 {len(maps)}개, 대본이 있는 맵 {scripted}개, 두 언어 이상 {pairs}개(그대로 합침 {whole}, 일부만 {pairs - whole}), 실패 {len(failures)}")
    for name, where in parted:
        print("  일부만 합침", name, ", ".join(where))
    for item in failures[:20]:
        print("  실패", *item)
    return 1 if failures else 0


def loose(text):
    """설정의 주석·공백·따옴표 차이를 뺀 비교용 글자이다. (2026-12-31 CM-NSMAP-1)"""
    return "\n".join(sorted(re.sub(r"[\s\"]+", "", re.sub(r"//.*", "", line)).lower() for line in text.split("\n") if line.strip()))


def sample_results(document):
    """표본 하나의 기대 결과를 만든다. (2026-12-31 CM-NSMAP-1)"""
    return {"default": document.default, "scripts": {name: expand(document, name) for name in LANGUAGES},
            "issues": [list(item) for item in inspect(document)]}


def run_samples(root, write):
    """공통 표본을 검사한다. 정상 표본의 결과, 거부 표본의 코드, 변환 표본의 파일이 같아야 한다. (2026-12-31 CM-NSMAP-1)"""
    failures, count = [], 0
    # 정상 표본은 풀린 대본과 검사 결과, 다시 쓴 바이트를 본다.
    for path in sorted((root / "valid").glob("*.nsmap")):
        count += 1
        document, target, saved = parse(path.read_bytes()), path.with_suffix(".expected.json"), path.with_suffix(".saved.nsmap.txt")
        text = (json.dumps(sample_results(document), ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        if write:
            target.write_bytes(text)
            saved.write_bytes(serialize(document))
        elif target.read_bytes() != text or saved.read_bytes() != serialize(document):
            failures.append(path.name)
    invalid = json.loads((root / "invalid" / "cases.json").read_text(encoding="utf-8"))
    # 거부 표본은 파일마다 정해 둔 코드로 거부해야 한다.
    for path in sorted((root / "invalid").glob("*.nsmap")):
        count += 1
        try:
            parse(path.read_bytes())
            code = "accepted"
        except NsmapError as error:
            code = error.code
        if invalid.get(path.name) != code:
            failures.append(f"{path.name}: {code}")
    if set(invalid) != {path.name for path in (root / "invalid").glob("*.nsmap")}:
        failures.append("invalid/cases.json의 파일 목록이 다릅니다")
    # 변환 표본은 폴더마다 기존 파일을 합친 결과를 본다.
    for folder in sorted(path for path in (root / "convert").iterdir() if path.is_dir()):
        count += 1
        files = read_folder(folder)["map"]
        document, issues = convert(files["fort"].read_bytes(), load_scripts(files))
        report = (json.dumps([list(item) for item in issues], ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        if write:
            (folder / "expected.nsmap").write_bytes(serialize(document))
            (folder / "expected.issues.json").write_bytes(report)
        elif (folder / "expected.nsmap").read_bytes() != serialize(document) or (folder / "expected.issues.json").read_bytes() != report:
            failures.append(folder.name)
    print(f"표본 {count}개, 실패 {len(failures)}")
    for item in failures:
        print("  실패", item)
    return 1 if failures else 0


def main(arguments=None):
    """명령줄을 해석해 선택한 검사를 실행하고 종료 코드를 준다. (2026-12-31 CM-NSMAP-1)"""
    parser = argparse.ArgumentParser(description="커스텀 맵 새 포맷 nsmap 검사 도구")
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("check", help="파일을 검사한다").add_argument("files", nargs="+", type=Path)
    item = commands.add_parser("expand", help="한 언어의 대본을 풀어 쓴다")
    item.add_argument("file", type=Path)
    item.add_argument("language")
    item = commands.add_parser("convert", help="기존 파일을 합친다")
    item.add_argument("fort", type=Path)
    item.add_argument("output", type=Path)
    item = commands.add_parser("originals", help="원본 맵 전체를 비교한다")
    item.add_argument("folder", nargs="?", type=Path, default=ORIGINALS)
    item.add_argument("--write", action="store_true")
    item = commands.add_parser("samples", help="공통 표본을 검사한다")
    item.add_argument("--write", action="store_true")
    item.add_argument("--root", type=Path, default=SAMPLES)
    options = parser.parse_args(arguments)
    try:
        if options.command == "originals":
            return verify_originals(options.folder, options.write)
        if options.command == "samples":
            return run_samples(options.root, options.write)
        if options.command == "expand":
            sys.stdout.buffer.write(expand(parse(options.file.read_bytes()), options.language).encode("utf-8"))
            return 0
        if options.command == "convert":
            if options.output.exists():
                raise NsmapError("exists", f"{options.output}이 이미 있습니다")
            files = read_folder(options.fort.parent)[options.fort.stem.lower()]
            document, issues = convert(options.fort.read_bytes(), load_scripts(files))
            options.output.write_bytes(serialize(document))
            for issue in issues:
                print("합치지 못함", *issue)
            return 0
        status = 0
        # 파일마다 오류와 경고를 출력한다.
        for path in options.files:
            try:
                issues = inspect(parse(path.read_bytes()))
            except NsmapError as error:
                issues = [("error", error.code, "", str(error))]
            for issue in issues:
                print(path, *issue)
            failed = any(issue[0] == "error" for issue in issues)
            print(path, "오류" if failed else "통과")
            status |= failed
        return int(status)
    except (NsmapError, OSError, KeyError) as error:
        print(f"실패: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
