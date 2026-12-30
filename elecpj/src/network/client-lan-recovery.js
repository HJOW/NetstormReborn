// ClientLanRecovery.cpp의 클라이언트 복구 읽기/판정을 옮긴다. 월드/소켓을 만들지 않는다.
// 검증한976B/원문을 Native 복구 전에 확정하고 설치 설정에는 쓰지 않는다.
// 파일 거래는 LanRecoveryStore(E1861), 캡슐은 mod-lan-recovery-capsule(E1860), guard 게시·완료는 LanRecoverySession(E1862)을 재사용한다. (2026-12-09 WB04-E1863)
// 읽기 분류와 여섯 언어 실패 안내는 렌더러 번들 안전한 lan-recovery-text.js에 두며 여기서 다시 내보낸다. (2026-12-09 WB04-E1872)
import { LanRecoveryStore, readLanRecoveryCheckpoint } from './lan-recovery-store.js';
import { decodeLanRecoveryCapsule } from './mod-lan-recovery-capsule.js';
import { LAN_RECOVERY_READ_KINDS, lanRecoveryFailureBody } from './lan-recovery-text.js';

export { LAN_RECOVERY_READ_KINDS, lanRecoveryFailureBody };

// LAN 복구 기록을 읽고 유효성을 판정해 준비 상태를 관리하는 클라이언트 클래스이다.
export class ClientLanRecovery {
    #store = null; #validatePackage; #trusted; #readLegacy; #readImage; #modsForcedOff; #fixedTimeEnabled; #onFailure; // 실제 호스트의 선택적 오류 로그 장치다.
    #inspectLegacy; #inspectImage; // 안내 조회의 독립 출력 장치이며 누락을 Apply로 우회하지 않는다.
    #prepared = null; #kind = 'Absent'; #rejected = false; #reported = false; #disposed = false; #failure = '';
    // 생성만으로 파일/검증기/JS를 실행하지 않는다. nativeFile이 없으면(CD·경로 없음) 원래 reader만 쓴다.
    constructor({ nativeFile = null, validatePackage = null, trusted = null, readLegacy = null, readImage = null, inspectLegacy = null, inspectImage = null, modsForcedOff = null, fixedTimeEnabled = null, onFailure = null } = {}) {
        if (onFailure !== null && typeof onFailure !== 'function') throw new TypeError('복구 Client 로그 장치는 함수여야 합니다.');
        this.#onFailure = onFailure;
        if (nativeFile !== null) this.#store = new LanRecoveryStore(nativeFile, message => this.#reportFailure('LAN recovery', message));
        this.#validatePackage = validatePackage; this.#trusted = trusted;
        this.#readLegacy = readLegacy ?? (() => { throw new Error('복구 단독 저장 읽기 장치 미연결'); });
        this.#readImage = readImage ?? (() => { throw new Error('복구 Native 이미지 읽기 장치 미연결'); });
        this.#inspectLegacy = inspectLegacy ?? (() => { throw new Error('복구 단독 저장 조회 장치 미연결'); });
        this.#inspectImage = inspectImage ?? (() => { throw new Error('복구 Native 이미지 조회 장치 미연결'); });
        this.#modsForcedOff = modsForcedOff ?? (() => false); this.#fixedTimeEnabled = fixedTimeEnabled ?? (() => false);
    }
    // 로그 장치가 실패해도 복구 거절·파일 거래의 실제 결과를 유지한다.
    #reportFailure(scope, message) { try { this.#onFailure?.(scope, message); } catch { /* 기록 실패가 원래 복구 오류를 가리지 않는다. */ } }
    // 일반 writer lease를 만들며 실제 전투가 준비 전에 고정 공급자를 추가한다.
    newSession(capture = null) {
        if (this.#disposed) throw new Error('반납한 복구 Client');
        return this.#store ? this.#store.newSession(capture) : null;
    }
    // 단일 읽기의 검증 사본만 caller에 공개한다. 빈 MOD도 현재 전투 ID/광고 경로를 대조한 뒤에만 Native 사본을 반영한다.
    // expected = { battleId, configSha256, hasMods, seed, faultedIds } | null, expectedRoutes = LanBattleRoutes | null.
    readSaved(expected = null, expectedBattleId = 0, expectedRoutes = null) { return this.#readSaved(expected, expectedBattleId, expectedRoutes, false); }
    // 시작 안내도 같은 기록/캡슐 검증을 거치되 원문 출력은 독립 조회 장치로 보낸다.
    inspectSaved() { return this.#readSaved(null, 0, null, true); }
    // 검증 정책과 거절 진단은 두 목적에 동일하다. 출력 장치만 선택 위치에서 구별한다.
    #readSaved(expected, expectedBattleId, expectedRoutes, inspect) {
        this.#prepared = null; this.#rejected = false; this.#reported = false; this.#failure = ''; this.#kind = 'Absent';
        if (this.#disposed) { this.reject('recoveryDisposed'); return 0; }
        try {
            if (!this.#store) { this.#kind = 'Legacy'; return inspect ? this.#inspectLegacy() : this.#readLegacy(); }
            const record = readLanRecoveryCheckpoint(this.#store.nativeFile, this.#store);
            this.#kind = record.kind;
            if (this.#kind === 'Blocked') { this.reject(record.error); return 0; }
            const lan = this.#kind === 'LanEmpty' || this.#kind === 'LanMods';
            if ((expected || expectedBattleId) && !lan) { this.reject('missingLanCheckpoint'); return 0; }
            if (lan) {
                if (this.#kind === 'LanMods' && (this.#modsForcedOff() || this.#fixedTimeEnabled())) { this.reject('modRecoveryForcedOff'); return 0; }
                if (this.#kind === 'LanMods' && typeof this.#validatePackage !== 'function') throw new Error('신뢰 복구 검증기 누락');
                const restored = decodeLanRecoveryCapsule(record.capsule, this.#kind === 'LanMods' ? { validatePackage: this.#validatePackage, trusted: this.#trusted } : {});
                if (expectedBattleId) {
                    if (restored.battleId !== expectedBattleId || Boolean(expected) !== (restored.frozen.packages.length !== 0) || !expectedRoutes || expectedRoutes.entries().length !== restored.routes.entries().length) throw new Error('현재 LAN 전투/복구 불일치');
                    // 저장된 경로마다 현재 포트가 같은지 확인하고 다르면 거절한다.
                    for (const route of expectedRoutes.entries()) if (restored.routes.find(route.subscriber) !== route.port) throw new Error('현재 LAN 경로/복구 불일치');
                }
                if (expected) {
                    if (expected.battleId !== restored.battleId || expected.configSha256 !== restored.frozen.config.sha256 || expected.seed == null || expected.seed !== restored.seed) throw new Error('현재 MOD 전투/복구 불일치'); // CPP optional seed는 DWORD0도 알려진 값이다.
                    restored.faultedIds = [...new Set([...restored.faultedIds, ...(expected.faultedIds ?? [])])].sort();
                }
                this.#prepared = restored;
            }
            if (this.#kind === 'Absent') return 0;
            if (this.#kind === 'Legacy') return inspect ? this.#inspectLegacy() : this.#readLegacy();
            return inspect ? this.#inspectImage(record.nativeImage) : this.#readImage(record.nativeImage);
        } catch (error) { this.reject(error?.message ?? '복구 읽기의 비표준 예외'); return 0; }
    }
    // 읽어 둔 복구 정보를 돌려준다.
    get prepared() { return this.#prepared; }
    // 복구 판정의 종류를 돌려준다.
    get kind() { return this.#kind; }
    // 복구가 거절됐는지 알려 준다.
    rejected() { return this.#rejected; }
    // 복구 기록이 없는 상태인지 알려 준다.
    absent() { return this.#kind === 'Absent'; }
    // 거절 사유를 진단과 호스트 로그에 남기며 UI에는 기존 일회성 안내를 유지한다.
    reject(reason) { this.#prepared = null; this.#kind = 'Blocked'; this.#rejected = true; this.#reported = false; this.#failure = String(reason); this.#reportFailure('MOD recovery', this.#failure); }
    // 준비해 둔 복구 정보만 버린다.
    clearPrepared() { this.#prepared = null; }
    // 아직 알리지 않은 거절 사유를 한 번만 꺼내 준다.
    takeFailure() { if (this.#disposed || !this.#rejected || this.#reported) return undefined; this.#reported = true; return this.#failure; }
    // 복구 상태와 실패 사유를 담은 진단 객체를 돌려준다.
    diagnostics() { return { kind: LAN_RECOVERY_READ_KINDS[this.#kind], rejected: this.#rejected, disposed: this.#disposed, prepared: this.#prepared !== null, failure: this.#failure, saveFailure: this.#store ? this.#store.lastFailure() : '' }; }
    // 준비 상태를 버리고 저장소를 한 번만 반납한다.
    dispose() { if (this.#disposed) return; this.#disposed = true; this.#prepared = null; if (this.#store) this.#store.dispose(); }
}
