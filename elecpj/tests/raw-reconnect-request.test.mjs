// 재접속 요청 인계(준비 캡슐/routes의 reconnect·recovery 요청과 next[31] 경로 해석)를 검사한다. 월드/소켓을 만들지 않는다. (2026-12-09 WB04-E1873)
import test from 'node:test';
import assert from 'node:assert/strict';
import { ReconnectReadRejected, rejectColdReconnectTakeover, queueReconnectBattleWorld, reconnectBattleRoutes, createReconnectBattleWorldRequest } from '../src/network/raw-reconnect-request.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';

// 이 시험이 만드는 값만 사용한다. 실제 전투/소켓/파일은 사용하지 않는다.
function handleBytes(text) {
    const bytes = new Uint8Array(64), encoded = new TextEncoder().encode(text);
    bytes.set(encoded.subarray(0, 63));
    return bytes;
}
// 재접속 요청 시험용 준비 캡슐을 만들며 overrides로 값을 바꾼다.
function preparedFixture(overrides = {}) {
    return {
        battleId: 42, seed: 5,
        routes: new LanBattleRoutes([[2, 81]]),
        frozen: { packages: [], config: { sha256: '0'.repeat(64) } },
        faultedIds: ['a'],
        ...overrides,
    };
}

// 캡처/생성 분리 때문에 실제 포트 해석이 중복 호출되지 않아야 한다.
test('경로 캡처와 요청 생성은 효과가 없고 순수 인계만 포트를 한 번 해석한다', () => {
    // 실제 경로 구현을 그대로 호출하면서 횟수만 기록한다.
    const calls = [];
    // 원래 경로 조회를 그대로 쓰면서 호출을 기록하도록 LanBattleRoutes를 확장한 클래스이다.
    class ObservedRoutes extends LanBattleRoutes {
        // 선택된 실제 subscriber/포트를 원래 조회에 위임한다.
        resolve(subscriber, fallback) { calls.push([subscriber, fallback]); return super.resolve(subscriber, fallback); }
    }
    // 두 생성 단계에 같은 실제 불변 경로를 전달한다.
    const routes = new ObservedRoutes([[2, 81]]), handle = handleBytes('Owner'), next = new Uint32Array(36);
    assert.equal(reconnectBattleRoutes(null, routes), routes);
    assert.equal(createReconnectBattleWorldRequest({ routes, handle }).routes, routes);
    assert.deepEqual(calls, []);
    next[31] = 7001;
    queueReconnectBattleWorld({ routes, handle, next, remoteSubscriber: 2 });
    assert.deepEqual(calls, [[2, 7001]]); assert.equal(next[31], 81);
});

test('cold 인수 takeServer는 복구를 거절하고 읽기를 중단한다', (t) => {
    void t;
    const rejected = [];
    assert.throws(() => rejectColdReconnectTakeover({ reject: (reason) => rejected.push(reason) }), (error) => error instanceof ReconnectReadRejected && error.message === 'coldRecoveryRequiresLivePeer');
    assert.deepEqual(rejected, ['coldRecoveryRequiresLivePeer']);
    assert.throws(() => rejectColdReconnectTakeover(null), /거절 장치 미연결/);
    assert.throws(() => rejectColdReconnectTakeover({}), /거절 장치 미연결/);
    assert.equal(new ReconnectReadRejected().name, 'ReconnectReadRejected');
});

test('경로 없이는 다음 상태를 그대로 두고 reconnect 요청만 만든다', (t) => {
    void t;
    const next = new Uint32Array(36); next[31] = 7001;
    const { next: returned, request } = queueReconnectBattleWorld({ prepared: null, routes: null, remoteSubscriber: 2, next, handle: handleBytes('GeneralOwner') });
    assert.equal(returned, next);
    assert.equal(next[31], 7001);
    assert.deepEqual(request, { routes: null, reconnect: true, handle: 'GeneralOwner' });
});

test('대기실 경로는 원격 후보 포트로 next31을 해석한다', (t) => {
    void t;
    const routes = new LanBattleRoutes([[2, 9999]]);
    const known = new Uint32Array(36); known[31] = 7001;
    assert.equal(queueReconnectBattleWorld({ prepared: null, routes, remoteSubscriber: 2, next: known, handle: handleBytes('Owner') }).next[31], 9999);
    const unknown = new Uint32Array(36); unknown[31] = 7001;
    assert.equal(queueReconnectBattleWorld({ prepared: null, routes, remoteSubscriber: 3, next: unknown, handle: handleBytes('Owner') }).next[31], 7001);
});

test('준비 캡슐은 대기실 경로보다 우선하고 불변 사본으로 인계한다', (t) => {
    void t;
    const prepared = preparedFixture();
    const lobby = new LanBattleRoutes([[2, 9999]]);
    const next = new Uint32Array(36); next[31] = 7001;
    const modBattle = { battleId: 42 };
    const { request } = queueReconnectBattleWorld({ prepared, routes: lobby, remoteSubscriber: 2, next, handle: handleBytes('GeneralOwner'), modBattle });
    assert.equal(next[31], 81);
    assert.equal(request.routes, prepared.routes);
    assert.equal(request.reconnect, true);
    assert.equal(request.handle, 'GeneralOwner');
    assert.notEqual(request.recovery, prepared);
    assert.deepEqual(request.recovery, { battleId: 42, seed: 5, routes: prepared.routes, frozen: prepared.frozen, faultedIds: ['a'] });
    assert.equal(request.mods, prepared.frozen);
    assert.equal(request.modBattleId, 42);
    assert.equal(request.recoverySource, modBattle);
    prepared.faultedIds.push('b');
    assert.deepEqual(request.recovery.faultedIds, ['a']);
});

test('준비 없는 요청은 복구 갈래를 두지 않는다', (t) => {
    void t;
    const next = new Uint32Array(36);
    const { request } = queueReconnectBattleWorld({ prepared: null, routes: new LanBattleRoutes([[2, 81]]), remoteSubscriber: 2, next, handle: handleBytes('Owner') });
    assert.equal('recovery' in request, false);
    assert.equal('mods' in request, false);
    assert.equal('modBattleId' in request, false);
    assert.equal('recoverySource' in request, false);
});

test('이름·상태·인수 계약 위반은 인계 전에 거부한다', (t) => {
    void t;
    const good = { prepared: null, routes: null, remoteSubscriber: 2, next: new Uint32Array(36), handle: handleBytes('Owner') };
    assert.throws(() => queueReconnectBattleWorld({ ...good, remoteSubscriber: -1 }), /DWORD 범위/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, next: new Uint32Array(3) }), /36DWORD/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, next: [0] }), /36DWORD/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, handle: 'Owner' }), /물리 필요/);
    const noNul = new Uint8Array(64); noNul.fill(65);
    assert.throws(() => queueReconnectBattleWorld({ ...good, handle: noNul }), /NUL 누락/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, routes: [[2, 81]] }), /대기실 경로 누락/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, prepared: preparedFixture({ routes: [[2, 81]] }) }), /복구 경로 누락/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, prepared: preparedFixture({ frozen: null }) }), /고정 구성 누락/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, prepared: preparedFixture({ faultedIds: 'a' }) }), /오류 목록 누락/);
    assert.throws(() => queueReconnectBattleWorld({ ...good, prepared: preparedFixture({ battleId: -1 }) }), /DWORD 범위/);
});
