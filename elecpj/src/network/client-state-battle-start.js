// cpppj InstallClientStateBattleStartReceivers의 1ah(방장)·1bh(참가자) 전투 시작 수신을 같은 Client의 현재 분배표에 등록한다.
// 사용: installClientStateBattleStartReceivers(client, dispatch). (2026-12-18 WB04-E2801 추가: 수신기와 State 부모 인계 미이식)
import {observeBattleStartZone,receiveBattleStartZone} from './raw-state-battle-start.js';
import {receiveClientBattleStartPeer} from './native-join-test-battle.js';

// 원문 고정 수신 주소와 1bh의 고정 길이다.
const ZONE_ENTRY = 0x004b4df0, PEER_ENTRY = 0x004b8b20, PEER_BYTES = 38;

// 수신 connection의 실제 전송을 고른다. connection이 없는 직접 호출은 현재 메뉴의 Source 선택을 쓴다.
export function resolveNativePacketSource(client, connection) {
    if (!connection) return client.menu()?.currentNativeBattleSource?.() ?? null;
    const source = client.connectionGlobals().packetSources().resolve(connection);
    if (!source) throw new Error('배송 connection의 실제 Source 장치 경로 누락');
    return source;
}

// 현재 UI State 부모를 요구한다. 없으면 이미 쓴 next/current를 보존한 채 실패한다.
function parent(client) {
    const menu = client.menu();
    if (typeof menu?.dispatchNativeBattleStart !== 'function') throw new Error('전투 시작의 실제 UI State 부모 미연결');
    return menu;
}

// 1ah: Zone을 소유 복제해 next7을 예약한다. 1bh: 참가자의 현재7을 쓰고 즉시 실행한다.
export function installClientStateBattleStartReceivers(client, dispatch) {
    const storage = () => client.surfaceStorage(), assertion = (...args) => storage().assertDisplay(...args);
    dispatch.observePacket(0x1a, (packet, sending) => observeBattleStartZone(packet, sending, {assertion}));
    dispatch.version(0x1a, 1, 0); dispatch.requireLength(0x1a, 0xffff);
    dispatch.registerCanonicalDirect(0x1a, ZONE_ENTRY, (_sender, connection, packet) => {
        const local = client.localStateGlobals(), game = client.gameplayGlobals(), record = client.packetRecordOwner();
        let source = null; // 실제 Source는 Zone 복제가 선택될 때만 고른다.
        const globals = {
            state: local.state(), get zonePending() { return local.zonePending().value; }, set zonePending(value) { local.zonePending().value = value >>> 0; },
            get gamePort() { return game.gameServerPort().value; }, get subscriber() { return game.subscribers().mySubscriber().value; },
            get recordRequested() { return record.requested; }, get checking() { return storage().checking(); },
        };
        receiveBattleStartZone(packet, globals, {
            assertion, openRecord: name => record.open(name),
            duplicate: bytes => { source = resolveNativePacketSource(client, connection); return local.zonePackets().duplicate(bytes, dispatch); },
            disconnect: id => client.connectionGlobals().disconnect(id),
        });
        parent(client).dispatchNativeBattleStart(source, false);
    });
    dispatch.observe(0x1b, () => {}); dispatch.version(0x1b, 1, 0); dispatch.requireLength(0x1b, PEER_BYTES);
    dispatch.registerCanonicalDirect(0x1b, PEER_ENTRY, (_sender, connection, packet) =>
        receiveClientBattleStartPeer(client, packet, () => resolveNativePacketSource(client, connection)));
}
