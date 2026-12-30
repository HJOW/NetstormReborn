// 실제 JS Client 초기화의 SP·시계 준비를 같은 실행의 C++ 최초 시각 호출과 대조한다. 게임/창을 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { ClientTimeSource } from '../../webpj/www/core/client-time-source.js';
import { CppTimeTapeSource } from '../tools/cpp-time-tape.mjs';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { replayCppRuntimeStartup, withCppRuntimeClockSources } from '../tools/cpp-runtime-startup-replay.mjs'; // 실제 첫 캡처의 OS 준비와 게임 갱신을 구별한다.

test('JS 실제 Runtime과 지연 원점 준비는 세 C++ 시작의 SP 난수·시각 호출 순서를 보존한다', async () => {
    const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));
    const methods = ['milliseconds', 'unixSeconds', 'advanceFixed'], original = Object.fromEntries(methods.map(name => [name, ClientTimeSource.prototype[name]]));
    try {
        // 각 실제 시작의 공급원을 하나씩 빌리고 모든 원본 함수는 마지막에 복구한다.
        for (const client of input.clients) {
            const tape = new CppTimeTapeSource(client.timeTape), app = new Netstorm();
            // 새 ClientTimeSource도 같은 관측을 소비하게 하되 결과·SP·시드·프레임은 직접 쓰지 않는다.
            for (const name of methods) ClientTimeSource.prototype[name] = function () { return tape[name](); };
            app._initializeClientRuntime(false, true);
            assert.equal(tape.position().consumed, 1); assert.equal(tape.position().nextKind, 3);
            assert.throws(() => app._gameClock.captureFrame(), /원점 준비 전/u); assert.equal(tape.position().consumed, 1);
            // 원본 창 준비에서 실행한 두 OS 메시지 펌프 사건은 바깥 드라이버가 명시 소비한다. JS 게임 프레임으로 세지 않는다.
            tape.advanceFixed(); tape.advanceFixed();
            assert.equal(await app._gameClock.prepareOrigin({ wait: async () => {} }), true);
            assert.equal(app._gameClock.time().number, 1); assert.equal(tape.position().nextKind, 3);
            const first = client.frameTable.rows[0]; // C++ 첫 주루프 갱신 전의 원문 두 난수 상태다.
            assert.deepEqual([app._clientRandom.game.state, app._clientRandom.crt.state], [first.gameRandom, first.crtRandom]);
            assert.equal(app._gameClock.time().game, app._gameClock.time().wall);
        }
    } finally { Object.assign(ClientTimeSource.prototype, original); }
});

test('실제 JS 첫 주루프 캡처의 세 시각 비트·프레임·난수는 C++ 세 시작과 같다', async () => {
    const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));
    const originals = Object.fromEntries(['milliseconds', 'unixSeconds', 'advanceFixed'].map(name => [name, ClientTimeSource.prototype[name]]));
    // 서로 다른 세 실행의 처음 관측을 합치지 않고 각각 전체 비트와 소비 위치를 확인한다.
    for (const client of input.clients) {
        const result = await replayCppRuntimeStartup(client), first = client.frameTable.rows[0];
        assert.equal(result.frame.number, first.frame); assert.deepEqual(result.bits, [first.gameBits, first.wallBits, first.deltaBits]);
        assert.deepEqual(result.random, { game: first.gameRandom, crt: first.crtRandom }); assert.equal(result.position.consumed, first.offset);
        assert.equal(result.origin.number, 1); assert.ok(result.windowsPrelude.length >= 2);
    }
    // 실패 경로에서도 같은 원래 공급 장치로 되돌아가 후속 앱에 기록 시각이 새지 않아야 한다.
    const invalid = { ...input.clients[0], frameTable: { rows: [{ ...input.clients[0].frameTable.rows[0], offset: 4 }] } };
    await assert.rejects(replayCppRuntimeStartup(invalid), /위치를 넘었습니다/u);
    assert.deepEqual(Object.fromEntries(Object.keys(originals).map(name => [name, ClientTimeSource.prototype[name]])), originals);
});

test('실제 앱/자산 재생 장치의 오류와 중첩 대여는 원래 시각 공급원을 보존한다', async () => {
    const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url))), client = input.clients[0];
    const original = ClientTimeSource.prototype.milliseconds;
    await assert.rejects(replayCppRuntimeStartup(client, { createApp: () => ({}) }), /실제 Netstorm/u);
    await assert.rejects(replayCppRuntimeStartup(client, { prepareAssets: true }), /장치 계약/u);
    await assert.rejects(replayCppRuntimeStartup(client, { prepareAssets: async () => {
        await assert.rejects(replayCppRuntimeStartup(client), /중첩 대여/u); throw new Error('실제 자산 오류');
    } }), /실제 자산 오류/u);
    assert.equal(ClientTimeSource.prototype.milliseconds, original);
});


test('다중 Runtime의 미등록 공급원과 종료된 범위는 다른 Client의 시각/앱을 소비하지 않는다', async () => {
    const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));
    const original = ClientTimeSource.prototype.milliseconds; let savedScope, constructed = 0;
    await assert.rejects(withCppRuntimeClockSources(null), /실행 장치 계약/u);
    await withCppRuntimeClockSources(async scope => {
        savedScope = scope;
        const clients = []; // 실제 Runtime을 먼저 모두 생성하고 반대 순서의 실제 OS 전진 공급원을 관찰한다.
        // 모든 Client의 Runtime을 먼저 만든다.
        for (const client of input.clients) clients.push(await scope.start(client, { afterCapture: (app, tape) => ({ app, tape }) }));
        const positions = clients.map(result => result.body.tape.position().consumed);
        assert.throws(() => new ClientTimeSource().unixSeconds(), /등록되지 않은 실제 공급원/u);
        assert.deepEqual(clients.map(result => result.body.tape.position().consumed), positions);
        // 생성 순서와 다른 순서로 시각을 진행해 해당 Client의 위치만 늘어나는지 본다.
        for (const index of [2, 0, 1]) {
            const before = clients.map(result => result.body.tape.position().consumed);
            assert.equal(clients[index].body.tape.position().nextKind, 3);
            clients[index].body.app._modTimeSource.advanceFixed();
            assert.deepEqual(clients.map(result => result.body.tape.position().consumed), before.map((position, other) => position + Number(index === other)));
        }
    });
    assert.equal(ClientTimeSource.prototype.milliseconds, original);
    assert.throws(() => savedScope.start(input.clients[0], { createApp: () => { constructed++; return new Netstorm(); } }), /종료된 범위/u);
    assert.equal(constructed, 0); // 종료된 범위는 새 실제 앱 생성보다 먼저 거부한다.
    await assert.rejects(withCppRuntimeClockSources(() => { throw new Error('세 앱 범위 오류'); }), /세 앱 범위 오류/u);
    assert.equal(ClientTimeSource.prototype.milliseconds, original);
});
