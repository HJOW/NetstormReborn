// 공개 CPP39사례의 packet·이전/현재 CS 전체와 callback/부분 실패를 비교한다. 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { createHash } from 'node:crypto';
import { metaBattleOptionsCase } from './native-meta-battle-options-support.mjs';
// 초안은 명시한 경로에서만 읽으며 기본 검사는 Git의 고정 관측 자료를 사용한다.
const file = process.env.NETSTORM_META_OPTIONS_FIXTURE ?? new URL('./fixtures/native-meta-battle-options-cpp-20261206.tsv.gz', import.meta.url), packed = fs.readFileSync(file), bytes = gunzipSync(packed), metadata = JSON.parse(fs.readFileSync(file instanceof URL ? new URL(file.href + '.json') : file + '.json', 'utf8')), rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n').map(line => line.split('\t'));
// UTF-8 원문 오류/trace의 빈 값도 구별한다.
function text(value) { return value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8'); }
test('CPP 메타67h 수신39사례의 압축/전체 BYTE 해시를 보존한다', () => { assert.equal(createHash('sha256').update(packed).digest('hex'), metadata.sha256); assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.rawSha256); assert.equal(rows.length, metadata.cases); });
// 같은 외곽 입력만 구성한 뒤 실제 CPP 결과의 모든 필드/물리를 비교한다.
for (const [kind, name, error, trace, changed, packet, first, current] of rows) test('CPP 메타67h 실제 수신 ' + name, () => {
    assert.equal(kind, 'case'); const result = metaBattleOptionsCase(name), expected = { error: text(error), trace: text(trace), changed: Number(changed), packet, first, current }; assert.deepEqual(result, expected);
});
