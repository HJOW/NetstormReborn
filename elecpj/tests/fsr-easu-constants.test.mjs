// C++ 공식 CPU 함수가 출력한 독립 비트 자료로 상수의 연산 순서와 정밀도를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { computeFsrEasuConstants } from '../src/platform/fsr-upscaler.js';

// 원본 상수·공식 헤더·관측 도구의 출처와 실제 결과 바이트를 확인한다.
test('FSR EASU 상수는 C++ CPU 19입력의 uint32 비트와 모두 같다', () => {
    // 문자열 소스만 LF로 정규화하며 TSV 관측 바이트는 그대로 검사한다.
    const fixture = new URL('./fixtures/fsr-easu-cpu-e2192.tsv', import.meta.url), bytes = fs.readFileSync(fixture);
    const metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/fsr-easu-cpu-e2192.json', import.meta.url), 'utf8'));
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    // 다른 컴퓨터에서도 같은 원본 코드로 얻은 관측인지 확인한다.
    for (const [name, hash] of Object.entries(metadata.sources)) {
        const source = fs.readFileSync(new URL('../../' + name, import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
        assert.equal(createHash('sha256').update(source).digest('hex'), hash, name);
    }
    // CPU 결과를 각 네 치수의 입력과 정확히 16개 상수로 분리한다.
    const rows = bytes.toString('utf8').trim().split(/\r?\n/u);
    assert.equal(rows.length, 19);
    // 12개 제품 해상도·작은 화면·비정수 배율을 각각 독립 비교한다.
    for (const row of rows) {
        const values = row.trim().split('\t').map(Number), dimensions = values.slice(0, 4);
        assert.equal(values.length, 20);
        assert.deepEqual([...computeFsrEasuConstants(...dimensions)], values.slice(4), dimensions.join('x'));
    }
});

// 공식 함수에 의미 없는 크기는 GPU에 올리기 전에 거절한다.
test('FSR EASU 상수는 잘못된 크기를 거절하고 호출마다 독립 버퍼를 만든다', () => {
    // 각 차원에 잘못된 값을 하나씩 넣어 모든 입력 관문을 검사한다.
    for (let index = 0; index < 4; index++) {
        // 유한 정수 조건과 양수 조건을 서로 다른 실패 값으로 확인한다.
        for (const invalid of [0, -1, 0.5, Infinity, NaN, Number.MAX_SAFE_INTEGER + 1]) {
            const dimensions = [1280, 720, 3840, 2160]; dimensions[index] = invalid;
            assert.throws(() => computeFsrEasuConstants(...dimensions), RangeError);
        }
    }
    // 전송한 버퍼의 외부 변경이 다음 계산에 영향을 주지 않는다.
    const first = computeFsrEasuConstants(1280, 720, 3840, 2160), second = computeFsrEasuConstants(1280, 720, 3840, 2160);
    first.fill(0); assert.notEqual(second[0], 0); assert.notEqual(first.buffer, second.buffer);
});
