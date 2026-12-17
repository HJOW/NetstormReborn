// 메타 대화창의 서버 메뉴 요청(RequestMenu)과 참가자 이름표 새로 고침(RefreshPlayers)이다(cpppj HtmlZsend·004d7181, 2026-12-18 E2780).
// 사용: client.connectionGlobals().sendMutable(11, requestMenuPacket(section), players) / refreshClientMetaPlayers(client)
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { coreTechnologyWeight } from '../../../webpj/www/core/raw-player-notification.js';
import { refreshNativeMetaPlayers } from './native-meta-participant-name.js';

// 원문 HTML Zsend의 고정 274바이트 길이다.
export const HTML_ZSEND_BYTES = 274;

// 87h 헤더(버전1·길이274) 뒤 0x22의 "GET"을 먼저 쓰고 4바이트부터 섹션 이름을 첫 NUL까지 복사한다.
// 긴 섹션은 원문처럼 GET 필드를 덮을 수 있으며 패킷 밖은 거부한다. 쓰지 않는 바이트는 0이다.
export function requestMenuPacket(section) {
    const text = Array.from(displayTextCodec.encode(String(section)));
    const packet = new Uint8Array(HTML_ZSEND_BYTES);
    packet.set([1, 0x87, 0x12, 1]); packet.set([71, 69, 84, 0], 0x22);
    for (let index = 0; ; index += 1) {
        const value = index < text.length ? text[index] : 0;
        if (4 + index >= packet.length) throw new RangeError('RequestMenu의 실제 패킷 밖 문자열 복사');
        packet[4 + index] = value;
        if (!value) return packet;
    }
}

// 현재 참가자 40기록의 이름표를 같은 번역·기술 합계로 다시 만든 뒤 정보창을 갱신한다.
export function refreshClientMetaPlayers(client) {
    const storage = () => client.surfaceStorage();
    refreshNativeMetaPlayers(client.challengeGlobals(), {
        translate: text => Array.from(displayTextCodec.encode(client.translate(text)), byte => String.fromCharCode(byte)).join(''),
        weight: core => coreTechnologyWeight(core, { count: () => storage().types.length, type: index => ({ bit: storage().types[index].techBitIndex, level: storage().types[index].level }) }),
        update: (participant, mask) => client.updateMetaParticipant(participant, mask),
        refreshInfo: () => client.menu().refreshNativePacketInfo(),
    });
}
