// Node API 없이 제한된 메인 복구 IPC를 제품 Client/Session 계약으로 대여한다.
import { makeSavedStateFileWriteHooks } from './saved-state-file-writer.js';
import { decodeLanRecoveryCapsule, encodeLanRecoveryCapsule } from './mod-lan-recovery-capsule.js';
import { builtLanRecoveryValidation } from './lan-recovery-validation.js';
import { LanBattleRoutes } from './lan-battle-routes.js';
import { makeClientSavedStateReader } from '../../../webpj/www/editor/client-saved-state-reader.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { LAN_RECOVERY_READ_KINDS } from './lan-recovery-text.js'; // 반납 뒤 진단도 같은 제품 분류 번호를 유지한다.

// 현재 앱의 실제 Native reader를 사용한다. 생성 자체는 파일을 읽거나 새 World를 만들지 않는다.
export function createRemoteLanRecovery(app, host) {
    const reader = makeClientSavedStateReader({ local: app._clientLocal, coreData: app._clientCoreData, players: app._clientPlayers, fort: app._clientFort, gameplay: app._clientGameplay, fileNames: new RawFileName(), device: host.savedState });
    return new RemoteLanRecovery(host.lanRecovery, reader, { fixedTimeEnabled: () => app.options.fixedFrameMs > 0 });
}

// read는 검증한 이미지 사본만 기존 Native reader에 반영한다. IPC 오류를 단독 저장 성공으로 바꾸지 않는다.
export class RemoteLanRecovery {
    // 현재 메인 Client ID·고정 통로·실제 Native reader와 마지막 읽기/진단 사본이다.
    #api; #reader; #client; #disposed = false; #kind = 'Absent'; #prepared = null; #rejected = false; #diagnostics = { kind: 0, rejected: false, disposed: false, prepared: false, failure: '', saveFailure: '' };
    #validation; #fixedTimeEnabled; // 현재 빌드/명시 검증 장치와 앱의 고정 시각 정책만 대여한다.
    // 메인의 실제 생성 결과만 ID로 사용한다. 경로/Node 객체를 받지 않는다.
    constructor(api, reader, { validation = null, fixedTimeEnabled = () => false } = {}) {
        if (typeof api?.request !== 'function' || typeof reader?.read !== 'function' || typeof reader.readImage !== 'function') throw new TypeError('출하 복구 IPC/Native reader 계약 위반');
        if (typeof fixedTimeEnabled !== 'function') throw new TypeError('복구 고정 시각 정책 계약 위반');
        this.#validation = validation; this.#fixedTimeEnabled = fixedTimeEnabled;
        this.#api = api; this.#reader = reader; this.#client = api.request({ op: 'create' });
    }
    // 모든 호출에 현재 세대 ID를 붙이며 IPC 호출자가 임의 Client를 선택하지 않는다.
    #send(op, values = {}) { return this.#api.request({ op, client: this.#client, ...values }); }
    // 현재 메인 Session에 같은 renderer writer의 관찰/guard와 고정 전투 캡처를 연결한다.
    newSession(capture = null) {
        if (this.#disposed) throw new Error('반납한 복구 Client');
        if (capture !== null && typeof capture !== 'function') throw new TypeError('복구 고정 공급자 계약 위반');
        const session = this.#send('newSession'); let retired = false, captureSource = null, capturing = false; // 반납·고정 공급자·공급자 재진입을 같은 수명에 보관한다.
        const send = (op, values = {}) => this.#send(op, { session, ...values });
        // 실제 guard/refresh 직전에 한 번만 공급자를 읽는다. 예외는 메인의 같은 저장 진단/거절 경로로 전달한다.
        const synchronize = () => {
            let capsule = null, error = ''; capturing = true;
            try {
                try { const value = captureSource(); if (value != null) capsule = encodeLanRecoveryCapsule(value); }
                catch (failure) { error = String(failure?.message ?? failure).slice(0, 2048) || '복구 공급자 오류'; }
                if (retired || this.#disposed) return false;
                send('capture', { capsule, error }); return true;
            } finally { capturing = false; }
        };
        const lease = {
            // 메인의 같은 lease 식별자이며 임의로 현재 세대를 바꾸지 않는다.
            get serial() { return session; },
            // 순수 반납 상태 조회다. 조회로 IPC/파일을 열지 않는다.
            get retired() { return retired; },
            // 같은 Client가 먼저 닫혔으면 메인에서 이미 모든 거래를 반납했다.
            retire: () => { if (!retired && !this.#disposed) send('retire'); retired = true; captureSource = null; },
            // 등록 성공 뒤에만 로컬 공급자를 바꾸며 사용/저장 뒤 교체는 메인의 실제 Session이 거절한다.
            setCapture: source => {
                if (this.#disposed || retired || capturing) throw new Error('반납/캡처 중인 복구 Session');
                if (source !== null && typeof source !== 'function') throw new TypeError('복구 고정 공급자 계약 위반');
                send('setCapture', { enabled: source !== null }); captureSource = source;
            },
            // Native 재작성 없이 같은 checkpoint의 오류 중지만 갱신한다. 반납 뒤에는 공급자도 읽지 않는다.
            refresh: () => { if (this.#disposed || retired || capturing || !send('refreshReady')) return false; if (captureSource && !synchronize()) return false; return send('refresh'); },
            // 원문 FileName 고리와 실제 고정 FILE 요청은 renderer의 기존 writer가 그대로 수행한다.
            hooks: ({ fileNames, device, currentFort }) => {
                if (this.#disposed) throw new Error('반납한 복구 Client');
                const writer = send('newWriter');
                return { hooks: makeSavedStateFileWriteHooks(fileNames, device, currentFort, {
                    guard: () => { if (this.#disposed || retired || capturing) return false; if (captureSource) { if (!send('guardReady', { writer }) || !synchronize()) return false; } return send('guard', { writer }); },
                    observer: report => { if (!this.#disposed) send('observe', { writer, report }); },
                }) };
            },
        };
        if (capture !== null) lease.setCapture(capture);
        return lease;
    }
    // reader의 전역 반영 전에 메인 검증·capsule 해독을 완료한다.
    readSaved(expected = null, battleId = 0, routes = null) { return this.#readSaved(expected, battleId, routes, false); }
    // 안내 조회도 실제 메인 검증을 사용하고 렌더러의 독립 Native 출력에만 읽는다.
    inspectSaved() { return this.#readSaved(null, 0, null, true); }
    // 메인 통로는 같은 검증 사본만 반환하며 게임 반영/독립 조회는 수신 후 명시 선택한다.
    #readSaved(expected, battleId, routes, inspect) {
        this.#prepared = null; this.#kind = 'Absent'; this.#rejected = false;
        if (this.#disposed) { this.reject('recoveryDisposed'); return 0; }
        try {
            if (routes !== null && !(routes instanceof LanBattleRoutes)) throw new TypeError('복구 현재 경로 장치 누락');
            const current = typeof expected?.diagnostics === 'function' ? expected.diagnostics() : expected;
            const snapshot = current ? { battleId: current.battleId, configSha256: current.configSha256, seed: current.seed, faultedIds: [...current.faultedIds] } : null;
            const value = this.#send('readContext', { expected: snapshot, battleId, routes: routes ? routes.entries().map(row => [row.subscriber, row.port]) : null, fixedTimeEnabled: Boolean(this.#fixedTimeEnabled()) }); this.#kind = value.kind; this.#diagnostics = value.diagnostics; this.#rejected = value.diagnostics.rejected;
            if (this.#rejected || this.#kind === 'Absent') return 0;
            if (value.capsule) this.#prepared = decodeLanRecoveryCapsule(value.capsule, this.#validation ?? builtLanRecoveryValidation(true));
            if (this.#kind === 'Legacy') return inspect ? this.#reader.inspect() : this.#reader.read();
            return inspect ? this.#reader.inspectImage(value.image) : this.#reader.readImage(value.image);
        } catch (error) { this.reject(error?.message ?? '출하 복구 읽기 오류'); return 0; }
    }
    // 값 사본만 공개하며 getter에서 파일을 읽지 않는다.
    get prepared() { return this.#prepared; }
    // 복구 판정의 종류를 돌려준다.
    get kind() { return this.#kind; }
    // 복구 요청이 거절됐는지 알려 준다.
    rejected() { return this.#rejected; }
    // 복구 기록이 없는지를 종류 값으로 판정한다.
    absent() { return this.#kind === 'Absent'; }
    // 거절은 메인의 한 번 실패 안내와 같은 진단에 기록한다.
    reject(reason) {
        this.#prepared = null; this.#kind = 'Blocked'; this.#rejected = true;
        const failure = String(reason).slice(0, 2048);
        if (!this.#disposed) this.#send('reject', { reason: failure });
        else this.#diagnostics = { ...this.#diagnostics, kind: LAN_RECOVERY_READ_KINDS.Blocked, rejected: true, prepared: false, failure };
    }
    // 다음 State에 이전 검증 사본을 넘기지 않는다.
    clearPrepared() { this.#prepared = null; if (!this.#disposed) this.#send('clear'); }
    // 삭제 경로/함수를 전달하지 않고 메인의 고정 Native/기록 거래만 실행한다.
    deleteCheckpoint() { if (this.#disposed) throw new Error('반납한 복구 Client'); return this.#send('delete'); }
    // 메인 실패 소비만 사용해 중복 안내를 만들지 않는다.
    takeFailure() { return this.#disposed ? undefined : this.#send('failure'); }
    // 반납 후에도 마지막 진단은 값 사본으로 조회할 수 있다.
    diagnostics() { if (!this.#disposed) this.#diagnostics = this.#send('diagnostics'); return { ...this.#diagnostics, disposed: this.#disposed || Boolean(this.#diagnostics?.disposed) }; }
    // 최종 종료는 실제 FILE/잠금 반납을 메인에 요청한 뒤 renderer 게시 권한을 닫는다.
    dispose() { if (this.#disposed) return; try { this.#diagnostics = this.#send('dispose') ?? this.#diagnostics; } finally { this.#disposed = true; this.#prepared = null; } }
}
