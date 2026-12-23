// 실제 cpppj 메타 실행에서 남긴 CameraRig·IslandRig 필드와 26h 배치·투영 전역 추적(E3003·E3006)을 elecpj 구현으로 재생해 float 비트를 대조한다(EL-9-19).
// fixture는 elecpj/tools/smoke-meta-rig-trace.mjs가 cpppj의 시험 전용 `test-meta-rig-trace` 단계(CP1558)로 남긴 행을 gzip한 것이다.
// 두 앱의 절대 게임 시각이 달라 실측끼리는 1/30초 하위 단계 경계가 몇 프레임 엇갈리므로, cpp의 시각 열을 그대로 넣어 재생한다. (2026-12-24 E3003 추가, E3006 전역 행·제3 참가자 섬 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { NativeCameraRig } from '../src/network/native-camera-rig.js';
import { NativeSpring3d } from '../src/network/native-spring-3d.js';
import { MetaProjectionCamera } from '../src/network/native-meta-projection.js';

// fixture를 풀고 메타데이터의 SHA-256과 맞춘 뒤 행 종류별 열로 나눈다.
const packed = fs.readFileSync(new URL('./fixtures/meta-rig-trace-cpp-20261224.tsv.gz', import.meta.url));
const metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/meta-rig-trace-cpp-20261224.tsv.gz.json', import.meta.url), 'utf8'));
const raw = gunzipSync(packed), lines = raw.toString('utf8').split('\n');
const rows = lines.filter(line => line.startsWith('rig\t')).map(line => line.split('\t')), metas = lines.filter(line => line.startsWith('meta\t')).map(line => line.split('\t'));
// 행의 게임 시각 비트(16진 double)를 값으로 바꾼다.
const timeOf = row => Buffer.from(row[2].padStart(16, '0'), 'hex').readDoubleBE(0);
// 같은 종류·부모 객체의 Rig 행들이다(부모 16=cpp 자기 섬, 24=제3 참가자 dotnetpj 섬).
const instance = (kind, parent) => rows.filter(row => row[4] === kind && row[6] === parent);
// 카메라 Rig 프레임별 높이(0x24)다. 섬 Rig가 먼저 실행되므로 직전 프레임 값을 읽는다.
const heights = new Map(instance('camera', '16').map(row => [row[1], Buffer.from(row[7], 'hex').readFloatLE(0x24)]));

// 섬 Rig 행들의 spring(+0x10..0x6c)을 직전 행에서 한 프레임씩 진행해 다음 행과 비교하고 진행한 단계 수를 돌려준다. 완료 프레임과 연속이 끊긴 곳은 건너뛴다.
function replayIsland(islandRows) {
    let steps = 0;
    // 연속한 두 행마다 직전 바이트에서 같은 시각으로 한 번 진행한다.
    for (let index = 1; index < islandRows.length; index += 1) {
        const previous = Buffer.from(islandRows[index - 1][7], 'hex'), next = Buffer.from(islandRows[index][7], 'hex');
        if (Number(islandRows[index][1]) !== Number(islandRows[index - 1][1]) + 1 || (previous.readUInt32LE(0x28) & 0x60000000) === 0x60000000) continue; // 새 인스턴스·완료 프레임이다.
        const bytes = new Uint8Array(previous.subarray(0x10, 0x6c)), height = heights.get(String(Number(islandRows[index][1]) - 1)) ?? 0;
        new NativeSpring3d(bytes, { now: () => timeOf(islandRows[index]), fast: () => 0, cameraHeight: () => height }).advance();
        assert.deepEqual(Buffer.from(bytes), next.subarray(0x10, 0x6c), `프레임 ${islandRows[index][1]}`); steps += 1;
    }
    return steps;
}

test('E3006 fixture는 기록한 SHA-256과 같고 cpp 카메라·자기 섬·제3 참가자 섬 Rig와 전역 행을 담는다', () => {
    assert.equal(crypto.createHash('sha256').update(packed).digest('hex'), metadata.sha256);
    assert.equal(crypto.createHash('sha256').update(raw).digest('hex'), metadata.rawSha256);
    assert.equal(instance('camera', '16').length, 280); assert.equal(instance('island', '16').length, 282); assert.equal(instance('island', '24').length, 560); assert.equal(metas.length, 213);
});

test('cpp 실측 자기 진입 CameraRig(-12→0)를 같은 시각 열로 재생하면 필드 전체가 비트 일치한다', () => {
    const cameraRows = instance('camera', '16'), camera = new MetaProjectionCamera(), refresh = { value: 0 }, rebuild = { value: 0 }; let now = timeOf(cameraRows[0]);
    const rig = new NativeCameraRig(-12, 0, { camera, refresh, rebuild, spring: { now: () => now, fast: () => 0, cameraHeight: () => camera.height } }, { denominator: () => {} });
    let compared = 0;
    // 생성 프레임과 같은 시각으로 첫 진행을 하고 매 행을 비교한다. 토큰(4~11)은 앱별 Form/부모 번호라 뺀다.
    for (const row of cameraRows) {
        const expected = Buffer.from(row[7], 'hex');
        now = timeOf(row); rig.runFrame();
        const actual = Buffer.from(rig.fields());
        assert.deepEqual([actual.subarray(0, 4), actual.subarray(12)], [expected.subarray(0, 4), expected.subarray(12)], `프레임 ${row[1]}`);
        assert.equal(camera.height, expected.readFloatLE(0x24)); compared += 1;
    }
    assert.equal(compared, 280);
});

test('cpp 실측 섬 IslandRig(자기 섬·제3 참가자 섬)의 spring은 직전 행에서 한 프레임씩 진행하면 매 프레임 비트 일치한다', () => {
    assert.equal(replayIsland(instance('island', '16')), 281);
    assert.equal(replayIsland(instance('island', '24')), 558); // 하강 진입 279 + 이탈 하강 279다.
    // 완료 뒤 자기 섬 객체 좌표(+0xe·+0x12)는 Rig 목표(0x1c·0x20) 비트와 같다.
    const last = instance('island', '16').at(-1), object = Buffer.from(last[8], 'hex'), fields = Buffer.from(last[7], 'hex');
    assert.deepEqual(object.subarray(0xe, 0x16), fields.subarray(0x1c, 0x24));
});

test('cpp 실측 26h 배치·투영 전역의 상태 전이 213개는 같은 실행의 elecpj 전이와 같은 해시이고 최종값은 원문 보정값이다', () => {
    const bodies = metas.map(row => row.slice(3).join('\t')).join('\n');
    assert.equal(crypto.createHash('sha256').update(bodies).digest('hex'), metadata.elecMetaBodiesSha256);
    const last = metas.at(-1);
    // mode1·초기화1, 보정 완료 뒤 기준 높이 60(0x42700000)과 sin=cos=0.7071068(0x3f3504f3)이다.
    assert.deepEqual([last[3], last[4], last[13], last[14], last[17], last[18]], ['1', '1', '3f3504f3', '3f3504f3', '1', '42700000']);
});
