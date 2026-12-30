// 7c 게임 로그인 수신의 cpppj ReceiveClientMetaGameLogin 분기를 가짜 Client로 고정한다(2026-12-18 E2785).
import assert from 'node:assert/strict';
import test from 'node:test';
import { receiveClientMetaGameLogin } from '../src/network/client-meta-game-login-receive.js';
import { CHALLENGE_PARTICIPANT_BYTES } from '../src/network/raw-challenge-state.js';

// DWORD를 쓴다.
function put(bytes, at, value) { new DataView(bytes.buffer, bytes.byteOffset + at, 4).setUint32(0, value >>> 0, true); }
// 방 7의 방장(참가자 1)과 참가자 2가 있는 가짜 CS와 호출 기록을 만든다.
function fixture({ ownerIsMaster = true } = {}) {
    const records = Array.from({ length: 40 }, () => new Uint8Array(CHALLENGE_PARTICIPANT_BYTES)), battles = Array.from({ length: 10 }, () => new Uint8Array(0x158)), calls = [];
    const owner = ownerIsMaster ? 1 : 2;
    // 방장과 참가자 두 기록에 구독자·좌석·방장 표시를 채운다.
    for (const [id, subscriber, seat, master] of [[1, 111, 2, true], [2, 222, 3, false]]) { const record = records[id]; put(record, 4, subscriber); put(record, 0xa4, 7); put(record, 0xa8, seat); record[0x64] = master ? 4 : 0; }
    put(battles[7], 0x38, 1); put(battles[7], 0x3c, 2);
    const server = { value: false }, cache = { value: 0 }, game = { player: { battleOwner: owner }, server: () => server };
    const registry = { sendMutableNative: (...args) => calls.push(['send', args[0], Array.from(args[1])]), disconnectNative: id => calls.push(['disconnect', id]), assignNative: (pending, target, serverFlag) => calls.push(['assign', pending, target, serverFlag]) };
    const client = { challengeGlobals: () => ({ participant: id => records[id], battle: id => battles[id] }), gameplayGlobals: () => game, surfaceStorage: () => ({ assertDisplay: () => {} }),
        connectionGlobals: () => registry, playerRecords: () => ({ records: () => [] }), currentSubscriber: () => 111, localStateGlobals: () => ({ cachedPeerIndex: () => cache }) };
    return { client, calls, server, cache };
}
// 28바이트 7c 요청 패킷이다.
function request(status, { id = 2, subscriber = 222, battle = 7, seat = 3 } = {}) { const packet = new Uint8Array(28); packet[0] = 1; packet[1] = 0x7c; packet[2] = 28; put(packet, 4, status); put(packet, 12, id); put(packet, 16, subscriber); put(packet, 20, battle); put(packet, 24, seat); return packet; }

test('방장은 구독자·전투·좌석이 맞는 참가자의 요청을 받아들이고 연결을 배정한다', () => {
    const { client, calls, server } = fixture();
    receiveClientMetaGameLogin(client, 9, request(0));
    assert.equal(calls[0][0], 'send'); assert.equal(calls[0][1], 9); assert.equal(new DataView(Uint8Array.from(calls[0][2]).buffer).getUint32(4, true), 1);
    assert.deepEqual(calls.slice(1), [['disconnect', 4], ['assign', 9, 4, 1]]); assert.equal(server.value, false);
});

test('좌석이 다르거나 방장이 아니면 거절(2)만 보내고 연결을 바꾸지 않는다', () => {
    // 좌석 불일치와 방장 아님 두 경우를 차례로 확인한다.
    for (const [options, packet] of [[{}, request(0, { seat: 5 })], [{ ownerIsMaster: false }, request(0)]]) {
        const { client, calls } = fixture(options);
        receiveClientMetaGameLogin(client, 9, packet);
        assert.equal(calls.length, 1); assert.equal(new DataView(Uint8Array.from(calls[0][2]).buffer).getUint32(4, true), 2);
    }
});

test('status 0·1이 아닌 요청은 현재 캐시 DWORD만 쓴다', () => {
    const { client, cache } = fixture({ ownerIsMaster: false });
    cache.value = 5; receiveClientMetaGameLogin(client, 9, request(7)); assert.equal(cache.value, 0xffffffff);
});
