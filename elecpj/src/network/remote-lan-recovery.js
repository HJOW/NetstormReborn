// Node API 없이 제한된 메인 복구 IPC를 제품 Client/Session 계약으로 대여한다.
import { makeSavedStateFileWriteHooks } from './saved-state-file-writer.js';
import { decodeLanRecoveryCapsule } from './mod-lan-recovery-capsule.js';
import { makeClientSavedStateReader } from '../editor/client-saved-state-reader.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { LAN_RECOVERY_READ_KINDS } from './lan-recovery-text.js'; // 반납 뒤 진단도 같은 제품 분류 번호를 유지한다.

// 현재 앱의 실제 Native reader를 사용한다. 생성 자체는 파일을 읽거나 새 World를 만들지 않는다.
export function createRemoteLanRecovery(app, host) {
    const reader = makeClientSavedStateReader({ local: app._clientLocal, coreData: app._clientCoreData, players: app._clientPlayers, fort: app._clientFort, gameplay: app._clientGameplay, fileNames: new RawFileName(), device: host.savedState });
    return new RemoteLanRecovery(host.lanRecovery, reader);
}

// read는 검증한 이미지 사본만 기존 Native reader에 반영한다. IPC 오류를 단독 저장 성공으로 바꾸지 않는다.
export class RemoteLanRecovery {
    // 현재 메인 Client ID·고정 통로·실제 Native reader와 마지막 읽기/진단 사본이다.
    #api; #reader; #client; #disposed = false; #kind = 'Absent'; #prepared = null; #rejected = false; #diagnostics = { kind: 0, rejected: false, disposed: false, prepared: false, failure: '', saveFailure: '' };
    // 메인의 실제 생성 결과만 ID로 사용한다. 경로/Node 객체를 받지 않는다.
    constructor(api, reader) {
        if (typeof api?.request !== 'function' || typeof reader?.read !== 'function' || typeof reader.readImage !== 'function') throw new TypeError('출하 복구 IPC/Native reader 계약 위반');
        this.#api = api; this.#reader = reader; this.#client = api.request({ op: 'create' });
    }
    // 모든 호출에 현재 세대 ID를 붙이며 IPC 호출자가 임의 Client를 선택하지 않는다.
    #send(op, values = {}) { return this.#api.request({ op, client: this.#client, ...values }); }
    // 현재 메인 Session에 같은 renderer writer의 관찰/guard를 연결한다. MOD 캡처는 후속 f에서 연결한다.
    newSession(capture = null) {
        if (this.#disposed) throw new Error('반납한 복구 Client');
        if (capture !== null) throw new Error('출하 복구 캡처 미연결(EL-9e3c1f)');
        const session = this.#send('newSession'); let retired = false; // Session 반납은 반복할 수 있지만 새 guard는 항상 거절한다.
        const send = (op, values = {}) => this.#send(op, { session, ...values });
        return {
            get serial() { return session; },
            get retired() { return retired; },
            // 같은 Client가 먼저 닫혔으면 메인에서 이미 모든 거래를 반납했다.
            retire: () => { if (!retired && !this.#disposed) send('retire'); retired = true; },
            // 원문 FileName 고리와 실제 고정 FILE 요청은 renderer의 기존 writer가 그대로 수행한다.
            hooks: ({ fileNames, device, currentFort }) => {
                if (this.#disposed) throw new Error('반납한 복구 Client');
                const writer = send('newWriter');
                return { hooks: makeSavedStateFileWriteHooks(fileNames, device, currentFort, {
                    guard: () => !this.#disposed && !retired && send('guard', { writer }),
                    observer: report => { if (!this.#disposed) send('observe', { writer, report }); },
                }) };
            },
        };
    }
    // reader의 전역 반영 전에 메인 검증·capsule 해독을 완료한다.
    readSaved() {
        this.#prepared = null; this.#kind = 'Absent'; this.#rejected = false;
        if (this.#disposed) { this.reject('recoveryDisposed'); return 0; }
        try {
            const value = this.#send('read'); this.#kind = value.kind; this.#diagnostics = value.diagnostics; this.#rejected = value.diagnostics.rejected;
            if (this.#rejected || this.#kind === 'Absent') return 0;
            if (value.capsule) this.#prepared = decodeLanRecoveryCapsule(value.capsule);
            return this.#kind === 'Legacy' ? this.#reader.read() : this.#reader.readImage(value.image);
        } catch (error) { this.reject(error?.message ?? '출하 복구 읽기 오류'); return 0; }
    }
    // 값 사본만 공개하며 getter에서 파일을 읽지 않는다.
    get prepared() { return this.#prepared; }
    get kind() { return this.#kind; }
    rejected() { return this.#rejected; }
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
