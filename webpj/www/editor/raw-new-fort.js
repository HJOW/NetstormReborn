// 원본 NewFort의 manager/신규 자료/파일 부재 부모만 옮긴다. 실제 Session·파일 장치는 호출자가 제공한다.

// 선택된 외부 장치만 원문 위치에서 요구해 미선택 분기와 실패 전 부분 효과를 보존한다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('NewFort의 선택된 실제 하위 미연결: ' + name); return hooks[name](...args); }

// 현재 handle의 첫NUL 앞 실제 뷰다. 문자열 복사/trim 없이 원본 포인터 내용을 빌린다.
function cString(bytes) { const end = bytes.indexOf(0); if (end < 0) throw new RangeError('NewFort 현재 handle의 NUL 물리 범위'); return bytes.subarray(0, end); }

// 정확한20BYTE header의 두 필드만 먼저 쓰고 임시 manager 삭제 뒤 현재 manager를 공개·초기화한다.
export function createNewFortManager(header, name, argument, hooks) {
    if (!(header instanceof Uint8Array) || header.length !== 20) throw new TypeError('NewFort의 실제20BYTE header 누락');
    const view = new DataView(header.buffer, header.byteOffset, header.byteLength);
    if (view.getUint32(0, true)) need(hooks, 'assertion', 0x172);
    view.setUint32(4, 0, true); view.setUint32(16, argument, true);
    if (need(hooks, 'exists', name)) {
        const allocation = need(hooks, 'allocate', 0x114), temporary = allocation ? need(hooks, 'construct', allocation, name) : 0;
        if (!temporary) throw new RangeError('원문 새 manager 임시NULL의 가상 이름 접근');
        const oldName = need(hooks, 'fileName', temporary); need(hooks, 'erase', oldName); need(hooks, 'destroy', temporary); need(hooks, 'release', temporary);
    }
    const allocation = need(hooks, 'allocate', 0x114), current = allocation ? need(hooks, 'construct', allocation, name) : 0;
    view.setUint32(0, current, true); need(hooks, 'initialize', current);
}

// Client의 현재 handle/소유자/난수 참조를 매 효과 직전에 읽고120BYTE Territory·Core10BYTE·State kind를 기록한다.
// translate는 원본 BYTE 뷰를 반환한다. UTF-8 현지화가 필요한 장치는 번역 문자열을 TextEncoder로 준비한다.
export function createNewFortData(globals, hooks) {
    globals.subscriber = 0xffffffff;
    const unnamed = need(hooks, 'translate', 'Unnamed'), end = unnamed.indexOf(0), text = end < 0 ? unnamed : unnamed.subarray(0, end), handle = need(globals, 'handle');
    if (!(text instanceof Uint8Array) || handle.length <= text.length) throw new RangeError('NewFort Unnamed의 실제 handle 출력 폭');
    for (let index = 0; index < text.length; index++) handle[index] = text[index]; // 원문의 전방 복사이며 뒤쪽 stale 바이트를 지우지 않는다.
    handle[text.length] = 0;
    need(hooks, 'configure', 'fort.mySubHandle', cString(need(globals, 'handle'))); need(hooks, 'title'); need(hooks, 'registerSubscriber');
    const records = new Uint8Array(120); //20개×6BYTE의 원문 지역 Territory 레코드다.
    if (!need(globals, 'editor')) {
        records[0] = (records[0] & 0xc7) | 7; need(hooks, 'prepareRandom'); records[3] = need(hooks, 'nextRandom', 254) + 1; records[1] |= 1; records[2] = 0x11;
    }
    const money = need(globals, 'playerKnown') ? Math.fround(need(hooks, 'sp', need(globals, 'localOwner'))) : 0;
    need(hooks, 'addSp', Math.fround(-money)); globals.coreActive = 1;
    const core = need(hooks, 'coreData'); if (!(core instanceof Uint8Array) || core.length < 10) throw new RangeError('NewFort 현재 CoreData의10BYTE 물리 범위'); core.fill(0, 0, 10);
    need(hooks, 'coreWrite', need(globals, 'templateOwner')); need(hooks, 'prepareRandom');
    do { // 난수 반환 뒤 현재 상위WORD를 다시 읽고0도 기록한 뒤 재시도한다.
        const next = need(hooks, 'nextRandom', 65536); globals.coreSeed = ((globals.coreSeed & 0xffff0000) | (next & 0xffff)) >>> 0;
    } while (!(globals.coreSeed & 0xffff));
    const currentHandle = need(globals, 'handle'), subscriberOwner = need(globals, 'templateOwner'), id = globals.subscriber;
    need(hooks, 'subscriber', subscriberOwner, id, currentHandle);
    need(hooks, 'configure', 'fort.mySubHandle', cString(need(globals, 'handle'))); need(hooks, 'title'); need(hooks, 'territory', need(globals, 'templateOwner'), records); need(hooks, 'money', need(globals, 'templateOwner'));
    const editor = need(globals, 'editor'), stateOwner = need(globals, 'templateOwner'), kind = editor ? 2 : 0, state = need(hooks, 'state', stateOwner);
    if (!(state instanceof Uint8Array) || state.length < 18) throw new RangeError('NewFort 현재 State+11의 물리 범위'); state[17] = kind; need(hooks, 'notify', need(globals, 'templateOwner'));
}

// 기존 파일이면 신규 효과 없이 false다. alternate는 호출자가 가진 {value} 참조이며 data 복귀 뒤에만1을 쓴다.
export function installMissingNewFort(alternate, hooks) {
    if (need(hooks, 'exists', need(hooks, 'path'))) return false;
    const name = need(hooks, 'path'); need(hooks, 'manager', need(hooks, 'owner'), name, 0);
    const state = need(hooks, 'state', need(hooks, 'owner')); if (!(state instanceof Uint8Array) || !state.length) throw new RangeError('NewFort State 첫BYTE 물리 범위');
    state[0] |= 1; need(hooks, 'notify', need(hooks, 'owner')); need(hooks, 'data'); alternate.value = 1;
    need(hooks, 'subscriber', need(hooks, 'owner')); need(hooks, 'configure', 'fort.mySubHandle', need(hooks, 'handle')); need(hooks, 'title'); return true;
}
