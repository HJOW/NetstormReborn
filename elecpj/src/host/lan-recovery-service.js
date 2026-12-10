// 메인 프로세스에서 고정 !state.dat의 복구 세대·거래를 소유한다. IPC는 값과 숫자 대여 ID만 받는다.
import { ClientLanRecovery } from '../network/client-lan-recovery.js';
import { deleteLanRecoveryCheckpoint } from '../network/lan-recovery-store.js';
import { encodeLanRecoveryCapsule, decodeLanRecoveryCapsule, LAN_RECOVERY_CAPSULE_MAX_BYTES } from '../network/mod-lan-recovery-capsule.js';
import { LanBattleRoutes } from '../network/lan-battle-routes.js';
export { builtLanRecoveryValidation } from '../network/lan-recovery-validation.js'; // main도 renderer와 동일한 빌드 신뢰 자료를 사용한다.
// 메인 설정 초기화도 같은 Native/기록 삭제 잠금 거래를 사용한다.
export { deleteLanRecoveryCheckpoint };

// 공개 연산별 정확 필드다. 임의 경로·파일명·함수·Node 객체는 받지 않는다.
const FIELDS = Object.freeze({ create: [], newSession: ['client'], newWriter: ['client', 'session'], retire: ['client', 'session'], guard: ['client', 'session', 'writer'], guardReady: ['client', 'session', 'writer'], observe: ['client', 'session', 'writer', 'report'], setCapture: ['client', 'session', 'enabled'], capture: ['client', 'session', 'capsule', 'error'], refresh: ['client', 'session'], refreshReady: ['client', 'session'], read: ['client'], readContext: ['client', 'expected', 'battleId', 'routes', 'fixedTimeEnabled'], clear: ['client'], failure: ['client'], reject: ['client', 'reason'], diagnostics: ['client'], dispose: ['client'], delete: ['client'] });
// SavedStateWriter가 보내는 관찰 값의 고정 필드이며 파일 성공은 실제 디스크와 다시 대조한다.
const REPORT_FLAGS = Object.freeze(['opened', 'closed', 'allWritesComplete', 'streamError', 'captureHealthy', 'observerHealthy', 'finished', 'normalReturn', 'success']);
// ID는 숫자 정수 한 종류만 허용한다. 부호 변환으로 오래된 ID를 재사용하지 않는다.
function id(value) { if (!Number.isSafeInteger(value) || value < 1) throw new TypeError('복구 대여 ID 범위 오류'); return value; }
// 고정 키만 가진 일반 값 객체인지 확인한다.
function fields(value, keys) {
    if (!value || Object.getPrototypeOf(value) !== Object.prototype || Object.keys(value).length !== keys.length || keys.some(key => !Object.hasOwn(value, key))) throw new TypeError('복구 IPC 필드 계약 위반');
}
// 부분 실패도 완료 관찰을 전달할 수 있게 하되 이미지 할당과 모든 수치의 범위를 제한한다.
function reportValue(value) {
    fields(value, ['attempt', 'closeResult', 'requestedBytes', 'image', ...REPORT_FLAGS]);
    id(value.attempt);
    if (!Number.isSafeInteger(value.closeResult) || !Number.isSafeInteger(value.requestedBytes) || value.requestedBytes < 0 || REPORT_FLAGS.some(key => typeof value[key] !== 'boolean')) throw new TypeError('복구 관찰 수치/표시 계약 위반');
    if (!(value.image instanceof Uint8Array) && !Array.isArray(value.image)) throw new TypeError('복구 관찰 이미지 형식 오류');
    if (value.image.length > 976 || [...value.image].some(byte => !Number.isInteger(byte) || byte < 0 || byte > 255)) throw new TypeError('복구 관찰 이미지 범위 오류');
    return { ...value, image: Uint8Array.from(value.image) };
}

// 메인만 생성한다. file은 사용자 고정 SavedStateFile이며 recoveryOptions는 신뢰 검증 장치의 내부 주입이다.
export class LanRecoveryHostService {
    // 고정 FILE·신뢰 검증 장치와 현재 Client 세대, 각 Session/writer의 실제 대여 장부다.
    #file; #options; #client = null; #generation = 0; #sessions = new Map(); #writers = new Map(); #captures = new Map(); #nextSession = 0; #nextWriter = 0; #readFixed = false;
    // 생성만으로 사용자 파일을 만들거나 읽지 않는다.
    constructor(file, recoveryOptions = {}) { this.#file = file; this.#options = recoveryOptions; }
    // 현재 세대만 조회하고 새로운 복구 Client를 암묵적으로 만들지 않는다.
    #current(client) { if (id(client) !== this.#generation || !this.#client) throw new Error('반납한 복구 Client 대여'); return this.#client; }
    // 같은 현재 Client의 실제 Session만 빌린다.
    #session(value) { this.#current(value.client); const lease = this.#sessions.get(id(value.session)); if (!lease) throw new Error('다른 복구 Session 대여'); return lease; }
    // 다른 Session의 writer로 guard·완료를 보내지 못하게 한다.
    #writer(value) { const lease = this.#session(value), writer = this.#writers.get(id(value.writer)); if (!writer || writer.lease !== lease) throw new Error('다른 복구 writer 대여'); return writer; }
    // 닫히는 세대의 실제 FILE을 먼저 반납하고 미완료 관찰을 실패로 마쳐 자기 디스크 잠금을 돌려준다.
    dispose() {
        if (!this.#client) return;
        for (const lease of this.#sessions.values()) lease.retire(); // 이전 세대의 새 guard를 모두 차단한다.
        try { this.#file.dispose(); }
        finally {
            for (const writer of this.#writers.values()) writer.selection.observer({ finished: true, attempt: writer.binding.attempt, success: false }); // 각 binding의 자기 잠금만 해제한다.
            this.#client.dispose(); this.#client = null; this.#sessions.clear(); this.#writers.clear(); this.#captures.clear();
        }
    }
    // 출처 검사는 호출자가 맡는다. 이 경계는 연산/세대/자료 범위를 검사한 뒤 같은 제품 복구 구현을 호출한다.
    request(value) {
        if (typeof value?.op !== 'string' || !Object.hasOwn(FIELDS, value.op)) throw new TypeError('허용하지 않은 복구 연산');
        const keys = FIELDS[value.op]; fields(value, ['op', ...keys]);
        const op = value.op;
        if (op === 'create') {
            this.dispose(); this.#generation = id(this.#generation + 1);
            this.#client = new ClientLanRecovery({ ...this.#options, fixedTimeEnabled: () => this.#readFixed || Boolean(this.#options.fixedTimeEnabled?.()), nativeFile: this.#file.path(), readLegacy: () => null, readImage: image => Uint8Array.from(image) });
            return this.#generation;
        }
        if (op === 'dispose' && id(value.client) === this.#generation) {
            const current = this.#client; this.dispose(); return current?.diagnostics() ?? null; // 반납 뒤 마지막 진단은 파일 접근 없이 renderer에 보존한다. 반복 종료는 무해하다.
        }
        const client = this.#current(value.client);
        if (op === 'newSession') {
            if (this.#sessions.size >= 1024) throw new Error('복구 Session 대여 상한');
            const token = id(++this.#nextSession), lease = client.newSession(); this.#sessions.set(token, lease); this.#captures.set(lease, { enabled: false, value: null, error: '' }); return token;
        }
        if (op === 'newWriter') {
            if (this.#writers.size >= 4096) throw new Error('복구 writer 대여 상한');
            const lease = this.#session(value), token = id(++this.#nextWriter); this.#writers.set(token, { lease, ...lease.writerSelection() }); return token;
        }
        if (op === 'retire') { const lease = this.#session(value); lease.retire(); const capture = this.#captures.get(lease); capture.value = null; capture.error = ''; capture.enabled = false; return undefined; }
        if (op === 'setCapture') {
            if (typeof value.enabled !== 'boolean') throw new TypeError('복구 캡처 등록 형식 오류');
            const lease = this.#session(value), capture = this.#captures.get(lease);
            lease.setCapture(value.enabled ? () => { if (capture.error) throw new Error(capture.error); return capture.value; } : null);
            capture.enabled = value.enabled; capture.value = null; capture.error = ''; return undefined;
        }
        if (op === 'capture') {
            const lease = this.#session(value), capture = this.#captures.get(lease);
            if (!capture.enabled || lease.retired) throw new Error('미등록/반납된 복구 캡처');
            if (typeof value.error !== 'string' || value.error.length > 2048 || (value.error && value.capsule !== null)) throw new TypeError('복구 캡처 오류 형식');
            if (value.capsule !== null && (!(value.capsule instanceof Uint8Array) || value.capsule.length > LAN_RECOVERY_CAPSULE_MAX_BYTES)) throw new TypeError('복구 캡처 BYTE 상한');
            capture.value = null; capture.error = value.error;
            if (capture.error) return false;
            try { capture.value = value.capsule === null ? null : decodeLanRecoveryCapsule(value.capsule, this.#options); return true; }
            catch (error) { capture.error = String(error?.message ?? error).slice(0, 2048) || '복구 캡슐 검증 실패'; return false; } // 실제 guard/refresh가 같은 저장 실패 진단을 남기고 파일을 보존한다.
        }
        if (op === 'refresh') return this.#session(value).refresh();
        if (op === 'refreshReady') return this.#session(value).refreshReady();
        if (op === 'guardReady') return this.#writer(value).selection.guardReady();
        if (op === 'guard') return this.#writer(value).selection.guard(this.#file.path());
        if (op === 'observe') {
            const writer = this.#writer(value);
            try { writer.selection.observer(reportValue(value.report)); }
            catch (error) { writer.lease.retire(); writer.selection.observer({ finished: true, attempt: writer.binding.attempt, success: false }); throw error; }
            return undefined;
        }
        if (op === 'read' || op === 'readContext') {
            let expected = null, battleId = 0, routes = null; // 옛 읽기는 현재 전투 제한 없는 시작 질문의 같은 경로다.
            this.#readFixed = false;
            if (op === 'readContext') {
                if (typeof value.fixedTimeEnabled !== 'boolean' || !Number.isInteger(value.battleId) || value.battleId < 0 || value.battleId > 0xffffffff) throw new TypeError('복구 읽기 정책/전투 ID 범위');
                this.#readFixed = value.fixedTimeEnabled; battleId = value.battleId;
                if (value.expected !== null) {
                    fields(value.expected, ['battleId', 'configSha256', 'seed', 'faultedIds']);
                    if (!Number.isInteger(value.expected.battleId) || value.expected.battleId < 1 || value.expected.battleId > 0xffffffff || !Number.isInteger(value.expected.seed) || value.expected.seed < 0 || value.expected.seed > 0xffffffff || typeof value.expected.configSha256 !== 'string' || !/^[a-f0-9]{64}$/u.test(value.expected.configSha256) || !Array.isArray(value.expected.faultedIds) || value.expected.faultedIds.length > 8 || value.expected.faultedIds.some(item => typeof item !== 'string' || item.length > 64)) throw new TypeError('복구 현재 MOD 사본 범위');
                    expected = value.expected;
                }
                if (value.routes !== null) { if (!Array.isArray(value.routes) || value.routes.length > 8 || value.routes.some(row => !Array.isArray(row) || row.length !== 2)) throw new TypeError('복구 현재 경로 범위'); routes = new LanBattleRoutes(value.routes); }
            }
            const image = client.readSaved(expected, battleId, routes);
            return { kind: client.kind, image, capsule: client.prepared ? encodeLanRecoveryCapsule(client.prepared) : null, diagnostics: client.diagnostics() };
        }
        if (op === 'clear') return client.clearPrepared();
        if (op === 'failure') return client.takeFailure();
        if (op === 'reject') { if (typeof value.reason !== 'string' || value.reason.length > 2048) throw new TypeError('복구 거절 진단 범위'); return client.reject(value.reason); }
        if (op === 'diagnostics') return client.diagnostics();
        if (op === 'dispose') return this.dispose();
        return deleteLanRecoveryCheckpoint(this.#file.path(), () => this.#file.remove());
    }
}

// 최상위 앱 출처와 단일 인수만 허용하고 예외는 기존 동기 IPC 응답 형식으로 전달한다.
export function makeLanRecoveryHandler({ service, isTrustedSender, canRequest = () => true, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 복구 호출자/인수');
            if (!canRequest(args[0]?.op)) throw new Error('초기화/종료 뒤 복구 요청 차단');
            event.returnValue = { ok: true, value: service.request(args[0]) };
        } catch (error) { try { onError?.(error); } catch { /* 로그 실패로 복구 오류를 덮지 않는다. */ } event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) }; }
    };
}
