// 현재 Guide 요청과 일반 Fort 이름 입력이 같은 Session의 실제 Subscriber/Config/파일 통지를 사용하게 한다.
import { changeFortSubscriber } from './raw-fort-subscriber.js';
import { saveSessionFortSubscriber } from './session-fort-subscriber.js';

// 선택된 실제 장치만 요구하며 그 앞의 이름/ID/파일 효과를 보존한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('현재 Session Subscriber 실제 장치 미연결:' + name); return hooks[name](...args); }
// 현재 Template9의 물리 헤더를 원문 조회 위치마다 읽는다. 고정 owner로 치환하지 않는다.
function manager(owner, slot) {
    const bytes = owner.templateStorage.headers(); // 같은 Client의180BYTE이며 별도 manager 복사본을 만들지 않는다.
    if (!Number.isInteger(slot) || slot < 0 || slot >= 9 || bytes.length !== 180) throw new RangeError('현재 Session Subscriber의 실제 Template9 범위');
    return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(slot * 20, true);
}

// cpppj RawCampaignSession::ChangeFortSubscriber의 현재 owner·fort 관문과 실제 writer/Notify를 빌린다.
export function changeSessionFortSubscriber(owner, id, name) {
    const my = { get value() { return owner.globals.mySubscriber; }, set value(value) { owner.globals.mySubscriber = value >>> 0; } }; // 같은 Client ID 참조다.
    changeFortSubscriber(id, name, my, {
        owner: () => owner.playerState.templateOwner, manager: (slot) => manager(owner, slot), fortMode: () => Number(owner.core.ownerMode.fort), handle: () => owner.handle,
        configure: (key, value) => {
            const terminated = new Uint8Array(value.buffer, value.byteOffset, value.byteLength + 1); // std::string_view 바로 뒤의 실제 NUL도 Config span에 포함한다.
            if (terminated[terminated.length - 1] !== 0) throw new RangeError('현재 Session Subscriber Config의 실제 NUL 누락');
            need(owner.services.install, 'setConfig', key, terminated);
        },
        title: () => need(owner.services.install, 'refreshWindowTitle'), subscriber: (slot, capturedId, handle) => saveSessionFortSubscriber(owner, slot, capturedId, handle),
        notify: (slot) => owner.templateState.changed(slot),
    });
}
