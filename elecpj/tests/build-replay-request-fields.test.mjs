// 동일 기록 비교기가 실제 요청의 헤더·미작성 바이트를 무시하지 않는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { buildReplayRequestFields } from '../tools/compare-build-replay.mjs';

test('같은 건설 기록 요청은 25바이트 전부와 좌표 비트·WORD 인자를 보존한다', () => {
    const packet = Buffer.from('013e1900a50000b2420000f642030000000000000000000000', 'hex'), value = buildReplayRequestFields(packet);
    assert.equal(value.type, 165); assert.equal(value.argument, 3); assert.equal(value.xBits, 0x42b20000); assert.equal(value.yBits, 0x42f60000);
    assert.equal(value.raw, packet.toString('hex')); assert.equal(value.timeBits, '0000000000000000');
    const changed = Buffer.from(packet); changed[24] = 0x80;
    assert.notEqual(buildReplayRequestFields(changed).raw, value.raw); assert.notEqual(buildReplayRequestFields(changed).timeBits, value.timeBits);
    assert.throws(() => buildReplayRequestFields(packet.subarray(1)), /25바이트/);
    changed[2] = 24; assert.throws(() => buildReplayRequestFields(changed), /머리/);
});
