"""같은 요청의 풀·해시 물리 꼬리를 원래 폭으로 검증한다."""
import re

# 숫자 범위를 먼저 좁혀 거대한 정수 변환을 피한다.
def bounded(value,maximum):
    """canonical 십진 문자열과 지정된 상한만 허용한다."""
    return (isinstance(value,str) and bool(re.fullmatch(r"0|[1-9][0-9]*",value,re.ASCII))
            and len(value)<=len(str(maximum)) and int(value)<=maximum)


def parse_surface_spatial(text):
    """풀 전체·양쪽 삭제 기록·4단계 해시·spot의 순서와 물리 폭을 검사한다."""
    if not isinstance(text,str) or not text.endswith("\n") or "\r" in text:
        raise ValueError("공간 관측 개행 오류")
    rows=[line.split("\t") for line in text[:-1].split("\n")]
    if len(rows)!=11 or rows[0]!=["netstorm_surface_spatial","1"]:
        raise ValueError("공간 관측 판번호/행 수 오류")
    pool=rows[1]
    if (len(pool)!=9 or pool[0]!="pool" or not bounded(pool[1],65535) or int(pool[1])==0
            or not bounded(pool[2],100) or int(pool[2])==0
            or any(not bounded(value,0xffffffff) for value in pool[3:5])
            or any(not bounded(value,65535) for value in pool[5:])):
        raise ValueError("공간 풀 메타 오류")

    def check_bytes(row,name,maximum):
        """큰 원문은 한 글자씩 검증해 정규식 반복의 거대한 임시 스택을 피한다."""
        if (len(row)!=3 or row[0]!=name or not bounded(row[1],maximum)
                or len(row[2])!=int(row[1])*2 or any(char not in "0123456789abcdef" for char in row[2])):
            raise ValueError("공간 BYTE 오류: "+name)

    check_bytes(rows[2],"poolBytes",4000000)
    if int(rows[2][1])!=int(pool[1])*int(pool[2]):
        raise ValueError("공간 풀 크기 불일치")
    for index in range(2):  # 서버·클라이언트 삭제 이력의 SID/type을 모두 검사한다.
        row=rows[3+index]
        if (len(row)!=43 or row[:3]!=["deletions",str(index),"20"]
                or any(not bounded(value,0xffffffff) for value in row[3:])):
            raise ValueError("공간 삭제 기록 오류")
    if len(rows[5])!=2 or rows[5][0]!="hashSelected" or not bounded(rows[5][1],3):
        raise ValueError("공간 해시 선택 오류")
    for level,count in enumerate((65536,16384,4096,256)):  # 네 단계 전체 WORD와 고정 크기다.
        row=rows[6+level]
        if (len(row)!=count+3 or row[:3]!=["hash",str(level),str(count)]
                or any(not bounded(value,65535) for value in row[3:])):
            raise ValueError("공간 해시 표 오류")
    check_bytes(rows[10],"spots",65536)
    if rows[10][1]!="65536":
        raise ValueError("공간 spot 크기 불일치")
    return text


def split_surface_spatial_sidecar(text,enabled):
    """선택된 마지막 공간 꼬리만 분리하고 누락·중복을 거부한다."""
    markers=list(re.finditer(r"(?m)^netstorm_surface_spatial(?:\t[^\n]*)?$",text))
    if len(markers)!=int(bool(enabled)):
        raise ValueError("공간 관측 선언/원문 존재 불일치")
    if not enabled:
        return text,None
    offset=markers[0].start()
    return text[:offset],parse_surface_spatial(text[offset:])
