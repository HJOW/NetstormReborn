// RequestMenu 패킷의 cpppj WriteRequestMenuPacket 배치를 고정한다(2026-12-18 E2780).
import assert from 'node:assert/strict';
import test from 'node:test';
import { requestMenuPacket, HTML_ZSEND_BYTES } from '../src/network/client-meta-requests.js';

test('RequestMenu는 87h 274바이트에 GET과 4바이트부터의 섹션을 쓴다', () => {
    const packet = requestMenuPacket('GuildAdded');
    assert.equal(packet.length, HTML_ZSEND_BYTES);
    assert.deepEqual([...packet.subarray(0, 4)], [1, 0x87, 0x12, 1]);
    assert.equal(Buffer.from(packet.subarray(4, 15)).toString('latin1'), 'GuildAdded\0');
    assert.deepEqual([...packet.subarray(0x22, 0x26)], [71, 69, 84, 0]);
    assert.ok(packet.subarray(0x26).every(value => value === 0));
});

test('긴 섹션은 원문처럼 GET 필드를 덮고 패킷 밖은 거부한다', () => {
    const long = requestMenuPacket('a'.repeat(40));
    assert.equal(long[0x22], 0x61);
    assert.throws(() => requestMenuPacket('a'.repeat(300)), RangeError);
});
