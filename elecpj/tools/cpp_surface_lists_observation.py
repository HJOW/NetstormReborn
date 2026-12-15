"""같은 요청의 정적 SID 목록과 섬 원문 꼬리를 엄격히 검증한다."""
import re

# 원문 정적 목록의 이름과 물리 용량 순서다.
LISTS = (("factories",500),("dudes",30),("outposts",100),("providers",256),("geysers",100),("priests",16),("residences",50),("temples",20))


def bounded(value, maximum):
    """정규 unsigned 십진수와 상한만 허용한다."""
    return isinstance(value,str) and bool(re.fullmatch(r"0|[1-9][0-9]*",value,re.ASCII)) and len(value)<=len(str(maximum)) and int(value)<=maximum


def parse_surface_lists(text):
    """등록표·목록 전체·섬 padding을 원래 순서와 폭으로 검증한다."""
    if not isinstance(text,str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("표면 목록 개행 오류")
    rows=[line.split("\t") for line in text[:-1].split("\n")]
    if len(rows)!=11 or rows[0]!=["netstorm_surface_lists","1"]:
        raise ValueError("표면 목록 판번호/행 오류")
    if len(rows[1])!=22 or rows[1][:2]!=["registry","20"] or any(not bounded(value,0xffffffff) for value in rows[1][2:]):
        raise ValueError("SID 등록 표 물리 오류")
    for index,(name,capacity) in enumerate(LISTS):  # 여덟 목록의 원소와 비활성 꼬리 전체다.
        row=rows[index+2]
        if len(row)!=capacity+4 or row[:2]!=["list",name] or not bounded(row[2],0xffffffff) or row[3]!=str(capacity) or any(not bounded(value,0xffffffff) for value in row[4:]):
            raise ValueError("SID 목록 물리 오류: "+name)
    islands=rows[10]
    if len(islands)!=3 or islands[:2]!=["islands","3204"] or len(islands[2])!=6408 or any(char not in "0123456789abcdef" for char in islands[2]):
        raise ValueError("섬 기록 물리 오류")
    return text


def split_surface_lists_sidecar(text,enabled):
    """선택된 마지막 목록 꼬리를 분리하며 중복과 선언 불일치를 거부한다."""
    markers=list(re.finditer(r"(?m)^netstorm_surface_lists(?:\t[^\n]*)?$",text))
    if len(markers)!=int(bool(enabled)):
        raise ValueError("표면 목록 선언/원문 존재 불일치")
    if not enabled:
        return text,None
    offset=markers[0].start()
    return text[:offset],parse_surface_lists(text[offset:])
