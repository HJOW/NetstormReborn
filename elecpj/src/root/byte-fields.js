// R 패킷/주소의 비정렬 little endian BYTE/WORD/DWORD만 읽고 쓴다. OS 포인터/소켓 객체를 절삭해 저장하지 않는다.

// 실제 선택 폭과 물리 범위를 검사한다. 부족한 바이트를0으로 채워 성공시키지 않는다.
function range(bytes, offset, width) { if (!(bytes instanceof Uint8Array) || ![1,2,4].includes(width) || !Number.isInteger(offset) || offset < 0 || offset + width > bytes.length) throw new RangeError('R BYTE/WORD/DWORD의 실제 물리 범위'); }

// 원문의 현재 바이트를 낮은 쪽부터 조합해 지정 폭의 unsigned 값을 반환한다.
export function readRootField(bytes, offset, width = 4) {
    range(bytes, offset, width); let value = 0;
    // 비정렬 입력도 각 실제 바이트만 읽는다.
    for (let index = 0; index < width; index++) value |= bytes[offset + index] << (index * 8);
    return value >>> 0;
}
// 현재 하위DWORD의 지정 폭만 쓰고 인접한 미작성 필드는 보존한다.
export function writeRootField(bytes, offset, value, width = 4) {
    range(bytes, offset, width);
    // 지정 폭 밖의 바이트는 덮지 않는다.
    for (let index = 0; index < width; index++) bytes[offset + index] = value >>> (index * 8);
}
