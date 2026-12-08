// ClientLanRecovery.cpp의 클라이언트 복구 읽기/판정을 옮긴다. 월드/소켓을 만들지 않는다.
// 검증한976B/원문을 Native 복구 전에 확정하고 설치 설정에는 쓰지 않는다.
// 파일 거래는 LanRecoveryStore(E1861), 캡슐은 mod-lan-recovery-capsule(E1860), guard 게시·완료는 LanRecoverySession(E1862)을 재사용한다. (2026-12-09 WB04-E1863)
import { LanRecoveryStore, readLanRecoveryCheckpoint } from './lan-recovery-store.js';
import { decodeLanRecoveryCapsule } from './mod-lan-recovery-capsule.js';

// 읽기의 실제 분류다. (CPP LanRecoveryReadKind)
export const LAN_RECOVERY_READ_KINDS = Object.freeze({ Absent: 0, Legacy: 1, Ordinary: 2, LanEmpty: 3, LanMods: 4, Blocked: 5 });
// 제품 UI에는 기술 상세 대신 여섯 언어 복구 실패 안내를 표시한다. (CPP LanRecoveryFailureBody 그대로)
export function lanRecoveryFailureBody(language) {
    switch (language) {
        case 7: return '저장된 전투 구성으로 복구할 수 없습니다. 로그에서 원인을 확인해 주세요.';
        case 2: return 'Impossible de reprendre cette bataille avec sa configuration enregistrée. Consultez le journal.';
        case 3: return 'Diese Schlacht kann mit der gespeicherten Konfiguration nicht fortgesetzt werden. Siehe Protokoll.';
        case 4: return 'No se puede reanudar esta batalla con la configuración guardada. Consulta el registro.';
        case 5: return '保存された構成で戦闘を再開できません。ログで原因を確認してください。';
        default: return 'This battle cannot be resumed with its saved configuration. Check the log for details.';
    }
}

export class ClientLanRecovery {
    #store = null; #validatePackage; #trusted; #readLegacy; #readImage; #modsForcedOff; #fixedTimeEnabled;
    #prepared = null; #kind = 'Absent'; #rejected = false; #reported = false; #disposed = false; #failure = '';
    // 생성만으로 파일/검증기/JS를 실행하지 않는다. nativeFile이 없으면(CD·경로 없음) 원래 reader만 쓴다.
    constructor({ nativeFile = null, validatePackage = null, trusted = null, readLegacy = null, readImage = null, modsForcedOff = null, fixedTimeEnabled = null } = {}) {
        if (nativeFile !== null) this.#store = new LanRecoveryStore(nativeFile);
        this.#validatePackage = validatePackage; this.#trusted = trusted;
        this.#readLegacy = readLegacy ?? (() => { throw new Error('복구 단독 저장 읽기 장치 미연결'); });
        this.#readImage = readImage ?? (() => { throw new Error('복구 Native 이미지 읽기 장치 미연결'); });
        this.#modsForcedOff = modsForcedOff ?? (() => false); this.#fixedTimeEnabled = fixedTimeEnabled ?? (() => false);
    }
    // 일반 writer lease를 만들며 실제 전투가 준비 전에 고정 공급자를 추가한다.
    newSession(capture = null) {
        if (this.#disposed) throw new Error('반납한 복구 Client');
        return this.#store ? this.#store.newSession(capture) : null;
    }
    // 단일 읽기의 검증 사본만 caller에 공개한다. 빈 MOD도 현재 전투 ID/광고 경로를 대조한 뒤에만 Native 사본을 반영한다.
    // expected = { battleId, configSha256, hasMods, seed, faultedIds } | null, expectedRoutes = LanBattleRoutes | null.
    readSaved(expected = null, expectedBattleId = 0, expectedRoutes = null) {
        this.#prepared = null; this.#rejected = false; this.#reported = false; this.#failure = ''; this.#kind = 'Absent';
        if (this.#disposed) { this.reject('recoveryDisposed'); return 0; }
        try {
            if (!this.#store) { this.#kind = 'Legacy'; return this.#readLegacy(); }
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
                    for (const route of expectedRoutes.entries()) if (restored.routes.find(route.subscriber) !== route.port) throw new Error('현재 LAN 경로/복구 불일치');
                }
                if (expected) {
                    if (expected.battleId !== restored.battleId || expected.configSha256 !== restored.frozen.config.sha256 || !expected.seed || expected.seed !== restored.seed) throw new Error('현재 MOD 전투/복구 불일치');
                    restored.faultedIds = [...new Set([...restored.faultedIds, ...(expected.faultedIds ?? [])])].sort();
                }
                this.#prepared = restored;
            }
            if (this.#kind === 'Absent') return 0;
            if (this.#kind === 'Legacy') return this.#readLegacy();
            return this.#readImage(record.nativeImage);
        } catch (error) { this.reject(error?.message ?? '복구 읽기의 비표준 예외'); return 0; }
    }
    get prepared() { return this.#prepared; }
    get kind() { return this.#kind; }
    rejected() { return this.#rejected; }
    absent() { return this.#kind === 'Absent'; }
    reject(reason) { this.#prepared = null; this.#kind = 'Blocked'; this.#rejected = true; this.#reported = false; this.#failure = String(reason); }
    clearPrepared() { this.#prepared = null; }
    takeFailure() { if (this.#disposed || !this.#rejected || this.#reported) return undefined; this.#reported = true; return this.#failure; }
    diagnostics() { return { kind: LAN_RECOVERY_READ_KINDS[this.#kind], rejected: this.#rejected, disposed: this.#disposed, prepared: this.#prepared !== null, failure: this.#failure, saveFailure: this.#store ? this.#store.lastFailure() : '' }; }
    dispose() { if (this.#disposed) return; this.#disposed = true; this.#prepared = null; if (this.#store) this.#store.dispose(); }
}
