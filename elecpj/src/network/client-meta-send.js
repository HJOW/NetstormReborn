// 현재 Client 연결표를 통해 원문 67h 메타 자료를 송신한다.

// 지정된 폭만 낮은 BYTE부터 쓰고 인접 필드를 보존한다.
function put(bytes, at, value, width) { for (let index = 0; index < width; index += 1) bytes[at + index] = value >>> (index * 8); }

// 현재 전투 옵션 등 160BYTE 미만을 작성하고 실제 송신 관찰기에 길이 확정을 맡긴다.
export function sendClientMetaData(client, key, data, count) {
    if (!Number.isInteger(count) || count < 0 || count > 0xffffffff) throw new RangeError('메타 자료의 실제 DWORD 길이 필요');
    count >>>= 0;
    if ((count | 0) >= 160) return;
    if (count > 159) throw new RangeError('메타 자료의 음수 원문 할당/복사 물리 범위');
    const packet = new Uint8Array(count + 7).fill(255);
    put(packet, 0, 1, 1); put(packet, 1, 0x67, 1); put(packet, 2, 4, 2); put(packet, 4, key, 1); put(packet, 5, count, 2);
    // 원문 DWORD와 마지막 BYTE 복사의 실제 소스 범위를 순서대로 검사한다.
    let offset = 0;
    // 4바이트 단위로 원본 범위를 확인하며 패킷에 복사한다.
    for (; offset + 4 <= count; offset += 4) {
        if (!(data instanceof Uint8Array) || offset + 4 > data.length) throw new RangeError('메타 자료의 실제 source DWORD 부족');
        packet.set(data.subarray(offset, offset + 4), 7 + offset);
    }
    // 4바이트가 안 되는 나머지를 한 바이트씩 복사한다.
    for (; offset < count; offset += 1) {
        if (!(data instanceof Uint8Array) || offset >= data.length) throw new RangeError('메타 자료의 실제 source BYTE 부족');
        packet[7 + offset] = data[offset];
    }
    const storage = client.surfaceStorage();
    client.connectionGlobals().sendMutableNative(11, packet, client.playerRecords().records(), (expression, file, line) => storage.assertDisplay(expression, file, line));
}
