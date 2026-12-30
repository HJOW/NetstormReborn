// 사용자 Captures의 번호별 건설 기록을 읽고 쓰며 임의 경로를 렌더러에 노출하지 않는다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 렌더러에는 OS descriptor 대신 이 장치가 발급한 불투명 대여 번호만 전달한다.
const { randomUUID } = require('node:crypto');

// 원본 FILE 텍스트 모드의 CRLF 변환과 Ctrl-Z EOF를 바이트 단위로 적용한다.
function windowsTextBytes(bytes) {
    const output = [];
    // 각 바이트는 원본 순서대로 한 번만 소비한다.
    for (let index = 0; index < bytes.length; index += 1) {
        const value = bytes[index]; if (value === 0x1a) break;
        if (value === 13 && bytes[index + 1] === 10) { output.push(10); index += 1; } else output.push(value);
    }
    return Uint8Array.from(output);
}

// 고정된 사용자 루트의 최신 연속 번호를 선택한다. 생성은 I/O를 하지 않는다.
class BuildReplayFile {
    // 사용자 루트에서 시작하는 네 고정 부모와 실제 파일 장치다.
    #parents; #io; #onWriteError;
    // 한 번의 동기 재생 부착 동안만 열린 파일과 대여 번호를 보유한다.
    #lease = null;
    // 교체 중인 최대 두 기록의 OS 파일과 불투명 식별자 및 반납 상태다.
    #records = new Map(); #disposing = false;
    // 선택적 I/O는 독립 오류 경로 검사에만 쓰며 제품은 Node fs를 쓴다.
    constructor(root, { io = fs, onWriteError = null } = {}) {
        const base = path.resolve(root), captures = path.join(base, 'Captures'), records = path.join(captures, 'BuildRecords');
        if (onWriteError !== null && typeof onWriteError !== 'function') throw new TypeError('건설 기록 오류 보고 장치 형식');
        this.#parents = [base, captures, records, path.join(records, 'd')]; this.#io = io; this.#onWriteError = onWriteError;
    }
    // 출력 오류는 진단하되 보고 실패가 원본의 무시된 fprintf 반환을 바꾸지 않는다.
    #reportWriteError(error) { try { this.#onWriteError?.(error); } catch { /* 보고 실패는 기존 기록 흐름을 유지한다. */ } }
    // 부재만 null이며 다른 오류는 그대로 전달한다.
    #status(name) { try { return this.#io.lstatSync(name); } catch (error) { if (error.code === 'ENOENT') return null; throw error; } }
    // 0부터 첫 빈 번호 전까지 확인하고 마지막 고정 파일 경로만 선택한다.
    #latestPath() {
        // 부모 부재는 기록 없음이며 심볼릭 링크나 다른 파일 종류는 고정 경계 밖이므로 거부한다.
        for (const directory of this.#parents) {
            const status = this.#status(directory); if (!status) return null;
            if (!status.isDirectory() || status.isSymbolicLink()) throw new Error('건설 기록 디렉터리 종류 오류');
        }
        const directory = this.#parents.at(-1); let number = 0;
        // 첫 공백에서 바로 멈추므로 뒤에 있는 번호는 조회하거나 선택하지 않는다.
        for (;;) {
            const file = path.join(directory, String(number | 0) + '.rec'), status = this.#status(file);
            if (!status) break;
            if (status.isSymbolicLink()) throw new Error('건설 기록 링크 거부');
            number = (number + 1) >>> 0;
            if (number === 0) throw new RangeError('건설 기록 번호 공간 소진');
        }
        if (number === 0) return null;
        const file = path.join(directory, String((number - 1) | 0) + '.rec'), status = this.#status(file);
        if (!status || !status.isFile() || status.isSymbolicLink()) throw new Error('현재 건설 기록 파일 열기 실패');
        return file;
    }
    // 판독부터 실제 ProcessForm 부착까지 파일을 유지한다. 부재는 대여를 만들지 않는다.
    openLatest() {
        if (this.#lease) throw new Error('건설 기록 파일이 이미 대여 중입니다');
        const file = this.#latestPath(); if (file === null) return null;
        const descriptor = this.#io.openSync(file, 'r'); let retained = false;
        try {
            if (!this.#io.fstatSync(descriptor).isFile()) throw new Error('열린 건설 기록 파일 종류 오류');
            const bytes = windowsTextBytes(this.#io.readFileSync(descriptor)), token = randomUUID();
            this.#lease = { descriptor, token }; retained = true; return { token, bytes };
        } finally {
            if (!retained) this.#io.closeSync(descriptor);
        }
    }
    // 현재 문서가 받은 대여만 닫는다. 잘못된 번호가 살아 있는 다른 파일을 닫지 않는다.
    release(token) {
        if (typeof token !== 'string' || !this.#lease || this.#lease.token !== token) throw new Error('건설 기록 파일 대여 번호 불일치');
        const { descriptor } = this.#lease; this.#lease = null; this.#io.closeSync(descriptor); return true;
    }
    // 단순 조회 소비자는 기존 API를 유지하되 복귀 전에 실제 파일을 반납한다.
    loadLatest() {
        const lease = this.openLatest(); if (lease === null) return null;
        try { return lease.bytes; } finally { this.release(lease.token); }
    }
    // 같은 고정 루트의 첫 빈 번호를 배타 생성하고 실제 파일의 대여를 유지한다.
    startRecord() {
        if (this.#disposing) throw new Error('건설 기록 반납 중에는 열 수 없습니다');
        if (this.#records.size >= 2) throw new Error('건설 기록 대여 한도 초과');
        for (const directory of this.#parents) { // 각 부모의 링크와 종류를 검사하며 필요한 디렉터리만 만든다.
            let status = this.#status(directory);
            if (!status) {
                try { this.#io.mkdirSync(directory, { recursive: directory === this.#parents[0] }); } catch (error) { if (error.code !== 'EEXIST') throw error; }
                status = this.#status(directory);
            }
            if (!status || !status.isDirectory() || status.isSymbolicLink()) throw new Error('건설 기록 디렉터리 종류 오류');
        }
        const directory = this.#parents.at(-1); let number = 0;
        for (;;) { // 기존 파일은 덮지 않고 생성 경쟁은 다음 실제 번호를 다시 확인한다.
            const file = path.join(directory, String(number | 0) + '.rec'), status = this.#status(file);
            if (status?.isSymbolicLink()) throw new Error('건설 기록 링크 거부');
            if (!status) {
                try {
                    const descriptor = this.#io.openSync(file, 'wx'); let retained = false;
                    try {
                        if (!this.#io.fstatSync(descriptor).isFile()) throw new Error('열린 건설 기록 파일 종류 오류');
                        const token = randomUUID(); this.#records.set(token, { descriptor, token, pending: Buffer.alloc(0) }); retained = true; return { token, number: number | 0, displayName: file };
                    } finally { if (!retained) this.#io.closeSync(descriptor); }
                } catch (error) { if (error.code !== 'EEXIST') throw error; }
            }
            number = (number + 1) >>> 0; if (number === 0) throw new RangeError('건설 기록 번호 공간 소진');
        }
    }
    // 논리 버퍼를 실제 파일로 내보내며 실패를 반환하고 원문처럼 다음 fprintf를 허용한다.
    #writeRecord(record, bytes) {
        const output = []; for (const byte of bytes) { if (byte === 10) output.push(13); output.push(byte); } // CRT 텍스트 모드는 LF마다 CR을 앞에 쓴다.
        const data = Buffer.from(output); let offset = 0;
        while (offset < data.length) { // 실제 부분 쓰기는 끝까지 이어가며 0 반환을 오류로 처리한다.
            let count;try { count = this.#io.writeSync(record.descriptor, data, offset, data.length - offset); } catch (error) { record.error = error; return false; }
            if (!Number.isSafeInteger(count) || count <= 0 || count > data.length - offset) { record.error = new Error('건설 기록 실제 쓰기 길이 오류'); return false; }
            offset += count;
        }
        return true;
    }
    // 현재 기록 대여에 논리 BYTE를 저장하며 4096BYTE를 넘길 때 가득 찬 버퍼를 내보낸다.
    appendRecord(token, bytes) {
        const record = typeof token === 'string' ? this.#records.get(token) : null;
        if (!record) throw new Error('건설 기록 대여 번호 불일치');
        if (!(bytes instanceof Uint8Array) || bytes.length > 4096) throw new TypeError('건설 기록 BYTE 범위 오류');
        const data = Buffer.concat([record.pending, bytes]); let offset = 0;
        while (data.length - offset > 4096) { // 정확히 가득 찬 버퍼도 다음 문자가 올 때까지 보유한다.
            if (!this.#writeRecord(record, data.subarray(offset, offset + 4096))) {
                const error = record.error; record.pending = Buffer.alloc(0); this.#reportWriteError(error); return false;
            }
            offset += 4096;
        }
        record.pending = Buffer.from(data.subarray(offset));
        return true;
    }
    // 같은 기록 대여만 닫으며 다른 열린 파일은 건드리지 않는다.
    stopRecord(token) {
        const record = typeof token === 'string' ? this.#records.get(token) : null;
        if (!record) throw new Error('건설 기록 대여 번호 불일치');
        const { descriptor, pending } = record;let ok=this.#writeRecord(record, pending),error=ok?null:record.error;this.#records.delete(token);
        try { this.#io.closeSync(descriptor); } catch (failure) { error??=failure;ok=false; }
        if(error)this.#reportWriteError(error); // 파일과 대여를 닫은 뒤 진단해 콜백 재진입을 허용한다.
        return ok;
    }
    // 문서 교체·충돌·앱 종료에서 렌더러가 반납하지 못한 파일도 닫는다.
    dispose() {
        if (this.#disposing) return;
        this.#disposing = true;
        try {
            for (const token of [...this.#records.keys()]) if (this.#records.has(token)) this.stopRecord(token); // 같은 문서의 열린 기록만 모두 닫는다.
            if (this.#lease) this.release(this.#lease.token);
        } finally { this.#disposing = false; }
    }
}

// 고정 경로 읽기·쓰기와 불투명 대여만 최상위 신뢰 문서에 제공한다.
function makeBuildReplayHandler({ getFile, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length > 1) throw new Error('건설 기록 호출자/인수 거부');
            const request = args[0]; let value;
            if (args.length === 0) value = getFile().loadLatest();
            else if (request && typeof request === 'object' && request.op === 'openLatest' && Object.keys(request).length === 1) value = getFile().openLatest();
            else if (request && typeof request === 'object' && request.op === 'release' && Object.keys(request).length === 2 && typeof request.token === 'string') value = getFile().release(request.token);
            else if (request && typeof request === 'object' && request.op === 'startRecord' && Object.keys(request).length === 1) value = getFile().startRecord();
            else if (request && typeof request === 'object' && request.op === 'appendRecord' && Object.keys(request).length === 3 && typeof request.token === 'string' && request.bytes instanceof Uint8Array) value = getFile().appendRecord(request.token, request.bytes);
            else if (request && typeof request === 'object' && request.op === 'stopRecord' && Object.keys(request).length === 2 && typeof request.token === 'string') value = getFile().stopRecord(request.token);
            else throw new Error('건설 기록 호출자/인수 거부');
            event.returnValue = { ok: true, value };
        } catch (error) {
            try { onError?.(error); } catch { /* 로그 실패가 실제 파일 오류를 덮지 않는다. */ }
            event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
        }
    };
}
module.exports = { BuildReplayFile, makeBuildReplayHandler, windowsTextBytes };
