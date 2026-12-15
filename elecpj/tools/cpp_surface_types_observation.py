"""같은 MCP 응답의 마지막 TYPE 표를 엄격히 분리한다."""
import re

# 독립 TYPE 관측 형식의 고정 판번호다.
HEADER = "netstorm_surface_types\t1\t"


def bounded(value, maximum):
    """정규 십진수와 실제 허용 최대값만 받는다."""
    return (isinstance(value, str) and bool(re.fullmatch(r"0|[1-9][0-9]*", value, re.ASCII))
            and len(value) <= len(str(maximum)) and int(value) <= maximum)


def parse_surface_types(text):
    """전체 TYPE 표의 번호·원시 폭·문자열 BYTE를 검증한다."""
    if not isinstance(text, str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("TYPE 관측 개행 오류")
    rows = [line.split("\t") for line in text[:-1].split("\n")]
    header = rows.pop(0)
    if (len(header) != 3 or header[:2] != ["netstorm_surface_types", "1"]
            or not bounded(header[2], 4096) or len(rows) != int(header[2])):
        raise ValueError("TYPE 관측 판번호/크기 오류")
    for index, row in enumerate(rows):  # 누락된 원소나 숫자 폭의 손상을 정규화하지 않는다.
        if (len(row) != 39 or row[:2] != ["type", str(index)]
                or any(not bounded(value, 0xffffffff) for value in row[2:32])
                or not bounded(row[32], 1)):
            raise ValueError("TYPE 관측 번호/숫자 오류")
        for column in (33, 35, 37):  # 각 원문 바이트를 길이와 별도로 검증한다.
            if (not bounded(row[column], 1048576)
                    or not re.fullmatch(r"(?:[0-9a-f]{2})*", row[column+1], re.ASCII)
                    or len(row[column+1]) != 2 * int(row[column])):
                raise ValueError("TYPE 관측 문자열 오류")
    return text


def split_surface_types_sidecar(text, enabled):
    """선언한 마지막 TYPE 조각만 분리하고 누락·중복·역순을 거부한다."""
    markers = list(re.finditer(r"(?m)^netstorm_surface_types(?:\t[^\n]*)?$", text))
    if len(markers) != int(bool(enabled)):
        raise ValueError("TYPE 관측 선언/원문 존재 불일치")
    if not enabled:
        return text, None
    offset = markers[0].start()
    return text[:offset], parse_surface_types(text[offset:])
