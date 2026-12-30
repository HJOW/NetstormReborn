// CPP UberGump::RequestBattleReconnect·QueueReconnectBattleWorld의 재접속 요청 인계를 옮긴다.
// Prepared 캡슐/routes로 reconnect·recovery 요청을 만들고 next[31] 경로 해석·State 인계를 수행한다.
// 대기실 종료·Zone 보존·LoadLanBattleWorld 게시는 제품 부모(EL-9e3c)가 맡으며 cold 인수 거절은 여기서 던진 뒤 호출자가 복구한다.
// (2026-12-09 WB04-E1873: EL-9e3b3 재접속 요청 인계)
import { LanBattleRoutes } from './lan-battle-routes.js';

const BLOCK_DWORDS = 36; // LocalMissionStateStorage 한 블록의 DWORD 수다.

// 거절된 읽기·cold 인수의 재접속 중단을 호출자에 알린다. 호출자는 현재 상태 복원과 실패 Tell 게시를 맡는다.
export class ReconnectReadRejected extends Error {
    // 재접속 읽기 거절을 알리는 예외를 만든다.
    constructor(message = '재접속 읽기 거절') { super(message); this.name = 'ReconnectReadRejected'; }
}

// cold 인수 거절: 현재 전투 World 보유 없이 takeServer에 들어가면 복구를 거절하고 재접속 읽기를 중단한다.
// (CPP RequestBattleReconnect의 takeServer 갈래: ownsBattle 거짓이면 LanRecovery().Reject("coldRecoveryRequiresLivePeer") 뒤 RecoveryReadRejected)
export function rejectColdReconnectTakeover(recovery) {
    if (!recovery || typeof recovery.reject !== 'function') throw new TypeError('재접속 복구 거절 장치 미연결');
    recovery.reject('coldRecoveryRequiresLivePeer');
    throw new ReconnectReadRejected('coldRecoveryRequiresLivePeer');
}

// DWORD는 정수 0..0xffffffff만 받는다.
function dword(value, name) {
    if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) throw new RangeError(`재접속 요청 ${name} DWORD 범위`);
    return value >>> 0;
}
// NUL까지의 현재 이름을 읽으며 다음 바이트를 문자열로 읽지 않는다.
function handleText(bytes) {
    if (!(bytes instanceof Uint8Array)) throw new TypeError('재접속 요청의 실제 현재 이름 물리 필요');
    const end = bytes.indexOf(0);
    if (end < 0) throw new RangeError('복구 현재 이름의 실제 NUL 누락');
    return String.fromCharCode(...bytes.subarray(0, end));
}
// 검증한 복구 값의 불변 사본을 호출자가 바꾸지 않는 계약으로 보관한다.
function checkPrepared(prepared) {
    if (prepared === null || typeof prepared !== 'object') throw new TypeError('재접속 요청의 실제 복구 검증값 누락');
    dword(prepared.battleId, '전투 ID'); dword(prepared.seed, 'seed');
    if (!(prepared.routes instanceof LanBattleRoutes)) throw new TypeError('재접속 요청의 실제 복구 경로 누락');
    if (prepared.frozen === null || typeof prepared.frozen !== 'object' || !Array.isArray(prepared.frozen.packages)) throw new TypeError('재접속 요청의 실제 복구 고정 구성 누락');
    if (!Array.isArray(prepared.faultedIds)) throw new TypeError('재접속 요청의 실제 복구 오류 목록 누락');
}

// 검증된 Prepared 캡슐의 경로를 현재 대기실 경로보다 우선해 캡처한다. 실제 포트 해석/전환/게시 효과는 없다.
// prepared는 ClientLanRecovery의 검증 사본 또는 null, routes는 현재 LanBattleRoutes 또는 null이다.
export function reconnectBattleRoutes(prepared = null, routes = null) {
    let effectiveRoutes = null;
    if (prepared !== null && prepared !== undefined) {
        checkPrepared(prepared);
        effectiveRoutes = prepared.routes;
    } else if (routes !== null && routes !== undefined) {
        if (!(routes instanceof LanBattleRoutes)) throw new TypeError('재접속 요청의 실제 대기실 경로 누락');
        effectiveRoutes = routes;
    }
    return effectiveRoutes;
}

// 제품 부모가 대기실 반납/State 복원/대기 검사/Prepared 반납을 마친 뒤 요청 사본만 만든다. 경로 해석은 실행하지 않는다.
export function createReconnectBattleWorldRequest({ prepared = null, routes = null, handle, modBattle = null }) {
    // NUL 검사와 복구 사본은 실제 요청 생성 위치에서만 실행한다.
    const name = handleText(handle), effectiveRoutes = reconnectBattleRoutes(prepared, routes);
    const request = { routes: effectiveRoutes, reconnect: true, handle: name };
    if (prepared !== null && prepared !== undefined) {
        request.recovery = { battleId: prepared.battleId, seed: prepared.seed, routes: prepared.routes, frozen: prepared.frozen, faultedIds: [...prepared.faultedIds] };
        request.mods = prepared.frozen;
        request.modBattleId = prepared.battleId;
        request.recoverySource = modBattle;
    }
    return request;
}

// 기존 순수 인계 API는 이름/복구 검증 뒤 같은 next31을 한 번만 해석하는 계약을 유지한다.
// remoteSubscriber는 DWORD, next는36DWORD, handle은 NUL 포함 BYTE 이름이다. 반환은 같은 next와 reconnect/recovery 요청 사본이다.
export function queueReconnectBattleWorld({ prepared = null, routes = null, remoteSubscriber, next, handle, modBattle = null }) {
    dword(remoteSubscriber, '원격 후보');
    if (!(next instanceof Uint32Array) || next.length !== BLOCK_DWORDS) throw new TypeError('재접속 요청의 실제 다음 상태 블록 36DWORD 필요');
    // 생성 중 실패하면 next를 쓰지 않는 기존 순수 API의 실패 경계다.
    const request = createReconnectBattleWorldRequest({ prepared, routes, handle, modBattle });
    if (request.routes) next[31] = request.routes.resolve(remoteSubscriber, next[31]);
    return { next, request };
}
