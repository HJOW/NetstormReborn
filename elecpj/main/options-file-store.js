// native options.cfg에 설정/Done*를 저장하고 모드 패키지는 기존 제한된 JSON 저장소에 둔다.
// 사용: new OptionsFileStore(확정한 사용자루트). 렌더러는 기존 세 문자열 키만 쓰며 파일 경로를 지정하지 않는다.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { randomUUID } = require('node:crypto');
const { FileKeyValueStore, KEY_LIMITS } = require('./key-value-store.js');

// 정상 cfg의 상한이다. 원래 설정/진행보다 넉넉하지만 무제한 파일 읽기를 허용하지 않는다.
const MAX_OPTIONS_BYTES = 4 * 1024 * 1024;

// 키와 값의 종류/크기를 디스크 접근 전에 검사한다. 임의 경로·이름은 IPC에서 받지 않는다.
function validate(key, value) {
    if (!Object.hasOwn(KEY_LIMITS, key)) throw new Error('허용하지 않은 저장 키입니다.');
    if (arguments.length > 1 && (typeof value !== 'string' || Buffer.byteLength(value, 'utf8') > KEY_LIMITS[key])) throw new Error('저장 값의 형식 또는 크기가 올바르지 않습니다.');
}

// 매 연산에 최신 cfg를 읽어 C++가 쓴 미지 옵션과 다른 저장 그룹을 보존한다.
class OptionsFileStore {
    // 사용자 cfg 고정 경로, 모드/옛 JSON 저장소, 순수 변환기와 실제 파일 장치다.
    #file; #legacy; #codec; #io;
    // codec/io 주입은 독립 검사용이다. 제품은 빌드한 공유 Config 변환기와 Node fs를 쓴다.
    constructor(root, { codec = null, io = fs } = {}) {
        this.#file = path.resolve(root, 'Saves', 'options.cfg');
        this.#legacy = new FileKeyValueStore(root, { io }); this.#io = io;
        this.#codec = codec || require('../app/dist/options-host.cjs');
    }
    // 실제 부재만 null이며 손상된 파일 종류·권한·크기 오류는 호출자에게 전달한다.
    #readFile() {
        let status;
        try { status = this.#io.lstatSync(this.#file); } catch (error) { if (error.code === 'ENOENT') return null; throw error; }
        if (!status.isFile() || status.isSymbolicLink() || status.size > MAX_OPTIONS_BYTES) throw new Error('설정 파일 종류 또는 크기가 올바르지 않습니다.');
        return this.#io.readFileSync(this.#file);
    }
    // 중간 JSON은 cfg가 없는 최초 이행에만 사용한다. 정상 cfg가 있으면 C++ 저장값이 우선이다.
    #read() {
        let bytes = this.#readFile();
        if (bytes !== null) return bytes;
        const settings = this.#legacy.getItem('netstorm.settings'), progress = this.#legacy.getItem('netstorm.progress');
        if (settings === null && progress === null) return null;
        if (settings !== null) bytes = this.#codec.writeOptions(bytes, 'netstorm.settings', settings);
        if (progress !== null) bytes = this.#codec.writeOptions(bytes, 'netstorm.progress', progress);
        this.#write(bytes);
        // 옛 JSON은 복구 자료로 남긴다. 이후 cfg 부재를 만들지 않아 초기화 때 재이행되지 않게 한다.
        return bytes;
    }
    // 동일 폴더의 배타 임시 파일을 fsync/close 뒤 교체한다. 실패 시 원래 파일을 지우지 않는다.
    #write(bytes) {
        if (bytes.byteLength > MAX_OPTIONS_BYTES) throw new Error('설정 파일 크기 한도를 넘었습니다.');
        const directory = path.dirname(this.#file);
        this.#io.mkdirSync(directory, { recursive: true });
        const temporary = path.join(directory, `.options-${process.pid}-${randomUUID()}.tmp`);
        let descriptor = null, published = false;
        try {
            descriptor = this.#io.openSync(temporary, 'wx', 0o600);
            this.#io.writeFileSync(descriptor, bytes); this.#io.fsyncSync(descriptor);
            this.#io.closeSync(descriptor); descriptor = null;
            this.#io.renameSync(temporary, this.#file); published = true;
        } finally {
            if (descriptor !== null) { try { this.#io.closeSync(descriptor); } catch { /* 원래 실패를 유지한다. */ } }
            if (!published) { try { this.#io.unlinkSync(temporary); } catch { /* 이번 임시 파일만 정리한다. */ } }
        }
    }
    // 설정·진행은 native에서 읽고 모드는 격리된 JSON에서 읽는다.
    getItem(key) {
        validate(key);
        if (key === 'netstorm.mods.v0') return this.#legacy.getItem(key);
        const bytes = this.#read();
        return bytes === null ? null : this.#codec.readOptions(bytes, key);
    }
    // 공유 저장 계약의 동기 완료를 유지한다. JSON 검증 실패 때 기존 cfg는 그대로다.
    setItem(key, value) {
        validate(key, value);
        if (key === 'netstorm.mods.v0') { this.#legacy.setItem(key, value); return; }
        const bytes = this.#codec.writeOptions(this.#read(), key, value); this.#write(bytes);
    }
    // 그룹만 제거하고 빈 cfg도 남긴다. 옛 설치/중간 JSON의 자동 재이행을 막는 초기화 표지다.
    removeItem(key) {
        validate(key);
        if (key === 'netstorm.mods.v0') { this.#legacy.removeItem(key); return; }
        this.#write(this.#codec.writeOptions(this.#read(), key, null));
    }
}

module.exports = { OptionsFileStore, MAX_OPTIONS_BYTES };
