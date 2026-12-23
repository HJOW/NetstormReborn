// 서버가 받은 41h 채팅의 다른 수신자 중계(cpppj RawChatRelay.cpp의 player→channel→connected→send)를 검사한다.
// 2026-12-23 E2955: elecpj 서버가 DN 참가자의 채팅(수신자 목록에 다른 참가자가 있음)을 받다 '웹 제외'로 종료하던 결함의 회귀 시험이다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { relayChatPacket, registerChatPacket } from '../www/ui/raw-chat-relay.js';
import { RawPacketDispatch } from '../www/core/raw-packet-dispatch.js';

// 이름1BYTE·본문4BYTE 뒤에 수신자 subscriber 목록을 둔 41h 본문이다. count는 +14 BYTE다.
function chatPacket(recipients) {
    const packet = new Uint8Array(20 + recipients.length * 4); packet[10] = 1; packet[12] = 4; packet[14] = recipients.length; packet.set([104, 105, 33, 0], 16);
    const view = new DataView(packet.buffer); recipients.forEach((subscriber, index) => view.setUint32(20 + index * 4, subscriber, true)); return packet;
}
// 서버(540bc0=1)·자기 subscriber 0x610001·전투 접두 없음의 현재 전역이다.
const read = (at) => (at === 0x540bc0 ? 1 : at === 0x540c74 ? 0x610001 : 0);

test('채팅 중계: 다른 수신자는 연결된 Player 채널로 보내고 자기 몫은 로컬에 표시한다', () => {
    const sent = [], received = [], packet = chatPacket([0x610002, 0x610001]);
    relayChatPacket(7, packet, { value: 0 }, { address: () => new Uint8Array(20), read, player: (subscriber) => (subscriber === 0x610002 ? 2 : 0), channel: (player) => player, connected: (channel) => channel === 2,
        send: (target, bytes) => sent.push([target, bytes]), receive: (bytes) => received.push(bytes) });
    assert.deepEqual(sent.map(([target]) => target), [2]); assert.equal(sent[0][1], packet); // 같은 mutable 패킷을 보낸다.
    assert.equal(received.length, 1); assert.equal(packet[14], 1); // 원문처럼 count를 1로 바꾼다.
});

test('채팅 중계: 연결이 닫힌 수신자나 Player가 없는 수신자는 건너뛰고, 자기 몫이 없으면 표시하지 않는다', () => {
    const sent = [], received = [];
    relayChatPacket(7, chatPacket([0x610002, 0x610003]), { value: 0 }, { address: () => new Uint8Array(20), read, player: (subscriber) => (subscriber === 0x610002 ? 2 : 0), channel: (player) => player, connected: () => false,
        send: (target) => sent.push(target), receive: (bytes) => received.push(bytes) });
    assert.deepEqual(sent, []); assert.deepEqual(received, []);
});

test('채팅 중계: 중계 장치를 주지 않은 웹 단일 미션 호출은 원래대로 거부한다', () => {
    assert.throws(() => relayChatPacket(7, chatPacket([0x610002]), { value: 0 }, { address: () => new Uint8Array(20), read, receive: () => {} }), /웹 제외/u);
});

test('채팅 등록: Client 장기 고정본문(42dc90)이 있으면 metadata를 검증해 그 F를 유지하고 Session 수신기로 덮지 않는다', () => {
    const dispatch = new RawPacketDispatch({ now: () => 0, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} }), calls = [];
    dispatch.version(0x41, 1, 0); dispatch.requireLength(0x41, 0xffff); dispatch.observePacket(0x41, () => {});
    dispatch.registerCanonicalDirect(0x41, 0x0042dc90, () => calls.push('client')); const client = dispatch.registration(0x41).canonicalReceive;
    registerChatPacket(dispatch, { value: 0 }, { address: () => new Uint8Array(20), read, receive: () => calls.push('session') });
    assert.equal(dispatch.registration(0x41).canonicalReceive, client); // 같은 고정 F를 다시 붙였다.
    dispatch.requireLength(0x41, 64); // metadata가 원문과 다르면 거부한다.
    assert.throws(() => registerChatPacket(dispatch, { value: 0 }, { address: () => new Uint8Array(20), read, receive: () => {} }), /metadata/u);
});

test('채팅 등록: 고정본문이 없는 단독 분배표는 Session 중계 수신기를 등록한다', () => {
    const dispatch = new RawPacketDispatch({ now: () => 0, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    registerChatPacket(dispatch, { value: 0 }, { address: () => new Uint8Array(20), read, receive: () => {} });
    const entry = dispatch.registration(0x41); assert.equal(entry.canonicalReceive, null); assert.equal(typeof entry.receive, 'function'); assert.equal(entry.version, 1);
});
