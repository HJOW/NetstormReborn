// 기존 C++ ClientPacketRecord의 21바이트 접두와 실제 패킷 본문을 손실 없이 읽는다.
// 사용: parseCppPacketRecords(바이트), nativeBeginPackets(레코드). CLI는 <기록 파일> <새 JSON>을 받는다.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';

// 완성된 각 기록의 정확한 길이와 원문 비트를 확인하고 독립 패킷 사본을 반환한다.
export function parseCppPacketRecords(input) {
    if (!(input instanceof Uint8Array)) throw new TypeError('C++ 패킷 기록은 바이트여야 합니다.');
    // Buffer 하위 보기의 byteOffset을 보존하며 입력은 변경하지 않는다.
    const bytes = Buffer.from(input.buffer, input.byteOffset, input.byteLength), records = []; let at = 0;
    // 원래 파일 순서를 따라 전진하고 부분 접두/본문은 완성 기록으로 취급하지 않는다.
    while (at < bytes.length) {
        if (at + 25 > bytes.length) throw new Error(`C++ 패킷 기록 ${at}: 접두·패킷 머리 부족`);
        const direction = bytes[at], length = bytes.readUInt16LE(at + 23), end = at + 21 + length;
        if (direction > 1 || length < 4 || end > bytes.length) throw new Error(`C++ 패킷 기록 ${at}: 방향·선언 길이·본문 범위 오류`);
        records.push({ offset: at, outgoing: direction === 1, wallBits: bytes.readBigUInt64LE(at + 1).toString(), frame: bytes.readUInt32LE(at + 9), address: bytes.readUInt32LE(at + 13), sender: bytes.readInt32LE(at + 17), packet: Buffer.from(bytes.subarray(at + 21, end)) });
        at = end;
    }
    return records;
}

// RawMissionLogin::SendBegin의 실제 29h(34바이트) 필드를 원래 비트로 읽는다.
export function nativeBeginPackets(records) {
    // 서로 다른 전송/수신 프레임은 합치지 않으며 시드와 소유자만 해석한다.
    return records.filter(row => row.packet[1] === 0x29).map(row => {
        const packet = row.packet;
        if (packet.length !== 34) throw new Error('Native LoginBegin은 실제34바이트여야 합니다.');
        return { offset: row.offset, outgoing: row.outgoing, frame: row.frame, wallBits: row.wallBits, sender: row.sender, owner: packet.readUInt32LE(4), zoneAddress: packet.subarray(8, 14).toString('hex'), beginSeed: packet.readUInt32LE(22), battleSeed: packet.readUInt32LE(30), packet: packet.toString('hex') };
    });
}

// 원문 전체 기록의 해시·종류별 개수·시작 패킷을 새 JSON으로 보존한다.
function main() {
    const [input, output] = process.argv.slice(2);
    if (!input || !output || process.argv.length !== 4) throw new Error('사용법: cpp-packet-records.mjs 기록파일 새JSON');
    const bytes = fs.readFileSync(path.resolve(input)), records = parseCppPacketRecords(bytes), counts = {};
    // 수신/송신과 메시지 번호를 분리해 모든 실제 레코드를 센다.
    for (const row of records) { const key = `${row.outgoing ? 'send' : 'receive'}:${row.packet[1].toString(16).padStart(2, '0')}`; counts[key] = (counts[key] ?? 0) + 1; }
    const result = { sha256: createHash('sha256').update(bytes).digest('hex'), bytes: bytes.length, records: records.length, counts, begin: nativeBeginPackets(records) };
    fs.writeFileSync(path.resolve(output), JSON.stringify(result, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify(result));
}

// 가져오기에서는 파일을 열지 않으며 CLI 직접 실행에서만 명시 경로를 처리한다.
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main();
