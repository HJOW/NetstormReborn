// 편집 목록의 제한된 요청/순수 메타 응답만 제공한다. 파일명·경로·Node 객체를 IPC 인수로 받지 않는다.
'use strict';
// 확정 루트와 검증된 workspace만 메인에서 조립한다.
const path = require('node:path');
// 저장소에 담은 원본 지도의 사본을 고른다. 없으면 원본 폴더다.
const { legacySourceRoot } = require('./app-paths.js');
const { EditorCatalogWorkspace } = require('./editor-catalog-workspace.js');
// 실제 편집 부모도 목록과 같은 workspace만 빌리도록 요청을 검증한다.
const { normalizeEditorFileRequest } = require('./editor-files-ipc.js');
// 요청 가능한 필드는 목록 갱신·필터·선택/번역뿐이다. 파일 I/O 경로는 고정한다.
const REQUEST_FIELDS = Object.freeze(['refresh', 'includeMissions', 'userName', 'current', 'fallback', 'corruptFormat', 'listMode']);
// 사용자 캠페인 열거는 제품이 지원하는 언어 확장자와 고정 guide 접두만 허용한다.
const CAMPAIGN_LANGUAGES = new Set(['english', 'korean', 'japanese', 'german', 'french', 'spanish']);

// 메인 장치 생성과 파일 접근 전에 지원 언어만 통과시킨다.
function campaignLanguage(language) {
    if (typeof language !== 'string' || !CAMPAIGN_LANGUAGES.has(language)) throw new TypeError('지원하지 않는 사용자 캠페인 언어입니다.');
    return language;
}

// 개발은 보호 원본 loose 입력, 배포는 별도 editor-maps를 읽고 생성 파일은 사용자 루트에만 둔다.
function editorCatalogRoots({ isPackaged, resourcesPath, repositoryRoot, userRoot }) {
    return { sourceRoot: isPackaged ? path.join(resourcesPath, 'editor-maps') : legacySourceRoot(repositoryRoot), workRoot: path.join(userRoot, 'CustomMaps'), metadataRoot: path.join(userRoot, 'Editor'), protectedRoots: isPackaged ? [] : [path.join(repositoryRoot, 'originals'), path.join(repositoryRoot, 'originalCD')] };
}
// 어떤 파일 접근보다 먼저 입력 종류·필드·상한을 확인한다. 빈 요청은 기본 목록 새로 열기다.
function normalizeCatalogRequest(input) {
    if (!input || typeof input !== 'object' || Array.isArray(input) || ![Object.prototype, null].includes(Object.getPrototypeOf(input)) || Object.keys(input).some((name) => !REQUEST_FIELDS.includes(name))) throw new Error('허용하지 않은 편집 목록 요청입니다.');
    const result = { refresh: true, includeMissions: false, userName: '', current: '', fallback: '', corruptFormat: '%s (~rCORRUPT~.)', ...input };
    if (result.listMode !== undefined && result.listMode !== 0 && result.listMode !== 2) throw new TypeError('맵 목록의 실제 Fort0/Edit2 모드만 허용합니다.');
    if (typeof result.refresh !== 'boolean' || typeof result.includeMissions !== 'boolean') throw new Error('편집 목록 설정은 불리언이어야 합니다.');
    for (const name of ['userName', 'current', 'fallback', 'corruptFormat']) { // 표시 문자열은 코드/경로로 평가하지 않고 크기만 제한한다.
        if (typeof result[name] !== 'string' || result[name].length > 4096 || result[name].includes('\0')) throw new Error('편집 목록 표시 문자열이 올바르지 않습니다.');
    }
    if (result.corruptFormat.split('%s').length !== 2) throw new Error('편집 목록의 손상 표시 형식이 올바르지 않습니다.');
    return result;
}

// 원문 signed 길이가 큰 할당으로 감기기 전에 고정35섹션의 물리 범위를 확인한다. 정상 tail은 그대로 둔다.
function catalogFortBytes(bytes, file) {
    if (bytes === null) return null;
    if (!(bytes instanceof Uint8Array) || bytes.length < 2 || bytes[0] !== 70) throw new Error('편집 맵 서명이 올바르지 않습니다: ' + file);
    let position = 2;
    for (let index = 0; index < 35; index++) { // 메타 외의 내용은 해석하지 않고 길이/입력 범위만 검사한다.
        const length = position + 2 <= bytes.length ? bytes[position] | bytes[position + 1] << 8 : 0;
        if (length < 2 || length > 0x7fff || length > bytes.length - position) throw new Error('편집 맵 섹션 길이가 올바르지 않습니다: ' + file + ', section=' + index);
        position += length;
    }
    return bytes;
}

// 경로의 확장자만 바꾼다. 폴더 이름의 점은 건드리지 않는다. (2026-12-31 EL-NSMAP-2)
function withExtension(file, extension) { return file.replace(/(?:\.[^.\\/]*)?$/u, extension); }
// 목록에서 맵 이름을 비교할 글자다. 원본 목록처럼 첫 점 앞까지이며 Windows의 폴더 순서처럼 영문을 대문자로 본다. (2026-12-31 EL-NSMAP-2)
function mapOrder(file) { return file.slice(Math.max(file.lastIndexOf('\\'), file.lastIndexOf('/')) + 1).split('.', 1)[0].replace(/[a-z]/gu, (letter) => letter.toUpperCase()); }

// 같은 파일 workspace/목록 캐시를 앱 수명에 공유한다. 생성만으로 이관하거나 lease를 열지 않는다.
class EditorCatalogDevice {
    // 보호 workspace·원본 목록 모델·현재 요청의 표시/필터 값이다.
    #workspace; #model; #values = normalizeCatalogRequest({}); #readMap; // 마지막은 nsmap 바이트에서 목록용 지도를 꺼내는 함수다.
    // 반납 뒤 남은 호출자가 캐시만으로 성공하지 못하게 한다.
    #closed = false;
    // 실제 화면 출력 사이에 같은 이관 생성기와 마지막 목록 요청을 유지한다.
    #importJob = null; #importRequest = null;
    // 순수 모델 주입은 독립 검사/빌드에만 사용한다. 제품은 빌드한 editor-host를 쓴다.
    constructor(roots, { createModel = null, workspace = null, readMap = null } = {}) {
        this.#workspace = workspace ?? new EditorCatalogWorkspace(roots);
        this.#readMap = readMap ?? ((bytes, report) => require('../app/dist/editor-host.cjs').editorMapListFort(bytes, report));
        const create = createModel ?? require('../app/dist/editor-host.cjs').createEditorCatalogModel;
        this.#model = create({ pathSpec: (key, name) => 'd/' + name + '.fort', fileSpecKey: () => (this.#values.listMode ?? 2) === 0 ? 'fortSpec' : 'SOLOSpec',
            enumeratePaths: (pattern) => this.#enumerate(pattern), readFile: (file) => this.#readFort(file),
            mayEditMissions: () => Number(this.#values.includeMissions), typeCount: () => 188, allocationBytes: (bytes) => bytes.fill(0), userName: () => this.#values.userName, translate: () => this.#values.corruptFormat });
    }
    // 멀티플레이 요새 목록(listMode 0)은 기존 `.fort`만 본다. 편집 목록만 nsmap을 함께 본다. (2026-12-31 EL-NSMAP-2)
    #editing() { return (this.#values.listMode ?? 2) !== 0; }
    // 기존 목록의 순서를 지키고 nsmap만 있는 이름을 이름순 자리에 `.fort` 경로로 끼워 넣는다. 둘 다 있으면 한 번만 넣는다. cpppj EditorMapStore::Enumerate와 같다.
    #enumerate(pattern) {
        const result = this.#workspace.enumerate(pattern); if (!this.#editing()) return result;
        for (const file of this.#workspace.enumerate(withExtension(pattern, '.nsmap'))) { // 같은 이름의 기존 맵이 있으면 그 줄을 함께 쓴다.
            const name = mapOrder(file); if (!name || result.some((other) => mapOrder(other) === name)) continue;
            const at = result.findIndex((other) => mapOrder(other) > name); result.splice(at < 0 ? result.length : at, 0, withExtension(file, '.fort'));
        }
        return result;
    }
    // 목록이 종류와 상태를 읽을 지도 바이트다. nsmap이 있으면 같은 이름의 기존 지도를 대신 읽지 않으며, 손상된 nsmap은 손상 표시가 나는 빈 지도로 준다.
    #readFort(file) {
        const report = (message) => console.warn('nsmap: ' + file + ': ' + message); let stored = null; // 읽지 못한 이유는 진단 기록에 남긴다.
        if (this.#editing()) { try { stored = this.#workspace.peek(withExtension(file, '.nsmap')); } catch (error) { report(error.message); stored = new Uint8Array(0); } } // 너무 큰 파일도 목록 전체를 막지 않는다.
        if (stored === null) return catalogFortBytes(this.#workspace.read(file), file);
        try { return catalogFortBytes(this.#readMap(stored, report), file); } catch (error) { report(error.message); return this.#readMap(new Uint8Array(0), () => {}); } // 구역이 모자란 지도 하나가 목록 전체를 막지 않게 손상된 맵으로 보인다.
    }
    // 목록 출력은 새 행 객체이며 현재 선택/언어는 매 요청에 읽는다. 실제 파일 갱신은 refresh일 때만 한다.
    list(input) {
        if (this.#closed) throw new Error('반납한 편집 목록 장치입니다.');
        if (this.#importJob) throw new Error('편집 이관 진행 중에는 다른 목록을 열 수 없습니다.');
        const previous = this.#values.listMode ?? 2; this.#values = normalizeCatalogRequest(input); const mode = this.#values.listMode ?? 2;
        if (this.#values.refresh || previous !== mode) this.#model.invalidate(); this.#model.refresh(mode);
        const rows = [];
        for (let index = 0; index < this.#model.cached.count; index++) rows.push({ ...this.#model.row(index, this.#values.current, this.#values.fallback), flags: this.#model.cached.flags[index] >>> 0 }); // 전체 수를50개로 자르지 않고 UI가 표시 창을 선택하게 한다.
        return { total: rows.length, rows };
    }
    // 사용자 캠페인 안내 파일을 같은 보호 workspace에서 읽는다. 요청은 언어만 받으며 파일 경로를 선택하지 못한다.
    userCampaigns(language) {
        if (this.#closed || this.#importJob) throw new Error('반납했거나 이관 중인 편집 목록 장치입니다.');
        campaignLanguage(language);
        const paths = this.#workspace.enumerate('d/guide*.' + language), records = [];
        // 실제 OS 목록 순서를 보존하고 파일별 바이트를 별도 사본으로 돌려준다.
        for (const file of paths) {
            const bytes = this.#workspace.read(file);
            if (bytes === null) throw new Error('열거한 사용자 캠페인 파일이 사라졌습니다: ' + file);
            records.push({ path: file.replaceAll('\\', '/'), bytes: Uint8Array.from(bytes) });
        }
        return records;
    }
    // 기존 목록과 같은 고정 패턴만 조사한다. 렌더러는 파일/폴더를 지정하지 못한다.
    needsImport() {
        if (this.#closed || this.#importJob) throw new Error('반납했거나 이관 중인 편집 목록 장치입니다.');
        return this.#workspace.needsImport('d/*.fort');
    }
    // 새 요청은 같은 workspace의 복사 배치를 시작한다. 완료 시 목록 분류까지 새로 수행한다.
    startImport(input) {
        if (this.#closed || this.#importJob) throw new Error('반납했거나 이관 중인 편집 목록 장치입니다.');
        this.#importRequest = { ...normalizeCatalogRequest(input), refresh: true };
        this.#importJob = this.#workspace.importSteps('d/*.fort'); return this.stepImport();
    }
    // 실제 복사4개/잔여마다 반환하고 마지막100%를 출력한 다음 호출에서 장부/분류를 마친다.
    stepImport() {
        if (this.#closed || !this.#importJob) throw new Error('진행 중인 편집 이관이 없습니다.');
        try {
            const step = this.#importJob.next();
            if (!step.done) return { done: false, ...step.value };
            const request = this.#importRequest; this.#importJob = null; this.#importRequest = null;
            return { done: true, total: this.list(request).total };
        } catch (error) { try { this.#releaseImport(); } catch { /* 최초 복사/게시 오류를 보존한다. */ } throw error; }
    }
    // 공개 취소는 부분 배치를 게시하며 반납된 장치의 재사용은 거부한다.
    cancelImport() { if (this.#closed) throw new Error('반납한 편집 목록 장치입니다.'); return this.#releaseImport(); }
    // 호출자 상태를 먼저 비워 생성기 반납 오류 뒤에도 같은 작업을 다시 진행하지 못하게 한다.
    #releaseImport() { const job = this.#importJob; this.#importJob = null; this.#importRequest = null; job?.return(); return null; }
    // 기존 목록의 이관 장부/삭제 표식/lease와 동일한 파일 수명이다. Node 객체는 응답하지 않는다.
    file(input) {
        if (this.#importJob) throw new Error('편집 이관 진행 중에는 다른 파일 작업을 할 수 없습니다.');
        if (this.#closed) throw new Error('반납한 편집 파일 장치입니다.'); const request = normalizeEditorFileRequest(input), workspace = this.#workspace, files = workspace.files;
        if (request.op === 'root') return files.root;
        if (request.op === 'ensureDirectory') return files.ensureDirectory(request.path);
        if (request.op === 'resolve') return workspace.resolve(request.path);
        if (request.op === 'deleted') return workspace.deleted(request.path);
        if (request.op === 'peek') { const bytes = workspace.peek(request.path); return bytes === null ? null : Uint8Array.from(bytes); } // 게임 폴더의 파일을 복사하지 않고 읽는다. (2026-12-31 EL-NSMAP-2)
        if (request.op === 'catalogRead') { const bytes = workspace.read(request.path), checked = path.extname(request.path).toLowerCase() === '.fort' ? catalogFortBytes(bytes, request.path) : bytes; return checked === null ? null : Uint8Array.from(checked); }
        if (request.op === 'prepare') { const resolved = workspace.resolve(request.path); files.ensureDirectory(path.dirname(resolved)); const result = workspace.prepare(request.path); this.#model.invalidate(); return result; }
        const file = workspace.resolve(request.path); let result;
        if (request.op === 'read') result = files.read(file); else if (request.op === 'tryRead') result = files.tryRead(file); else if (request.op === 'exists') result = files.exists(file); else if (request.op === 'existsReadable') result = files.existsReadable(file); else if (request.op === 'readOnly') result = files.readOnly(file); else if (request.op === 'permissions') result = files.makeWritable(file, request.mode);
        else if (request.op === 'writeTemplate') result = files.writeTemplate(file, request.bytes); else if (request.op === 'writeAtomic') result = files.writeAtomic(file, request.bytes); else if (request.op === 'prepareBytes') result = files.prepare(file, request.bytes); else if (request.op === 'remove') result = files.remove(file);
        else throw new Error('편집 파일의 미연결 연산입니다.');
        if (['writeTemplate', 'writeAtomic', 'prepareBytes', 'remove'].includes(request.op)) this.#model.invalidate(); return result instanceof Uint8Array ? Uint8Array.from(result) : result;
    }
    // 미션/창/앱 종료 뒤 소유한 manager와 lease를 한 번 반납한다.
    dispose() { if (this.#closed) return; this.#closed = true; try { this.#releaseImport(); } finally { try { this.#model.dispose(); } finally { this.#workspace.dispose(); } } }
}

// 자기 최상위 문서와 정확히 한 요청만 받는다. 검증 실패에는 장치를 생성하지 않는다.
function makeEditorCatalogHandler({ getCatalog, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 편집 목록 호출자/인수입니다.');
            const input = args[0];
            if (input && typeof input === 'object' && !Array.isArray(input) && input.op === 'campaigns') {
                if (![Object.prototype, null].includes(Object.getPrototypeOf(input)) || Object.keys(input).length !== 2 || !Object.hasOwn(input, 'language')) throw new TypeError('허용하지 않은 사용자 캠페인 요청 필드입니다.');
                const language = campaignLanguage(input.language); event.returnValue = { ok: true, value: getCatalog().userCampaigns(language) };
            } else {
                const request = normalizeCatalogRequest(input); event.returnValue = { ok: true, value: getCatalog().list(request) };
            }
        } catch (error) {
            try { onError?.(error); } catch { /* 기록 실패가 원래 파일/요청 오류를 숨기지 않는다. */ }
            event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
        }
    };
}

module.exports = { EditorCatalogDevice, editorCatalogRoots, normalizeCatalogRequest, makeEditorCatalogHandler };
