// cpppj EditorScenarioFiles의 언어 선택/기본 생성/충돌·저장 정책이다. 모든 I/O는 같은 보호 workspace의 명시 장치를 빌린다.
import { Config, ConfigRegistry, asciiLower } from '../../../webpj/www/assets/config.js';
import { ScenarioDocument, createDefaultEditorScenario } from './scenario-document.js';

// 기존 맵 파일명의 ASCII 정책만 허용한다. 표시 제목의 UTF-8 편집과 구별한다.
function checkMap(name) { if (typeof name !== 'string' || !/^[A-Za-z0-9_ ]+$/u.test(name)) throw new TypeError('시나리오 파일명은 기존 ASCII 영숫자/밑줄/공백 정책을 사용합니다'); }
// 같은 namespace의 ASCII 대소문자/슬래시 차이만 한 파일로 판정한다.
function same(first, second) { return asciiLower(first).replace(/\\/gu, '/') === asciiLower(second).replace(/\\/gu, '/'); }
// optional 파일의 부재와 실제 전체 바이트 동일성을 구별한다.
function equal(first, second) { return first === null || second === null ? first === second : first.length === second.length && first.every((byte, at) => byte === second[at]); }

// 현재 등록 순서/Prefix/본문/환경 정책만 복제한다. 실제 전역이나 외부 mission 파일을 읽고 수정하지 않는다.
function snapshot(source) {
    if (!(source?.registry instanceof ConfigRegistry) || !(source.configuration instanceof Config)) throw new TypeError('시나리오 경로의 실제 Config 소유자 누락');
    const registry = new ConfigRegistry({ environment: source.registry.environment, registryValue: source.registry.registryValue });
    let configuration = null;
    // 같은 순서와 이름 없는 Configuration을 유지해야 실제 bare/이름 붙은 조회 우선순위가 같다.
    for (const original of source.registry.objects) {
        const copy = new Config(registry, original.prefix ? original.prefix.slice(0, -1) : null);
        if (original.text !== null) copy.assign(original.text);
        copy.environmentEnabled = original.environmentEnabled;
        if (original === source.configuration) configuration = copy;
    }
    if (!configuration) throw new Error('시나리오 경로의 실제 Configuration 사본 누락');
    return { registry, configuration };
}

// local.1과 현재 언어/English만 독립 사본에 설치해 사용자 missionSpec의 실제 간접 치환을 사용한다.
export function resolveEditorScenarioPaths(config, map) {
    checkMap(map);
    const copy = snapshot(config), local = new Config(copy.registry, 'local'), literal = ScenarioDocument.fromUtf8('');
    literal.setLiteral('1', map); local.assign(literal.text);
    const requested = copy.configuration.get('missionSpec') ?? '';
    copy.configuration.set('currentLanguage', 'english');
    const english = copy.configuration.get('missionSpec') ?? '';
    if (!requested || !english) throw new TypeError('시나리오 missionSpec 경로가 비었습니다');
    return { requested, english };
}

// 마지막 mission 사본만 staged 문서로 바꾸어 현재 실제 전역 문맥에서 해당 필드를 미리 본다.
export function resolveEditorScenarioField(config, document, key) {
    const copy = snapshot(config), mission = new Config(copy.registry, 'mission');
    mission.assign(document.text);
    return mission.get('mission.' + key) ?? '';
}

// 원본 보호/이관/삭제 장부를 공유하는 renderer 어댑터를 파일 정책의 실제 장치로 연결한다.
export function makeEditorScenarioFileHooks(files, config) {
    return {
        read: (path) => files.source.tryRead(path), deleted: (path) => files.deleted(path),
        write: (path, bytes) => files.work.writeAtomic(files.resolve(path), bytes),
        paths: (map) => resolveEditorScenarioPaths(config, map),
    };
}

// 문서와 최초 파일 identity를 함께 보유하는 편집 파일 정책이다. 생성 자체는 I/O를 하지 않는다.
export class EditorScenarioFiles {
    // 같은 workspace/Config를 빌리는 필수 I/O·경로 장치의 값 사본이다.
    #hooks;

    // read/deleted/write/paths가 모두 실제 함수인지 확인한다. 선택 전 파일은 만들지 않는다.
    constructor(hooks) {
        // 이 정책의 네 실제 입구만 요구한다.
        for (const key of ['read', 'deleted', 'write', 'paths']) if (typeof hooks?.[key] !== 'function') throw new TypeError('시나리오 파일 장치 누락');
        this.#hooks = { ...hooks };
    }

    // C++ optional<vector>처럼 각 읽기의 바이트를 값으로 소유하며 부재와 빈 파일을 구별한다.
    #read(path) {
        const bytes = this.#hooks.read(path);
        if (bytes === null || bytes === undefined) return null;
        if (!(bytes instanceof Uint8Array)) throw new TypeError('시나리오 파일 읽기의 실제 BYTE 뷰 누락');
        return Uint8Array.from(bytes);
    }

    // 실제 부재만 English 한 개를 기본 생성한다. 명시 삭제된 이관 파일은 자동 부활시키지 않는다.
    ensureEnglish(map) {
        checkMap(map); const paths = this.#hooks.paths(map);
        if (this.#read(paths.english)) return true;
        if (this.#hooks.deleted(paths.english)) return false;
        this.#hooks.write(paths.english, createDefaultEditorScenario(map).serialize());
        return true;
    }

    // 요청 언어→English 순서로 선택한다. 손상/읽기 오류는 신규 기본값으로 덮지 않는다.
    open(map) {
        checkMap(map); const paths = this.#hooks.paths(map), requested = this.#read(paths.requested);
        if (requested) return { map, path: paths.requested, document: ScenarioDocument.fromBytes(requested), baseline: requested, deleted: false };
        if (!same(paths.requested, paths.english)) {
            const english = this.#read(paths.english);
            if (english) return { map, path: paths.english, document: ScenarioDocument.fromBytes(english), baseline: english, deleted: false };
        }
        return { map, path: paths.english, document: createDefaultEditorScenario(map), baseline: null, deleted: this.#hooks.deleted(paths.english) };
    }

    // 최초 바이트 대비 동시 변경/삭제를 검사한 뒤 atomic 저장한다. 실패 전 baseline/문서는 유지한다.
    save(opened, document, explicitSave) {
        if (opened.deleted && !explicitSave) throw new Error('삭제한 시나리오는 Scenario의 Save로 명시 재작성해야 합니다');
        const current = this.#read(opened.path);
        if (!equal(current, opened.baseline)) throw new Error('시나리오 파일이 편집 중 다른 곳에서 변경되거나 삭제되었습니다');
        const bytes = document.serialize();
        if (current && equal(current, bytes)) return;
        this.#hooks.write(opened.path, Uint8Array.from(bytes));
        opened.baseline = bytes; opened.document = ScenarioDocument.fromBytes(bytes); opened.deleted = false;
    }

    // English/현재 언어의 원문만 보존 복사한다. 대상 충돌은 첫 쓰기 전에 모두 확인하며 두 파일의 부분 성공은 숨기지 않는다.
    copyAs(previous, next) {
        checkMap(previous); checkMap(next); if (same(previous, next)) return;
        const old = this.#hooks.paths(previous), target = this.#hooks.paths(next), copies = [];
        // 같은 대상은 보류 복사 목록에서만 중복 제거한다. 미지원 대본 전체 치환은 하지 않는다.
        for (const [from, to] of [[old.english, target.english], [old.requested, target.requested]]) {
            if (copies.some(([path]) => same(path, to))) continue;
            const bytes = this.#read(from);
            if (!bytes) continue;
            const existing = this.#read(to);
            if (existing && !equal(existing, bytes)) throw new Error('Save as 대상 시나리오가 이미 있습니다');
            if (!existing) copies.push([to, bytes]);
        }
        // 첫 파일 성공/뒤 실패를 그대로 남겨 재시도 시 실제 동일 바이트 여부를 다시 판단한다.
        for (const [path, bytes] of copies) this.#hooks.write(path, bytes);
    }

    // 실제 요청 파일을 먼저 읽고 현재 언어 대본의 부재에만 English로 대체한다.
    readForMission(map, requested) {
        const paths = this.#hooks.paths(map), bytes = this.#read(requested);
        if (bytes) return bytes;
        return same(requested, paths.requested) && !same(paths.requested, paths.english) ? this.#read(paths.english) : null;
    }
}
