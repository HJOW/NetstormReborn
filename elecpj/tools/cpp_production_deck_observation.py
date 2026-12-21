"""같은 요청 끝의 생산 Deck 블록 원문을 엄격히 분리한다."""
import re

# Deck 블록 하나의 실제 바이트 수다(원문 352바이트).
DECK_BYTES = 352


def unsigned(value, maximum):
    """정규 십진수와 상한을 검증한다."""
    return isinstance(value, str) and bool(re.fullmatch(r"0|[1-9][0-9]*", value, re.ASCII)) and len(value) <= len(str(maximum)) and int(value) <= maximum


def parse_production_deck(text):
    """블록 수·토큰 오름차순·352바이트 hex를 모두 검증한다. 판 2는 뒤에 Subscriber·Fort 이름·배지 장부 행 셋이 더 있다."""
    if not isinstance(text, str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("생산 Deck 원문 개행 오류")
    rows = [line.split("\t") for line in text[:-1].split("\n")]
    version = rows[0][1] if len(rows[0]) == 2 and rows[0][0] == "netstorm_production_deck" else None
    if len(rows) < 2 or version not in ("1", "2") or len(rows[1]) != 2 or rows[1][0] != "blocks" or not unsigned(rows[1][1], 4096):
        raise ValueError("생산 Deck 판번호/블록 수 오류")
    extra = 3 if version == "2" else 0  # 판 2의 추가 행 수(subscriber·fortNames·badges)다.
    if len(rows) != 2 + int(rows[1][1]) + extra:
        raise ValueError("생산 Deck 블록 행 수 오류")
    previous = -1
    for row in rows[2:2 + int(rows[1][1])]:
        if len(row) != 3 or row[0] != "block" or not unsigned(row[1], 0xffffffff) or int(row[1]) <= previous or not re.fullmatch(r"(?:[0-9a-f]{2}){%d}" % DECK_BYTES, row[2], re.ASCII):
            raise ValueError("생산 Deck 블록 물리 오류")
        previous = int(row[1])
    if extra:
        subscriber, names, badges = rows[-3:]
        if len(subscriber) != 4 or subscriber[0] != "subscriber" or not unsigned(subscriber[1], 0xffffffff) or not unsigned(subscriber[2], 0xffffffff) or not re.fullmatch(r"(?:[0-9a-f]{2}){64}", subscriber[3], re.ASCII):
            raise ValueError("Subscriber 관측 행 오류")
        if len(names) != 4 or names[0] != "fortNames" or not re.fullmatch(r"(?:[0-9a-f]{2}){0,255}", names[1], re.ASCII) or not re.fullmatch(r"(?:[0-9a-f]{2}){0,255}", names[2], re.ASCII) or not unsigned(names[3], 0xffffffff):
            raise ValueError("Fort 이름 관측 행 오류")
        if len(badges) != 2 or badges[0] != "badges" or not re.fullmatch(r"(?:[0-9a-f]{2}){6160}", badges[1], re.ASCII):
            raise ValueError("배지 장부 관측 행 오류")
    return text


def split_production_deck_sidecar(text, enabled):
    """선택된 마지막 Deck 원문만 분리하고 중복·누락을 거부한다."""
    markers = list(re.finditer(r"(?m)^netstorm_production_deck(?:\t[^\n]*)?$", text))
    if len(markers) != int(bool(enabled)):
        raise ValueError("생산 Deck 선언/원문 존재 불일치")
    if not enabled:
        return text, None
    offset = markers[0].start()
    return text[:offset], parse_production_deck(text[offset:])
