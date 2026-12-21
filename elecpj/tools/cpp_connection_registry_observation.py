"""동일 요청의 Client 연결 Registry 원문을 손실 없이 검증한다."""
import re

# 원래 unsigned 정수만 허용한다.
def bounded(value, maximum):
    """canonical 십진수와 필드 최대치를 확인한다."""
    return bool(re.fullmatch(r"0|[1-9][0-9]*", value, re.ASCII)) and len(value)<=len(str(maximum)) and int(value)<=maximum


def parse_connection_registry(text):
    """표와 노드의 모든 물리·참조·중복 토큰 관계를 검사한다."""
    if not isinstance(text,str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("연결 관측 개행 오류")
    rows=[line.split("\t") for line in text[:-1].split("\n")]
    if len(rows)!=60 or rows[0] not in (["netstorm_connection_registry","1"],["netstorm_connection_registry","2"],["netstorm_connection_registry","3"]):  # 판 2는 열13에 지연 큐 대기 수를 더한다(E2895).
        raise ValueError("연결 관측 판번호/행 수 오류")
    for index,name,count in [(1,"transceivers",22),(2,"buffers",22),(3,"pending",32),(4,"registryMeta",2)]:  # 실제 세 표와 동기화/개수다.
        row=rows[index]
        if len(row)!=count+1 or row[0]!=name or any(not bounded(value,0xffffffff) for value in row[1:]):
            raise ValueError("연결 관측 표 오류: "+name)
    width={"1":13,"2":14,"3":15}[rows[0][1]]  # 판별 열 수다(판 3은 열14에 지연 큐 대기 항목 내용).
    seen={}
    for index in range(55):  # 양수22·pending32·동기화1의 순서와 토큰이 일치해야 한다.
        row=rows[5+index]
        kind="transceiver" if index<22 else "pending" if index<54 else "sync"
        slot=index if index<22 else index-22 if index<54 else 0
        token=rows[1][1+index] if index<22 else rows[3][1+slot] if index<54 else rows[4][2]
        if len(row)!=width or row[:4]!=["node",kind,str(slot),token] or not bounded(row[4],2):
            raise ValueError("연결 관측 노드/토큰 오류")
        if row[4]=="2":
            if token=="0" or any(not bounded(value,0xffffffff) for value in row[5:10]) or not bounded(row[10],1) or not bounded(row[11],1) or not re.fullmatch(r"[0-9a-f]{40}",row[12],re.ASCII) or (width>=14 and ((row[13]=="-")!=(row[11]=="0") or row[13]!="-" and not bounded(row[13],99))) or (width==15 and not re.fullmatch(r"-|[0-9]+:[0-9]+:[0-9a-f]{16}:(?:[0-9a-f]{2})*(?:,[0-9]+:[0-9]+:[0-9a-f]{16}:(?:[0-9a-f]{2})*)*",row[14],re.ASCII)):
                raise ValueError("연결 관측 노드 물리 오류")
        elif (row[4]=="0")!=(token=="0") or any(value!="-" for value in row[5:]):
            raise ValueError("연결 관측 노드 생존 오류")
        data=row[4:]
        if token in seen and seen[token]!=data:
            raise ValueError("연결 관측 공유 관계 오류")
        seen[token]=data
    return text


def split_connection_registry_sidecar(text,enabled):
    """선택한 마지막 꼬리만 분리하고 중복·누락·역순을 거부한다."""
    markers=list(re.finditer(r"(?m)^netstorm_connection_registry(?:\t[^\n]*)?$",text))
    if len(markers)!=int(bool(enabled)):
        raise ValueError("연결 관측 선언/원문 존재 불일치")
    if not enabled:
        return text,None
    offset=markers[0].start()
    return text[:offset],parse_connection_registry(text[offset:])
