"""같은 MCP 응답의 하위 owner 꼬리를 원래 폭과 문자열 바이트로 검증한다."""
import re

# 별도 판번호와 실제 고정 행 순서다. globals 형식1과 합치지 않는다.
HEADER="netstorm_gameplay_owners\t1\n"
SCHEMA=(('gameplayPlayer', 6, 4294967295), ('gameplayPlayerFlags', 1, 1), ('gameplayCursorDrop', 17, 4294967295), ('gameplayCursorTokens', 3, 1), ('gameplayCursorLife', 17, 4294967295), ('gameplayCursorLifeFlags', 3, 1), ('gameplayCursorPreviews', 30, 4294967295), ('gameplayWarningContext', 8, 4294967295), ('gameplayCostContext', 8, 4294967295), ('gameplayWarningWidths', 5, 4294967295), ('gameplayWarningHeights', 5, 4294967295), ('gameplayCursorPlacement', 16, 4294967295), ('gameplayCursorBounds', 4, 4294967295), ('gameplayCursorCameraBinding', 2, 1), ('gameplaySelection', 10, 4294967295), ('gameplayFinder', 2, 4294967295), ('gameplayFinderAuthority', 4, 1), ('gameplayWorld', 3, 4294967295), ('gameplayWorldFlags', 2, 1), ('gameplayEnergy', 7, 4294967295), ('gameplayCameraTarget', 5, 4294967295), ('gameplayCameraDenominator', 2, 4294967295), ('gameplayCameraHistory', 11, 4294967295), ('gameplaySavedCamera', 20, 4294967295), ('gameplaySidDiagnostics', 2, 4294967295), ('gameplayAiDebug', 8, 4294967295), ('gameplayCameraSnapshot', 16, 4294967295), ('gameplayCameraRenderer', 16, 4294967295))
# 물리 자료를 잘라 출력하지 않는 관측 상한이다.
MAXIMUM_MULTIPLE=4096
MAXIMUM_TEXT_BYTES=1048576


def bounded(value,maximum):
    """canonical 십진 비트만 허용하며 거대한 정수 변환을 피한다."""
    return (isinstance(value,str) and bool(re.fullmatch(r"0|[1-9][0-9]*",value,re.ASCII))
            and len(value)<=len(str(maximum)) and int(value)<=maximum)


def parse_gameplay_owners(text):
    """원래 행/원소/문자열 바이트가 맞으면 원문을 그대로 반환한다."""
    if not isinstance(text,str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("Gameplay 하위 관측 개행 형식 오류")
    rows=[line.split("\t") for line in text[:-1].split("\n")]  # 정상 마지막 개행 하나만 소비한다.
    if rows.pop(0)!=HEADER[:-1].split("\t") or len(rows)!=len(SCHEMA)+4:
        raise ValueError("Gameplay 하위 관측 판번호/행 수 오류")
    for row,(name,count,maximum) in zip(rows,SCHEMA):  # 고정28행의 순서와 원시DWORD/BOOL 폭이다.
        if row[0]!=name or len(row)!=count+1 or any(not bounded(value,maximum) for value in row[1:]):
            raise ValueError("Gameplay 하위 관측 필드/폭 오류: "+name)
    row=rows[len(SCHEMA)]  # 유효 MultipleCount와 별도로 실제 목록 전체를 검사한다.
    if (len(row)<2 or row[0]!="gameplayMultiple" or not bounded(row[1],MAXIMUM_MULTIPLE)
            or len(row)!=int(row[1])+2 or any(not bounded(value,0xffffffff) for value in row[2:])):
        raise ValueError("Gameplay 하위 관측 목록 오류")
    for row,name in zip(rows[len(SCHEMA)+1:],("gameplayCostText","gameplayDescription","gameplayAssertionDetail")):
        # nullable 상세 외의 문자열은 존재하며 길이와 실제 소문자hex가 맞아야 한다.
        if (len(row)!=4 or row[0]!=name or not bounded(row[1],1) or not bounded(row[2],MAXIMUM_TEXT_BYTES)
                or len(row[3])!=int(row[2])*2 or not re.fullmatch(r"(?:[0-9a-f]{2})*",row[3],re.ASCII)
                or row[1]=="0" and (row[2]!="0" or row[3]!="" or name!="gameplayAssertionDetail")):
            raise ValueError("Gameplay 하위 관측 문자열 오류: "+name)
    return text


def split_gameplay_owners_sidecar(text,enabled):
    """선택된 실제 응답의 마지막 꼬리만 분리하고 누락/중복/잘못된 판번호를 거부한다."""
    markers=re.findall(r"(?m)^netstorm_gameplay_owners(?:\t[^\n]*)?$",text)  # 사용자 이름 중간의 같은 문자열과 헤더를 구분한다.
    if len(markers)!=int(bool(enabled)):
        raise ValueError("Gameplay 하위 관측 선언/원문 존재 불일치")
    if not enabled:
        return text,None
    before,marker,after=text.partition(HEADER)  # owners를 먼저 떼고 기존 globals 엄격 분리기에 나머지를 준다.
    if not marker:
        raise ValueError("Gameplay 하위 관측 판번호 오류")
    return before,parse_gameplay_owners(marker+after)
