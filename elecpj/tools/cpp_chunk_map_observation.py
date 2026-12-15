"""같은 요청 끝의 고정 청크 지도 물리를 엄격히 분리한다."""
import re


def unsigned(value, maximum):
    """정규 십진수와 상한을 검증한다."""
    return isinstance(value, str) and bool(re.fullmatch(r"0|[1-9][0-9]*", value, re.ASCII)) and len(value) <= len(str(maximum)) and int(value) <= maximum


def signed(value):
    """음수 0과 범위 밖을 거부하는 signed DWORD다."""
    return isinstance(value, str) and bool(re.fullmatch(r"0|-?[1-9][0-9]*", value, re.ASCII)) and len(value) <= 11 and -2147483648 <= int(value) <= 2147483647


def parse_chunk_map(text):
    """mode·치수·256칸의 순서와 모든 BYTE 및 순번을 검증한다."""
    if not isinstance(text, str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("청크 원문 개행 오류")
    rows = [line.split("\t") for line in text[:-1].split("\n")]
    if len(rows) != 258 or rows[0] != ["netstorm_chunk_map", "1"]:
        raise ValueError("청크 원문 판번호/행 오류")
    row = rows[1]
    if len(row) != 4 or row[0] != "map" or not unsigned(row[1], 0xffffffff) or not all(unsigned(value, 16) and value != "0" for value in row[2:]):
        raise ValueError("청크 지도 물리 오류")
    for index in range(256):  # 현재 차원 밖도 원래 물리 순서에 포함한다.
        row = rows[index + 2]
        if len(row) != 11 or row[:2] != ["entry", str(index)] or not all(unsigned(value, 255) for value in row[2:10]) or not signed(row[10]):
            raise ValueError("청크 항목 물리 오류")
    return text


def split_chunk_map_sidecar(text, enabled):
    """선택된 마지막 청크 원문만 분리하고 중복·누락을 거부한다."""
    markers = list(re.finditer(r"(?m)^netstorm_chunk_map(?:\t[^\n]*)?$", text))
    if len(markers) != int(bool(enabled)):
        raise ValueError("청크 선언/원문 존재 불일치")
    if not enabled:
        return text, None
    offset = markers[0].start()
    return text[:offset], parse_chunk_map(text[offset:])
