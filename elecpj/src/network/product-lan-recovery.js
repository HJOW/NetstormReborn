// CPP Client::LanRecovery/DisposeLanRecovery/ExistingLanRecovery의 제품 owner를 옮긴다. 생성 자체는 I/O가 없다.
// 실제 Native 읽기/검증 사본을 같은 Client 수명에서 소유하며 월드/소켓을 만들지 않는다.
// Store/파일 거래는 주입된 factory가 만든 실제 Client가 소유하므로 이 모듈은 node:fs를 import하지 않는다(렌더러 번들 안전).
// factory가 없으면 Native 파일 없는 Legacy 경로로 둔다(CPP store_ null 대응: NewSession은 null을 돌려 원래 파일 factory를 사용한다).
// (2026-12-09 WB04-E1868: EL-9e2c3b Client 복구 owner)
class LegacyLanRecovery {
    // 이 빈 복구 owner가 반납됐는지 기록한다.
    #disposed = false;
    // 일반 writer lease가 없으므로 원래 파일 factory를 사용하라는 null을 돌려준다.
    newSession() {
        if (this.#disposed) throw new Error('반납한 복구 Client');
        return null;
    }
    // Legacy 판정은 제품 호출자가 원래 단독 저장 읽기로 처리하므로 명시 오류로 남긴다.
    readSaved() {
        if (this.#disposed) { this.reject('recoveryDisposed'); return 0; }
        throw new Error('복구 단독 저장 읽기 장치 미연결');
    }
    // 준비된 복구 정보가 없으므로 항상 null을 돌려준다.
    get prepared() { return null; }
    // 복구 기록이 없음을 뜻하는 'Absent' 종류를 돌려준다.
    get kind() { return 'Absent'; }
    // 거절 판정을 하지 않으므로 항상 false이다.
    rejected() { return false; }
    // 복구 기록이 없으므로 항상 true이다.
    absent() { return true; }
    // 거절 요청을 무시한다.
    reject() {}
    // 지울 준비 정보가 없어 아무 일도 하지 않는다.
    clearPrepared() {}
    // 알릴 실패가 없으므로 undefined를 돌려준다.
    takeFailure() { return undefined; }
    // 순수 메모리 조회이며 새 파일을 만들지 않는다.
    diagnostics() { return { kind: 0, rejected: false, disposed: this.#disposed, prepared: false, failure: '', saveFailure: '' }; }
    // 반납 상태를 표시한다.
    dispose() { this.#disposed = true; }
}

// 복구 Client의 생성과 반납을 관리하는 제품 쪽 owner 클래스이다.
export class ProductLanRecoveryOwner {
    // 복구 Client를 만드는 공장이다. 호출될 때만 실제 Client를 만들며 생성 자체는 파일을 만들지 않는다.
    #create;
    // 지연 생성된 실제 복구 Client이며 반납 뒤에도 참조를 유지한다(CPP unique_ptr 대응).
    #instance = null;
    // 종료·Reset All·MOD 종료 뒤의 늦은 게시 차단 표시다(CPP lanRecoveryClosed_ 대응).
    #closed = false;
    // factory가 없으면 Legacy 경로로 둔다(실제 Native 파일 없이 원래 reader만 사용).
    constructor(createClient = null) {
        if (createClient !== null && typeof createClient !== 'function') throw new TypeError('복구 Client 공장 계약 위반');
        this.#create = createClient;
    }
    // 필요할 때만 복구 owner를 생성하며 생성 자체는 I/O가 없다. 닫힌 뒤에는 즉시 반납된 사본을 돌려준다.
    lanRecovery() {
        if (!this.#instance) {
            const created = this.#create ? this.#create() : new LegacyLanRecovery();
            if (!created || typeof created.newSession !== 'function' || typeof created.dispose !== 'function' || typeof created.diagnostics !== 'function') throw new TypeError('복구 Client 공장 결과 계약 위반');
            this.#instance = created;
            if (this.#closed) this.#instance.dispose();
        }
        return this.#instance;
    }
    // MCP 진단은 새 저장소/파일을 만들지 않는다. 생성된 사본만 돌려주며 없으면 null이다.
    existingLanRecovery() {
        return this.#instance;
    }
    // 실제 복구 Client 공장의 존재를 조회한다. 시작 질문의 읽기 경로 선택에 사용하며 파일을 만들지 않는다.
    hasFactory() {
        return this.#create !== null;
    }
    // Reset All/종료/MOD 종료 사건 뒤에 writer/검증 사본을 반납한다. 이후 생성·게시·쓰기를 함께 차단한다.
    disposeLanRecovery() {
        this.#closed = true;
        if (this.#instance) this.#instance.dispose();
    }
    // 닫힘 표시를 조회한다. 실제 파일/세대를 바꾸지 않는다.
    get closed() {
        return this.#closed;
    }
    // 마지막 검증/저장 실패의 순수 진단 사본이다. I/O·VM·시계 없이 메모리만 읽으며 새 파일을 만들지 않는다.
    diagnostics() {
        if (!this.#instance) return { kind: 0, rejected: false, disposed: false, prepared: false, failure: '', saveFailure: '' };
        return this.#instance.diagnostics();
    }
}
