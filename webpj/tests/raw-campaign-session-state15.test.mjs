// 실제 Session 저장소의 Login 앞단에서 State15 서버 인수(CPP TakeServer 상당)의 순서·상태 기록·거부 경로를 검사한다.
// 게임 실행과 유닛 행동은 수행하지 않고, 전송 함수만 기록용으로 바꾼다. (2026-12-09 WB04-E1874 EL-9e3c1a 신설)
import test from 'node:test';
import assert from 'node:assert/strict';
import { campaignOwners } from './campaign-session-support.mjs';
import { RawCampaignSessionLoginFront } from '../www/core/raw-campaign-session-login-front.js';
import { ARCHIVE_PATH } from '../www/assets/game-data.js';
import { TaffArchive } from '../www/assets/taff.js';
import { decodeOriginalText } from '../www/assets/text-encoding.js';
import { TypeTable } from '../www/assets/type-table.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { parseFort } from '../www/assets/fort.js';
import { loadOriginalForts, readData } from './helpers.mjs';
import { RawCampaignSession } from '../www/core/raw-campaign-session.js';
import { GameAssets } from '../www/assets/game-assets.js';
import { GamePalette } from '../www/assets/palette.js';
import { SoundList } from '../www/audio/sound-list.js';
import { realCaptureAssets } from './capture-assets-support.mjs';

// 실제 Tutorial 1 자산으로 Login 소유자를 준비한다(기존 Login 앞단 시험과 같은 준비 순서).
function serverOwner() {
    const archive = new TaffArchive(readData(ARCHIVE_PATH)), entry = loadOriginalForts(archive).find((candidate) => /thewarbegins.fort$/i.test(candidate.source));
    const fort = parseFort(entry.bytes, createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText))), o = campaignOwners();
    try { o.connectWorldInstall(fort); o.connectOutcome(); o.connectAiBrains(); return o; } catch (error) { o.dispose(); throw error; }
}

// 원문 설정·시각·로그·정리 장치를 호출 순서대로 기록한다. 값은 원문 기본값을 그대로 돌려준다.
function devices(trace) {
    return {
        configInt: (key, fallback) => { trace.push(['config', key]); return fallback; },
        wallSeconds: () => 100.5,
        log: (message) => trace.push(['log', message]),
        clearStatus: (...args) => trace.push(['clear', ...args]),
        observePacket: () => {},
    };
}

// 내부 전송의 serve/connect/send와 레지스트리 closeAll을 기록하되 원래 동작도 그대로 수행한다.
function spyTransport(front, trace) {
    const transport = front.transport, registry = transport.registry, closeAll = registry.closeAll.bind(registry);
    transport.serve = (port) => trace.push(['serve', port]);
    transport.connect = (address, port) => trace.push(['connect', String.fromCharCode(...address.subarray(0, 8)), address.length, port]);
    transport.send = (target, packet) => trace.push(['send', target, packet.slice()]);
    registry.closeAll = () => { trace.push(['closeAll']); closeAll(); };
}

// 사람이 읽을 수 있는 송신 기록 중 63h 지역 패킷만 고른다.
function subscriberPackets(trace) { return trace.filter((item) => item[0] === 'send' && item[2][1] === 0x63); }

test('State15 서버 인수: 실제 Login Run이 CPP 순서로 서버 역할·지역 송신·즉시 16을 만든다', () => {
    const o = serverOwner(), trace = [], front = new RawCampaignSessionLoginFront(o, devices(trace));
    try {
        spyTransport(front, trace);
        const local = o.localStateGlobals, clock = local.clockSynchronization(), view = new DataView(o.players.buffer, o.players.byteOffset, o.players.byteLength);
        // 원문 시계 3DWORD를 0이 아닌 값으로 두어 초기화 뒤 GameTicks 복구를 확인한다.
        clock.connection = 7; clock.replyMode = 3; clock.gameTicks = 4321;
        o.core.processState.server = false; o.state.assetState.writeBoss(false); local.savedGame().value = false;
        // 3번 참여자는 연결 기록(0x2c)이 있고 로그인 표식이 없어 0x102가 되며, 4번 참여자는 모든 flags가 0x702로 줄어든다.
        view.setUint32(3 * 180 + 0x2c, 9, true); view.setUint32(3 * 180 + 0x50, 0x2, true); view.setUint32(4 * 180 + 0x50, 0xffffffff, true);
        const revision = o.revision;
        // 원문 blocks[3][0]=15 와 같은 입력이다. 상태 기계는 State15 갈래에서 front.takeServer를 실행한다.
        local.state().current[0] = 15;
        front.state.run();
        // 상태 기계가 남기는 '로컬 미션 상태 N' 전이 로그는 제외하고, 원문 순서만 비교한다: 로그 → 레지스트리 닫기 → 정리 → 설정 → serve → connect → 63h 송신.
        const order = trace.filter((item) => !(item[0] === 'log' && String(item[1]).startsWith('로컬 미션 상태')));
        assert.deepEqual(order.slice(0, 7).map((item) => item[0]), ['log', 'closeAll', 'clear', 'config', 'serve', 'connect', 'send']);
        assert.equal(order[0][1], 'Server takeover\n');
        assert.deepEqual(order[2], ['clear', 1, 0, 0]);
        assert.deepEqual(order[4], ['serve', 6799]);
        assert.deepEqual(order[5], ['connect', 'zlocal,*', 20, 6799]);
        const [hello] = subscriberPackets(trace);
        assert.equal(hello[1], 9);
        assert.deepEqual([...hello[2].subarray(0, 4)], [1, 0x63, 8, 0]);
        assert.equal(new DataView(hello[2].buffer, hello[2].byteOffset, hello[2].byteLength).getUint32(4, true), o.globals.mySubscriber >>> 0);
        // 상태 쓰기: 서버 역할·Boss·저장 표식과 참여자 flags.
        assert.equal(o.core.processState.server, true);
        assert.equal(o.state.assetState.readBoss(), true);
        assert.equal(local.savedGame().value, true);
        assert.equal(view.getUint32(3 * 180 + 0x50, true), 0x102);
        assert.equal(view.getUint32(4 * 180 + 0x50, true), 0x702);
        // 시계 3DWORD는 초기화 뒤 GameTicks만 원래 값으로 돌아오고, Revision은 한 번 증가한다.
        assert.equal(clock.connection, 0);
        assert.equal(clock.replyMode, 0);
        assert.equal(clock.gameTicks, 4321);
        assert.equal(o.revision, (revision + 1) >>> 0);
        // 원문 RunBody와 같이 즉시 16은 같은 Run 안에서 한 번 현재가 되어 확정 단계에서 phase 16으로 남고(이전 15는 old로 밀린다), 16 몸체는 아무 일도 하지 않아 다음 Poll에서만 소비된다.
        assert.equal(local.state().old[0], 15);
        assert.equal(local.state().phase[0], 16);
        assert.equal(local.state().current[0], 0);
        assert.equal(local.state().immediate[0], 0);
    } finally { front.dispose(); o.dispose(); }
});

test('State15 서버 인수: 수신 callback 중에는 상태를 전혀 쓰지 않고 거부한다', () => {
    const o = serverOwner(), trace = [], front = new RawCampaignSessionLoginFront(o, devices(trace));
    try {
        spyTransport(front, trace);
        // 시작 상태를 명시적으로 꺼 두어 거부 뒤 값이 바뀌지 않았음을 확인한다(기본 소유자는 서버 역할이 켜져 있다).
        o.core.processState.server = false; o.localStateGlobals.savedGame().value = false;
        front.transport.callbacksActive = () => true;
        assert.throws(() => front.takeServer(), /State15 실행 거부/);
        assert.deepEqual(trace, []);
        assert.equal(o.core.processState.server, false);
        assert.equal(o.localStateGlobals.savedGame().value, false);
    } finally { front.dispose(); o.dispose(); }
});

test('State15 서버 인수: 반납한 Login 앞단은 거부한다', () => {
    const o = serverOwner(), trace = [], front = new RawCampaignSessionLoginFront(o, devices(trace));
    try {
        spyTransport(front, trace);
        o.core.processState.server = false;
        front.dispose();
        assert.throws(() => front.takeServer(), /반납한 Session Login 앞단/);
        assert.deepEqual(trace, []);
        assert.equal(o.core.processState.server, false);
    } finally { o.dispose(); }
});

// 외곽 Session 수준의 거부 경로다. 미설치 Session은 Login 없이 서버 인수를 쓰지 않고, 반납 뒤에는 공개 호출도 거부한다.
// 시험 외곽 Session 한 벌이다. 미선택 파일·소리 효과는 호출 지점에서 오류로 남긴다(raw-campaign-session.test.mjs 와 같은 준비).
const captureData = realCaptureAssets(), captureGame = new GameAssets(captureData.table, captureData.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));
// 선택되지 않아야 할 효과가 불리면 오류를 내는 함수이다.
function unusedEffect() { throw new Error('서버 인수 거부 검사에서 선택하지 않은 효과'); }
// 빈 섹션 Fort로 아직 로드하지 않은 Session을 만든다.
function unloadedSession() {
    const fort = { sections: Array.from({ length: 35 }, () => new Uint8Array(0)) };
    return new RawCampaignSession(captureGame, { read: unusedEffect }, fort, 'thewarbegins', {
        unixSeconds: () => 1700000000, soundNames: new SoundList(),
        sound: { wallSeconds: () => 0, play: unusedEffect, playOnceAt: unusedEffect, playLoopAt: unusedEffect, stop: unusedEffect, isPlaying: unusedEffect },
    });
}

test('State15 Session 경로: 미설치 Session은 Login 없이 서버 인수를 거부하고 반납 뒤에도 거부한다', () => {
    const s = unloadedSession();
    try {
        assert.equal(s.loaded, false);
        assert.throws(() => s.takeServerForState(), /실제 Login\/외부 Poll 없는 서버 인수 요청/);
    } finally { s.dispose(); }
    assert.throws(() => s.takeServerForState(), /반납한 외곽 Session/);
});

// OS 준비와 내부 접속을 각각 멈춰 원래 패킷/상태 확정이 대기 경계를 앞지르지 않는지 검사한다.
test('State15는 listener와 내부 접속 완료를 차례로 기다리고 실제 실패/owner 교체를 확정하지 않는다', async () => {
    for (const mode of ['complete', 'serveFailure', 'connectFailure', 'owner']) { // 두 OS 실패와 대기 중 소유자 반납을 독립 검증한다.
        const o = serverOwner(), trace = [], front = new RawCampaignSessionLoginFront(o, devices(trace)), failure = new Error(mode);
        let serveResolve, serveReject, connectResolve, connectReject, alive = true; // 외부 OS 장치의 완료만 제어하며 상태 값은 제품 실행기에 맡긴다.
        const listening = new Promise((yes, no) => { serveResolve = yes; serveReject = no; }), connecting = new Promise((yes, no) => { connectResolve = yes; connectReject = no; });
        void connecting.catch(() => {});
        try {
            spyTransport(front, trace); front.transport.serve = () => { trace.push(['listen']); return listening; }; front.transport.connect = () => { trace.push(['connect']); return connecting; };
            const blocks = o.localStateGlobals.state(), previous = blocks.phase.slice(); blocks.current[0] = 15;
            const pending = front.runTakeServer(() => { if (!alive) throw failure; });
            assert.deepEqual(blocks.phase, previous); assert.equal(trace.some(item => item[0] === 'connect'), false); assert.equal(subscriberPackets(trace).length, 0);
            if (mode === 'serveFailure') { serveReject(failure); await assert.rejects(pending, value => value === failure); }
            else if (mode === 'owner') { alive = false; serveResolve(); await assert.rejects(pending, value => value === failure); assert.equal(trace.some(item => item[0] === 'connect'), false); }
            else {
                serveResolve(); await new Promise(setImmediate); assert.equal(trace.filter(item => item[0] === 'connect').length, 1); assert.equal(subscriberPackets(trace).length, 0); assert.deepEqual(blocks.phase, previous);
                if (mode === 'connectFailure') { connectReject(failure); await assert.rejects(pending, value => value === failure); }
                else { connectResolve(); await pending; assert.equal(subscriberPackets(trace).length, 1); assert.equal(blocks.phase[0], 16); assert.equal(blocks.old[0], 15); }
            }
            if (mode !== 'complete') { assert.deepEqual(blocks.phase, previous); assert.equal(subscriberPackets(trace).length, 0); }
        } finally { front.dispose(); o.dispose(); }
    }
});
