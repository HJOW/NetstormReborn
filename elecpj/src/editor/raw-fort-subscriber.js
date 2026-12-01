// 원본 Subscriber 스트림 읽기/등록/쓰기/변경의 현재 manager·물리 handle·부분 효과를 보존한다.
import { saveFortMissionName } from '../../../webpj/www/core/raw-fort-mission-save.js';

// 읽기 부모의 원본 Template/memstream 진단 줄이다. 복귀하는 진단 뒤 현재 상태를 다시 읽는다.
export const SUBSCRIBER_LOAD_ASSERTION = Object.freeze({ missingManager: 0x1d8, positionPastEnd: 0x2e });

// 선택된 장치에서만 누락을 보고해 앞선 실제 효과를 보존한다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('Fort Subscriber 실제 경계 미연결: ' + name); return hooks[name](...args); }
// 한 원문 DWORD/WORD/BYTE 접근만 물리 검사한다. 논리 end로 선행 복사를 생략하지 않는다.
function read(bytes, offset, width) {
    if (!(bytes instanceof Uint8Array) || offset > bytes.length || width > bytes.length - offset) throw new RangeError('Fort Subscriber 직접읽기 물리범위');
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); return width === 4 ? view.getUint32(offset, true) : width === 2 ? view.getUint16(offset, true) : view.getUint8(offset);
}
// 한 복사 단위의 쓰기만 검사해 실패 이전의 prefix와 stale 꼬리를 보존한다.
function write(bytes, offset, width, value) {
    if (!(bytes instanceof Uint8Array) || offset > bytes.length || width > bytes.length - offset) throw new RangeError('Fort Subscriber 직접쓰기 물리범위');
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); if (width === 4) view.setUint32(offset, value, true); else if (width === 2) view.setUint16(offset, value, true); else view.setUint8(offset, value);
}
// 현재 pos/end를 캡처한 뒤 DWORD pos 공개와 signed 진단을 순서대로 수행한다.
function advance(fields, length, hooks) { const next = (read(fields, 4, 4) + length) >>> 0, end = read(fields, 8, 4); write(fields, 4, 4, next); if ((next | 0) > (end | 0)) need(hooks, 'assertion', SUBSCRIBER_LOAD_ASSERTION.positionPastEnd); }
// 원본 signedWORD 길이를 캡처하고 진단 뒤 현재 버퍼/위치에서 DWORD·잔여BYTE를 앞으로 복사한다.
function loadString(fields, memory, handle, hooks) {
    const initialData = read(fields, 0, 4), initialPosition = read(fields, 4, 4), word = read(need(memory, 'buffer', initialData), initialPosition, 2);
    advance(fields, 2, hooks); const length = ((word << 16) >> 16) >>> 0;
    const data = read(fields, 0, 4), position = read(fields, 4, 4), source = need(memory, 'buffer', data); let copied = 0;
    for (let chunk = 0; chunk < length >>> 2; chunk++, copied += 4) { // REP MOVSD처럼 네 BYTE를 먼저 읽고 한 단위로 쓴다.
        const value = read(source, (position + copied) >>> 0, 4); write(handle, copied, 4, value);
    }
    for (let byte = 0; byte < (length & 3); byte++, copied++) { // 나머지BYTE도 전방으로 복사하며 내부NUL을 종료로 쓰지 않는다.
        const value = read(source, (position + copied) >>> 0, 1); write(handle, copied, 1, value);
    }
    advance(fields, length, hooks); write(handle, length, 1, 0);
}

// readRegistered(key, globals)는 같은 subscriber getter/setter를 변경하며 ReadInt의 변경 여부를 반환한다.
export function finishFortSubscriberRegistration(globals, hooks) {
    if ((globals.subscriber >>> 0) !== 0xffffffff) return;
    if (need(hooks, 'readRegistered', 'registeredSubId', globals)) return;
    globals.subscriber = need(hooks, 'generate') >>> 0; need(hooks, 'configure', `registerdSubId = "${globals.subscriber >>> 0}"`);
}

// 선택된 같은 stream을 동기 빌린 동안 ID/문자열을 읽고 반납 뒤 등록 helper를 호출한다.
export function loadFortSubscriber(slot, handle, globals, hooks) {
    if (!need(hooks, 'manager', slot | 0)) need(hooks, 'assertion', SUBSCRIBER_LOAD_ASSERTION.missingManager);
    const manager = need(hooks, 'manager', slot | 0), stream = need(hooks, 'select', manager, 'Subscriber', 0);
    need(hooks, 'access', stream, (fields, memory) => {
        const data = read(fields, 0, 4), position = read(fields, 4, 4); globals.subscriber = read(need(memory, 'buffer', data), position, 4);
        advance(fields, 4, hooks); loadString(fields, memory, handle, hooks);
    });
    finishFortSubscriberRegistration(globals, hooks);
}

// ID는 인자값을 보존하고 handle은 같은 물리 뷰를 ID 쓰기 뒤에 처음 읽는다. 문자열 저장은 공유 원문 본체다.
export function saveFortSubscriber(slot, capturedId, capturedHandle, hooks) {
    if (!need(hooks, 'manager', slot >>> 0)) need(hooks, 'assertion', 0x1cf);
    need(hooks, 'registerSubscriber'); const manager = need(hooks, 'manager', slot >>> 0), stream = need(hooks, 'create', manager, 'Subscriber'), id = new Uint8Array(4);
    new DataView(id.buffer).setUint32(0, capturedId, true); need(hooks, 'write', stream, id);
    saveFortMissionName(stream, capturedHandle, { write: hooks.write, assertion: () => need(hooks, 'assertion', 0x9b) });
}

// 현재 manager/fort 관문 뒤 이름·설정·제목·ID·Subscriber 쓰기·현재 owner 통지를 수행한다.
export function changeFortSubscriber(id, name, my, hooks) {
    if (!need(hooks, 'manager', need(hooks, 'owner')) || !need(hooks, 'fortMode')) return;
    if (name !== null && name !== undefined) {
        const destination = need(hooks, 'handle');
        for (let index = 0; ; index++) { // strcpy처럼 NUL까지 전방 복사하고 물리 실패 이전의 prefix는 남긴다.
            if (index >= name.length || index >= destination.length) throw new RangeError('Fort Subscriber strcpy 물리 범위 부족');
            const byte = name[index]; destination[index] = byte; if (!byte) break;
        }
        const current = need(hooks, 'handle'), end = current.indexOf(0); if (end < 0) throw new RangeError('Fort Subscriber handle NUL 누락');
        need(hooks, 'configure', 'fort.mySubHandle', current.subarray(0, end)); need(hooks, 'title');
    }
    my.value = id >>> 0; const current = need(hooks, 'handle'), owner = need(hooks, 'owner'); need(hooks, 'subscriber', owner, id >>> 0, current); need(hooks, 'notify', need(hooks, 'owner'));
}
