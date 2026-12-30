// 개발자 조각 목록의 단일 사용자 Cache 파일과 동기 지역 writer를 소유한다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 겹치지 않는 임시 이름을 만들 때 쓰는 UUID 함수이다.
const { randomUUID } = require('node:crypto');

// 경로/파일명을 renderer에 받지 않고 한 번의 쓰기와 전체 출력의 크기도 제한한다.
const HELP_LIST_NAME = 'NetStormPieceList.html', MAX_WRITE_BYTES = 65536, MAX_LIST_BYTES = 16 * 1024 * 1024;

// 사용자 Cache의 조각 목록 파일 하나를 열고 쓰고 닫는 클래스이다.
class HelpListFile {
    // 메인이 확정한 사용자 루트·고정 파일과 현재 문서의 한 지역 FILE 대여다.
    #root; #directory; #file; #io; #lease = null;
    // 구성 자체는 파일/폴더를 만들지 않는다. io는 실제 오류/짧은 쓰기 검사에서만 바꾼다.
    constructor(root, { io = fs } = {}) {
        if (typeof root !== 'string' || !path.isAbsolute(root)) throw new TypeError('조각 목록의 절대 사용자 루트 필요');
        this.#root = path.resolve(root); this.#directory = path.join(this.#root, 'Cache'); this.#file = path.join(this.#directory, HELP_LIST_NAME); this.#io = io;
    }
    // 부재만 null로 구분하고 권한 오류는 그대로 전달한다.
    #status(file) { try { return this.#io.lstatSync(file); } catch (error) { if (error.code === 'ENOENT') return null; throw error; } }
    // 고정 부모와 파일의 링크/종류·크기를 검사한다. 기존 파일의 뒤쪽 바이트는 지우지 않는다.
    #check(create) {
        for (const directory of [this.#root, this.#directory]) { // 사용자 루트와 Cache 밖으로 링크를 따라 쓰지 않는다.
            let status = this.#status(directory);
            if (!status && create) { this.#io.mkdirSync(directory, { recursive: true }); status = this.#status(directory); }
            if (!status) return null;
            if (!status.isDirectory() || status.isSymbolicLink()) throw new Error('조각 목록 부모 디렉터리 종류 오류');
        }
        const status = this.#status(this.#file);
        if (status && (!status.isFile() || status.isSymbolicLink() || status.nlink !== 1 || status.size > MAX_LIST_BYTES)) throw new Error('조각 목록 파일 종류/크기 오류');
        return status;
    }
    // 원문의 r+b → 실패 시 w+b 순서다. 실제 OS descriptor는 메인에만 남긴다.
    open() {
        if (this.#lease) throw new Error('조각 목록 파일 중복 열기'); this.#check(true);
        let descriptor;
        try {
            try { descriptor = this.#io.openSync(this.#file, 'r+'); } catch { descriptor = this.#io.openSync(this.#file, 'w+', 0o600); }
            const status = this.#check(false), opened = this.#io.fstatSync(descriptor);
            if (!status || !opened.isFile() || status.dev !== opened.dev || status.ino !== opened.ino) throw new Error('조각 목록의 같은 실제 파일 필요');
            const token = randomUUID(); this.#lease = { token, descriptor, position: 0 }; return token;
        } catch (error) {
            if (descriptor !== undefined) try { this.#io.closeSync(descriptor); } catch (cleanup) { console.error('조각 목록 열기 실패 뒤 파일 반납 실패:', cleanup); }
            throw error;
        }
    }
    // 다른 문서/반납된 토큰은 현재 FILE로 치환하지 않는다.
    #current(token) { if (!this.#lease || typeof token !== 'string' || token !== this.#lease.token) throw new Error('조각 목록 대여 번호 불일치'); return this.#lease; }
    // 원문 binary fwrite처럼 한 번만 쓰고 짧은 쓰기 이전 접두/OS 위치를 보존한다.
    write(token, bytes) {
        const current = this.#current(token);
        if (!(bytes instanceof Uint8Array) || bytes.length > MAX_WRITE_BYTES || current.position + bytes.length > MAX_LIST_BYTES) throw new RangeError('조각 목록 쓰기 바이트 범위');
        current.position += this.#io.writeSync(current.descriptor, bytes, 0, bytes.length, null);
    }
    // 명시 Close 뒤에는 같은 FILE이 남지 않아 지역 소멸/문서 반납에서 다시 닫지 않는다.
    close(token) { const current = this.#current(token); this.#lease = null; this.#io.closeSync(current.descriptor); }
    // 렌더러 교체·충돌·앱 종료 때 자기 문서가 남긴 FILE만 반납한다.
    dispose() { if (this.#lease) this.close(this.#lease.token); }
    // 사용자 선택으로 열기는 닫힌 고정 HTML에만 허용한다. renderer가 OS 경로를 고르지 않는다.
    existingPath() { if (this.#lease || !this.#check(false)) throw new Error('완료된 조각 목록 파일이 없습니다'); return this.#file; }
}

// 실패는 현재 IPC/로그에 전달하며 다음 출력이나 정상 완료로 숨기지 않는다.
function failure(event, error, onError) {
    try { onError?.(error); } catch { /* 진단 실패가 실제 파일 오류를 가리지 않는다. */ }
    event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
}

// 최상위 신뢰 문서에 고정 open/write/close와 불투명 대여만 허용한다.
function makeHelpListHandler({ file, isTrustedSender, canRequest = () => true, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('조각 목록 호출자/인수 거부');
            const request = args[0];
            if (!request || typeof request !== 'object' || Array.isArray(request)) throw new TypeError('조각 목록 요청 형식');
            const fields = request.op === 'open' ? ['op'] : request.op === 'close' ? ['op', 'token'] : request.op === 'write' ? ['op', 'token', 'bytes'] : [];
            if (!fields.length || Object.keys(request).length !== fields.length || Object.keys(request).some(key => !fields.includes(key)) || !canRequest(request.op)) throw new Error('조각 목록 연산/필드 거부');
            let value;
            if (request.op === 'open') value = file.open();
            else if (request.op === 'write') file.write(request.token, request.bytes);
            else file.close(request.token);
            event.returnValue = { ok: true, value };
        } catch (error) { failure(event, error, onError); }
    };
}

// 인수 없는 사용자 선택만 같은 완료 파일을 OS 기본 HTML 뷰어에 연다.
function makeHelpListOpenHandler({ file, isTrustedSender, openPath, onError = null }) {
    return async (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 0) throw new Error('조각 목록 열기 호출자/인수 거부');
            const error = await openPath(file.existingPath()); if (error) throw new Error(error); return { ok: true };
        } catch (error) { const reply = {}; failure(reply, error, onError); return reply.returnValue; }
    };
}

module.exports = { HelpListFile, makeHelpListHandler, makeHelpListOpenHandler, HELP_LIST_NAME, MAX_WRITE_BYTES, MAX_LIST_BYTES };
