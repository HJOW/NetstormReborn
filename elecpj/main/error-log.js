// C++ ErrorLog와 같은 지연 파일 생성·최근 활동 기록을 가진 메인 프로세스 공통 로그다.
// 사용: new ErrorLog({root}).note(...)/record(...). WARNING 이상에서 logs/yyyyMMddHHmmss.log를 만들고 동기 반영한다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');

// 오류 직전의 메모리 활동과 직렬화 크기를 제한한다. 원인/스택은 일반 문자열보다 넉넉히 보존한다.
const RING_LIMIT = 1024;
const STRING_LIMIT = 8192;
const STACK_LIMIT = 32768;
const LOG_LEVELS = new Set(['info', 'warning', 'error', 'fatal']);

// 지역 시각의 14자리 파일명이다. 프로세스가 같은 초에 기록하면 기존 파일에 추가한다.
function logFileName(date) {
    const pad = (value, width = 2) => String(value).padStart(width, '0');
    return pad(date.getFullYear(), 4) + [date.getMonth() + 1, date.getDate(), date.getHours(), date.getMinutes(), date.getSeconds()].map((value) => pad(value)).join('') + '.log';
}

// 진단 자체의 getter/문자열 변환 실패가 원래 예외를 가리지 않게 한다.
function safeText(value, limit = STRING_LIMIT) {
    try { const text = String(value); return text.length <= limit ? text : text.slice(0, limit) + '…[생략]'; }
    catch { return '[문자열 변환 실패]'; }
}

// 순환·깊이·배열/멤버 수와 getter를 제한하면서 Error의 이름/원인/스택을 보존한다.
function logValue(value, depth = 0, seen = new WeakSet()) {
    if (value === null || value === undefined || typeof value === 'boolean') return value;
    if (typeof value === 'number') return Number.isFinite(value) ? value : String(value);
    if (typeof value !== 'object') return safeText(value);
    if (depth > 6) return '[깊이 한도]';
    if (seen.has(value)) return '[순환 참조]';
    seen.add(value);
    try {
        if (value instanceof Error) {
            const result = {};
            // Error의 비열거 스택/원인도 명시 기록한다. 특수 getter 실패는 해당 필드에만 남긴다.
            for (const name of ['name', 'message', 'stack', 'code', 'cause']) {
                try { if (value[name] !== undefined) result[name] = name === 'stack' ? safeText(value[name], STACK_LIMIT) : logValue(value[name], depth + 1, seen); }
                catch { result[name] = '[오류 필드 조회 실패]'; }
            }
            return result;
        }
        if (ArrayBuffer.isView(value)) return { type: value.constructor.name, bytes: value.byteLength };
        if (Array.isArray(value)) return value.slice(0, 64).map((item) => logValue(item, depth + 1, seen));
        const result = {};
        // 임의 getter는 실행하지 않고 값형 필드만 기록한다.
        for (const name of Object.keys(value).slice(0, 64)) {
            const descriptor = Object.getOwnPropertyDescriptor(value, name);
            Object.defineProperty(result, name, { value: descriptor && Object.hasOwn(descriptor, 'value') ? logValue(descriptor.value, depth + 1, seen) : '[접근자]', enumerable: true });
        }
        return result;
    } catch (error) { return '[진단 값 조회 실패: ' + safeText(error?.message) + ']'; }
}

// 경로는 메인이 결정한 사용자 루트에 고정되며 렌더러 로그가 파일명을 선택할 수 없다.
class ErrorLog {
    // 확정 디렉터리·시계·장치와 정상 활동의 제한된 버퍼다.
    #directory; #clock; #io; #metadata; #ring = []; #file = null; #onFailure; #failureReported = false;
    // 구성만으로 파일/폴더를 만들지 않는다. metadata는 제품·실행 환경의 값형 정보다.
    constructor({ root, version = '11.01', metadata = {}, clock = () => new Date(), io = fs, onFailure = (error) => process.stderr.write('[elecpj] 로그 저장 실패: ' + safeText(error) + '\n') }) {
        this.#directory = path.resolve(root, 'logs'); this.#clock = clock; this.#io = io;
        this.#metadata = { productVersion: version, pid: process.pid, ...logValue(metadata) }; this.#onFailure = onFailure;
    }
    // 아직 오류가 없으면 null이다. 반환 경로는 진단/검사 용도이며 renderer API로 넘기지 않는다.
    get currentFile() { return this.#file; }
    // 최근 활동 버퍼의 실제 크기다.
    get bufferedLineCount() { return this.#ring.length; }
    // 정상 활동은 메모리만 사용한다. 이미 오류 파일을 만들었으면 이후 활동도 이어 쓴다.
    note(scope, message, context = null) { return this.record('info', scope, message, { context }); }
    // 오류/스택/원인/문맥을 한 기록으로 동기 반영한다. 로그 장치 실패는 한 번 보고하고 원래 실행을 가리지 않는다.
    record(level, scope, message, { error = null, context = null } = {}) {
        if (!LOG_LEVELS.has(level)) throw new TypeError('로그 심각도가 올바르지 않습니다.');
        const date = this.#clock();
        const details = JSON.stringify({ error: error === null ? undefined : logValue(error), context: context === null ? undefined : logValue(context) });
        const line = '[' + date.toISOString() + '] [' + level.toUpperCase() + '] [' + safeText(scope, 128).replaceAll('\n', '_') + '] ' + safeText(message).replaceAll('\n', '\n    ') + (details === '{}' ? '' : '\n    ' + details);
        this.#ring.push(line); if (this.#ring.length > RING_LIMIT) this.#ring.shift();
        if (level === 'info' && this.#file === null) return true;
        // 첫 게시가 실패하면 다음 시도도 머리말/직전 활동을 포함해 다시 연다.
        const previousFile = this.#file;
        try {
            const first = this.#file === null;
            if (first) this.#open(date);
            this.#append(first ? '==== NetStorm 오류 로그 ====\n' + JSON.stringify(this.#metadata) + '\n---- 이전 활동/발생 오류 ----\n' + this.#ring.join('\n') + '\n---- 이후 기록 ----\n' : line + '\n');
            return true;
        } catch (failure) {
            this.#file = previousFile;
            if (!this.#failureReported) { this.#failureReported = true; try { this.#onFailure(failure); } catch { /* 로그 실패 처리기의 추가 예외도 원래 오류를 가리지 않는다. */ } }
            return false;
        }
    }
    // 일반 디렉터리/파일만 허용하고 같은 초의 기존 파일을 절삭하지 않는다.
    #open(date) {
        this.#io.mkdirSync(this.#directory, { recursive: true });
        const directory = this.#io.lstatSync(this.#directory);
        if (!directory.isDirectory() || directory.isSymbolicLink()) throw new Error('로그 디렉터리 종류가 올바르지 않습니다.');
        const file = path.join(this.#directory, logFileName(date));
        try { const status = this.#io.lstatSync(file); if (!status.isFile() || status.isSymbolicLink()) throw new Error('로그 파일 종류가 올바르지 않습니다.'); }
        catch (error) { if (error.code !== 'ENOENT') throw error; }
        this.#file = file;
    }
    // 닫힌 핸들까지 동기 반영해 정상적인 프로세스 종료 직전의 기록도 디스크에 남긴다.
    #append(text) {
        const descriptor = this.#io.openSync(this.#file, 'a', 0o600);
        try { const bom = this.#io.fstatSync(descriptor).size === 0 ? '\uFEFF' : ''; this.#io.writeFileSync(descriptor, bom + text, 'utf8'); this.#io.fsyncSync(descriptor); }
        finally { this.#io.closeSync(descriptor); }
    }
}

module.exports = { ErrorLog, logFileName, logValue };
