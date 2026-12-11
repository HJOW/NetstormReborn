// 세 실제 초기 Client 관측의 서버 해시 링크 좌표를 같은 C++ 실행 결과와 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { threeInitialHashRows } from '../tools/three-initial-hash-input.mjs';

// 실제 float32 좌표 비트를 산술 변환 없이 읽는다.
function fromBits(bits) { const raw = new DataView(new ArrayBuffer(4)); raw.setUint32(0, bits, true); return raw.getFloat32(0, true); }

// C++ 도구의 각 입력과 출력에 같은 실제 관측을 적용하고 JS 구현도 비교한다.
test('세 Client 초기 서버 링크의 좌표는 C++과 같은 해시 버킷이다', () => {
    const observed = threeInitialHashRows(), lines = fs.readFileSync(new URL('./fixtures/three-initial-hash-cpp-e2006.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t').map(Number));
    assert.equal(observed.length, 14); assert.equal(lines.length, observed.length);
    // 각 원본 입력·세 버킷을 하나씩 대조하고 다른 예측 SID를 같은 객체로 치환하지 않는다.
    for (const [index, values] of observed.entries()) {
        const row = lines[index]; assert.equal(row.length, 18); assert.deepEqual(row.slice(0, 15), values);
        const bucket = offset => SquidHash.bucketIndex(values[offset], fromBits(values[offset + 1]), fromBits(values[offset + 2]));
        assert.notEqual(values[4], values[5]); assert.ok(values[4] > 23001 && values[5] > 23001);
        assert.deepEqual([bucket(6), bucket(9), bucket(12)], row.slice(15)); assert.equal(row[15], row[16]); assert.equal(row[15], row[17]);
    }
});
