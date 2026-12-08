// Session AI postPop 위임(notifyAiObject·recheckCurrentSelection)의 같은 장기 본체 전달을 검사한다. Load·자연 플레이는 실행하지 않는다. (2026-12-09 WB04-E1843)
import test from 'node:test';
import assert from 'node:assert/strict';
import { campaignOwners } from './campaign-session-support.mjs';
import { get, put } from './raw-support.mjs';
import { RawCampaignSessionAiActions } from '../www/core/raw-campaign-session-ai-actions.js';

// 실제 외부 채널과 로그만 기록하며 게임 본체 계산을 대체하지 않는다.
function owner(extra = {}) {
    const trace = []; const o = campaignOwners({ missionOutcome: { demo: () => 0 }, player: { log: (...args) => trace.push(['log', ...args]) },
        ...extra, ai: { allocationBytes: (bytes) => bytes.fill(0), defaultName: () => 'World probe',
            participation: { clearChat: (...args) => trace.push(['clear', ...args]), addChat: (...args) => trace.push(['add', ...args]), sendAlliance: (...args) => trace.push(['send', ...args]) }, ...extra.ai } });
    try { o.connectWorldInstall({ sections: Array.from({ length: 35 }, () => new Uint8Array(0)) }); o.connectOutcome(); o.connectAiBrains(); return { o, trace }; }
    catch (error) { o.dispose(); throw error; }
}
// 명시600BYTE AI 입력이며 실제 Player152 생성/초기 갱신은 실제 부모가 처리한다.
function brain(o, id = 2) {
    o.playerState.playerKnown = 1; const settings = new Uint8Array(600); put(settings, 0x22c, 500); put(settings, 0x240, 1);
    return o.aiCreate.create(id, settings);
}

test('Session AI postPop 위임: 생성/삭제 통지가 같은 장기 본체 통계를 바꾼다', () => {
    const { o } = owner();
    try {
        o.connectAiWorld();
        const actions = new RawCampaignSessionAiActions(o);
        const token = brain(o); const parent = o.player.technology(2); const raw = o.aiMemory.bytes(token);
        assert.equal(get(raw, 0x6d4 + 152 * 4), 1);
        actions.notifyAiObject(2, parent, false);
        assert.equal(get(raw, 0x6d4 + 152 * 4), 0);
        actions.notifyAiObject(2, parent, true);
        assert.equal(get(raw, 0x6d4 + 152 * 4), 1);
    } finally { o.dispose(); }
});

test('Session AI postPop 위임: 미설치 본체·월드는 명시 거부한다', () => {
    const bare = campaignOwners();
    try {
        const actions = new RawCampaignSessionAiActions(bare);
        assert.throws(() => actions.notifyAiObject(2, 0, true), /미설치/);
        assert.throws(() => actions.recheckSelection(), /미결선/);
    } finally { bare.dispose(); }
});

test('Session AI 재확인 위임: 같은 AI 월드 본체에 전달한다', () => {
    const { o } = owner();
    try {
        o.connectAiWorld();
        const actions = new RawCampaignSessionAiActions(o);
        const current = o.gameplayGlobals.selection; current.mouseType = 0;
        actions.recheckSelection();
        const calls = []; const link = { selection: { recheckMouse: (find) => calls.push(typeof find) } }; o.activeSelection = new WeakRef(link);
        actions.recheckSelection(); assert.deepEqual(calls, ['function']); o.activeSelection = null;
    } finally { o.dispose(); }
});
