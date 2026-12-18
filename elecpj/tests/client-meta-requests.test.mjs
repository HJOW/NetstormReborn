// RequestMenu 패킷의 cpppj WriteRequestMenuPacket 배치를 고정한다(2026-12-18 E2780).
import assert from 'node:assert/strict';
import test from 'node:test';
import { requestMenuPacket, htmlZsendPacket, HTML_ZSEND_BYTES } from '../src/network/client-meta-requests.js';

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

// Zsend 세 칸의 배치와 NUL·80바이트 범위를 고정한다(2026-12-18 E2800).
test('Zsend는 0x22·0x72·0xc2에 세 문자열을 첫 NUL까지 쓴다', () => {
    const text = value => Uint8Array.from(Buffer.from(value, 'latin1'));
    const packet = htmlZsendPacket(text('GUILDADD'), text('name\0tail'), text('p'.repeat(79)));
    assert.equal(packet.length, HTML_ZSEND_BYTES);
    assert.deepEqual([...packet.subarray(0, 4)], [1, 0x87, 0x12, 1]);
    assert.equal(Buffer.from(packet.subarray(0x22, 0x2b)).toString('latin1'), 'GUILDADD\0');
    assert.equal(Buffer.from(packet.subarray(0x72, 0x7b)).toString('latin1'), 'name\0\0\0\0\0');
    assert.equal(Buffer.from(packet.subarray(0xc2, 0x112)).toString('latin1'), `${'p'.repeat(79)}\0`);
    assert.throws(() => htmlZsendPacket(text('a'), text('b'.repeat(80)), text('c')), RangeError);
    assert.throws(() => htmlZsendPacket(text('a'), text('b')), TypeError);
});
