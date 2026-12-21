// 실제 공통 송신·압축 수신·슬롯 수신·선택 HP 막대를 이어 BYTE HP의 상위 바이트 잔존을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { SidPool } from '../www/core/sid-pool.js';
import { SQUID_BASE_VTABLE } from '../www/core/squid-vtables.js';
import { RawSquidTransmission, createSquidTransmissionState } from '../www/core/raw-squid-transmission.js';
import { decodeCompressedSquid, observeCompressedSquid } from '../www/core/raw-squid-compressed-receive.js';
import { receiveRawSquid } from '../www/core/raw-squid-receive.js';
import { readSpriteHitPointBar } from '../www/core/sprite-hit-point-bar.js';

// 최대5000 TYPE의 독립 원시 슬롯을 만들어 실제 writer에서 변경 없는 패킷 바이트를 얻는다.
function transmit(hp) {
    const pool = new SidPool(24000, { server: true }), sid = pool.allocate(), raw = pool.physical(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
    raw.fill(0); view.setUint32(0, SQUID_BASE_VTABLE, true); raw[10] = 80; raw[34] = 1; view.setInt32(26, hp, true);
    const state = createSquidTransmissionState(), type = { flags1: 0x10, zOrder: 0 };
    const wire = new RawSquidTransmission(pool, state, { type: () => type, defaultType: () => 80, maxHp: () => 5000 });
    const length = wire.write(sid, 0), packet = state.buffer.slice(0, length);
    observeCompressedSquid(packet, true);
    return { packet, sid, type };
}

// 실제 수신 저장은 HP를 signed WORD에서 DWORD로 확장하고 선택 막대가 그 같은 DWORD를 읽는다.
function receive(image, type, sid) {
    const pool = new SidPool(24000, { server: true }), allocated = pool.allocate(), raw = pool.physical(allocated), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), pops = [];
    assert.equal(allocated, sid); raw.fill(0); raw[10] = 80; raw[30] = 0xa5; view.setInt32(26, 5000, true);
    receiveRawSquid(pool, image, { verifySid: 0, typeWas: 0, noMakeWarnings: new Uint32Array(255) }, {
        take: (number, incoming) => { assert.equal(number, 80); assert.equal(incoming, sid); return incoming; },
        word: (_object, value) => view.setUint16(12, value, true), owner: (_object, value) => { raw[34] = value; },
        flags1: () => type.flags1, firstPop: () => 0, hasTechnology: () => true,
        pop: (_object, x, y, flags) => pops.push([x, y, flags]),
    });
    assert.deepEqual(pops, [[0, 0, 8]]); assert.equal(raw[30], 0xa5, 'HP DWORD 밖 재고 BYTE 보존'); assert.equal(raw[34], 1);
    return { hp: view.getInt32(26, true), bar: readSpriteHitPointBar([11, 22, 33], { current: () => view.getInt32(26, true), maximum: () => 5000 }) };
}

// 독립 기대 바이트로 BYTE/WORD/생략 형식을 고정하여 수신 수정이 송신 형식을 바꾸지 않게 한다.
for (const [hp, hex, color] of [
    [0, '017a0e00983a0123050000010000', 33],
    [255, '017a0e00983a012305000001ff00', 33],
    [256, '017a0f00983a012506000001000100', 33],
    [5000, '017a0d00983a01210400000100', 11],
    [-7, '017a0f00983a012506000001f9ff00', 33],
]) {
    // 각 경계는 새 송수신 풀과 새 압축 owner 캐시를 사용한다.
    test(`원격 HP 왕복: 최대5000·HP${hp}의 wire/수신 DWORD/막대`, () => {
        const { packet, sid, type } = transmit(hp);
        assert.equal(Buffer.from(packet).toString('hex'), hex);
        const image = decodeCompressedSquid(packet, createSquidTransmissionState(), { defaultType: () => 80, type: () => type, maximumHp: () => 5000, assertion: () => assert.fail('정상 압축 입력의 진단') });
        assert.equal(new DataView(image.buffer).getInt16(27, true), hp);
        const result = receive(image, type, sid);
        assert.equal(result.hp, hp); assert.deepEqual(result.bar, { color, current: hp, maximum: 5000 });
    });
}
