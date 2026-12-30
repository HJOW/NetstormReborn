// 색표의 단일 !color.dat만 사용자 Cache에 읽고 쓴다. 경로/파일명/임의 핸들은 renderer에 공개하지 않는다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');

// 원래9표2304바이트와 후행 자료에 여유를 두되 무제한 읽기/쓰기는 거부한다.
const MAX_CACHE_BYTES = 1024 * 1024;

// 실제 파일 내용은 원본과 같은 평문9표 순서다. 생성/각 쓰기가 즉시 보여 부분 파일 규칙도 유지한다.
class ColorCacheFile {
    // 메인이 확정한 단일 경로와 실제 파일 장치다.
    #directory; #file; #io;
    // root는 사용자 데이터 루트다. 생성자는 파일을 만들지 않는다.
    constructor(root, { io = fs } = {}) { this.#directory = path.resolve(root, 'Cache'); this.#file = path.join(this.#directory, '!color.dat'); this.#io = io; }
    // 없음은 null이고 링크/폴더·권한·과대 파일은 오류다. 작은 파일의 부분 읽기 의미는 바꾸지 않는다.
    #status() {
        let directory;
        try { directory = this.#io.lstatSync(this.#directory); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
        if (!directory.isDirectory() || directory.isSymbolicLink()) throw new Error('색표 캐시 디렉터리 종류가 올바르지 않습니다.');
        let status;
        try { status = this.#io.lstatSync(this.#file); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
        if (!status.isFile() || status.isSymbolicLink() || status.size > MAX_CACHE_BYTES) throw new Error('색표 캐시 파일 종류 또는 크기가 올바르지 않습니다.');
        return status;
    }
    // 원본 byte 사본만 돌려준다. Node Buffer나 파일 장치를 넘기지 않는다.
    read() { return this.#status() === null ? null : Uint8Array.from(this.#io.readFileSync(this.#file)); }
    // 기존 캐시를 비우는 원문 writer 열기다. 대상 폴더/파일 링크는 따라가지 않는다.
    create() {
        this.#status();
        this.#io.mkdirSync(this.#directory, { recursive: true });
        const directory = this.#io.lstatSync(this.#directory);
        if (!directory.isDirectory() || directory.isSymbolicLink()) throw new Error('색표 캐시 디렉터리 종류가 올바르지 않습니다.');
        this.#io.writeFileSync(this.#file, new Uint8Array(), { mode: 0o600 });
    }
    // 입력 바이트를 즉시 이어 쓰고 닫기 전에 동기 반영한다. 원문 write 간의 공개 상태도 보존한다.
    append(bytes) {
        if (!(bytes instanceof Uint8Array) || bytes.byteLength > MAX_CACHE_BYTES) throw new Error('색표 캐시 쓰기 값이 올바르지 않습니다.');
        const status = this.#status();
        if (status === null || status.size + bytes.byteLength > MAX_CACHE_BYTES) throw new Error('색표 캐시 쓰기 크기 또는 수명이 올바르지 않습니다.');
        const descriptor = this.#io.openSync(this.#file, 'a');
        try { this.#io.writeFileSync(descriptor, bytes); this.#io.fsyncSync(descriptor); }
        finally { this.#io.closeSync(descriptor); }
    }
}

// 최상위 앱의 고정 read/create/append만 허용한다. core에 전달할 수 있는 오류를 IPC 값으로 돌려준다.
function makeColorCacheHandler({ cache, isTrustedSender, onError = null }) {
    return (event, request) => {
        try {
            if (!isTrustedSender(event)) throw new Error('허용하지 않은 색표 캐시 호출자입니다.');
            if (!request || typeof request !== 'object' || Array.isArray(request)) throw new Error('색표 캐시 요청이 올바르지 않습니다.');
            const fields = request.op === 'append' ? ['op', 'bytes'] : ['op'];
            if (Object.keys(request).some((name) => !fields.includes(name))) throw new Error('허용하지 않은 색표 캐시 요청 필드입니다.');
            if (request.op === 'read') event.returnValue = { ok: true, value: cache.read() };
            else if (request.op === 'create') { cache.create(); event.returnValue = { ok: true }; }
            else if (request.op === 'append') { cache.append(request.bytes); event.returnValue = { ok: true }; }
            else throw new Error('허용하지 않은 색표 캐시 연산입니다.');
        } catch (error) {
            try { onError?.(error); } catch { /* 진단 실패가 캐시 오류를 가리지 않는다. */ }
            event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
        }
    };
}

module.exports = { ColorCacheFile, makeColorCacheHandler, MAX_CACHE_BYTES };
