// 1ah(방장)·1bh(참가자) 전투 시작 수신기가 current/next·Zone·연결과 UI 부모를 어떻게 바꾸는지 고정한다(2026-12-18 WB04-E2801).
import assert from 'node:assert/strict';
import test from 'node:test';
import { RawPacketDispatch } from '../../webpj/www/core/raw-packet-dispatch.js';
import { PacketRegistrationTable } from '../../webpj/www/core/packet-registration-table.js';
import { RawPacketCopies } from '../../webpj/www/core/raw-packet-copy.js';
import { installClientStateBattleStartReceivers } from '../src/network/client-state-battle-start.js';

// 실제 분배표와 Zone 장부에 가짜 Client 전역을 묶고 등록한 수신 함수를 가로챈다.
function fixture({ server = false } = {}) {
    const calls = [], receivers = new Map();
    const unused = () => { throw new Error('미선택 분배 장치'); };
    const dispatch = new RawPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused }, new PacketRegistrationTable());
    const register = dispatch.registerCanonicalDirect.bind(dispatch);
    dispatch.registerCanonicalDirect = (type, entry, receive) => { receivers.set(type, receive); register(type, entry, receive); };
    const state = { phase: new Uint32Array(36), current: new Uint32Array(36), next: new Uint32Array(36) }; state.phase[0] = 29;
    const zonePending = { value: 0 }, zones = new RawPacketCopies(), source = { network: {}, meta: null, device: {} };
    const client = {
        surfaceStorage: () => ({ assertDisplay: (...args) => calls.push(['assert', ...args]), checking: () => true }),
        localStateGlobals: () => ({ state: () => state, zonePending: () => zonePending, zonePackets: () => zones }),
        gameplayGlobals: () => ({ gameServerPort: () => ({ value: 6666 }), subscribers: () => ({ mySubscriber: () => ({ value: 77 }) }), server: () => ({ value: server }) }),
        packetRecordOwner: () => ({ requested: false, open: name => calls.push(['record', name]) }),
        connectionGlobals: () => ({ disconnect: id => calls.push(['disconnect', id]), packetSources: () => ({ resolve: () => source }) }),
        menu: () => ({ dispatchNativeBattleStart: (selected, direct) => calls.push(['start', selected === source, direct]), currentNativeBattleSource: () => source }),
    };
    installClientStateBattleStartReceivers(client, dispatch);
    return { calls, receivers, state, zonePending, zones };
}

test('1ah는 next7/포트/Zone을 예약하고 10·11을 끊은 뒤 직접 실행하지 않는 인계를 부른다', () => {
    const { calls, receivers, state, zonePending, zones } = fixture(), packet = new Uint8Array(15 + 71);
    packet[0] = 1; packet[1] = 0x1a; packet[14] = 1;
    receivers.get(0x1a)(0, {}, packet);
    assert.equal(state.next[0], 7); assert.equal(state.next[31], 6666); assert.equal(zonePending.value, 1);
    const zone = zones.acquire(state.next[32]);
    assert.equal(zone.length, 71 + 15); assert.equal(zone[14], 1);
    assert.deepEqual(calls, [['disconnect', 10], ['disconnect', 11], ['start', true, false]]);
});

test('1bh는 참가자 주소와 current7을 쓰고 즉시 실행 인계를 부른다', () => {
    const { calls, receivers, state } = fixture(), packet = new Uint8Array(38);
    packet[1] = 0x1b; packet.set([49, 50, 55, 46, 48, 46, 48, 46, 49, 0], 8);
    receivers.get(0x1b)(0, {}, packet);
    const current = new Uint8Array(state.current.buffer);
    assert.equal(state.current[0], 7); assert.equal(state.current[31], 6666);
    assert.equal(Buffer.from(current.subarray(0x54, 0x5d)).toString('latin1'), '127.0.0.1');
    assert.deepEqual(calls, [['start', true, true]]);
});

test('서버이거나 예약이 있으면 1bh는 아무것도 바꾸지 않는다', () => {
    const { calls, receivers, state } = fixture({ server: true });
    receivers.get(0x1b)(0, {}, new Uint8Array(38));
    assert.equal(state.current[0], 0); assert.deepEqual(calls, []);
});
