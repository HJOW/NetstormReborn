// CPP `client/ModLanBattle`의 고정 원문/합의 seed/입장 정책/로컬 오류 수명을 옮긴 모듈이다(10.78 전용).
// Network/VM 콜백은 약한 전투 owner만 보유하며 Native RNG/소켓을 실행하지 않는다.
// 사용: const battle = new ModLanBattle(frozen, battleId, host, { seed, recovery });
//   const policy = battle.policy(); // packages가 비어 있으면 null(기존 no-policy 경로)
//   transport.setModAdmission(policy); // offer/rulesFor/accepted/rejected 장치 묶음이다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-12-09 WB04-E1848: EL-9e1d MOD 전투·EL-9f2c ModLanBattle 이식)
import { encodeModLanConfig } from './mod-lan-config.js';

// offer/합의 seed의 DWORD 범위다. (2026-12-09 WB04-E1848)
function uint32(value, name) {
    if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) throw new RangeError(`MOD 전투 ${name} DWORD 범위`);
    return value >>> 0;
}

// 개별 거부의 제한 ASCII 코드/ID만 합친다. (2026-12-09 WB04-E1848)
function faultMessage(code, id) {
    if (typeof code !== 'string' || !code) throw new TypeError('MOD 거부 코드 필요');
    if (typeof id !== 'string') throw new TypeError('MOD 거부 ID 형식');
    return id ? `${code}:${id}` : code;
}

// 실제 LAN 전투의 불변 원문과 합의 seed/로컬 오류 중지를 한 수명으로 묶는다. (2026-12-09 WB04-E1848)
export class ModLanBattle {
    // 고정 사본/전투 ID/역할만 보관하며 소켓/VM/합의는 실행하지 않는다.
    #frozen; #battleId; #host; #recovery;
    // 합의 seed(없으면 미정)·오류 집합·실패 문구·보고/수락/반납 상태다.
    #seed; #faulted = new Set(); #faultChanged = null; #failure = ''; #reported = false; #accepted = false; #disposed = false;
    // 생성: frozen{packages[], config{sha256}}, battleId DWORD, host 역할. recovery는 seed를 필수로 받는다.
    constructor(frozen, battleId, host, { seed = null, recovery = false } = {}) {
        if (!frozen || !Array.isArray(frozen.packages) || !frozen.config || typeof frozen.config.sha256 !== 'string') throw new TypeError('MOD 전투의 실제 고정 원문/구성 누락');
        encodeModLanConfig(frozen.config); // 저장된 digest와 본문이 다르면 여기서 거부한다.
        if (recovery && seed == null) throw new TypeError('MOD 복구 전투의 실제 최초 seed 필요');
        if (seed != null) uint32(seed, 'seed');
        this.#frozen = frozen; this.#battleId = uint32(battleId, 'battleId'); this.#host = Boolean(host);
        this.#recovery = Boolean(recovery); this.#seed = seed == null ? null : seed >>> 0;
    }
    // 빈 구성은 기존 no-policy 게임 경로를 반환한다. 반납 뒤에도 약한 정책은 만들 수 있으나 새 합의를 공개하지 못한다.
    policy() {
        if (!this.#frozen.packages.length) return null;
        const self = new WeakRef(this);
        const live = () => self.deref();
        return {
            // host/수신 연결은 seed 합의를 기다리고 실패 뒤에는 제안하지 않는다.
            offer: (incoming) => { const battle = live(); if (!battle || battle.#disposed || battle.#failure || (battle.#seed == null && (battle.#host || incoming))) return null; return { config: battle.#frozen.config, battleId: battle.#battleId, seed: battle.#seed ?? 0 }; },
            // 선택 장치는 offer가 준비된 같은 역할/seed 조건을 고정한다.
            rulesFor: (incoming) => { const battle = live(); if (!battle) return { verifyBattle: true, verifySeed: false, sendEmptyProfile: false }; return { verifyBattle: true, verifySeed: battle.#recovery || (!incoming && battle.#seed != null), sendEmptyProfile: false }; },
            // 합의한 seed/구성의 값 사본이다. 충돌 seed/구성은 거부한다.
            accepted: (incoming, offer) => { const battle = live(); if (!battle) throw new Error('반납된 MOD 전투의 합의 수신'); battle.accept(offer); },
            // 개별 거부는 기록하고 송신 실패만 현재 입장을 중단한다.
            rejected: (incoming, code, id) => { const battle = live(); if (battle) battle.reject(incoming, code, id); },
        };
    }
    // 합의 seed를 고정한다. 호스트만 한 번 기록한다.
    freezeHostSeed(seed) {
        if (this.#disposed || !this.#host || this.#seed != null) throw new Error('MOD 호스트 seed 고정 불가');
        this.#seed = uint32(seed, 'seed');
    }
    // MOD 전용 합의값이며 게임 RNG에 다시 쓰지 않는다.
    seed() { return this.#seed; }
    // seed가 있고 오류/종료가 없으며 복구는 수락까지 마친 상태다. Native Ready를 합성하지 않는다.
    ready() { return !this.#disposed && !this.#failure && this.#seed != null && (!this.#recovery || this.#accepted); }
    // 같은 원본 Zone과 입장이 확인할 식별자다.
    battleId() { return this.#battleId; }
    // 다음 설치 설정과 별개인 고정 원문이다.
    frozen() { return this.#frozen; }
    // 고정 원문과 같은 실행 원문의 오류만 먼저 남긴다. 모르는 ID는 무시한다.
    markFault(id, normalized = '') {
        if (this.#disposed) return;
        if (typeof id !== 'string' || !id || typeof normalized !== 'string') throw new TypeError('MOD 오류 ID/원문 형식');
        // 같은 ID라도 다음 설치본의 오류는 현재 전투를 중지시키지 않는다(CPP MarkFault의 원문 일치).
        if (!this.#frozen.packages.some((entry) => (entry.id ?? entry.package?.manifest?.id) === id && entry.normalized === normalized)) return;
        if (this.#faulted.has(id)) return;
        this.#faulted.add(id);
        if (this.#faultChanged) { try { this.#faultChanged(); } catch { /* 원문처럼 오류 통지 실패는 전투를 멈추지 않는다. */ } }
    }
    // 구성/seed를 바꾸지 않고 새 로컬 오류만 통지한다.
    onFaultChanged(callback) {
        if (this.#disposed) throw new Error('반납된 MOD 전투 오류 관찰');
        if (typeof callback !== 'function') throw new TypeError('MOD 오류 통지 장치 필요');
        this.#faultChanged = callback;
    }
    // 최초 입장 구성 해시는 바꾸지 않는다.
    faulted() { return [...this.#faulted].sort(); }
    // 오류 중지한 로컬 VM만 생략하고 다른 참가자의 선언은 바꾸지 않는다.
    sessionPackages() {
        if (this.#disposed) return [];
        return this.#frozen.packages.filter((entry) => !this.#faulted.has(entry.id ?? entry.package?.manifest?.id));
    }
    // 실제 송신 입장의 실패를 UI에 한 번만 넘긴다.
    takeFailure() {
        if (this.#reported || !this.#failure || this.#disposed) return null;
        this.#reported = true; return this.#failure;
    }
    // 합의/오류 값만 복사한다. 파일/VM/Native RNG를 실행하지 않는다.
    diagnostics() {
        return { battleId: this.#battleId, configSha256: this.#frozen.config.sha256, seedKnown: this.#seed != null, seed: this.#seed, faultedIds: this.faulted(), ready: this.ready(), disposed: this.#disposed, failure: this.#failure };
    }
    // 종료 뒤 입장/오류 콜백이 상태를 갱신하지 못하게 한다.
    dispose() { this.#disposed = true; this.#faultChanged = null; }
    // 합의한 최초 seed를 바꾸지 못하게 한다. 전투/구성 불일치는 거부한다.
    accept(offer) {
        if (this.#disposed) throw new Error('반납된 MOD 전투의 합의 수신');
        if (!offer || offer.battleId !== this.#battleId || offer.config?.sha256 !== this.#frozen.config.sha256 || (this.#seed != null && this.#seed !== offer.seed)) throw new TypeError('충돌하는 LAN MOD 합의');
        this.#seed = offer.seed >>> 0; this.#accepted = true;
    }
    // 개별 거부는 기록하고 송신 실패만 현재 입장을 중단한다.
    reject(incoming, code, id = '') {
        if (this.#disposed) return;
        const message = faultMessage(code, id);
        if (!incoming && !this.#failure) this.#failure = message;
    }
}

// 전투 요청(takeBattle 결과)에서 MOD 전투를 만든다. MOD 구성이 비었으면 기존 no-policy 경로를 위해 null 을 돌려준다.
// host seed 고정은 호출자가 게임 난수 상태로 한다. (2026-12-09 WB04-E1848)
export function makeModLanBattleForRequest(request, hooks = {}) {
    const mods = request?.mods ?? null;
    if (!mods || !Array.isArray(mods.packages) || !mods.packages.length) return null;
    // 이전 sessionEnd가 추가한 오류까지 복구 사본에 합친 뒤 같은 입장 전투를 재사용한다.
    const recovery = request.recovery;
    if (recovery && request.recoverySource) recovery.faultedIds = [...new Set([...recovery.faultedIds, ...request.recoverySource.faulted()])];
    const host = request.host ?? Boolean(request.starting?.zonePending);
    const battle = request.modBattle ?? new ModLanBattle(mods, (request.modBattleId ?? request.battleId) >>> 0, Boolean(host), { seed: recovery ? recovery.seed : null, recovery: Boolean(recovery) });
    if (recovery) for (const entry of mods.packages) { // 전체 선언은 유지하고 같은 오류 VM만 제외한다.
        const id = entry.id ?? entry.package?.manifest?.id;
        if (recovery.faultedIds.includes(id)) battle.markFault(id, entry.normalized);
    }
    request.modBattle = battle; // 약한 전송 정책보다 오래 사는 실제 요청/World가 전투 owner를 보유한다.
    if (host && battle.seed() == null && typeof hooks.randomState === 'function') battle.freezeHostSeed(hooks.randomState() >>> 0);
    return battle;
}
