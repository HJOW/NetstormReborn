// 선택 전송의 공장/실제 Player·Registry·등록표/Session 대여 계약만 검사한다. 게임 계산을 대신하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { bindCampaignPacketTransport, campaignInstallingPacketRegistrationAllowed } from '../www/core/raw-campaign-packet-transport.js';
import { RawPacketDispatch } from '../www/core/raw-packet-dispatch.js';
import { RawConnectionRegistry } from '../www/core/raw-connection-registry.js';

// 실제 공용 등록소/분배기와 외부 호출 관측 장치를 만든다. 큐 동작은 Electron의 실제 zlocal 결합 시험에서 검사한다.
function scene() {
    const owner = { players: new Uint8Array(1620), core: { processState: { server: true } }, services: {}, loaded: false }, calls = [];
    const registry = new RawConnectionRegistry(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    const wire = { players: owner.players, registry, dispatch, send: (...args) => { calls.push(['send', ...args]); return true; }, sendMutable: (...args) => { calls.push(['mutable', ...args]); return false; }, poll: () => { calls.push(['poll']); return 17; } };
    return { owner, calls, wire, registry, dispatch };
}

test('선택 전송: 기본 공장 부재는 서비스/등록표를 변경하지 않는다', () => {
    const { owner } = scene(), before = { ...owner.services };
    assert.equal(bindCampaignPacketTransport(owner, {}), null); assert.deepEqual(owner.services, before);
    assert.equal(campaignInstallingPacketRegistrationAllowed(owner, undefined), false);
});

test('선택 전송: 같은 물리의 별도 뷰·현재 서버·원본 패킷/반환과 loaded Poll 관문', () => {
    const { owner, wire, calls } = scene(), packet = Uint8Array.of(1, 0x24, 5, 0, 77);
    let context;
    wire.players = new Uint8Array(owner.players.buffer, owner.players.byteOffset, owner.players.length);
    owner.services.packetTransport = (value) => { context = value; return wire; };
    const channel = bindCampaignPacketTransport(owner, {});
    assert.equal(context.players, owner.players); assert.equal(context.registry, null); assert.equal(context.server(), true);
    owner.core.processState.server = false; assert.equal(context.server(), false);
    assert.equal(owner.services.connectionRegistry, wire.registry);
    assert.equal(owner.services.carrierRequest(9, packet), true); assert.equal(channel.sendMutable(-1, packet), false);
    assert.equal(calls[0][2], packet); assert.equal(calls[1][2], packet);
    assert.throws(() => channel.poll(), /최종 Session 설치 전/); assert.equal(calls.length, 2);
    owner.loaded = true; assert.equal(channel.poll(), 17);
    channel.detach(); assert.equal(calls.length, 3);
});

test('선택 전송: 다른 Player·Registry·누락 입구·로그인/비공장과 중복 대여를 거부', () => {
    // 각각 독립 소유자에서 한 가지 명시 계약 위반만 검사한다.
    for (const invalid of ['players', 'registry', 'dispatch', 'send', 'foreign', 'login', 'factory']) {
        const { owner, wire } = scene(); owner.services.packetTransport = () => wire;
        if (invalid === 'players') wire.players = Uint8Array.from(owner.players);
        if (invalid === 'registry') wire.registry = {};
        if (invalid === 'dispatch') wire.dispatch = {};
        if (invalid === 'send') wire.send = null;
        if (invalid === 'foreign') owner.services.connectionRegistry = new RawConnectionRegistry();
        if (invalid === 'login') owner.services.localLogin = {};
        if (invalid === 'factory') owner.services.packetTransport = {};
        assert.throws(() => bindCampaignPacketTransport(owner, {}), undefined, invalid);
    }
    const { owner, wire } = scene(); owner.services.packetTransport = () => wire;
    const first = bindCampaignPacketTransport(owner, {});
    assert.throws(() => bindCampaignPacketTransport(owner, {}), /중복 대여/); first.detach();
});

test('선택 전송: 콜백 중 반납의 실제 활동·baseline 복원과 낡은 송신 차단', () => {
    const { owner, wire, dispatch, calls } = scene(); owner.services.packetTransport = () => wire;
    dispatch.registerCanonicalDirect(0x24, 0x00400000, () => calls.push(['baseline']));
    const baseline = dispatch.snapshotReceiver(0x24), channel = bindCampaignPacketTransport(owner, {}), saved = owner.services.carrierRequest;
    dispatch.registerDirect(0x24, () => {
        assert.equal(channel.callbacksActive(), true); channel.detach(); assert.equal(channel.callbacksActive(), true);
        assert.equal(dispatch.snapshotReceiver(0x24), baseline); assert.throws(() => dispatch.registrations.bindSession({}), /콜백 복귀 전/);
    });
    dispatch.invokeDirect(0x24, 9, null, new Uint8Array(4));
    assert.equal(channel.callbacksActive(), false); assert.throws(() => saved(9, new Uint8Array(4)), /반납한 Session/);
    channel.detach(); assert.equal(calls.length, 0);
    dispatch.invokeDirect(0x24, 9, null, new Uint8Array(4)); assert.deepEqual(calls, [['baseline']]);
    dispatch.registrations.bindSession({}).detach();
});

// 로그인 없는 실제 Session 대여는 선택된 wire의 Carrier 등록만 전달하고 반납 뒤에는 거부한다.
test('선택 전송: Carrier 고정 수신 대여의 누락·전달·반납', () => {
    const { owner, wire, calls } = scene(); owner.services.packetTransport = () => wire;
    const channel = bindCampaignPacketTransport(owner, {});
    assert.throws(() => channel.bindCarrierPacketReceiver(0x40), /실제 Client 기본 수신기 미설치/);
    wire.bindCarrierPacketReceiver = type => { calls.push(type); return 'same-wire'; };
    assert.equal(channel.bindCarrierPacketReceiver(0x40), 'same-wire'); assert.deepEqual(calls, [0x40]);
    channel.detach(); assert.throws(() => channel.bindCarrierPacketReceiver(0x40), /반납한 Session/);
});
