"""Windows의 실제 inet_addr 숫자 문법을 기록한다. 소켓 생성·DNS·게임 실행을 하지 않는다."""
import ctypes
import json
import os
import sys
from datetime import date

# 같은 숫자 입력을 다른 OS의 Node 구현과 대조하기 위한 경계/축약/진수/공백 사례다.
INPUTS = [
    "", " ", "0", "0.0.0.0", "1", "127.1", "127.0.1", "127.0.0.1", "10.1.2.3",
    "0177.0.0.1", "0x7f000001", "0x7f.1", "255.255.255.255", "0xffffffff",
    "4294967295", "4294967296", "256.1.1.1", "1.2.65535", "1.2.65536",
    "1.2.3.256", "1.2.3.4.5", "1.2.3.4 ", " 1.2.3.4", "1.2.3.4\tX",
    "1.2.3.4\nx", "1.2.3.4foo", "1.2.3.04", "1.2.3.09", "1.2.3.0x10",
    "+1.2.3.4", "-1", "0x", "08", "0777", "0377.0377.0377.0377",
    "1..2.3", ".1", "1.", "1.2.", "127", "10.65535", "10.0xffff",
    "0xfffffffff", "00000000000000000000001", "127.0.0.1:6799", "localhost",
    "192.168.0.94", "169.254.10.11",
    "\t", "\r\n", " 0", "0 ", "0 X", "0x0", "0x0000000001", "1 2",
    "1.2.3.4 X", "\t1", "1.2.3.4\t", "1.2.3.", "1.2.0x1", "1.0x100.1",
    "01.02.03.04", "00", "0XFF", "0x100000000", "0.0.0.-1", "0.0.0.+1",
    "1.2.3.004", "1.2.3.08", "1.2.3.4\0tail", "1.2.3.4\r", "1.2.3.4,cb",
    "0b1010", "1e3",
    "  ", "   ", " \t", "\t ", " \r", " \n", "\v", "\f", "0\tX", "1\vfoo",
]


def main():
    """실제 Ws2_32 파서의 DWORD/network 바이트를 UTF-8 JSON stdout에 기록한다."""
    if sys.platform != "win32":
        raise RuntimeError("이 수집기는 Windows의 실제 inet_addr 장치를 요구합니다.")
    # inet_addr만 호출하고 WSAStartup/소켓/이름 해석 함수는 호출하지 않는다.
    parse = ctypes.WinDLL("Ws2_32.dll").inet_addr
    parse.argtypes = [ctypes.c_char_p]
    parse.restype = ctypes.c_uint32
    rows = []
    # 입력 순서대로 실제 함수 반환을 복사하며 invalid와 broadcast의 같은 FFFFFFFF도 구별해서 재해석하지 않는다.
    for text in INPUTS:
        value = parse(text.encode("ascii"))
        rows.append({"text": text, "value": value, "networkBytes": list(value.to_bytes(4, "little"))})
    print(json.dumps({"api": "Windows Ws2_32.inet_addr", "date": date.today().isoformat(), "host": os.environ.get("COMPUTERNAME"), "dns": False, "sockets": False, "rows": rows}, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
