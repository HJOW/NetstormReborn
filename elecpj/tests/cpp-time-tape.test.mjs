// 실제 C++ 관측 파일의 큰 반복 구간을 펼치지 않고 순서·마감·시계 준비 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { readCppLanReplayInput, replayInputHash } from '../tools/cpp-lan-replay-input.mjs';
import { parseCppTimeTape, CppTimeTapeSource } from '../tools/cpp-time-tape.mjs';
import { prepareClientClockOrigin } from '../../webpj/www/core/client-clock-origin.js';

// 같은 실제 실행의 파일·패킷·슬롯 검증을 먼저 통과시킨 독립 입력이다.
const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-time-e2198/', import.meta.url)));

test('C++ 실제 세 시각 기록은 수억 호출의 종류·값·반복 수와 정상 마감을 보존한다', () => {
    assert.equal(input.clockTapeAvailable, true); assert.equal(input.frameScheduleAvailable, false);
    // Python struct의 독립 전체 집계와 같은 값이어야 하며 억 단위의 호출을 배열로 펼치지 않는다.
    for (const [index, client] of input.clients.entries()) {
        const expected = input.manifest.timeSummary[client.role], parsed = parseCppTimeTape(client.timeTape), source = new CppTimeTapeSource(client.timeTape);
        assert.equal(replayInputHash(client.timeTape), expected.sha256);
        assert.equal(client.timeTape.length, expected.bytes); assert.equal(parsed.calls, expected.calls); assert.equal(parsed.segments.length, expected.segments);
        assert.equal(parsed.calls, [1024367382, 961361667, 824360087][index]);
        assert.equal(source.remaining, expected.calls); assert.equal(source.unixSeconds(), [1797156994, 1797157005, 1797157016][index]);
        const position = source.position(); assert.throws(() => source.milliseconds(), /순서 불일치/u); assert.deepEqual(source.position(), position);
        source.advanceFixed(); source.advanceFixed(); assert.equal(source.milliseconds(), [162464000, 162475062, 162486031][index]);
        assert.equal(source.remaining, expected.calls - 4);
    }
});

test('JS 원점 준비는 실제 C++ 최초 밀리초부터 초 경계까지 같은 시각 호출을 소비한다', async () => {
    // 생성 이전 SP 초기화와 메시지 펌프의 세 실제 호출만 먼저 소비하고 원점 알고리즘은 제품 함수를 쓴다.
    for (const client of input.clients) {
        const source = new CppTimeTapeSource(client.timeTape); source.unixSeconds(); source.advanceFixed(); source.advanceFixed();
        const origin = await prepareClientClockOrigin(source, { wait: async () => {} });
        assert.equal(origin.initialCapture, true); assert.ok(origin.originMilliseconds > 0); assert.ok(origin.baseSeconds > 0);
        assert.equal(source.milliseconds(), origin.originMilliseconds);
        assert.equal(source.position().nextKind, 3);
    }
});

test('부분 마감·잘못된 호출·영 반복·정상 마감 뒤 자료는 실제 시각 기록으로 거부한다', () => {
    const original = input.clients[0].timeTape;
    assert.throws(() => parseCppTimeTape(null), TypeError);
    assert.throws(() => parseCppTimeTape(original.subarray(0, original.length - 1)), /길이/u);
    assert.throws(() => parseCppTimeTape(original.subarray(0, original.length - 14)), /마감/u);
    // 각 손상은 독립 사본에서 한 위치만 바꾸고 원본 fixture는 보존한다.
    for (const [offset, value, message] of [[8, 9, /종류/u], [18, 0, /반복/u], [original.length - 4, 1, /종료/u]]) {
        const changed = Buffer.from(original); changed[offset] = value; assert.throws(() => parseCppTimeTape(changed), message);
    }
    assert.throws(() => parseCppTimeTape(Buffer.concat([original, Buffer.alloc(14)])), /종료/u);
});
