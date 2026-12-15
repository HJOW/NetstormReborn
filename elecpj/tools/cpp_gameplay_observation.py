"""같은 MCP 응답의 Gameplay sidecar를 원래 폭·개행 그대로 분리하고 검증한다."""
import re

# 기존 Session/Client 전역 판번호와 독립인 새 관측 표지다.
HEADER = "netstorm_gameplay_globals\t1\n"
# 행 순서·원소 수·최대 unsigned 원시 비트다.
SCHEMA = (("gameplayFields", 22, 0xffffffff), ("gameplayAuthority", 2, 1),
          ("gameplayManaRanges", 4, 0xffffffff), ("gameplayBattleOptions", 87, 255),
          ("gameplayPriestTaken", 9, 0xffffffffffffffff))


def parse_gameplay(text):
    """손실 숫자 변환 없이 판번호·모든 원소·행 순서를 검사하고 원문을 반환한다."""
    if not isinstance(text, str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("Gameplay 관측 개행 형식 오류")
    rows = text[:-1].split("\n")  # 마지막 개행 하나만 제거한다.
    if rows.pop(0) != HEADER[:-1] or len(rows) != len(SCHEMA):
        raise ValueError("Gameplay 관측 판번호/행 수 오류")
    for row, (name, count, maximum) in zip(rows, SCHEMA):  # 실제 순서와 전 원소의 비트 범위를 확인한다.
        values = row.split("\t")
        if values.pop(0) != name or len(values) != count or any(not re.fullmatch(r"0|[1-9][0-9]*", value, re.ASCII) or int(value) > maximum for value in values):
            raise ValueError("Gameplay 관측 행/폭/비트 범위 오류: " + name)
    return text


def split_gameplay_sidecar(text, enabled):
    """선택한 같은 응답의 마지막 sidecar만 분리하며 선언 누락·중복·순서 손상을 거부한다."""
    if ("netstorm_gameplay_globals" in text) != bool(enabled):
        raise ValueError("Gameplay 관측 선언/원문 존재 불일치")
    if not enabled:
        return text, None
    before, marker, after = text.partition(HEADER)  # 별도 MCP 요청이나 외부 관측을 섞지 않는다.
    if not marker or "netstorm_gameplay_globals" in before or "netstorm_gameplay_globals" in after:
        raise ValueError("Gameplay 관측 판번호/유일성 오류")
    return before, parse_gameplay(marker + after)
