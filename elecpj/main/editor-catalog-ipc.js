// 편집 목록의 제한된 요청/순수 메타 응답만 제공한다. 파일명·경로·Node 객체를 IPC 인수로 받지 않는다.
'use strict';
// 확정 루트와 검증된 workspace만 메인에서 조립한다.
const path = require('node:path');
const { EditorCatalogWorkspace } = require('./editor-catalog-workspace.js');
// 요청 가능한 필드는 목록 갱신·필터·선택/번역뿐이다. 파일 I/O 경로는 고정한다.
const REQUEST_FIELDS = Object.freeze(['refresh', 'includeMissions', 'userName', 'current', 'fallback', 'corruptFormat']);

// 개발은 보호 원본 loose 입력, 배포는 별도 editor-maps를 읽고 생성 파일은 사용자 루트에만 둔다.
function editorCatalogRoots({ isPackaged, resourcesPath, repositoryRoot, userRoot }) {
    return { sourceRoot: isPackaged ? path.join(resourcesPath, 'editor-maps') : path.join(repositoryRoot, 'originals'), workRoot: path.join(userRoot, 'CustomMaps'), metadataRoot: path.join(userRoot, 'Editor'), protectedRoots: isPackaged ? [] : [path.join(repositoryRoot, 'originalCD')] };
}
// 어떤 파일 접근보다 먼저 입력 종류·필드·상한을 확인한다. 빈 요청은 기본 목록 새로 열기다.
function normalizeCatalogRequest(input) {
    if (!input || typeof input !== 'object' || Array.isArray(input) || ![Object.prototype, null].includes(Object.getPrototypeOf(input)) || Object.keys(input).some((name) => !REQUEST_FIELDS.includes(name))) throw new Error('허용하지 않은 편집 목록 요청입니다.');
    const result = { refresh: true, includeMissions: false, userName: '', current: '', fallback: '', corruptFormat: '%s (~rCORRUPT~.)', ...input };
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

// 같은 파일 workspace/목록 캐시를 앱 수명에 공유한다. 생성만으로 이관하거나 lease를 열지 않는다.
class EditorCatalogDevice {
    // 보호 workspace·원본 목록 모델·현재 요청의 표시/필터 값이다.
    #workspace; #model; #values = normalizeCatalogRequest({});
    // 반납 뒤 남은 호출자가 캐시만으로 성공하지 못하게 한다.
    #closed = false;
    // 순수 모델 주입은 독립 검사/빌드에만 사용한다. 제품은 빌드한 editor-host를 쓴다.
    constructor(roots, { createModel = null, workspace = null } = {}) {
        this.#workspace = workspace ?? new EditorCatalogWorkspace(roots);
        const create = createModel ?? require('../app/dist/editor-host.cjs').createEditorCatalogModel;
        this.#model = create({ pathSpec: (key, name) => 'd/' + name + '.fort', fileSpecKey: () => 'SOLOSpec',
            enumeratePaths: (pattern) => this.#workspace.enumerate(pattern), readFile: (file) => catalogFortBytes(this.#workspace.read(file), file),
            mayEditMissions: () => Number(this.#values.includeMissions), typeCount: () => 188, allocationBytes: (bytes) => bytes.fill(0), userName: () => this.#values.userName, translate: () => this.#values.corruptFormat });
    }
    // 목록 출력은 새 행 객체이며 현재 선택/언어는 매 요청에 읽는다. 실제 파일 갱신은 refresh일 때만 한다.
    list(input) {
        if (this.#closed) throw new Error('반납한 편집 목록 장치입니다.');
        this.#values = normalizeCatalogRequest(input); if (this.#values.refresh) this.#model.invalidate(); this.#model.refresh(2);
        const rows = [];
        for (let index = 0; index < this.#model.cached.count; index++) rows.push({ ...this.#model.row(index, this.#values.current, this.#values.fallback), flags: this.#model.cached.flags[index] >>> 0 }); // 전체 수를50개로 자르지 않고 UI가 표시 창을 선택하게 한다.
        return { total: rows.length, rows };
    }
    // 미션/창/앱 종료 뒤 소유한 manager와 lease를 한 번 반납한다.
    dispose() { if (this.#closed) return; this.#closed = true; try { this.#model.dispose(); } finally { this.#workspace.dispose(); } }
}

// 자기 최상위 문서와 정확히 한 요청만 받는다. 검증 실패에는 장치를 생성하지 않는다.
function makeEditorCatalogHandler({ getCatalog, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 편집 목록 호출자/인수입니다.');
            const request = normalizeCatalogRequest(args[0]); event.returnValue = { ok: true, value: getCatalog().list(request) };
        } catch (error) {
            try { onError?.(error); } catch { /* 기록 실패가 원래 파일/요청 오류를 숨기지 않는다. */ }
            event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
        }
    };
}

module.exports = { EditorCatalogDevice, editorCatalogRoots, normalizeCatalogRequest, makeEditorCatalogHandler };
