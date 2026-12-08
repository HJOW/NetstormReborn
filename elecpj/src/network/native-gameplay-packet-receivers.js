// CPP NativeGameplayPacketReceivers의26개 장기 F/observer/metadata와 현재 Runtime 배송을 연결한다.
import { RawConnectionRegistry } from '../../../webpj/www/core/raw-connection-registry.js';
import { releaseRuntimePin } from '../../../webpj/www/core/runtime-pin.js';
import { observePathData } from '../../../webpj/www/core/raw-path-data.js';
import { observeDeveloperCommandPacket } from '../../../webpj/www/core/raw-developer-command-packet.js';
import { observeRemoteTellPacket } from '../../../webpj/www/core/raw-remote-tell-packet.js';
import { observeRemoteDeletedSquids } from '../../../webpj/www/core/raw-squid-remote-deletion.js';
import { observeCompressedSquid } from '../../../webpj/www/core/raw-squid-compressed-receive.js';

// 보호10.78의 type/불변 진입값/길이WORD/observer 종류다.32h는 기존 Client 전역을 보존한다.
export const NATIVE_GAMEPLAY_RECEIVERS = Object.freeze([
    [0x2c, 0x00433c30, 35, 'empty'], [0x2d, 0x004327b0, 18, 'empty'], [0x2e, 0x00433170, 8, 'empty'],
    [0x30, 0x00489ee0, 0xffff, 'path'], [0x31, 0x0044dba0, 0xffff, 'developer'], [0x33, 0x004a71c0, 18, 'empty'],
    [0x34, 0x004333f0, 12, 'empty'], [0x35, 0x0046e940, 20, 'empty'], [0x38, 0x0045e410, 0xffff, 'none'],
    [0x39, 0x0045e2b0, 0xffff, 'none'], [0x3a, 0x0046a0c0, 0xffff, 'none'], [0x3b, 0x00466d30, 0xffff, 'none'],
    [0x3c, 0x00466b60, 0xffff, 'none'], [0x4a, 0x00432710, 7, 'empty'], [0x4b, 0x004326e0, 6, 'empty'],
    [0x53, 0x004436b0, 6, 'empty'], [0x5b, 0x004266c0, 6, 'empty'], [0x62, 0x00433120, 0xffff, 'delete'],
    [0x65, 0x00432850, 13, 'empty'], [0x6a, 0x0044a280, 0xffff, 'none'], [0x70, 0x004cf980, 0xffff, 'tell'],
    [0x73, 0x0045e5d0, 0xffff, 'none'], [0x74, 0x0045e4f0, 0xffff, 'none'], [0x7a, 0x00434080, 0xffff, 'compressed'],
    [0x7e, 0x00497030, 28, 'empty'], [0x86, 0x00426490, 20, 'empty'],
].map(row => Object.freeze(row)));

// 설치는 Session/Player/현재 모드를 읽지 않고 실제 장기 Client/전역만 보유한다. 원문처럼 Native 장기 장치가 없는 저장소에는 설치하지 않는다. (2026-12-09 WB04-E1840)
export function installNativeGameplayPacketReceivers(client, dispatch) {
    const game = client.gameplayGlobals(), storage = client.surfaceStorage();
    if (!game || !storage || !(client.connectionGlobals() instanceof RawConnectionRegistry) || !(storage.usesNativeTransmissionDevices?.() ?? false)) throw new TypeError('Native gameplay의 실제 Client 소유자 미연결');
    const assertion = (expression, file, line) => storage.assertDisplay(expression, file, line); // 송신 때 같은 현재 Client 진단을 호출한다.
    const observers = { path: observePathData, developer: observeDeveloperCommandPacket, delete: observeRemoteDeletedSquids, tell: observeRemoteTellPacket, compressed: observeCompressedSquid }; // 검토한 다섯 실제 mutable 본문만 선택한다.
    // 같은26행만 설치하며32h·다른 등록/현재 게임 상태를 바꾸지 않는다.
    for (const [type, entry, length, observer] of NATIVE_GAMEPLAY_RECEIVERS) {
        if (observer === 'none') dispatch.observe(type, null);
        else if (observer === 'empty') dispatch.observe(type, () => {}); // 실제 비NULL ret4다.
        else dispatch.observePacket(type, (packet, sending) => observers[observer](packet, sending, assertion));
        dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        dispatch.registerCanonicalDirect(type, entry, (_sender, _connection, packet) => {
            const session = game.requireSession(), pin = game.pinCurrentRuntime(session);
            try { session.receiveFixedGameplayPacket(entry, packet); } finally { releaseRuntimePin(pin); } // 배송 시점의 같은 현재 전체 Runtime만 복귀까지 보유한다.
        });
    }
}

// 원래 caller 위치에서 같은 고정 F/metadata를 검사하고 이번 Session의 대여만 붙인다.
export function bindNativeGameplayPacketReceiver(dispatch, type) {
    const expected = NATIVE_GAMEPLAY_RECEIVERS.find(row => row[0] === type); if (!expected) throw new RangeError('알 수 없는 Native gameplay 수신 등록 종류');
    const [, entry, length, observer] = expected, row = dispatch.registration(type), receiver = dispatch.snapshotReceiver(type), matches = observer === 'none' ? !row.observer && !row.packetObserver : observer === 'empty' ? Boolean(row.observer) && !row.packetObserver : Boolean(row.packetObserver) && !row.observer;
    if (!receiver || receiver.nativeEntry !== entry || row.version !== 1 || row.mismatch !== 0 || row.length !== length || !matches) throw new Error('Native gameplay의 실제 고정F/metadata 불일치');
    dispatch.registerCanonical(type, receiver);
}
