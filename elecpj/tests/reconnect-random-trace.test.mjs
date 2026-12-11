// 실제 세 Client 재입장에서 기록하고 C++ GameRandom 본문으로 전수 대조한 입력·반환·상태를 재생한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { GameRandom } from '../../webpj/www/core/random.js';

// 실제 원격 World 재입장 중 연속 호출의 순서와 매 호출 결과를 검사한다.
test('재접속 게임 난수: 실제 기록 9124호출이 C++ 대조 결과와 같다', () => {
    const trace = JSON.parse(gunzipSync(readFileSync(new URL('./fixtures/reconnect-random-e1986.json.gz', import.meta.url))).toString('utf8'));
    const random = new GameRandom(trace.initial); // 실제 관찰한 재입장 직전 상태다.
    assert.equal(trace.calls.length, 9124);
    for (const [index, [limit, value, state]] of trace.calls.entries()) { // 소비자의 실제 순서·상한과 C++에서 검증한 반환·상태를 보존한다.
        assert.equal(random.next(limit), value, `난수 반환 ${index + 1}`);
        assert.equal(random.state, state, `난수 상태 ${index + 1}`);
    }
    assert.equal(random.state, trace.final);
});
