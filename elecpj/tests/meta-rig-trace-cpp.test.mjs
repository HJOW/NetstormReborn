// 실제 cpppj 메타 실행에서 남긴 CameraRig·IslandRig 필드 추적(E3003)을 elecpj Rig 구현으로 재생해 float 비트를 대조한다(EL-9-19).
// fixture는 elecpj/tools/smoke-meta-rig-trace.mjs가 cpppj의 시험 전용 `test-meta-rig-trace` 단계로 남긴 행을 gzip한 것이다.
// 두 앱의 절대 게임 시각이 달라 실측끼리는 1/30초 하위 단계 경계가 몇 프레임 엇갈리므로, cpp의 시각 열을 그대로 넣어 재생한다. (2026-12-24 E3003 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { NativeCameraRig } from '../src/network/native-camera-rig.js';
import { NativeSpring3d } from '../src/network/native-spring-3d.js';
import { MetaProjectionCamera } from '../src/network/native-meta-projection.js';

// fixture를 풀고 메타데이터의 SHA-256과 맞춘 뒤 rig 행만 열로 나눈다.
const packed = fs.readFileSync(new URL('./fixtures/meta-rig-trace-cpp-20261224.tsv.gz', import.meta.url));
const metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/meta-rig-trace-cpp-20261224.tsv.gz.json', import.meta.url), 'utf8'));
const raw = gunzipSync(packed), rows = raw.toString('utf8').split('\n').filter(line => line.startsWith('rig\t')).map(line => line.split('\t'));
// 행의 게임 시각 비트(16진 double)를 값으로 바꾼다.
const timeOf = row => Buffer.from(row[2].padStart(16, '0'), 'hex').readDoubleBE(0);
// 같은 pid·부모의 한 Rig 인스턴스 행들이다.
const instance = (kind, pid) => rows.filter(row => row[4] === kind && row[3] === pid);

test('E3003 fixture는 기록한 SHA-256과 같고 cpp 카메라·섬 Rig 행을 담는다', () => {
    assert.equal(crypto.createHash('sha256').update(packed).digest('hex'), metadata.sha256);
    assert.equal(crypto.createHash('sha256').update(raw).digest('hex'), metadata.rawSha256);
    assert.equal(instance('camera', '2').length, 280); assert.equal(instance('island', '1').length, 282);
});

test('cpp 실측 자기 진입 CameraRig(-12→0)를 같은 시각 열로 재생하면 필드 전체가 비트 일치한다', () => {
    const cameraRows = instance('camera', '2'), camera = new MetaProjectionCamera(), refresh = { value: 0 }, rebuild = { value: 0 }; let now = timeOf(cameraRows[0]);
    const rig = new NativeCameraRig(-12, 0, { camera, refresh, rebuild, spring: { now: () => now, fast: () => 0, cameraHeight: () => camera.height } }, { denominator: () => {} });
    let compared = 0;
    // 생성 프레임과 같은 시각으로 첫 진행을 하고, 완료(0x60000000) 프레임 전까지 매 행을 비교한다. 토큰(4~11)은 앱별 Form/부모 번호라 뺀다.
    for (const row of cameraRows) {
        const expected = Buffer.from(row[7], 'hex');
        if ((Buffer.from(rig.fields()).readUInt32LE(0x28) & 0x60000000) === 0x60000000) { assert.deepEqual(expected.subarray(12), Buffer.from(rig.fields()).subarray(12), '완료 뒤 행은 직전 필드 그대로'); break; }
        now = timeOf(row); rig.runFrame();
        const actual = Buffer.from(rig.fields());
        assert.deepEqual([actual.subarray(0, 4), actual.subarray(12)], [expected.subarray(0, 4), expected.subarray(12)], `프레임 ${row[1]}`);
        assert.equal(camera.height, expected.readFloatLE(0x24)); compared += 1;
    }
    assert.equal(compared, 280);
});

test('cpp 실측 자기 섬 IslandRig의 spring은 직전 행에서 한 프레임씩 진행하면 매 프레임 비트 일치한다', () => {
    const islandRows = instance('island', '1'), heights = new Map(instance('camera', '2').map(row => [row[1], Buffer.from(row[7], 'hex').readFloatLE(0x24)]));
    let steps = 0;
    // 섬 Rig(pid1)는 카메라 Rig(pid2)보다 먼저 실행되므로 flag 10h의 카메라 높이는 직전 프레임 값이다(없으면 0).
    for (let index = 1; index < islandRows.length; index += 1) {
        const previous = Buffer.from(islandRows[index - 1][7], 'hex'), next = Buffer.from(islandRows[index][7], 'hex');
        if ((previous.readUInt32LE(0x28) & 0x60000000) === 0x60000000) break; // 완료 프레임은 spring을 진행하지 않는다.
        const bytes = new Uint8Array(previous.subarray(0x10, 0x6c)), height = heights.get(String(Number(islandRows[index][1]) - 1)) ?? 0;
        new NativeSpring3d(bytes, { now: () => timeOf(islandRows[index]), fast: () => 0, cameraHeight: () => height }).advance();
        assert.deepEqual(Buffer.from(bytes), next.subarray(0x10, 0x6c), `프레임 ${islandRows[index][1]}`); steps += 1;
    }
    assert.equal(steps, 281);
    // 완료 뒤 부모 객체 좌표(+0xe·+0x12)는 Rig 목표(0x1c·0x20) 비트와 같다.
    const last = islandRows.at(-1), object = Buffer.from(last[8], 'hex'), fields = Buffer.from(last[7], 'hex');
    assert.deepEqual(object.subarray(0xe, 0x16), fields.subarray(0x1c, 0x24));
});
