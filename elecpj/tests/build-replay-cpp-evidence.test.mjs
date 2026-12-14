// 실제 E2296 기록의 요청·최종 물리와 전체 Session 미일치 범위를 구분해 고정한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { buildReplayRequestFields } from '../tools/compare-build-replay.mjs';

test('실제 C++와 Electron의 같은 기록은 요청25바이트·제단50바이트·등록 관계가 같다', () => {
    const fixture = JSON.parse(fs.readFileSync(new URL('./fixtures/build-replay-cpp-e2296.json', import.meta.url), 'utf8'));
    assert.equal(createHash('sha256').update(fixture.record).digest('hex'), fixture.recordSha256);
    const request = buildReplayRequestFields(Buffer.from(fixture.request.cpp, 'hex'));
    assert.deepEqual(buildReplayRequestFields(Buffer.from(fixture.request.cppReceived, 'hex')), request);
    assert.deepEqual(buildReplayRequestFields(Buffer.from(fixture.request.electron, 'hex')), request);
    assert.equal(fixture.cpp.raw, fixture.electron.raw); assert.equal(Buffer.from(fixture.cpp.raw, 'hex').length, 50);
    // 전역 SID 자체가 아니라 각 실제 Session의 선택·등록이 같은 실제 건물을 가리키는지 확인한다.
    for (const role of ['cpp', 'electron']) {
        const value = fixture[role], raw = Buffer.from(value.raw, 'hex');
        assert.equal(value.selected, value.sid); assert.ok(value.registered.every(sid => sid === value.sid));
        assert.equal(value.exitCode, 0); assert.equal(value.initialHp, 0); assert.equal(value.initialFlags & 1, 1);
        assert.equal(raw.readUInt32LE(0), 0x00507950); assert.equal(raw[10], request.type); assert.equal(raw[40] & 9, 0);
        assert.equal(raw.readUInt32LE(26), 1500); assert.equal(raw.readUInt32LE(14), request.xBits); assert.equal(raw.readUInt32LE(18), request.yBits);
    }
    assert.equal(fixture.cpp.ownerSpBits, fixture.electron.ownerSpBits);
    assert.notEqual(fixture.cpp.sid, fixture.electron.sid);
    assert.ok(fixture.wholeSession.beforeDifferences > 0 && fixture.wholeSession.afterDifferences > 0);
    assert.deepEqual(fixture.wholeSession.ignored, []); assert.notEqual(fixture.wholeSession.cppAfterSha256, fixture.wholeSession.electronAfterSha256);
});
