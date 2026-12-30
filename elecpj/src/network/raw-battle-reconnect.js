// o/RawBattleReconnect.cpp의 저장 복구/자동 서버 선택을 같은 현재 Player와 상태 블록으로 수행한다.
// 자동/복구 후보를 고르고 실제 원격 next7을 작성했을 때만 참을 돌려주며, 입력 관문 복귀를 새 시작으로 오해하지 않는다.
// 월드 교체는 다음 State7 부모가 담당하며 이 모듈은 상태/next 쓰기와 통지만 수행한다. 소켓/VM/파일을 열지 않는다.
// (2026-12-09 WB04-E1871: EL-9e3b1 RawBattleReconnect 이식)

const STRIDE = 180, PLAYER_COUNT = 9, ROW_BYTES = STRIDE * PLAYER_COUNT; // 현재 Player9행의 물리 폭이다.
const BLOCK_DWORDS = 36; // LocalMissionStateStorage 한 블록의 DWORD 수다.
const FLAG_ACTIVE = 1, FLAG_SERVER = 8, FLAG_EXCLUDED = 0x200; // 원문 0x50행의 참가/서버/제외 비트다.

// 선택한 실제 효과만 요구하며 호출 전 상태를 되돌리지 않는다.
function need(hook) { if (typeof hook !== 'function') throw new Error('재접속의 실제 장치 미연결'); return hook; }
// 현재 base를 매조회 읽으며 행 범위를 확인한다.
function row(players, owner) {
    if (!(players instanceof Uint8Array) || players.length !== ROW_BYTES || !Number.isInteger(owner) || owner < 0 || owner >= PLAYER_COUNT) throw new RangeError('재접속 Player9 물리 범위');
    return players.subarray(owner * STRIDE, owner * STRIDE + STRIDE);
}
// 실제 네 BYTE를 낮은 순서로 읽는다.
function read(rowBytes, offset) {
    if (offset < 0 || offset > STRIDE - 4) throw new RangeError('재접속 Player 읽기 범위');
    return new DataView(rowBytes.buffer, rowBytes.byteOffset, rowBytes.byteLength).getUint32(offset, true);
}
// NUL까지의 이름/주소를 읽으며 다음 필드의 바이트를 문자열로 읽지 않는다.
function text(bytes) {
    const end = bytes.indexOf(0);
    if (end < 0) throw new RangeError('재접속 이름/주소 NUL 누락');
    return String.fromCharCode(...bytes.subarray(0, end));
}
// NUL 포함 복사이며 뒤 바이트 보존/실패 전 부분 쓰기다.
function copy(target, source) {
    // NUL까지 바이트를 복사하며 범위를 벗어나면 예외를 낸다.
    for (let index = 0; ; index += 1) {
        if (index >= source.length || index >= target.length) throw new RangeError('재접속 이름 복사 물리 범위');
        target[index] = source[index];
        if (!source[index]) return;
    }
}
// x87_ftol의 signed64 정수부와 하위 DWORD, 범위 밖 indefinite 하위 0을 보존한다.
function truncate(value) {
    const wide = Number(value);
    if (!Number.isFinite(wide) || wide >= 2 ** 63 || wide < -(2 ** 63)) return 0;
    return Number(BigInt(Math.trunc(wide)) & 0xffffffffn);
}
// DWORD는 정수 0..0xffffffff만 받는다.
function dword(value, name) {
    if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) throw new RangeError(`재접속 ${name} DWORD 범위`);
    return value >>> 0;
}
// 값 상자는 `{ value }` 객체이며 읽기와 쓰기를 같은 위치에서 수행한다.
function box(owner, name) {
    const candidate = owner?.[name];
    if (candidate === null || typeof candidate !== 'object' || !('value' in candidate)) throw new TypeError(`재접속의 실제 ${name} 상자 누락`);
    return candidate;
}
// 같은 현재 Player/상태 블록과 선택된 실제 효과를 빌리며 생성은 게임/전송/UI 효과를 실행하지 않는다.
function checkGlobals(globals) {
    if (globals === null || typeof globals !== 'object') throw new TypeError('재접속의 실제 전역 누락');
    // 현재와 다음 상태 블록이 36 DWORD 배열인지 검사한다.
    for (const name of ['current', 'next']) {
        const block = globals.state?.[name];
        if (!(block instanceof Uint32Array) || block.length !== BLOCK_DWORDS) throw new TypeError('재접속의 실제 상태 블록 36DWORD 필요');
    }
    if (!Number.isInteger(globals.abortPending) || globals.abortPending < 0 || globals.abortPending > 0xffffffff) throw new RangeError('재접속 중단 DWORD 범위');
    // 상자 형태여야 하는 전역 값들을 하나씩 검사한다.
    for (const name of ['scriptBreak', 'sourceType', 'mySubscriber', 'noRestartSerial']) box(globals, name);
    if (!Number.isInteger(globals.restoreOwner) || globals.restoreOwner < 0 || globals.restoreOwner > 0xffffffff) throw new RangeError('재접속 복구 owner 범위');
    if (!Number.isInteger(globals.restoreSubscriber) || globals.restoreSubscriber < 0 || globals.restoreSubscriber > 0xffffffff) throw new RangeError('재접속 복구 subscriber 범위');
    if (!(globals.previousHandle instanceof Uint8Array) || !(globals.handle instanceof Uint8Array)) throw new TypeError('재접속의 실제 이전/현재 이름 물리 필요');
    if (typeof globals.players !== 'function') throw new TypeError('재접속의 실제 Player 조회 누락');
}

// 자동/복구 후보를 고르고 실제 원격 next7을 작성했을 때만 참이다.
// globals: { state: { current, next } (36DWORD Uint32Array), abortPending (DWORD), scriptBreak/sourceType/mySubscriber/noRestartSerial ({value} 상자),
//   restoreOwner/restoreSubscriber (DWORD), previousHandle/handle (Uint8Array), players ((): Uint8Array(1620)) }.
// hooks: { battleFinished/closeAll/readSaved/takeServer/deleteSaved ((), 필수), setHandle ((string)), gamePort (()=>DWORD),
//   localSp (()=>float), checking ((()=>boolean)), assertion ((string, line)), serialAlive ((serial)=>boolean),
//   tellNotRestart ((()=>DWORD)), log ((string)), remoteSelected? ((owner, subscriber)) }.
// cold 인수 거절(coldRecoveryRequiresLivePeer)은 호출자(UberReconnect 상당)가 takeServer 갈래에서 수행한다.
export function reconnectBattle(reloadFile, globals, hooks) {
    checkGlobals(globals);
    if (globals.abortPending || need(hooks.battleFinished)()) return false;
    globals.scriptBreak.value = 1;
    need(hooks.closeAll)();
    need(hooks.readSaved)();
    const players = () => need(globals.players)();
    let serverCount = 0, serverOwner = 0; // flags8 집계는 subscriber 유무와 독립이다.
    for (let owner = 1; owner < PLAYER_COUNT; owner += 1) {
        if (read(row(players(), owner), 0x50) & FLAG_SERVER) { serverCount += 1; serverOwner = owner; } // 원문의 마지막 발견 owner를 보관한다.
    }
    if (serverCount !== 1 || !serverOwner) { globals.sourceType.value = 0; globals.state.next[0] = 3; return false; }
    let activeCount = 0, activeOwner = 0; // flags1 집계 역시 미가입 행을 미리 제외하지 않는다.
    for (let owner = 1; owner < PLAYER_COUNT; owner += 1) {
        if (read(row(players(), owner), 0x50) & FLAG_ACTIVE) { activeCount += 1; activeOwner = owner; } // 원문의 마지막 flags1 행이다.
    }
    const takeover = () => { globals.state.current[0] = 15; need(hooks.takeServer)(); }; // next/immediate를 쓰지 않고 같은 현재15를 동기 실행한다.
    if (activeCount === 1 && !reloadFile && read(row(players(), activeOwner), 0x2c) === globals.mySubscriber.value) { takeover(); return false; }
    let attempt = reloadFile ? 0 : 1, index = serverOwner + attempt - 1; // 자동7후보/복구8후보의 서로 다른 최초 위치다.
    for (; attempt < 8; attempt += 1, index += 1) { // 원문 owner1..8을 한 바퀴 이내로 순환하며 실패 때만 다음 후보를 읽는다.
        const owner = index % 8 + 1, currentRow = row(players(), owner), flags = read(currentRow, 0x50);
        if (!(flags & FLAG_ACTIVE) || (flags & FLAG_EXCLUDED) || (reloadFile && owner === globals.restoreOwner)) continue;
        const candidateSubscriber = read(currentRow, 0x2c); // 자기 인수 비교에서 읽은 실제 후보 ID를 후행 통지에도 그대로 사용한다.
        if (candidateSubscriber === globals.mySubscriber.value) {
            if (need(hooks.checking)() && reloadFile) need(hooks.assertion)('!reloadFile', 0xf24);
            takeover();
            return false;
        }
        globals.mySubscriber.value = globals.restoreSubscriber;
        copy(globals.handle, globals.previousHandle);
        need(hooks.setHandle)(text(globals.handle));
        const nextBytes = new Uint8Array(globals.state.next.buffer, globals.state.next.byteOffset, globals.state.next.byteLength);
        copy(nextBytes.subarray(0x54, 0x54 + 40), currentRow.subarray(0x30, 0x30 + 30));
        globals.state.next[31] = dword(need(hooks.gamePort)(), '게임 포트');
        globals.state.next[0] = 7;
        globals.state.next[33] = 1;
        globals.state.next[34] = truncate(need(hooks.localSp)());
        need(hooks.log)(`Server down, reconnecting to new server ${text(currentRow.subarray(0x30, 0x30 + 30))}\n`);
        if (hooks.remoteSelected) hooks.remoteSelected(owner, candidateSubscriber);
        return true;
    }
    if (!reloadFile) {
        if (need(hooks.serialAlive)(globals.noRestartSerial.value)) return false;
        globals.noRestartSerial.value = dword(need(hooks.tellNotRestart)(), '안내 serial');
    }
    need(hooks.deleteSaved)();
    return false; // 자동은 안내 신규 생성 때만, 수동은 후보 소진 때마다 삭제한다.
}
