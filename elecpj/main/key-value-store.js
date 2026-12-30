// 메인 프로세스 전용의 제한된 문자열 저장소다. 렌더러는 키 이름만 전달하고 파일 경로/Node API는 받지 않는다.
// 사용: new FileKeyValueStore(사용자루트).getItem/setItem/removeItem. cpppj options.cfg 호환은 별도 설정 어댑터가 맡는다.
'use strict';

// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 겹치지 않는 임시 이름을 만들 때 쓰는 UUID 함수이다.
const { randomUUID } = require('node:crypto');

// 저장 키는 웹 공개 저장 계약 세 개로 제한한다. 모드 원문의 JSON 이스케이프 여유까지 포함한 바이트 상한이다.
const KEY_LIMITS = Object.freeze({ 'netstorm.settings': 1024 * 1024, 'netstorm.lan': 4096, 'netstorm.progress': 1024 * 1024, 'netstorm.mods.v0': 32 * 1024 * 1024 });
// 파일 전체의 읽기/파싱 상한이다. 저장 키와 JSON 이스케이프 바깥의 무제한 입력은 허용하지 않는다.
const MAX_FILE_BYTES = 64 * 1024 * 1024;
// JSON 파일을 구별하는 형식과 버전이다. 다른 문서를 빈 저장소로 덮어쓰지 않는다.
const STORE_FORMAT = 'netstorm-electron-storage';
const STORE_VERSION = 1;

// 키/문자열 한도를 읽기와 쓰기 양쪽에서 동일하게 검사한다.
function validateEntry(key, value) {
    if (!Object.hasOwn(KEY_LIMITS, key)) throw new Error('허용하지 않은 저장 키입니다.');
    if (arguments.length > 1 && (typeof value !== 'string' || Buffer.byteLength(value, 'utf8') > KEY_LIMITS[key])) throw new Error('저장 값의 형식 또는 크기가 올바르지 않습니다.');
}

// 같은 디렉터리의 독립 임시 파일을 flush/close한 뒤에만 정상 파일로 게시한다.
// io 주입은 실제 디스크 경계의 실패 검사용이며 IPC에 노출하지 않는다.
class FileKeyValueStore {
    // 사용자 저장 폴더·고정 파일과 실제 파일 장치다. 임의 렌더러 경로는 보관하지 않는다.
    #directory; #file; #io;
    // root는 메인 프로세스가 확정한 사용자 데이터 루트다. 생성자는 파일을 쓰지 않는다.
    constructor(root, { io = fs } = {}) { this.#directory = path.resolve(root, 'Saves'); this.#file = path.join(this.#directory, 'electron-user-state.json'); this.#io = io; }
    // 손상·권한 실패를 파일 부재로 숨기지 않는다. 매 연산에 최신 파일을 읽어 다른 키의 변경도 보존한다.
    #read() {
        let status;
        try { status = this.#io.lstatSync(this.#file); } catch (error) { if (error.code === 'ENOENT') return {}; throw error; }
        if (!status.isFile() || status.isSymbolicLink() || status.size > MAX_FILE_BYTES) throw new Error('저장 파일 종류 또는 크기가 올바르지 않습니다.');
        const parsed = JSON.parse(this.#io.readFileSync(this.#file, 'utf8'));
        if (!parsed || parsed.format !== STORE_FORMAT || parsed.version !== STORE_VERSION || !parsed.values || typeof parsed.values !== 'object' || Array.isArray(parsed.values)) throw new Error('저장 파일 형식이 올바르지 않습니다.');
        // 파일에 있는 모든 키/값을 먼저 검증한다. 알 수 없는 키를 조용히 버리지 않는다.
        for (const [key, value] of Object.entries(parsed.values)) validateEntry(key, value);
        return parsed.values;
    }
    // 쓰기 실패 시 기존 정상 파일을 보존한다. 정리 대상은 이 연산이 독점 생성한 임시 파일 하나뿐이다.
    #write(values) {
        const text = JSON.stringify({ format: STORE_FORMAT, version: STORE_VERSION, values }) + '\n';
        if (Buffer.byteLength(text, 'utf8') > MAX_FILE_BYTES) throw new Error('저장 파일 크기 한도를 넘었습니다.');
        this.#io.mkdirSync(this.#directory, { recursive: true });
        const temporary = path.join(this.#directory, `.electron-state-${process.pid}-${randomUUID()}.tmp`);
        let descriptor = null, published = false;
        try {
            descriptor = this.#io.openSync(temporary, 'wx', 0o600);
            this.#io.writeFileSync(descriptor, text, 'utf8'); this.#io.fsyncSync(descriptor);
            this.#io.closeSync(descriptor); descriptor = null;
            this.#io.renameSync(temporary, this.#file); published = true;
        } finally {
            if (descriptor !== null) { try { this.#io.closeSync(descriptor); } catch { /* 원래 쓰기 실패를 보존한다. */ } }
            if (!published) { try { this.#io.unlinkSync(temporary); } catch { /* 생성 전 실패/정리 실패가 원래 오류를 가리지 않는다. */ } }
        }
    }
    // localStorage와 같은 누락=null 계약이다. 읽기 실패는 호출자에게 전달한다.
    getItem(key) { validateEntry(key); return this.#read()[key] ?? null; }
    // 같은 파일의 다른 두 키를 보존하며 문자열 하나를 교체한다.
    setItem(key, value) { validateEntry(key, value); const values = this.#read(); values[key] = value; this.#write(values); }
    // 해당 키만 지운다. 없는 키는 파일 생성 없이 정상 복귀한다.
    removeItem(key) { validateEntry(key); const values = this.#read(); if (Object.hasOwn(values, key)) { delete values[key]; this.#write(values); } }
}

module.exports = { FileKeyValueStore, KEY_LIMITS, MAX_FILE_BYTES };
