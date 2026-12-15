"""Client 상태·연결 활동 원문과 마지막 MCP 꼬리를 엄격히 검증한다."""
import re

# 원래 폭의 canonical 십진수만 허용한다.
def bounded(value,maximum):
    """필드별 DWORD/QWORD 상한을 넘는 숫자를 거부한다."""
    return (isinstance(value,str) and bool(re.fullmatch(r"0|[1-9][0-9]*",value,re.ASCII))
            and len(value)<=len(str(maximum)) and int(value)<=maximum)


def parse_local_state(text):
    """상태 블록·토큰 관계·전체 표본/고정 물리의 행과 길이를 확인한다."""
    if not isinstance(text,str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("상태 관측 개행 오류")
    rows=[line.split("\t") for line in text[:-1].split("\n")]
    if len(rows)!=26 or rows[0]!=["netstorm_local_state","1"]:
        raise ValueError("상태 관측 판번호/행 수 오류")

    def words(row,name,count,maximum=0xffffffff):
        """고정 행의 모든 정수 폭을 확인한다."""
        if len(row)!=count+1 or row[0]!=name or any(not bounded(value,maximum) for value in row[1:]):
            raise ValueError("상태 관측 DWORD 오류: "+name)

    def bytes_fields(length,hex_text,maximum):
        """문자열이 아닌 원시 BYTE의 길이와 소문자 hex를 확인한다."""
        if (not bounded(length,maximum) or len(hex_text)!=int(length)*2
                or any(char not in "0123456789abcdef" for char in hex_text)):
            raise ValueError("상태 관측 BYTE 오류")

    for index in range(5):  # 다섯 상태의 모든 칸과 같은 소유 token을 비교한다.
        block,packet=rows[1+index],rows[6+index]
        if (len(block)!=38 or block[:2]!=["block",str(index)]
                or any(not bounded(value,0xffffffff) for value in block[2:])):
            raise ValueError("상태 블록 오류")
        if len(packet)!=6 or packet[:2]!=["zonePacket",str(index)] or packet[2]!=block[34] or not bounded(packet[3],2):
            raise ValueError("상태 Zone 토큰 오류")
        bytes_fields(packet[4],packet[5],1048576)
        if (packet[2]=="0") != (packet[3]=="0") or (packet[3]!="2" and (packet[4]!="0" or packet[5]!="")):
            raise ValueError("상태 Zone 소유 관계 오류")
        for previous in range(index):  # 같은 token은 같은 생존 상태와 바이트여야 한다.
            other=rows[6+previous]
            if packet[2]==other[2] and packet[3:]!=other[3:]:
                raise ValueError("상태 Zone 토큰 관계 오류")
    words(rows[11],"localFields",41);words(rows[12],"localFlags",2,1);words(rows[13],"deadlines",10,0xffffffffffffffff)
    words(rows[14],"monitorAmbient",5);words(rows[15],"clockCounters",3)
    samples=rows[16]
    if len(samples)!=142 or samples[:2]!=["clockSamples","70"]:
        raise ValueError("상태 시각 표본 오류")
    for index in range(70):  # 각 표본의 32BYTE 전체다.
        length,hex_text=samples[2+index*2:4+index*2]
        bytes_fields(length,hex_text,32)
        if length!="32":
            raise ValueError("상태 표본 폭 오류")
    words(rows[17],"zoneWords",2);words(rows[18],"warnings",255)
    for position,name,size in [(19,"previousHandle",64),(20,"testBattleAddress",64),(21,"metaZones",7344)]:  # 각각의 고정 BYTE 물리다.
        row=rows[position]
        if len(row)!=3 or row[0]!=name:
            raise ValueError("상태 BYTE 행 오류")
        bytes_fields(row[1],row[2],size)
        if row[1]!=str(size):
            raise ValueError("상태 BYTE 폭 오류")
    words(rows[22],"activityFrames",22);words(rows[23],"activityWall",22);words(rows[24],"activityFields",3);words(rows[25],"randomFields",3)
    return text


def split_local_state_sidecar(text,enabled):
    """선택된 마지막 꼬리만 분리하며 중복·누락·잘못된 판번호를 거부한다."""
    markers=list(re.finditer(r"(?m)^netstorm_local_state(?:\t[^\n]*)?$",text))
    if len(markers)!=int(bool(enabled)):
        raise ValueError("상태 관측 선언/원문 존재 불일치")
    if not enabled:
        return text,None
    offset=markers[0].start()
    return text[:offset],parse_local_state(text[offset:])
