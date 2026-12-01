// 편집 Fort의120BYTE Territory와 현재 State 첫BYTE에서 전투회복 bit4를 원문순서로 지운다.

// 원본20개×6BYTE의 전체 크기와 조건부29번 로그문구다.
const TERRITORY_BYTES = 120, TERRITORY_COUNT = 20, RECOVERED = 'Territory recovered from Battle!\n';
// 선택된 장치만 요구하며 부분읽기·기록쓰기·현재owner 변이를 되돌리지 않는다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('Territory 회복 장치 미연결: ' + name); return hooks[name](...args); }

// hooks는 현재owner/read/log/write/state를 동기로 제공한다. 기록은 지역120BYTE이며 callback수명 밖에 보관하지 않는다.
export function recoverFortTerritory(hooks) {
    const records = new Uint8Array(TERRITORY_BYTES);
    need(hooks, 'read', need(hooks, 'owner'), records);
    for (let index = 0; index < TERRITORY_COUNT; index++) { // 각두번째BYTE만읽고 로그복귀뒤 같은 현재BYTE의bit4를 지운다.
        const offset = index * 6 + 1;
        if (records[offset] & 4) { need(hooks, 'log', 29, RECOVERED); records[offset] &= 0xfb; }
    }
    need(hooks, 'write', need(hooks, 'owner'), records);
    const state = need(hooks, 'state', need(hooks, 'owner'));
    if (!(state instanceof Uint8Array) || state.length === 0) throw new RangeError('Territory 회복State 첫BYTE 물리범위');
    state[0] &= 0xfb;
}

// 실제 Session owner의 같은 Runtime/Template/State와 현재templateOwner를 사용한다. World Load/loaded는 실행하지 않는다.
export function recoverSessionFortTerritory(owner) {
    if (!owner?.runtime || owner.runtime.pool !== owner.core?.pool || owner.headers !== owner.templateStorage?.headers()) throw new Error('Territory 회복의 같은 실제 Session Runtime/Template 계약');
    recoverFortTerritory({
        owner: () => owner.playerState.templateOwner, read: (slot, records) => owner.runtime.readTerritory(slot, records),
        log: (level, message) => need(owner.services.player, 'log', level, message), write: (slot, records) => owner.writeTerritory(slot, records), state: (slot) => owner.templateState.get(slot),
    });
}
