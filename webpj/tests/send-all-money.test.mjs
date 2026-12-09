// 모두 보내기(Send All)의 금액·대상 경계와 Player 메뉴의 정적 asksend 토큰 조회를 확인한다.
// 사용자 제보(2026-12-10, 미션에서 모두 보내기 무동작)의 원인이 정적 토큰 조회 누락이어서 추가했다. (2026-12-10 WB04-E1875)
import test from 'node:test';
import assert from 'node:assert/strict';
import { SEND_ALL_COMMAND, dispatchSendMoneyInput } from '../www/core/send-money-input.js';
import { RawPlayerMenu, createPlayerMenuState } from '../www/core/raw-player-menu.js';
import { ClientPlayerMenu } from '../www/ui/client-player-menu.js';

// 모두 보내기 한 번의 효과를 순서대로 기록한다. 대상 플래그 0x20 은 AI, 0x1 은 연결 Player 다.
function sendAll(sp, flags) {
    const effects = [];
    dispatchSendMoneyInput({ code: SEND_ALL_COMMAND, x: 2, y: 2 }, {
        money: () => sp, canAfford: (amount) => amount <= sp, flags: () => flags, local: () => 1,
        addLocal: (amount) => effects.push(['local', amount]), addOwner: (owner, amount) => effects.push(['owner', owner, amount]),
        wallet: (owner, amount) => effects.push(['wallet', owner, amount]), send: (packet) => effects.push(['send', [...packet]]),
    });
    return effects;
}

test('모두 보내기는 확인 순간 SP 의 정수 부분을 AI 지갑 또는 송금 패킷으로 보낸다', () => {
    // 0·1 미만·정수·소수점 SP 를 AI 와 연결 Player 대상 양쪽에서 확인한다.
    for (const [sp, amount] of [[0, 0], [0.75, 0], [1, 1], [775, 775], [1234.75, 1234], [3000, 3000]]) {
        const negative = Math.fround((0 - amount) | 0);
        assert.deepEqual(sendAll(sp, 0x20), [['local', negative], ['wallet', 2, amount]], `AI SP ${sp}`);
        const packet = [1, 0x6c, 11, 0, 2, 1, 0, amount & 0xff, (amount >>> 8) & 0xff, 0, 0];
        assert.deepEqual(sendAll(sp, 0x1), [['owner', 1, negative], ['send', packet]], `연결 Player SP ${sp}`);
    }
});

test('Player 메뉴의 두 정적 asksend 토큰만 현재 문자열로 조회한다', () => {
    const state = createPlayerMenuState();
    const menu = new ClientPlayerMenu({ makePlayerMenu: () => new RawPlayerMenu({}, new Uint8Array(81), new Uint8Array(9), new Uint8Array(9), state, {}) }, {}, {
        beginFancy() {}, beginVertical() {}, separator() {}, title() {}, header() {}, takeCurrent() {}, submenu() {}, entry() {}, checked() {},
    }, { translate() {}, assertion() {}, parseAddress() {}, reliability() {}, ignored() {}, whispered() {} });
    // 버퍼를 나중에 써도 같은 토큰이 최신 문자열을 돌려줘야 한다.
    for (const [token, bytes, section] of [[state.missionTextToken, state.sendMission, 'asksend(2)'], [state.lobbyTextToken, state.sendLobby, 'asksend(3)']]) {
        bytes.set([...section].map((letter) => letter.charCodeAt(0)));
        assert.equal(menu.staticText(token), section);
    }
    // 문자열 고리 토큰 등 다른 값은 호출자가 문자열 고리에서 찾도록 undefined 다.
    assert.equal(menu.staticText(0), undefined);
    assert.equal(menu.staticText(0x71000000), undefined);
});
