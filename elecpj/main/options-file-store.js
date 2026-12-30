// native options.cfg에 설정/Done*를 저장하고 모드 패키지는 기존 제한된 JSON 저장소에 둔다.
// 사용: new OptionsFileStore(확정한 사용자루트). 렌더러는 기존 세 문자열 키만 쓰며 파일 경로를 지정하지 않는다.
'use strict';
// 기록 파일을 읽고 쓰는 Node 파일 시스템 모듈이다.
const fs = require('node:fs');
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 겹치지 않는 임시 이름을 만들 때 쓰는 UUID 함수이다.
const { randomUUID } = require('node:crypto');
// 크기 상한이 있는 JSON 키-값 저장소와 그 키 제한이다.
const { FileKeyValueStore, KEY_LIMITS } = require('./key-value-store.js');

// 정상 cfg의 상한이다. 원래 설정/진행보다 넉넉하지만 무제한 파일 읽기를 허용하지 않는다.
const MAX_OPTIONS_BYTES = 4 * 1024 * 1024;
// 확인된 전체 초기화가 삭제하는 사용자 Saves의 고정 파일이다. 커스텀 맵/캡처/로그는 포함하지 않는다.
const RESET_FILES = Object.freeze(['electron-user-state.json', '!state.dat', 'fullscreenStateFile.dat', '!rootservers.dat', '!state.dat.lan', '!state.dat.lan.next', '!state.dat.lan.prev']);

// 키와 값의 종류/크기를 디스크 접근 전에 검사한다. 임의 경로·이름은 IPC에서 받지 않는다.
function validate(key, value) {
    if (!Object.hasOwn(KEY_LIMITS, key)) throw new Error('허용하지 않은 저장 키입니다.');
    if (arguments.length > 1 && (typeof value !== 'string' || Buffer.byteLength(value, 'utf8') > KEY_LIMITS[key])) throw new Error('저장 값의 형식 또는 크기가 올바르지 않습니다.');
}

// 매 연산에 최신 cfg를 읽어 C++가 쓴 미지 옵션과 다른 저장 그룹을 보존한다.
class OptionsFileStore {
    // 사용자 cfg 고정 경로, 모드/옛 JSON 저장소, 순수 변환기와 실제 파일 장치다.
    #file; #legacy; #codec; #io; #deleteCheckpoint; // 전체 초기화의 Native/기록 거래만 좁게 대여한다.
    // 전체 초기화 성공 뒤 늦은 모드/설정 저장이 예전 값을 되살리지 못하게 하는 프로세스 수명 가드다.
    #reset = false;
    // 같은 사용자 파일 제공자가 전체 초기화 뒤 늦은 저장을 차단할 때 현재 결과만 조회한다.
    isReset() { return this.#reset; }
    // codec/io 주입은 독립 검사용이다. 제품은 빌드한 공유 Config 변환기와 Node fs를 쓴다.
    constructor(root, { codec = null, io = fs, deleteCheckpoint = null } = {}) {
        if (deleteCheckpoint !== null && typeof deleteCheckpoint !== 'function') throw new TypeError('초기화 복구 거래 계약 위반');
        this.#deleteCheckpoint = deleteCheckpoint;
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
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        validate(key, value);
        if (key === 'netstorm.mods.v0') { this.#legacy.setItem(key, value); return; }
        const bytes = this.#codec.writeOptions(this.#read(), key, value); this.#write(bytes);
    }
    // 그룹만 제거하고 빈 cfg도 남긴다. 옛 설치/중간 JSON의 자동 재이행을 막는 초기화 표지다.
    removeItem(key) {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        validate(key);
        if (key === 'netstorm.mods.v0') { this.#legacy.removeItem(key); return; }
        this.#write(this.#codec.writeOptions(this.#read(), key, null));
    }
    // native 표시 설정은 별도 API로 읽는다. 큰 해상도는 명시 허용할 때만 보존한다.
    getDisplay(upscale = false) { if (typeof upscale !== 'boolean') throw new TypeError('업스케일 해상도 허용은 불리언이어야 합니다.'); return this.#codec.readDisplayOptions(this.#read(), upscale); }
    // 확대 선택은 다른 설정과 같은 파일에 별도 제한 연산으로 보관한다.
    getUpscale() { return this.#codec.readUpscaleOption(this.#read()); }
    // 검증·임시 파일·원자 게시와 초기화 가드는 다른 설정과 공유한다.
    setUpscale(enabled) {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        this.#write(this.#codec.writeUpscaleOption(this.#read(), enabled));
    }
    // 8차 안티앨리어싱 선택은 cpppj와 같은 antiAliasing 키를 제한 연산으로 보관한다(E2759).
    getAntiAlias() { return this.#codec.readAntiAliasOption(this.#read()); }
    // 초기화 가드와 원자 게시는 확대 선택과 같다.
    setAntiAlias(enabled) {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        this.#write(this.#codec.writeAntiAliasOption(this.#read(), enabled));
    }
    // 18차 향상된 에셋 사용 여부는 dotnetpj와 같은 enhancedAssets 키를 제한 연산으로 보관한다(E3015).
    getEnhanced() { return this.#codec.readEnhancedOption(this.#read()); }
    // 초기화 가드와 원자 게시는 확대 선택과 같다.
    setEnhanced(enabled) {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        this.#write(this.#codec.writeEnhancedOption(this.#read(), enabled));
    }
    // 첫 실행 인트로를 봤는지 cpppj와 같은 intro 키로 읽는다(E3035).
    getIntroSeen() { return this.#codec.readIntroOption(this.#read()); }
    // 봤다는 표시만 저장한다. 초기화 가드와 원자 게시는 다른 설정과 같다.
    setIntroSeen() {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        this.#write(this.#codec.writeIntroOption(this.#read()));
    }
    // 해상도·웹 설정과 별개로 C++ 호환 화면 모드를 읽고 확인된 모드만 원자 저장한다.
    getScreenMode() { return this.#codec.readScreenModeOptions(this.#read()); }
    // 미리보기는 이 메서드를 호출하지 않으므로 비정상 종료 뒤에도 마지막 확인 모드로 시작한다.
    setScreenMode(flags) {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        this.#write(this.#codec.writeScreenModeOptions(this.#read(), flags));
    }
    // 실제 창을 변경하기 전에 파일 변환기와 같은 목록으로 검사한다.
    supportsDisplay(width, height, upscale = false) { if (typeof upscale !== 'boolean') throw new TypeError('업스케일 해상도 허용은 불리언이어야 합니다.'); return this.#codec.supportedResolution(width, height, upscale); }
    // 두 축과 필요한 확대 선택을 함께 검증/원자 게시한다. 전체 초기화 뒤의 늦은 쓰기도 거부한다.
    setDisplay(width, height, upscale = false) {
        if (this.#reset) throw new Error('전체 초기화 뒤에는 저장할 수 없습니다.');
        if (!this.supportsDisplay(width, height, upscale)) throw new RangeError('지원하지 않는 화면 해상도입니다.');
        this.#write(this.#codec.writeDisplayOptions(this.#read(), width, height, upscale));
    }
    // 모든 경로 종류를 먼저 확인한 뒤 빈 cfg 표지와 명시 파일만 초기화한다. 성공 뒤 이 인스턴스의 쓰기를 닫는다.
    resetAll() {
        if (this.#reset) return;
        const directory = path.dirname(this.#file), root = path.dirname(directory);
        const files = [this.#file, ...RESET_FILES.map((name) => path.join(directory, name))];
        // 링크/폴더를 따라 지우지 않으며 어느 경로가 잘못됐어도 쓰기 전에 실패한다.
        for (const [file, isDirectory] of [[root, true], [directory, true], ...files.map((file) => [file, false])]) {
            let status;
            try { status = this.#io.lstatSync(file); } catch (error) { if (error.code === 'ENOENT') continue; throw error; }
            if (status.isSymbolicLink() || (isDirectory ? !status.isDirectory() : !status.isFile())) throw new Error('초기화 경로 종류가 올바르지 않습니다: ' + file);
        }
        // C++가 현재 복구 저장을 소유한 동안에는 그 체크포인트를 지우지 않는다.
        try { this.#io.lstatSync(path.join(directory, '!state.dat.lan.lock')); throw new Error('다른 프로세스가 복구 저장 파일을 사용하고 있습니다.'); }
        catch (error) { if (error.code !== 'ENOENT') throw error; }
        this.#io.mkdirSync(directory, { recursive: true }); // C++처럼 새 사용자 홈도 먼저 부모를 만든 뒤 거래 잠금을 잡는다.
        const transaction = this.#deleteCheckpoint ?? require('../app/dist/recovery-host.cjs').deleteLanRecoveryCheckpoint;
        this.#reset = true;
        try {
            transaction(path.join(directory, '!state.dat'), () => {
                this.#write(Buffer.alloc(0));
                // 파일 부재는 정상이며 나머지 삭제 실패는 성공으로 숨기지 않는다. 전체 변경 동안 같은 거래 잠금을 유지한다.
                for (const file of files.slice(1)) { try { this.#io.unlinkSync(file); } catch (error) { if (error.code !== 'ENOENT') throw error; } }
                return 0;
            });
        } catch (error) { this.#reset = false; throw error; }
    }
}

module.exports = { OptionsFileStore, MAX_OPTIONS_BYTES };
