// CPP NativeConstructionPacketReceivers의8개 고정 F/observer/metadata와 현재 Runtime 배송을 연결한다.
import { releaseRuntimePin } from '../../../webpj/www/core/runtime-pin.js';
import { finalizeConstructionPacket } from '../../../webpj/www/core/raw-construction-packet.js';

// 원문 type/불변 진입값/길이WORD와 NULL·빈·건설 최종화 observer를 구별한다.
export const NATIVE_CONSTRUCTION_RECEIVERS = Object.freeze([
    [0x3e, 0x00444af0, 25, 'empty'], [0x3f, 0x004441b0, 0xffff, 'construction'], [0x37, 0x004427b0, 0xffff, 'none'],
    [0x58, 0x00453d70, 16, 'empty'], [0x54, 0x004436f0, 8, 'empty'], [0x51, 0x004dc050, 8, 'empty'],
    [0x2f, 0x004332c0, 15, 'empty'], [0x6c, 0x004d56f0, 11, 'empty'],
].map(row => Object.freeze(row)));

// 설치는 현재 Session/Player/모드를 읽지 않으며 Native 장기 장치가 있는 실제 Client만 사용한다.
export function installNativeConstructionPacketReceivers(client, dispatch) {
    const game = client.gameplayGlobals(), storage = client.surfaceStorage();
    if (!game || !storage || !storage.usesNativeTransmissionDevices?.()) throw new TypeError('Native 건설/연구의 실제 Client 소유자 미연결');
    for (const [type, entry, length, observer] of NATIVE_CONSTRUCTION_RECEIVERS) { // 같은8행만 설치하고 다른 현재 등록은 보존한다.
        if (observer === 'construction') dispatch.observePacket(type, (packet, sending) => finalizeConstructionPacket(packet, Boolean(sending), () => storage.assertDisplay('sidCount != (unsigned char)-1', '\\Ns\\O\\_p_packets.cpp', 0x7c9)));
        else dispatch.observe(type, observer === 'none' ? null : () => {});
        dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        dispatch.registerCanonicalDirect(type, entry, (sender, _connection, packet) => {
            const session = game.requireSession(), pin = game.pinCurrentRuntime(session); // 배송 시점의 현재 전체 Runtime만 정상/예외 복귀까지 보유한다.
            try { session.receiveFixedConstructionPacket(entry, sender, packet); } finally { releaseRuntimePin(pin); }
        });
    }
}

// 원래 caller 위치에서 metadata/F 정체성을 확인하고 같은 F값만 이번 Session 등록에 대여한다.
export function bindNativeConstructionPacketReceiver(dispatch, type) {
    const expected = NATIVE_CONSTRUCTION_RECEIVERS.find(row => row[0] === type); if (!expected) throw new RangeError('알 수 없는 Native 건설 수신 등록 종류');
    const [, entry, length, observer] = expected, row = dispatch.registration(type), fixed = dispatch.snapshotReceiver(type), matches = observer === 'none' ? !row.observer && !row.packetObserver : observer === 'construction' ? Boolean(row.packetObserver) && !row.observer : Boolean(row.observer) && !row.packetObserver;
    if (!fixed || fixed.nativeEntry !== entry || row.version !== 1 || row.mismatch !== 0 || row.length !== length || !matches) throw new Error('Native 건설/연구의 실제 고정F/metadata 불일치');
    dispatch.registerCanonical(type, fixed);
}
