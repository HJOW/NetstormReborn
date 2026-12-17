// 영역 하강(DecendToChalLevel)의 cpppj DescendToZone 순서를 가짜 Client/UI로 고정한다(3차 LAN 메타, 2026-12-18 E2775).
import assert from 'node:assert/strict';
import test from 'node:test';
import { descendClientMetaZone, META_ZONE_BYTES, META_ZONE_STRIDE } from '../src/network/client-meta-descend.js';

// 존 표 한 기록의 DWORD를 쓴다.
function put(records, at, value) { new DataView(records.buffer, records.byteOffset + at, 4).setUint32(0, value >>> 0, true); }
// 호출 순서를 기록하는 가짜 장치를 만든다. processState는 존 표를 지워 복원 시점을 관찰하게 한다.
function fixture({ locked = 0, challenge = true } = {}) {
    const records = new Uint8Array(META_ZONE_BYTES), calls = [], state = { current: new Uint32Array(32) };
    put(records, 2 * META_ZONE_STRIDE, 7); put(records, 2 * META_ZONE_STRIDE + 0x88, 30); put(records, 2 * META_ZONE_STRIDE + 0x8c, 40);
    put(records, 7 * META_ZONE_STRIDE + 0x84, locked);
    const ui = {
        challenge: () => challenge, records: () => records, tell: name => calls.push(['tell', name]),
        sendStatus: writer => { const packet = new Uint8Array(12); writer(packet); calls.push(['status', new DataView(packet.buffer).getUint32(4, true), new DataView(packet.buffer).getUint32(8, true)]); },
        sail: position => calls.push(['sail', ...position]), leaveDisplay: () => calls.push(['leave']), state: () => state,
        processState: async () => { calls.push(['process', state.current[0], state.current[0x34 / 4], state.current[0x40 / 4]]); records.fill(0); },
    };
    return { records, calls, ui };
}

test('하강은 상태 통지·항해·19 상태 기록·표시 반납·직접 실행 뒤 존 표를 되돌린다', async () => {
    const { records, calls, ui } = fixture(), before = records.slice();
    assert.equal(await descendClientMetaZone({ currentSubscriber: () => 0x1234 }, 7, ui), true);
    assert.deepEqual(calls, [['status', 0x1234, 0x80], ['sail', 30, 40], ['leave'], ['process', 19, 7, 1]]);
    assert.deepEqual(records, before);
});

test('잠긴 영역은 안내만 열고 메타가 아니면 아무것도 하지 않는다', async () => {
    const locked = fixture({ locked: 1 });
    assert.equal(await descendClientMetaZone({ currentSubscriber: () => 1 }, 7, locked.ui), false);
    assert.deepEqual(locked.calls, [['tell', 'ZoneLocked']]);
    const outside = fixture({ challenge: false });
    assert.equal(await descendClientMetaZone({ currentSubscriber: () => 1 }, 7, outside.ui), false);
    assert.deepEqual(outside.calls, []);
    await assert.rejects(descendClientMetaZone({}, 51, fixture().ui), RangeError);
});
