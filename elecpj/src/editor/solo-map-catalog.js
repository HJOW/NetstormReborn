// 전체 지형을 만들지 않고 원본 Template/State 부모로 단독·편집 맵 종류와 목록 메타를 읽는다.
// 사용: new SoloMapCatalog({pathSpec,readFile,enumeratePaths,mayEditMissions,typeCount,allocationBytes,userName,translate,fileSpecKey}).
import { CampaignTemplateStorage } from '../../../webpj/www/core/campaign-template-storage.js';
import { RawPlayerTemplateState } from '../../../webpj/www/core/raw-player-template-state.js';
import { FortSerializationGlobals } from '../../../webpj/www/core/fort-serialization-globals.js';
import { ClientTemplateSectionNames } from '../../../webpj/www/core/client-template-section-names.js';
import { RawSoloMapList, createSoloMapListState } from './raw-solo-map-list.js';

// 각 PathSpec 직전에 읽는 같은9바이트 키다. UI의 키 변경은 캐시 dirty와 별개다.
export class SoloMapFileSpec {
    // 원문 고정 버퍼와 마지막 NUL을 소유한다. 참조를 교체하지 않는다.
    bytes = Uint8Array.from('fortSpec\0', (letter) => letter.charCodeAt(0));
    // 현재8문자 키를 읽는다.
    current() { return String.fromCharCode(...this.bytes.subarray(0, 8)); }
    // 원본 fortSpec으로 같은 버퍼를 덮어쓴다.
    selectFort() { this.bytes.set(Uint8Array.from('fortSpec\0', (letter) => letter.charCodeAt(0))); }
    // 편집/단독 목록의 SOLOSpec으로 같은 버퍼를 덮어쓴다.
    selectSolo() { this.bytes.set(Uint8Array.from('SOLOSpec\0', (letter) => letter.charCodeAt(0))); }
}

// 선택된 장치만 요구한다. 파일/서명/권한 오류를 정상 빈 목록으로 숨기지 않는다.
function call(effects, name, ...args) { if (typeof effects[name] !== 'function') throw new Error('단독 맵 파일 목록의 현재 장치 미연결: ' + name); return effects[name](...args); }
// 원본 MapName은 마지막 확장자가 아니라 파일명 첫 점 뒤를 모두 지운다.
function mapName(value) { return String(value).replaceAll('\\', '/').split('/').at(-1).split('.', 1)[0]; }

// 분류용과 목록용은 별도 Template을 만들며 같은 Client 전역/섹션 이름표만 공유한다.
class MapProbe {
    // 실제 manager와 State cursor를 소유하며 미션 월드를 만들지 않는다.
    storage; state; effects;
    // 빈/짧은 State도 기존 원본 getter와 초기화·최소 확장 부모로 연결한다.
    constructor(effects) {
        this.effects = effects; this.storage = new CampaignTemplateStorage(effects.serializationGlobals, effects.sectionNames);
        this.state = new RawPlayerTemplateState(this.storage.headers(), (slot) => this.storage.selectState(slot), (slot) => this.storage.name(slot), { value: false }, () => { throw new Error('단독 맵 메타 조회의 실제 Template State 진단'); });
        this.state.bindInitialization({ bytes: (slot, bytes) => call(effects, 'allocationBytes', bytes), replace: (slot, bytes) => this.storage.initializeState(slot, bytes) });
        this.state.bindMinimumSize((slot, size) => this.storage.ensureStateSize(slot, size));
    }
    // 매 읽기 직전에 현재 키와 PathSpec을 다시 조회한다. 부재는 빈 Template으로 남는다.
    load(name, mine) {
        const file = call(this.effects, 'pathSpec', call(this.effects, 'fileSpecKey'), name), bytes = call(this.effects, 'readFile', file);
        if (bytes === null || bytes === undefined) return;
        try {
            // manager의 오래된256바이트 파일명은 메타용 고정 태그로 대체한다. 실제 긴/한글 경로는 I/O와 예외 문맥에 그대로 남긴다.
            this.storage.installFile(0, {}, bytes, 'metadata.fort', call(this.effects, 'typeCount')); this.storage.headers()[8] = mine ? 1 : 0;
        } catch (error) { throw new Error('단독 맵 파일 메타 읽기 실패: ' + file, { cause: error }); }
    }
    // 현재 첫 DWORD의 manager 존재만 조회한다.
    present() { return this.storage.headers().subarray(0, 4).some((value) => value !== 0); }
    // 분류/메타 수명 끝에서 실제 manager와 섹션을 반납한다.
    dispose() { this.storage.clear(0); }
}

// 원본 목록과 실제 파일 읽기 장치를 조립한다. C++처럼 파일마다 분류와 메타를 따로 읽는다.
export class SoloMapCatalog {
    // 변경 가능한 외부 효과·목록 상태·원본 목록 몸체와 현재 메타 Template이다.
    #effects; #state; #list; #metadata = null;
    // 기본 파일 키도 catalog 수명 안에 소유한다.
    #fileSpec = new SoloMapFileSpec();
    // 독립 catalog의 기본 limit은50이다. 제품 사용자 홈 목록은 명시 state의 limit을 무제한으로 올린다.
    constructor(effects, { state = createSoloMapListState() } = {}) {
        if (!effects || typeof effects !== 'object') throw new TypeError('단독 맵 파일 장치가 필요합니다.');
        this.#effects = { ...effects, serializationGlobals: effects.serializationGlobals ?? new FortSerializationGlobals(), sectionNames: effects.sectionNames ?? new ClientTemplateSectionNames(), fileSpecKey: effects.fileSpecKey ?? (() => this.#fileSpec.current()) }; this.#state = state;
        this.#list = new RawSoloMapList(state, {
            mayEditMissions: () => call(this.#effects, 'mayEditMissions'),
            enumerate: () => call(this.#effects, 'enumeratePaths', call(this.#effects, 'pathSpec', call(this.#effects, 'fileSpecKey'), '*')).map(mapName),
            kind: (name) => this.kind(name), construct: () => { this.#metadata?.dispose(); this.#metadata = new MapProbe(this.#effects); },
            load: (name) => this.#current().load(name, true), present: () => this.#current().present(), subscriber: () => this.#current().storage.readSubscriberName(0),
            stateByte: () => this.#current().state.get(0)[0], userName: () => call(this.#effects, 'userName'), reserved: () => { if (!this.#current().present()) throw new Error('단독 맵 예약 조회의 누락 Template 진단'); return 0; }, translate: (text) => call(this.#effects, 'translate', text),
        });
    }
    // 실제 construct가 먼저 실행된 메타 소유자만 빌린다.
    #current() { if (!this.#metadata) throw new Error('단독 맵 목록의 임시 Template 생성 누락'); return this.#metadata; }
    // 같은 파일도 새 Template에서 State+17을 읽고 즉시 반납한다.
    kind(name) { const probe = new MapProbe(this.#effects); try { probe.load(name, false); return probe.state.get(0)[17]; } finally { probe.dispose(); } }
    // 실제 종류 필터/캐시 몸체의 반환이다.
    refresh(mode) { return this.#list.refresh(mode); }
    // 표시 시점의 현재 선택 이름으로 원본 행을 조회한다.
    row(index, current = '', fallback = '') { return this.#list.row(index, current, fallback); }
    // 다음 갱신 때 정리하도록 dirty만 세운다.
    invalidate() { this.#state.dirty = 1; }
    // 스크롤 표시와 캐시가 같은 상태를 빌린다.
    get cached() { return this.#state; }
    // 목록을 닫을 때 보유한 마지막 메타 manager를 반납한다.
    dispose() { this.#metadata?.dispose(); this.#metadata = null; }
}
