// 사용자 Saves/!state.dat 한 파일의 실제 순차 읽기/쓰기/삭제만 제공한다. 경로 입력·Node 핸들은 renderer에 주지 않는다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');

// Native reader의 가장 큰 단일 요청은 이름256BYTE다.
const MAX_READ_BYTES = 256;
// Native writer의 가장 큰 단일 요청도 Fort 이름256BYTE다. 전체 이미지를 임의 위치에 쓰는 API는 제공하지 않는다.
const MAX_WRITE_BYTES = 256;
// 하나의 동기 reader 또는 writer lease를 소유한다. 생성/조회는 폴더나 파일을 만들지 않는다.
class SavedStateFile {
    // 고정 사용자 경로·시험 가능한 OS 장치·현재 fd와 세대 토큰이다.
    #root; #directory; #file; #io; #descriptor = null; #token = 0; #serial = 0;
    #mode = null; #streamError = false; // 같은 대여의 읽기/쓰기 종류와 CRT ferror에 대응하는 누적 OS 쓰기 오류다.
    // 메인이 확정한 사용자 루트에 고정 파일명을 붙이며 OS 파일을 열거나 만들지 않는다.
    constructor(root, { io = fs } = {}) { this.#root = path.resolve(root); this.#directory = path.join(this.#root, 'Saves'); this.#file = path.join(this.#directory, '!state.dat'); this.#io = io; }
    // 논리 파일명 고리를 쓴 뒤 실제 Unicode 사용자 경로를 선택하는 장치다.
    path() { return this.#file; }
    // 기존 root/Saves 링크와 파일 링크를 거부한다. 부재 부모는 파일 부재이며 다른 장치 오류는 숨기지 않는다.
    #status() {
        for (const directory of [this.#root, this.#directory]) { // 고정 두 디렉터리만 방문한다.
            let status; try { status = this.#io.lstatSync(directory); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
            if (!status.isDirectory() || status.isSymbolicLink()) throw new Error('저장 상태 디렉터리 종류가 올바르지 않습니다.');
        }
        let status; try { status = this.#io.lstatSync(this.#file); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
        if (status.isSymbolicLink()) throw new Error('저장 상태 파일의 링크는 허용하지 않습니다.'); return status;
    }
    // 원문 GetFileAttributes처럼 디렉터리도 존재하며 열기에서 실패한다.
    exists() { return this.#status() === null ? 0 : 1; }
    // 고정 파일만 삭제하고 원문 unlink의0/-1을 돌려준다. Node의 Windows unlink가 readonly를 지울 수 있어 쓰기 비트가 없는 파일은 먼저 거부한다.
    remove() {
        const status = this.#status(); if (status === null || !status.isFile() || (status.mode & 0o222) === 0) return -1;
        try { this.#io.unlinkSync(this.#file); return 0; } catch { return -1; }
    }
    // 실제 open이 끝난 뒤에만 lease를 게시한다. 이전 lease를 새 열기로 덮지 않는다.
    open() {
        if (this.#descriptor !== null) throw new Error('저장 상태 파일의 이전 읽기가 반납되지 않았습니다.');
        if (this.#status() === null) throw new Error('저장 상태 파일이 없습니다.'); const descriptor = this.#io.openSync(this.#file, 'r');
        try { if (!this.#io.fstatSync(descriptor).isFile()) throw new Error('저장 상태 읽기 대상이 일반 파일이 아닙니다.'); }
        catch (error) { this.#io.closeSync(descriptor); throw error; }
        this.#descriptor = descriptor; this.#mode = 'read'; this.#token = ++this.#serial; return this.#token;
    }
    // Native mode2/create1의 w+b를 한 고정 파일에만 적용한다. 기존 대여·링크·readonly는 절삭 전에 거부한다.
    openWrite() {
        if (this.#descriptor !== null) throw new Error('저장 상태 파일의 이전 대여가 반납되지 않았습니다.');
        this.#status(); this.#io.mkdirSync(this.#directory, { recursive: true }); const status = this.#status();
        if (status && (!status.isFile() || (status.mode & 0o222) === 0)) throw new Error('저장 상태 쓰기 대상의 종류/권한이 올바르지 않습니다.');
        const descriptor = this.#io.openSync(this.#file, 'w+');
        try { if (!this.#io.fstatSync(descriptor).isFile()) throw new Error('저장 상태 쓰기 대상이 일반 파일이 아닙니다.'); }
        catch (error) { this.#io.closeSync(descriptor); throw error; }
        this.#descriptor = descriptor; this.#mode = 'write'; this.#streamError = false; this.#token = ++this.#serial; return this.#token;
    }
    // 토큰은 fd가 아니며 같은 앱/현재 File 대여의 수명만 나타낸다.
    #check(token) { if (!Number.isSafeInteger(token) || token !== this.#token || this.#descriptor === null) throw new Error('저장 상태 파일의 현재 대여가 아닙니다.'); }
    // 올바른 토큰도 다른 연산 종류의 FILE에는 사용할 수 없다.
    #checkMode(token, mode) { this.#check(token); if (this.#mode !== mode) throw new Error('저장 상태 파일 대여의 읽기/쓰기 종류가 다릅니다.'); }
    // 남은 입력만 반환한다. 채우지 못한 요청 폭을0으로 만들어 반환하지 않는다.
    read(token, length) {
        this.#checkMode(token, 'read'); if (!Number.isInteger(length) || length < 1 || length > MAX_READ_BYTES) throw new RangeError('저장 상태 읽기 폭이 올바르지 않습니다.');
        const bytes = Buffer.alloc(length), count = this.#io.readSync(this.#descriptor, bytes, 0, length, null); return Uint8Array.from(bytes.subarray(0, count));
    }
    // 한 번의 fwrite처럼 현재 위치에만 쓴다. 짧은 쓰기는 재시도하지 않으며 OS 오류는0BYTE/ferror로 남긴다.
    write(token, bytes) {
        this.#checkMode(token, 'write'); if (!(bytes instanceof Uint8Array) || bytes.length < 1 || bytes.length > MAX_WRITE_BYTES) throw new RangeError('저장 상태 쓰기 폭/바이트가 올바르지 않습니다.');
        try { return this.#io.writeSync(this.#descriptor, bytes, 0, bytes.length, null); }
        catch { this.#streamError = true; return 0; }
    }
    // 관찰자가 선택한 현재 실제 FILE의 누적 오류만 반환한다. 짧은 반환값 자체를 ferror로 합성하지 않는다.
    error(token) { this.#checkMode(token, 'write'); return this.#streamError; }
    // 닫기 전에 소유권을 비워 OS close 실패에서도 이중 반납하지 않는다.
    close(token) {
        this.#check(token); const descriptor = this.#descriptor, writing = this.#mode === 'write'; this.#descriptor = null; this.#token = 0; this.#mode = null;
        try { this.#io.closeSync(descriptor); return writing ? 0 : undefined; }
        catch (error) { if (!writing) throw error; return -1; } // CRT fclose EOF는 원문 예외를 새로 만들지 않는다.
    }
    // 창 종료/앱 종료에서 현재 lease만 한 번 반납한다.
    dispose() { if (this.#descriptor !== null) this.close(this.#token); }
}
// 요청 구조를 장치 접근 전에 검사한다. 현재 최상위 창만 고정 파일 연산을 수행한다.
function makeSavedStateFileHandler({ file, isTrustedSender, canRequest = () => true, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 저장 상태 호출자/인수입니다.');
            const request = args[0]; if (!request || Object.getPrototypeOf(request) !== Object.prototype || typeof request.op !== 'string') throw new TypeError('저장 상태 요청이 올바르지 않습니다.');
            if (!canRequest(request.op)) throw new Error('초기화 뒤 저장 상태 파일 요청은 허용하지 않습니다.');
            const fields = request.op === 'read' ? ['op', 'token', 'length'] : request.op === 'write' ? ['op', 'token', 'bytes'] : ['close', 'error'].includes(request.op) ? ['op', 'token'] : ['op']; if (Object.keys(request).length !== fields.length || fields.some((key) => !Object.hasOwn(request, key))) throw new TypeError('허용하지 않은 저장 상태 요청 필드입니다.');
            let value;
            if (request.op === 'path') value = file.path(); else if (request.op === 'exists') value = file.exists(); else if (request.op === 'remove') value = file.remove(); else if (request.op === 'open') value = file.open(); else if (request.op === 'openWrite') value = file.openWrite(); else if (request.op === 'read') value = file.read(request.token, request.length); else if (request.op === 'write') value = file.write(request.token, request.bytes); else if (request.op === 'error') value = file.error(request.token); else if (request.op === 'close') value = file.close(request.token); else throw new Error('허용하지 않은 저장 상태 연산입니다.');
            event.returnValue = { ok: true, value };
        } catch (error) { try { onError?.(error); } catch { /* 로그 실패가 원래 장치 오류를 바꾸지 않는다. */ } event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) }; }
    };
}
module.exports = { SavedStateFile, makeSavedStateFileHandler, MAX_READ_BYTES, MAX_WRITE_BYTES };
