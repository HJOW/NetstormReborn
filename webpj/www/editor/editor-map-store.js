// 편집기의 맵을 nsmap으로 읽고 저장하는 저장소다. 기존 편집 코드가 쓰는 `.fort` 경로를 그대로 받아 실제 파일만 바꾼다.
// 사용: const maps = new EditorMapStore(createEditorFiles(host), hooks)로 만들고, 편집 코드에는 maps.files를 넘긴다. 생성만으로 파일을 읽지 않는다.
// cpppj EditorMapStore와 같은 규칙이다. 실제 쓰기는 모두 메인 프로세스의 원자적 저장을 거친다. (2026-12-31 EL-NSMAP-2)
import { asciiLower, checkNsmapFort, convertNsmap, damagedNsmapFort, decodeNsmap, encodeNsmap, inspectNsmap, legacyScriptText, normalizeNsmapNewlines, NSMAP_FORT_SECTIONS, NSMAP_LANGUAGES, NSMAP_MAXIMUM_BYTES, NsmapError, nsmapScriptBytes, sameBytes } from './nsmap-document.js';
import { createDefaultEditorScenario } from './scenario-document.js';

const EXTENSION = '.nsmap'; // 새 포맷의 확장자다.
const CONTENT_SECTIONS = new Set([4, 5, 6, 7, 9, 11]); // 사용자가 고치는 지도·배지·영역·타입·기술·덱 구역이다. 15번부터의 영역별 구역도 함께 본다.

// 경로의 마지막 확장자를 바꾼다. 폴더 이름의 점은 건드리지 않는다.
function withExtension(path, extension) { return path.replace(/(?:\.[^.\\/]*)?$/u, extension); }
// 경로의 소문자 확장자다. 점은 빼고, 없으면 비어 있다.
function extensionOf(path) { return asciiLower(/\.([^.\\/]*)$/u.exec(path)?.[1] ?? ''); }
// 경로의 마지막 이름에서 확장자를 뺀 맵 이름이다.
function stemOf(path) { return withExtension(path, '').slice(Math.max(path.lastIndexOf('\\'), path.lastIndexOf('/')) + 1); }
// `.fort`를 구역으로 나눈다. 잘못된 뒤쪽은 버린다.
function sections(fort) {
    const result = [];
    for (let at = 2; at + 2 <= fort.length && result.length < NSMAP_FORT_SECTIONS;) { const length = fort[at] | fort[at + 1] << 8; if (length < 2 || at + length > fort.length) break; result.push(fort.subarray(at + 2, at + length)); at += length; } // 이름이 있는 구역만 모은다.
    return result;
}
// nsmap을 읽고, 게임이 읽을 이름 있는 구역이 모두 있는지도 본다. 모자라면 손상된 지도다. 형식 검사는 짧은 지도도 받지만 게임은 열 수 없다.
function decodeMap(bytes) { const document = decodeNsmap(bytes); if (sections(document.fort).length < NSMAP_FORT_SECTIONS) throw new NsmapError('badMap', '지도의 구역이 모자랍니다'); return document; }
// 사용자가 고치는 내용이 달라졌는지 본다. 저장할 때마다 바뀌는 자금 난수·상태·소유자 구역은 보지 않는다.
function mapChanged(left, right) {
    const first = sections(left), second = sections(right); return first.length !== second.length || first.some((bytes, index) => (CONTENT_SECTIONS.has(index) || index >= 15) && !sameBytes(bytes, second[index]));
}

// 저장할 때마다 바뀌는 난수를 뺀 지도의 실제 내용이 달라졌는지 본다. 6번 구역은 섬 20개의 6바이트 기록이고, 없는 섬은 넷째 바이트에 새 난수를 쓴다.
// 그 바이트는 섬 모양의 씨앗이라 섬을 더하거나 지우면 다른 바이트와 구역도 함께 바뀐다. (2027-01-01 WB04-E3091)
function contentChanged(left, right) {
    const steady = (fort) => sections(fort).map((bytes, index) => index === 6 ? bytes.map((byte, at) => at % 6 === 3 ? 0 : byte) : CONTENT_SECTIONS.has(index) || index >= 15 ? bytes : new Uint8Array(0)), first = steady(left), second = steady(right);
    return first.length !== second.length || first.some((bytes, index) => !sameBytes(bytes, second[index]));
}

// 이름 하나의 맵을 열어 두고 저장을 맡는다. 이름 확인과 미션 읽기는 맵을 열지 않아도 쓸 수 있다.
export class EditorMapStore {
    // 실제 파일 장치와 게임에 묻거나 알리는 연결이다.
    #raw; #hooks;
    // 열어 둔 맵의 상태다. 없으면 null이다. { name, key, target, document, issues, disk, latest, baseline, fresh, opening, renaming, previous, failure }
    // key는 비교용 `.fort` 경로, target은 nsmap 경로, disk는 마지막으로 본 nsmap 바이트, latest와 baseline은 마지막 저장 요청과 연 직후의 지도다.
    #session = null;
    // 편집 코드에 넘길 파일 장치다.
    #files;
    // files는 createEditorFiles의 결과다. hooks의 fortPath(name)은 `.fort` 설정 경로, editing()은 지금 편집 화면인지, language()는 게임 언어의 확장자,
    // merged(issues)는 기존 맵을 처음 저장할 때 합치지 못한 구역 알림, log(text)는 진단 기록이다.
    constructor(files, hooks) {
        for (const name of ['fortPath', 'editing', 'language', 'merged', 'log']) if (typeof hooks?.[name] !== 'function') throw new TypeError('편집 맵 저장소의 연결 누락: ' + name); // 다섯 연결이 모두 있어야 한다.
        this.#raw = files; this.#hooks = { ...hooks }; const work = files.work;
        const read = (method) => (path) => this.#mine(path) && this.#session.disk ? Uint8Array.from(this.#session.document.fort) : work[method](path); // 저장한 nsmap이 있으면 그 안의 지도를 준다.
        const target = (method) => (path, ...values) => work[method](this.#mine(path) && this.#session.disk ? this.#session.target : path, ...values); // 존재와 권한은 실제 nsmap 파일에서 본다.
        const actual = (method) => (path) => target(method)(path); // 인자가 경로 하나인 조회다.
        this.#files = Object.freeze({ ...files, work: Object.freeze({ ...work, read: read('read'), tryRead: read('tryRead'), exists: actual('exists'), existsReadable: actual('existsReadable'), readOnly: actual('readOnly'),
            remove: (path) => this.#keeps(path) ? false : work.remove(path), // 기존 파일과 저장한 nsmap은 편집 코드가 지울 수 없다.
            writer: () => { const writer = work.writer(); return { permissions: (path, mode) => { if (!this.#mine(path) || !this.#session.disk) { writer.permissions(path, mode); return; } try { writer.permissions(this.#session.target, mode); } catch (error) { this.#hooks.log(error.message); } }, // 저장할 수 있는지는 뒤의 저장이 판정해 사용자에게 알린다.
                write: (path, bytes) => { if (!this.#write(path, bytes)) writer.write(path, bytes); } }; } }),
        readMap: (path) => this.readForList(path) });
    }
    // 편집 코드가 원래 파일 장치 대신 쓸 장치다. 열어 둔 맵의 `.fort` 경로만 nsmap으로 바꾸고 나머지는 그대로 전달한다.
    get files() { return this.#files; }
    // 같은 파일인지 비교할 소문자 실제 경로다.
    #key(path) { return asciiLower(this.#raw.resolve(path)); }
    // 열어 둔 맵의 `.fort` 경로인지 본다. 멀티플레이 요새는 여기에 맞지 않는다.
    #mine(path) { return this.#session !== null && extensionOf(path) === 'fort' && this.#key(path) === this.#session.key; }
    // 편집 코드의 삭제 요청을 막아야 하는지 본다. 다른 이름으로 저장하는 동안에는 원래 맵도 지킨다.
    #keeps(path) { const session = this.#session; return this.#mine(path) ? Boolean(session.disk || session.renaming) : Boolean(session?.renaming && extensionOf(path) === 'fort' && this.#key(path) === session.previous); }
    // 이름의 nsmap 설정 경로다.
    #target(name) { return withExtension(this.#hooks.fortPath(name), EXTENSION); }
    // 열어 둔 맵을 준다. 없으면 오류다.
    #open() { if (!this.#session) throw new Error('열어 둔 편집 맵이 없습니다'); return this.#session; }

    // 분류가 종류를 읽을 지도 바이트다. nsmap이 있으면 같은 이름의 기존 지도를 대신 읽지 않으며, 손상되었으면 손상 표시가 나는 빈 지도를 준다.
    readForList(path) {
        const bytes = this.#raw.peek(withExtension(path, EXTENSION)); if (bytes === null) return this.#raw.source.tryRead(path);
        try { return decodeMap(bytes).fort; } catch (error) { this.#hooks.log(path + ': ' + error.message); return damagedNsmapFort(); }
    }
    // 이름의 nsmap 파일이 있는지다. 내용은 확인하지 않는다.
    hasMission(name) { return this.#raw.peek(this.#target(name)) !== null; }
    // 새 이름으로 쓸 수 없으면 참이다. nsmap이나 기존 `.fort`가 있는지 본다.
    taken(name) { return this.hasMission(name) || this.#raw.peek(this.#hooks.fortPath(name)) !== null; }
    // nsmap이 있으면 열 수 있는지 확인한다. 열 수 없으면 NsmapError를 던지고, 없으면 아무 일도 하지 않는다.
    check(name) { const bytes = this.#raw.peek(this.#target(name)); if (bytes !== null) { try { decodeMap(bytes); } catch (error) { this.#hooks.log(name + EXTENSION + ': ' + error.message); throw error; } } }
    // 기존 `.fort`와 언어별 파일을 읽어 합친다. `.fort`가 없으면 null이다. 사용자 폴더를 먼저, 없으면 게임 폴더를 보며 복사하지 않는다.
    #legacy(name) {
        const path = this.#hooks.fortPath(name), fort = this.#raw.peek(path); if (fort === null) return null; const scripts = new Map();
        for (const language of NSMAP_LANGUAGES) { const bytes = this.#raw.peek(withExtension(path, '.' + language)); if (bytes !== null) scripts.set(language, legacyScriptText(bytes)); } // 있는 언어만 모은다.
        if (!scripts.size) scripts.set('english', normalizeNsmapNewlines(createDefaultEditorScenario(name).text)); // 대본이 없는 맵은 새 맵과 같은 기본 시나리오로 시작한다.
        return convertNsmap(fort, scripts, this.#hooks.language());
    }

    // 편집할 맵을 연다. 파일은 만들지 않는다. finishOpening 전의 지도 저장 요청은 비교 기준으로만 쓴다. 같은 맵을 여는 중에 다시 부르면 그대로 둔다.
    open(name) {
        const path = this.#hooks.fortPath(name), key = this.#key(path); if (this.#session?.opening && this.#session.key === key) return;
        const target = withExtension(path, EXTENSION), disk = this.#raw.source.tryRead(target); // 게임 폴더에 든 nsmap은 이때 사용자 폴더로 한 번 복사된다.
        const next = { name, key, target, document: null, issues: [], disk, latest: null, baseline: null, fresh: false, opening: true, renaming: false, previous: '', failure: null };
        if (disk) next.document = decodeMap(disk);
        else {
            const legacy = this.#legacy(name); next.fresh = legacy === null; // 기존 맵도 없으면 새 맵이다. 지도는 편집 코드가 새로 만들어 보낸다.
            if (legacy) { next.document = legacy.document; next.issues = legacy.issues; } else next.document = { ...convertNsmap(damagedNsmapFort(), new Map([['english', normalizeNsmapNewlines(createDefaultEditorScenario(name).text)]])).document, fort: new Uint8Array(0) };
        }
        this.#session = next;
    }
    // 편집 화면이 다 열렸음을 알린다. 새로 만든 맵이면 이때 처음 저장한다.
    finishOpening() { const session = this.#session; if (!session?.opening) return; session.opening = false; session.baseline = session.latest; if (session.fresh) this.#persist(); }
    // 편집을 끝낸다. 저장하지 않은 내용은 버린다.
    close() { this.#session = null; }
    // 열어 둔 맵이 있는지다.
    get active() { return this.#session !== null; }
    // 열어 둔 맵의 이름이다.
    get name() { return this.#open().name; }
    // 열어 둔 맵이 nsmap 파일로 있는지다. 기존 맵을 아직 저장하지 않았으면 거짓이다.
    get stored() { return Boolean(this.#session?.disk); }
    // 열어 둔 맵의 문서다. 기존 맵이면 변환한 결과다.
    get document() { return this.#open().document; }
    // 지금 맵의 내용을 나중에 견줄 표시로 준다. 파일을 쓰지 않는다. (2027-01-01 WB04-E3091)
    mark() { const session = this.#open(); return { fort: session.latest ?? session.document.fort, text: this.#words(session.document) }; }
    // 표시한 뒤로 사용자가 고치는 지도나 시나리오·문구가 달라졌는지다. 열어 둔 맵이 없으면 거짓이다. 지도는 마지막 저장 요청 때의 것을 본다. (2027-01-01 WB04-E3091)
    changedSince(mark) { const session = this.#session; return session !== null && (contentChanged(mark.fort, session.latest ?? session.document.fort) || this.#words(session.document) !== mark.text); }
    // 지도를 뺀 문서 전체를 견줄 글자로 만든다.
    #words(document) { return JSON.stringify([document.defaultLanguage, document.scenario, [...document.texts].map(([language, entries]) => [language, [...entries]])]); }
    // 편집 코드의 지도 저장 요청을 받는다. 처리했거나 무시했으면 참이다. 편집 코드는 저장 실패를 처리하지 못하므로 오류를 적어 두고 throwFailure에서 던진다.
    #write(path, bytes) {
        const session = this.#session; if (!session || extensionOf(path) !== 'fort') return false; const key = this.#key(path);
        if (session.renaming && key === session.previous) return true; // 다른 이름으로 저장할 때 원래 맵은 바꾸지 않는다.
        if (key !== session.key) return false; if (!this.#hooks.editing()) return true; // Test Battle의 지도는 저장하지 않는다.
        session.latest = Uint8Array.from(bytes); if (session.opening || session.renaming || !mapChanged(session.baseline ?? new Uint8Array(0), session.latest)) return true;
        try { this.#persist(); } catch (error) { session.failure = error; } return true;
    }
    // 지도 저장 요청 안에서 생긴 오류가 있으면 여기서 던진다. 저장을 시킨 쪽이 끝난 뒤에 부른다.
    throwFailure() { const session = this.#session, failure = session?.failure; if (failure) { session.failure = null; throw failure; } }
    // 검사하고 파일을 바꾼다. 오류가 있는 문서는 저장하지 않고, 여는 동안 다른 곳에서 바뀐 파일은 덮어쓰지 않는다.
    #persist() {
        const session = this.#session, next = { ...session.document, fort: session.latest ?? session.document.fort }; checkNsmapFort(next.fort);
        const issue = inspectNsmap(next).find((item) => item.error); if (issue) throw new NsmapError(issue.code, issue.language + '/' + issue.where); // 첫 오류의 자리를 알린다.
        const bytes = encodeNsmap(next), file = this.#raw.resolve(session.target); if (bytes.length > NSMAP_MAXIMUM_BYTES) throw new NsmapError('tooLarge', '파일이 4MB를 넘습니다');
        if (!sameBytes(this.#raw.work.tryRead(file), session.disk)) throw new NsmapError('changedOutside', '편집하는 동안 다른 곳에서 파일이 바뀌었습니다');
        if (!session.disk || !sameBytes(bytes, session.disk)) this.#raw.work.writeAtomic(file, bytes); // 목록 캐시는 메인 프로세스가 이 쓰기에서 비운다.
        const issues = session.issues; Object.assign(session, { document: next, disk: bytes, baseline: session.latest, fresh: false, failure: null, issues: [] }); if (issues.length) this.#hooks.merged(issues);
    }
    // 지금 지도와 시나리오를 저장한다. 바뀐 것이 없어도 nsmap 파일이 없으면 만든다.
    save() { this.#open(); this.#persist(); }
    // 시나리오와 문구를 바꾸고 지금 지도와 함께 저장한다. 저장하지 못하면 문서를 되돌려 화면의 보류 내용과 어긋나지 않게 한다.
    saveScenario(document) { const session = this.#open(), previous = session.document; session.document = { ...document, fort: previous.fort }; try { this.#persist(); } catch (error) { session.document = previous; throw error; } }
    // 새 이름으로 저장한다. rename은 게임 안의 이름과 지도 상태를 바꾸는 기존 동작이고 scenario는 함께 저장할 보류 문서(없으면 null)다. 원래 파일은 그대로 둔다.
    saveAs(name, scenario, rename) {
        const session = this.#open(); if (this.taken(name)) throw new NsmapError('nameTaken', '같은 이름의 맵이 이미 있습니다'); const old = { ...session }, path = this.#hooks.fortPath(name);
        if (scenario) session.document = { ...scenario, fort: session.document.fort };
        Object.assign(session, { previous: session.key, name, key: this.#key(path), target: withExtension(path, EXTENSION), disk: null, renaming: true }); // 이름을 바꾸는 동안 두 경로의 쓰기와 지우기를 모두 받아 둔다.
        try { rename(); } catch (error) { this.#session = old; throw error; } Object.assign(session, { renaming: false, previous: '' }); this.#persist(); // 새 파일을 쓰지 못하면 다음 저장에서 다시 시도한다.
    }

    // 미션이 쓸 파일 읽기 함수다. 같은 이름의 nsmap이 있으면 지도와 대본을 그 파일에서 주고, 없으면 fallback(경로)을 쓴다. 이름마다 처음 찾은 결과를 기억해 미션 도중 파일이 바뀌어도 지도와 대본이 섞이지 않는다.
    missionReader(fallback) {
        const cache = new Map();
        return (path) => {
            const extension = extensionOf(path); if (extension !== 'fort' && !NSMAP_LANGUAGES.includes(extension)) return fallback(path); // 그림·음악·설정은 nsmap과 관계없다.
            const key = asciiLower(withExtension(path, '')).replaceAll('\\', '/');
            if (!cache.has(key)) { const bytes = this.#raw.peek(withExtension(path, EXTENSION)); try { cache.set(key, bytes === null ? null : decodeMap(bytes)); } catch (error) { this.#hooks.log(path + ': ' + error.message); throw error; } } // 손상된 파일 대신 기존 맵을 쓰지 않는다.
            const found = cache.get(key); return found === null ? fallback(path) : extension === 'fort' ? Uint8Array.from(found.fort) : nsmapScriptBytes(found, extension);
        };
    }
    // Test Battle용 읽기 함수다. nsmap이 없는 이름은 사용자 맵 폴더의 기존 파일을 읽고, 없는 언어는 영어 대본으로 대신한다.
    testReader() { return this.missionReader((path) => this.#raw.source.tryRead(path) ?? (NSMAP_LANGUAGES.includes(extensionOf(path)) ? this.#raw.source.tryRead(withExtension(path, '.english')) : null)); }
    // 이미 쓰는 이름인지 경로로 묻는다. 새 이름 창이 만든 `.fort` 경로를 받는다.
    takenPath(path) { return this.taken(stemOf(path)); }
}
