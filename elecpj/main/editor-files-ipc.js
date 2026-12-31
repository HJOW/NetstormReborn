// 실제 편집 부모의 동기 파일 요청을 사용자 CustomMaps namespace로 제한한다. 임의 Node/채널/설치 쓰기는 허용하지 않는다.
'use strict';
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 편집기가 한 번에 다루는 파일 크기의 상한이다.
const { MAX_EDITOR_FILE_BYTES } = require('./editor-files.js');
// 맵(22차 nsmap 포함)/시나리오와 원문 BattleFortSpec의 Template9 원격 Fort 데이터 확장자만 허용한다. 경로/보호 루트 검사는 같은 workspace가 수행한다.
const EXTENSIONS = new Set(['.fort', '.nsmap', '.english', '.korean', '.japanese', '.german', '.french', '.spanish', '.player0', '.player1', '.player2', '.player3', '.player4', '.player5', '.player6', '.player7', '.player8']);
// 연산마다 정확한 인수만 받으며 경로 없는 root 조회도 별도로 둔다.
const FIELDS = Object.freeze({ root: ['op'], resolve: ['op', 'path'], prepare: ['op', 'path'], read: ['op', 'path'], tryRead: ['op', 'path'], catalogRead: ['op', 'path'], peek: ['op', 'path'], exists: ['op', 'path'], existsReadable: ['op', 'path'], readOnly: ['op', 'path'], ensureDirectory: ['op', 'path'], permissions: ['op', 'path', 'mode'], writeTemplate: ['op', 'path', 'bytes'], writeAtomic: ['op', 'path', 'bytes'], prepareBytes: ['op', 'path', 'bytes'], remove: ['op', 'path'], deleted: ['op', 'path'] });
// owner 생성/파일 접근보다 먼저 형태·확장자·원문 권한/크기를 확인한다. 보호/실제 경로 검사는 기존 workspace가 수행한다.
function normalizeEditorFileRequest(input) {
    if (!input || ![Object.prototype, null].includes(Object.getPrototypeOf(input)) || typeof input.op !== 'string' || !Object.hasOwn(FIELDS, input.op)) throw new TypeError('허용하지 않은 편집 파일 연산입니다.');
    const fields = FIELDS[input.op]; if (Object.keys(input).length !== fields.length || fields.some((key) => !Object.hasOwn(input, key))) throw new TypeError('허용하지 않은 편집 파일 요청 필드입니다.');
    if (fields.includes('path')) { if (typeof input.path !== 'string' || !input.path || input.path.length > 4096 || input.path.includes('\0')) throw new TypeError('편집 파일 요청 경로가 올바르지 않습니다.'); if (input.op !== 'ensureDirectory' && !EXTENSIONS.has(path.posix.extname(input.path.replaceAll('\\', '/')).toLowerCase())) throw new TypeError('허용하지 않은 편집 파일 확장자입니다.'); }
    if (fields.includes('mode') && input.mode !== 0x180) throw new TypeError('편집 파일 원문 권한 모드가 올바르지 않습니다.');
    if (fields.includes('bytes') && (!(input.bytes instanceof Uint8Array) || input.bytes.length > MAX_EDITOR_FILE_BYTES)) throw new TypeError('편집 파일 요청 바이트가 올바르지 않습니다.');
    return { ...input };
}
// 현재 최상위 창만 같은 목록 workspace의 파일 장치를 사용한다. OS 오류 코드는 Native 진단 분기에만 전달한다.
function makeEditorFilesHandler({ getCatalog, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try { if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 편집 파일 호출자/인수입니다.'); const request = normalizeEditorFileRequest(args[0]); event.returnValue = { ok: true, value: getCatalog().file(request) }; }
        catch (error) { try { onError?.(error); } catch { /* 기록 실패로 원래 파일 오류를 가리지 않는다. */ } const code = typeof error?.code === 'string' && /^[A-Z0-9_]{1,32}$/u.test(error.code) ? error.code : undefined; event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048), code }; }
    };
}
module.exports = { normalizeEditorFileRequest, makeEditorFilesHandler };
