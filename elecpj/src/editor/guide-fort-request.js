// 현재 Guide의 원문 한 슬롯 요청을 작성한다. Fort 재선택·World 설치·요청 소유권은 호출자가 처리한다.
import { makeGuideMissionZone } from '../../../webpj/www/core/local-mission-transport.js';

// 도달한 실제 장치만 확인하며 실패 이전의 Subscriber/요청 prefix는 되돌리지 않는다.
function need(hook) { if (typeof hook !== 'function') throw new Error('현재 Guide Fort 요청의 실제 장치 미연결'); return hook; }
// 큰 Subscriber 효과 뒤 살아 있는 포트를 읽는다. 숫자·함수·참조 상자 중 현재 장치 형식을 사용한다.
function portValue(port) { return Number(typeof port === 'function' ? port() : port && typeof port === 'object' && 'value' in port ? port.value : port) >>> 0; }

// cpppj WriteCurrentGuideFortRequest의 Subscriber1/Champion→현재 handle Zone→State7→복제→현재 순번 증가다.
export function writeCurrentGuideFortRequest(globals, hooks) {
    if (!(globals?.next instanceof Uint32Array) || globals.next.length !== 36 || !globals.sequence || !('value' in globals.sequence)) throw new TypeError('현재 Guide Fort 요청의 실제36DWORD/순번 참조 누락');
    if (!(globals.localAddress instanceof Uint8Array) || globals.localAddress.length < 9) throw new RangeError('현재 Guide Fort 요청의 실제9BYTE 주소 누락');
    need(hooks?.subscriber)(1, Uint8Array.of(67, 104, 97, 109, 112, 105, 111, 110, 0));
    const packet = makeGuideMissionZone(need(hooks.handle)()); // Subscriber가 바꾼 같은 handle을 복귀 뒤 처음 읽는다.
    const next = globals.next, address = globals.localAddress, view = new DataView(address.buffer, address.byteOffset, address.byteLength); // 현재 주소의 낮은8BYTE만 DWORD 둘로 읽는다.
    next[0x54 / 4] = view.getUint32(0, true); next[0x58 / 4] = view.getUint32(4, true);
    next[0x5c / 4] = ((next[0x5c / 4] & 0xffffff00) | address[8]) >>> 0;
    next[0] = 7; next[0x7c / 4] = portValue(globals.port);
    next[0x80 / 4] = Number(need(hooks.duplicate)(packet)) >>> 0;
    globals.sequence.value = (globals.sequence.value + 1) >>> 0;
}
