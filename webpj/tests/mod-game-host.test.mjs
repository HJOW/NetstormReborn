// 실제 Native 참가 처리기로 로그인/AI의 서로 다른 기록과 반납 뒤 잔류 비트를 만든다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { RawPlayerParticipation, PlayerParticipationState } from '../www/core/raw-player-participation.js';
import { InputQueue } from '../www/core/input-queue.js';
import { ModGameHost } from '../www/modding/mod-game-host.js';
import { validateModSnapshot } from '../www/modding/mod-api.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
import { GameRandom } from '../www/core/random.js';
import { floatToBits, bitsToFloat } from './raw-support.mjs';

// 조회 어댑터가 빌리는 Client 외곽만 제공한다. 참가자 기록은 원래 처리기가 직접 만든다.
function makeHost() {
    const records = new Uint8Array(9 * 180), alliances = new Uint32Array(81), moneyReads = [], state = new PlayerParticipationState();
    const participation = new RawPlayerParticipation(records, alliances, new Uint8Array(9), state, { assignConnection() {}, destructBrain() {}, freeBrain() {}, assertion() { throw new Error('예상하지 않은 Native 단정'); } });
    participation.checkLogin(1, 1); participation.attachBrain(2, 123);
    const spState = { initialized: true }, session = { localConnectionReady: () => true, spStorage: () => spState, playerRecords: () => records, alliances: () => alliances, sp: (owner) => { moneyReads.push(owner); return owner * 1000; }, localOwner: () => 1, core: () => ({ pool: { capacity: 5 } }), participation: () => participation };
    const world = { connecting: false, session: () => session, mapView: () => ({ left: 85, top: 0, right: 1024, bottom: 768 }), selected: () => 0 };
    const app = { _campaignDisplayActive: () => true, _clientInputQueue: new InputQueue(), _campaignWorld: world, _clientRandom: { fortCoreSeed: 1 }, _layout: { logicalWidth: 1024, logicalHeight: 768 }, _clientGuide: { current: () => ({ script: { name: 'TheWarBegins' } }) }, _gameClock: { time: () => ({ game: 0 }), paused: () => false } };
    return { host: new ModGameHost(app), app, session, records, alliances, participation, moneyReads, spState };
}

test('모드 조회: 로그인 없는 실제 AI도 포함하고 반납 뒤 남은 AI bit는 제외한다', () => {
    const { host, records, participation, moneyReads } = makeHost(), flags = new DataView(records.buffer);
    assert.equal(flags.getUint32(2 * 180 + 0x50, true), 0x20); assert.equal(participation.brain(2), 123);
    const snapshot = host.snapshot(); assert.deepEqual(snapshot.players.map((player) => player.owner), [1, 2]); assert.deepEqual(snapshot.players.map((player) => player.stormPower), [1000, 2000]); assert.deepEqual(moneyReads, [1, 2]);
    participation.removeBrain(2); assert.equal(flags.getUint32(2 * 180 + 0x50, true), 0x20); assert.equal(participation.brain(2), 0);
    moneyReads.length = 0; assert.deepEqual(host.snapshot().players.map((player) => player.owner), [1]); assert.deepEqual(moneyReads, [1]); host.dispose();
});

test('모드 조회: 방향 동맹·로그인 참가자는 유지하고 사본 수정이 Native 기록을 바꾸지 않는다', () => {
    const { host, records, alliances, participation } = makeHost(); participation.checkLogin(3, 3); participation.setAlliance(1, 1 << 2);
    const before = records.slice(), beforeAllies = alliances.slice(), snapshot = host.snapshot();
    assert.deepEqual(snapshot.players.map((player) => player.owner), [1, 2, 3]); assert.deepEqual(snapshot.players[0].allies, [2]); assert.deepEqual(snapshot.players[1].allies, []);
    snapshot.players[0].allies.length = 0; snapshot.players[1].stormPower = 0;
    assert.deepEqual(host.snapshot().players[0].allies, [2]); assert.equal(host.snapshot().players[1].stormPower, 2000); assert.deepEqual(records, before); assert.deepEqual(alliances, beforeAllies); host.dispose();
});

test('모드 조회: SP 초기화 전에는 참가자 금액을 읽어서 초기화하지 않는다', () => {
    const { host, spState, moneyReads } = makeHost(); spState.initialized = false;
    assert.equal(host.snapshot().state.sessionId, null); assert.deepEqual(host.snapshot().players, []); assert.deepEqual(moneyReads, []);
    spState.initialized = true; assert.deepEqual(host.snapshot().players.map((player) => player.owner), [1, 2]); host.dispose();
});

test('Guide 반납 뒤 World가 잠시 남아도 종료된 미션을 노출하지 않는다', () => {
    const { host, app } = makeHost(); assert.equal(host.snapshot().state.sessionId, 'session-1'); app._clientGuide.current = () => null;
    assert.equal(host.snapshot().state.sessionId, null); assert.deepEqual(host.snapshot().players, []); host.dispose();
});

// DOM 패널은 Gump 토큰 대신 자체 존재 상태로 입력을 차단한다.
test('웹 모드 관리 패널이 열려 있으면 게임 정지 판정과 독립적으로 모드 입력을 막는다', () => {
    const { host, app } = makeHost(); app._modPanel = {};
    assert.equal(app._gameClock.paused(), false); assert.equal(host.inputBlocked(), true); host.dispose();
});

// 실제 분산 float 지갑의 조회만 공개 정수로 바꾸고 저장 비트·공용 난수는 보존한다.
test('모드 SP 사본: 음수·소수·부호0·uint32 경계에서 지갑과 난수가 불변', () => {
    const { host, session } = makeHost(), random = new GameRandom(123), store = new ScrambledSpStore(random, () => 123);
    store.set(1, floatToBits(1000)); session.spStorage = () => store; session.sp = owner => bitsToFloat(store.get(owner));
    // CPP1462의 유한 입력과 같은 경계다. 실제 float 저장 반올림도 통과시킨다.
    for (const [raw, expected] of [[-600.5, 0], [-1, 0], [-0, 0], [0, 0], [0.75, 0], [775.75, 775], [5000, 5000], [4294967040, 4294967040], [4294967295, 4294967295], [4294967296, 4294967295], [1e30, 4294967295]]) {
        store.set(2, floatToBits(raw)); const seed = random.state, bits = store.get(2), pools = store.pools();
        const snapshot = host.snapshot();
        assert.equal(snapshot.players[1].stormPower, expected, String(raw));
        assert.equal(store.get(2), bits); assert.equal(random.state, seed); assert.deepEqual(store.pools(), pools);
        snapshot.players[1].stormPower = 123; assert.equal(store.get(2), bits);
    }
    host.dispose();
});

// 비유한 내부 상태는 사본 정규화로 숨기지 않는다.
test('모드 SP 사본: NaN·양/음 무한대는 명시 오류이며 조회 뒤 지갑 복구 불필요', () => {
    const { host, session } = makeHost();
    // SP가 NaN이나 무한대이면 스냅샷 생성이 invalidArgument로 실패하는지 확인한다.
    for (const raw of [NaN, Infinity, -Infinity]) {
        session.sp = () => raw;
        assert.throws(() => host.snapshot(), error => error.code === 'invalidArgument' && /유한/u.test(error.message));
    }
    session.sp = () => 5000; assert.equal(host.snapshot().players[1].stormPower, 5000); host.dispose();
});

// 정규화는 호스트 읽기에만 적용한다. 외부에서 들어오는 공개 상태는 여전히 엄격하다.
test('모드 외부 SP 상태: 음수·소수·상한 초과를 계속 거부한다', () => {
    const { host } = makeHost();
    // 음수·소수·32비트 초과 SP를 담은 스냅샷은 검증에서 거부되는지 확인한다.
    for (const raw of [-1, 0.75, 4294967296]) {
        const snapshot = host.snapshot(); snapshot.players[0].stormPower = raw;
        assert.throws(() => validateModSnapshot(snapshot), error => error.code === 'invalidArgument');
    }
    host.dispose();
});

// LAN 시각 동기화가 Native 게임 시각을 되돌려도 모드 상태 사본은 단조로 유지되고, 새 세션에서만 0부터 다시 공개한다(cpppj ModGameClock, 2026-12-23 E2974).
test('모드 게임 시각: 뒤로 간 관측은 이전 공개 값을 유지하고 세션 교체 때만 초기화한다', () => {
    const { host, app } = makeHost(); let game = -1; app._gameClock.time = () => ({ game });
    assert.equal(host.snapshot().state.gameSeconds, 0); game = 10; assert.equal(host.snapshot().state.gameSeconds, 10);
    game = 7.5; assert.equal(host.snapshot().state.gameSeconds, 10); assert.equal(host.clockHeldObservations, 1);
    game = 12.25; assert.equal(host.snapshot().state.gameSeconds, 12.25); assert.equal(host.clockHeldObservations, 1);
    const previous = app._campaignWorld; app._campaignWorld = { ...previous }; game = 3; // 다른 World(새 세션)는 공개 시각을 0부터 다시 잰다.
    assert.equal(host.snapshot().state.gameSeconds, 3); assert.equal(host.clockHeldObservations, 0); host.dispose();
});
