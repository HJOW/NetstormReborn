// 실제 CPP 실행에서 채집한 모델 관측 해시를 재생하여 공개 값·600BYTE·보존형 저장을 함께 검사한다.
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { makeScenarioOriginalReader, scenarioDigest, scenarioModelRows, scenarioSampleBytes } from './scenario-model-oracle-support.mjs';

test('CPP 시나리오 모델 원본32·경계56사례의12551행/저장 바이트와 일치한다', () => {
    const bytes = fs.readFileSync(new URL('./fixtures/editor-scenario-model-cpp.json', import.meta.url));
    assert.equal(scenarioDigest(bytes), 'e7796c4ed2b81108a59d6674cf6a716e7240012571160eb401f4d5b89d827aa7');
    const fixture = JSON.parse(bytes), original = makeScenarioOriginalReader();
    assert.equal(fixture.schema, 1); assert.equal(fixture.cases.length, 88); assert.equal(fixture.cases.filter((item) => item.original).length, 32);
    assert.equal(fixture.cases.reduce((sum, item) => sum + item.rows, 0), 12551);
    for (const sample of fixture.cases) { // 독립 CPP 관측값과 현재 JS 결과를 입력별로 비교하고 입력 무변경도 확인한다.
        const input = scenarioSampleBytes(sample, original); assert.equal(scenarioDigest(input), sample.inputSha256, sample.id + ' 입력');
        const actual = scenarioModelRows(sample, input); assert.equal(actual.trimEnd().split('\n').length, sample.rows, sample.id + ' 행 수');
        assert.equal(scenarioDigest(actual), sample.nativeSha256, sample.id + ' 실제 CPP 관측'); assert.equal(scenarioDigest(input), sample.inputSha256, sample.id + ' 원문 보존');
    }
});
