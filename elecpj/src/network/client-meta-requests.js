// 메타 대화창의 서버 메뉴 요청(RequestMenu)·세 문자열 Zsend와 참가자 이름표 새로 고침(RefreshPlayers)이다(cpppj HtmlZsend·004d7181, 2026-12-18 E2780·E2800).
// 사용: client.connectionGlobals().sendMutable(11, requestMenuPacket(section), players) / refreshClientMetaPlayers(client)
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { coreTechnologyWeight } from '../../../webpj/www/core/raw-player-notification.js';
import { refreshNativeMetaPlayers } from './native-meta-participant-name.js';

// 원문 HTML Zsend의 고정 274바이트 길이다.
export const HTML_ZSEND_BYTES = 274;

// Zsend의 세 문자열 칸(0x22·0x72·0xc2)은 각각 80바이트이며 NUL까지 복사한다(cpppj WriteHtmlZsendPacket).
const HTML_ZSEND_FIELDS = Object.freeze([0x22, 0x72, 0xc2]);
const HTML_ZSEND_FIELD_BYTES = 80;

// 87h 274바이트에 표시 부호화를 마친 세 바이트열을 차례로 쓴다. 첫 NUL 뒤는 복사하지 않고 NUL을 뺀 79바이트를 넘으면 거부한다.
// 사용: htmlZsendPacket(operation, first, second). 쓰지 않는 바이트는 0이다. (2026-12-18 WB04-E2800 추가)
export function htmlZsendPacket(...fields) {
    if (fields.length !== HTML_ZSEND_FIELDS.length) throw new TypeError('HTML Zsend는 세 문자열이 필요합니다.');
    const packet = new Uint8Array(HTML_ZSEND_BYTES); packet.set([1, 0x87, 0x12, 1]);
    // 원문 순서대로 세 칸을 채우며 앞 칸을 쓴 뒤의 실패는 송신하지 않는다.
    fields.forEach((field, index) => {
        const bytes = Array.from(field), end = bytes.indexOf(0), text = end < 0 ? bytes : bytes.slice(0, end);
        if (text.length >= HTML_ZSEND_FIELD_BYTES) throw new RangeError('HTML Zsend의 원문 80바이트 필드 범위');
        packet.set(text, HTML_ZSEND_FIELDS[index]);
    });
    return packet;
}

// 87h 헤더(버전1·길이274) 뒤 0x22의 "GET"을 먼저 쓰고 4바이트부터 섹션 이름을 첫 NUL까지 복사한다.
// 긴 섹션은 원문처럼 GET 필드를 덮을 수 있으며 패킷 밖은 거부한다. 쓰지 않는 바이트는 0이다.
export function requestMenuPacket(section) {
    const text = Array.from(displayTextCodec.encode(String(section)));
    const packet = new Uint8Array(HTML_ZSEND_BYTES);
    packet.set([1, 0x87, 0x12, 1]); packet.set([71, 69, 84, 0], 0x22);
    // 문자열을 NUL까지 요청 패킷에 복사하고 패킷을 넘으면 예외를 낸다.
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
