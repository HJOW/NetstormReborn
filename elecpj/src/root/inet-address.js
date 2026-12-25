// R의 inet_addr 숫자 문법을 모든 대상 OS에 제공한다. Windows Ws2_32의85입력 관측을 별도 fixture로 대조한다. DNS/소켓을 사용하지 않는다.

// 실제 Windows 파서의 invalid/broadcast 공통 DWORD다.
const INVALID_INET_ADDRESS = 0xffffffff;

// 진수 표기와 unsigned32 물리 범위만 읽는다. 부호/지수 표기/잘못된8진수는 허용하지 않는다.
function component(text) {
    if (!text) return null;
    let value;
    if (/^0[xX][0-9a-fA-F]+$/u.test(text)) value = BigInt(text);
    else if (text.length > 1 && text[0] === '0') { if (!/^0[0-7]*$/u.test(text)) return null; value = BigInt('0o' + text.slice(1)); }
    else { if (!/^[0-9]+$/u.test(text)) return null; value = BigInt(text); }
    return value <= 0xffffffffn ? value : null;
}

// Windows inet_addr의 축약/10·8·16진수/끝 공백/NUL과 network DWORD를 재현한다. 주소 연결/이름 해석은 상위 장치가 담당한다.
export function parseRootInetAddress(input) {
    const text = String(input).split('\0', 1)[0];
    if (text === ' ') return 0; // 실제 Windows 장치의 단일 space 특례이며 다른 선두 공백은 실패한다.
    if (!/^[0-9]/u.test(text)) return INVALID_INET_ADDRESS;
    const end = text.search(/[\t\n\v\f\r ]/u), source = end < 0 ? text : text.slice(0, end), parts = source.split('.');
    if (parts.length > 4) return INVALID_INET_ADDRESS;
    const values = parts.map(component); if (values.some((value) => value === null)) return INVALID_INET_ADDRESS;
    let packed = 0n;
    // 마지막 항목만 남은 비트 폭(32/24/16/8)을 쓰고 앞 항목은 각각8비트다.
    for (let index = 0; index < values.length; index++) {
        const width = index === values.length - 1 ? (5 - values.length) * 8 : 8;
        if (values[index] >= (1n << BigInt(width))) return INVALID_INET_ADDRESS;
        packed = (packed << BigInt(width)) | values[index];
    }
    const value = Number(packed); return (((value >>> 24) & 255) | (((value >>> 16) & 255) << 8) | (((value >>> 8) & 255) << 16) | ((value & 255) << 24)) >>> 0;
}

// CPP와 같은 loopback/RFC1918/link-local IPv4만 선택한다. 공용 주소나 임의의 대체 loopback을 만들지 않는다.
export function isRootLanIpv4(bytes) { return bytes?.length === 4 && (bytes[0] === 127 || bytes[0] === 10 || (bytes[0] === 172 && bytes[1] >= 16 && bytes[1] <= 31) || (bytes[0] === 192 && bytes[1] === 168) || (bytes[0] === 169 && bytes[1] === 254)); }

// 로그인 상대의 실제20BYTE 주소를 판정한다. 사용: isRootPeerAllowed(address, allowRemote). 기본은 LAN 범위, allowRemote면 공인 유니캐스트(첫 바이트1~223)까지다. (cpppj 1562 RootPeerAddressAllowed, 2026-12-26 EL-RMT-02)
export function isRootPeerAllowed(address, allowRemote) { const peer = address.subarray(4, 8); return (address[0] | (address[1] << 8)) === 2 && (isRootLanIpv4(peer) || (allowRemote === true && peer[0] > 0 && peer[0] < 224)); }
