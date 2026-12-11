// 원본 Carrier 15개 고정 수신기·관찰기와 현재 Session Runtime 대여를 연결한다.
import { releaseRuntimePin } from '../../../webpj/www/core/runtime-pin.js';
import { observeBombEffectPacket } from '../../../webpj/www/core/raw-bomb-effect.js';
import { finalizeBombTimerPacket } from '../../../webpj/www/core/raw-bomb-timer-packet.js';
import { RawMeltdown } from '../../../webpj/www/core/raw-meltdown.js';

// 원본 메시지 번호·불변 진입값·길이와 관찰기 종류다.
export const NATIVE_CARRIER_RECEIVERS = Object.freeze([
    [0x77, 0x0048f7f0, 6, 'empty'], [0x79, 0x0048f8f0, 6, 'empty'], [0x6f, 0x004900e0, 6, 'empty'],
    [0x40, 0x00428570, 18, 'empty'], [0x4f, 0x00426520, 9, 'empty'], [0x50, 0x00444bc0, 9, 'empty'],
    [0x60, 0x004267c0, 10, 'empty'], [0x61, 0x0048bfe0, 11, 'empty'], [0x5c, 0x0041e860, 6, 'empty'],
    [0x5f, 0x00420bf0, 0xffff, 'effect'], [0x7d, 0x0041e320, 0xffff, 'timer'], [0x6b, 0x00448e90, 10, 'empty'],
    [0x6d, 0x00493f80, 8, 'empty'], [0x75, 0x004205f0, 0xffff, 'meltdown'], [0x76, 0x004207a0, 6, 'empty'],
].map(row => Object.freeze(row)));

// 실제 Native Client에 장기 고정 수신기를 설치하며 Session은 배송 시점에만 선택한다.
export function installNativeCarrierPacketReceivers(client, dispatch) {
    const game = client.gameplayGlobals(), storage = client.surfaceStorage();
    if (!game || !storage || !storage.usesNativeTransmissionDevices?.()) throw new TypeError('Native Carrier의 실제 Client 소유자 미연결');
    // 원본 15행의 관찰기와 메타데이터를 설치하고 다른 등록은 보존한다.
    for (const [type, entry, length, observer] of NATIVE_CARRIER_RECEIVERS) {
        if (observer === 'effect') dispatch.observePacket(type, (packet, sending) => observeBombEffectPacket(packet, sending, () => storage.assertDisplay('count != (int)-1', '\\Ns\\O\\_p_packets.cpp', 0x96b)));
        else if (observer === 'timer') dispatch.observePacket(type, (packet, sending) => finalizeBombTimerPacket(packet, Boolean(sending)));
        else if (observer === 'meltdown') dispatch.observePacket(type, (packet, sending) => RawMeltdown.finalizePacket(packet, Boolean(sending), () => storage.assertDisplay('count != (int)-1', '\\Ns\\O\\_p_packets.cpp', 0xb23)));
        else dispatch.observe(type, () => {});
        dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        dispatch.registerCanonicalDirect(type, entry, (sender, _connection, packet) => {
            const session = game.requireSession(), pin = game.pinCurrentRuntime(session);
            try { session.receiveFixedCarrierPacket(entry, sender, packet); } finally { releaseRuntimePin(pin); }
        });
    }
}

// 현재 메타데이터와 불변 진입값이 같을 때만 기존 고정 수신기를 다시 대여한다.
export function bindNativeCarrierPacketReceiver(dispatch, type) {
    const expected = NATIVE_CARRIER_RECEIVERS.find(row => row[0] === type);
    if (!expected) throw new RangeError('알 수 없는 Native Carrier 수신 등록 종류');
    const [, entry, length, observer] = expected, row = dispatch.registration(type), fixed = dispatch.snapshotReceiver(type);
    const matches = observer === 'empty' ? Boolean(row.observer) && !row.packetObserver : Boolean(row.packetObserver) && !row.observer;
    if (!fixed || fixed.nativeEntry !== entry || row.version !== 1 || row.mismatch !== 0 || row.length !== length || !matches) throw new Error('Native Carrier의 실제 고정F/metadata 불일치');
    dispatch.registerCanonical(type, fixed);
}
