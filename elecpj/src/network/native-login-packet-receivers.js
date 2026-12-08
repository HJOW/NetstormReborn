// CPP NativeLoginPacketReceivers의14개 장기 F와15행 대여 검사를 같은 실제 Client에 연결한다.
import { RawConnectionRegistry } from '../../../webpj/www/core/raw-connection-registry.js';
import { RawConnectionActivity } from '../../../webpj/www/core/raw-connection-activity.js';
import { receiveBattleLeave } from '../../../webpj/www/core/raw-battle-leave.js';
import { observeMissionClientPacket } from '../../../webpj/www/core/raw-mission-client-packets.js';
import { observeMissionMetadataPacket } from '../../../webpj/www/core/raw-mission-server-packets.js';
import { releaseRuntimePin } from '../../../webpj/www/core/runtime-pin.js';

// 원문 type/진입값/WORD 길이와 observer 종류다.67h는 별도 Client 전역을 보존하며 설치하지 않는다.
export const NATIVE_LOGIN_RECEIVERS = Object.freeze([
    [0x27, 0x004a7800, 0xffff, 'login'], [0x63, 0x004a7510, 8, 'empty'], [0x29, 0x004b3b40, 34, 'empty'],
    [0x67, 0x004b4900, 0xffff, 'client'], [0x2b, 0x004912d0, 0xffff, 'client'], [0x2a, 0x004b3d30, 0xffff, 'client'],
    [0x28, 0x004b8940, 18, 'empty'], [0x81, 0x004b3e90, 0xffff, 'client'], [0x84, 0x004a6f30, 8, 'empty'],
    [0x6e, 0x004a7050, 8, 'empty'], [0x72, 0x004b3bc0, 0xffff, 'metadata'], [0x3d, 0x00491220, 9, 'empty'],
    [0x78, 0x0048f880, 6, 'empty'], [0x52, 0x004a71a0, 5, 'empty'], [0x64, 0x004b6180, 5, 'empty'],
].map(row => Object.freeze(row)));

// 가변27h observer의 실제 비정렬 BYTE/WORD/DWORD만 읽는다.
function read(packet, at, width) { if (at > packet.length || width > packet.length - at) throw new RangeError('Login observer의 실제 필드 물리 부족'); let value = 0; for (let byte = 0; byte < width; byte += 1) value += packet[at + byte] * 2 ** (8 * byte); return value; } // 지정한 낮은 BYTE부터 조립한다.
// 원문40a450은 수신 방향에서 즉시 반환하며 두 진단 뒤 현재 값으로 선언 WORD만 갱신한다.
export function observeNativeLogin(packet, sending, storage) {
    if (!sending) return;
    if (read(packet, 12, 1) === 255) storage.assertDisplay('len != (unsigned char)-1', '\\Ns\\O\\_p_packets.cpp', 0x611);
    if (read(packet, 13, 4) === 0xffffffff) storage.assertDisplay('fortFileSize != (int)-1', '\\Ns\\O\\_p_packets.cpp', 0x612);
    const length = read(packet, 12, 1) + read(packet, 13, 2) + 17; packet[2] = length & 255; packet[3] = length >>> 8 & 255;
}

// 설치는 현재 Session/Player/모드를 조회하지 않는다. 실제 Client의 장기 전역만 F에 보관한다. 원문처럼 Native 장기 장치가 없는 저장소에는 설치하지 않는다. (2026-12-09 WB04-E1840)
export function installNativeLoginPacketReceivers(client, dispatch) {
    const storage = client.surfaceStorage(), game = client.gameplayGlobals();
    if (!storage || !game || !(client.connectionGlobals() instanceof RawConnectionRegistry) || !(storage.usesNativeTransmissionDevices?.() ?? false)) throw new TypeError('Native Login의 실제 Client owner 미연결');
    const assertion = (expression, file, line) => storage.assertDisplay(expression, file, line); // 송신 진단은 같은 장기 Client에 전달한다.
    // 원래15행 중 별도 전역67h를 제외한14개 F만 설치한다.
    for (const [type, entry, length, observer] of NATIVE_LOGIN_RECEIVERS) {
        if (type === 0x67) continue;
        if (observer === 'login') dispatch.observePacket(type, (packet, sending) => observeNativeLogin(packet, sending, storage));
        else if (observer === 'client') dispatch.observePacket(type, (packet, sending) => observeMissionClientPacket(type, packet, sending, assertion));
        else if (observer === 'metadata') dispatch.observePacket(type, (packet, sending) => observeMissionMetadataPacket(packet, sending, expression => storage.assertDisplay(expression, '\\Ns\\O\\_p_packets.cpp', 0xb03)));
        else dispatch.observe(type, () => {}); // 실제 비NULL 빈 ret4 observer다.
        dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        if (type === 0x52) { const players = client.playerRecords(); dispatch.registerCanonicalDirect(type, entry, sender => receiveBattleLeave(sender, players.records())); } // 같은 장기 Player owner를 설치 때 한 번 보유한다.
        else if (type === 0x64) dispatch.registerCanonicalDirect(type, entry, sender => {
            const activity = new RawConnectionActivity(client.connectionActivityGlobals().tables(), {
                wallSeconds: () => client.wallSeconds(), frameNumber: () => client.frameNumber(), server: () => Boolean(game.server().value),
                eraseStatus: (kind, player) => { if (game.world.missionPost && kind !== 11 && kind !== 16) return; const menu = client.menu(); if (typeof menu?.removeNativePacketMessage !== 'function') throw new Error('활동 안내 제거의 실제 현재 UI 미연결'); menu.removeNativePacketMessage(kind | 0, player | 0, 0); },
            }); activity.receive(sender | 0);
        });
        else dispatch.registerCanonicalDirect(type, entry, (sender, connection, packet) => {
            const session = game.requireSession(), pin = game.pinCurrentRuntime(session); try { session.receiveFixedLoginPacket(entry, sender, connection, packet); } finally { releaseRuntimePin(pin); } // 배송 때만 같은 현재 Runtime을 보유하며 이전 Front/Session을 저장하지 않는다.
        });
    }
}

// 현재 표의 실제 F/metadata가 같은 원문 행인지 확인한 뒤 이번 등록 대여만 붙인다.
export function bindNativeLoginPacketReceiver(dispatch, type) {
    const expected = NATIVE_LOGIN_RECEIVERS.find(row => row[0] === type); if (!expected) throw new RangeError('알 수 없는 Native Login 수신 등록 종류');
    const [, entry, length, observer] = expected, row = dispatch.registration(type), receiver = dispatch.snapshotReceiver(type), matches = observer === 'empty' ? Boolean(row.observer) && !row.packetObserver : Boolean(row.packetObserver) && !row.observer;
    if (!receiver || receiver.nativeEntry !== entry || row.version !== 1 || row.mismatch !== 0 || row.length !== length || !matches) throw new Error('Native Login의 실제 고정F/metadata 불일치');
    dispatch.registerCanonical(type, receiver);
}
