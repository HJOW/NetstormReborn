// 실제 현재 Fort 이름/고정 FileSpec/Config와 보호 namespace를 빌린다. Node/파일 API는 제공 장치 밖에 노출하지 않는다.
import { decodeEditorManagerName } from './new-fort-manager-devices.js';

// 원문 BaseFile의 좁은 ASCII 경로/이름 비교다. Unicode 이름의 대소문자를 임의 변환하지 않는다.
const lower = (value) => String(value).replace(/[A-Z]/gu, (letter) => letter.toLowerCase());
// C++ UTF-8 std::string의 BYTE를 공유 Template 이름에 전달하는 인코더다.
const encoder = new TextEncoder();
// 선택한 효과에서만 실제 장치 누락을 검사한다.
function need(effects, name, ...args) { if (typeof effects[name] !== 'function') throw new Error('Editor 파일의 현재 장치 미연결: ' + name); return effects[name](...args); }
// 원문 NormalizeGamePath: 한 번의 ./와 선행 / 제거, 역슬래시 치환·ASCII 접기다.
export function normalizeEditorGamePath(value) { let result = lower(value).replaceAll('\\', '/'); if (result.startsWith('./')) result = result.slice(2); return result.replace(/^\/+/u, ''); }
// Windows의 단일 선행 역슬래시는 게임 상대 경로다. 드라이브/UNC와 POSIX 실제 절대 경로를 구분한다.
function absolute(value, root) { const windows = /^[A-Za-z]:[\\/]|^\\\\/u.test(root); return windows ? /^[A-Za-z]:[\\/]|^\\\\[^\\/]+[\\/][^\\/]+/u.test(value) : value.startsWith('/'); }
// 검증된 작업 파일의 부모만 준비한다. 드라이브/루트 구분자는 보존한다.
function parentPath(value) { const at = Math.max(value.lastIndexOf('/'), value.lastIndexOf('\\')), parent = value.slice(0, at); return /^[A-Za-z]:$/u.test(parent) || !parent ? value.slice(0, at + 1) : parent; }
// Template 부모에 전달할 UTF-8 BYTE 문자열이다. 실제 파일 경로 문자열과 구별한다.
function rawPath(value) { return String.fromCharCode(...encoder.encode(value)); }

// 생성은 장기 장치 참조만 보관하고 파일/manager/디렉터리/이관 장부를 만들지 않는다.
export class EditorFortFileDevices {
    // 같은 사용자 작업본·읽기 전용 원본·Config와 현재 이름/키의 상위 효과다.
    #work; #source; #config; #effects;
    // 마지막 경로 조회의 세 scratch다. 현재 Fort 이름의 별도 소유자가 아니다.
    #configuredPath = ''; #namespacePath = ''; #workingPath = '';
    // 경로/Config 장치는 실제 같은 owner를 그대로 빌린다.
    constructor(work, source, config, effects) { this.#work = work; this.#source = source; this.#config = config; this.#effects = effects; }
    // 빈 이름 진단 뒤 현재 이름을 다시 읽고 선택된 같은 FileSpec과 실제 Config.PathSpec을 사용한다.
    currentPath() {
        const name = need(this.#effects, 'currentName'); if (!name || !name.charCodeAt(0)) need(this.#effects, 'assertion', 39);
        need(this.#effects, 'selectFileSpec'); const key = need(this.#effects, 'fileSpecKey'), current = need(this.#effects, 'currentName'); this.#configuredPath = this.#config.pathSpec(key, current);
        this.#namespacePath = absolute(this.#configuredPath, this.#work.root) ? this.#configuredPath : normalizeEditorGamePath(this.#configuredPath);
        this.#workingPath = this.#effects.resolve ? this.#effects.resolve(this.#configuredPath) : this.#work.resolvePath(this.#namespacePath); return this.#workingPath;
    }
    // 이관 장부가 있으면 그 정책을 쓰며 독립 호출만 기존 lazy 복사를 수행한다.
    prepareCurrent() {
        this.currentPath(); this.#work.ensureDirectory(parentPath(this.#workingPath));
        if (this.#effects.prepare) { this.#effects.prepare(this.#configuredPath); return this.#workingPath; }
        if (this.#work.existsReadable(this.#workingPath)) return this.#workingPath;
        const bytes = this.#source.tryRead(this.#namespacePath); if (bytes !== null) this.#work.prepare(this.#namespacePath, bytes); return this.#workingPath;
    }
    // 원문 fopen rb 결과5/0만 읽는다. 서명/manager는 조회하지 않는다.
    exists(file) { return this.#work.existsReadable(file); }
    // 현재 OS 권한과 Config readOnlyForts를 섞지 않고 실제 stat 실패 진단만 전달한다.
    readOnly(file) {
        if (!file || !file.charCodeAt(0)) { need(this.#effects, 'assertion', 0x480); throw new Error('편집 readonly의 빈 실제 경로'); }
        this.#work.resolvePath(file);
        try { return this.#work.readOnly(file); } catch (error) { if (error.code || error.message === '편집 파일이 없습니다.') need(this.#effects, 'assertion', 0x48e); throw error; }
    }
    // 준비된 작업본만 읽는다. 삭제한 작업본을 원본/아카이브로 되살리지 않는다.
    read(file) { return this.#work.tryRead(file) ?? new Uint8Array(0); }
    // 원문 Template의 BYTE 파일명과 실제 Unicode 경로 사이에서만 UTF-8을 변환한다.
    bindLoad(hooks) { return { ...hooks, read: (file) => this.read(decodeEditorManagerName(file)), readOnly: (file) => this.readOnly(decodeEditorManagerName(file)), sameName: (first, second) => lower(first).split('\0', 1)[0] === lower(second).split('\0', 1)[0] }; }
    // 실제 LoadFile 부모는 그대로 실행하며 Unicode 경로를 원문 BYTE 인자로만 변환한다. 작업본 준비는 별도 명시 단계다.
    loadFile(storage, slot, fort, file, hooks) { return storage.loadFile(slot, fort, rawPath(file), this.bindLoad(hooks)); }
}

// 원문 valid는 manager 첫 DWORD 비영만 검사한다. 알려지지 않은 토큰의 lookup/서명 검사는 후속 경계다.
export function existingEditorTemplateValid(storage, slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('Editor valid의 실제9슬롯범위'); const header = storage.headers(); return header[slot * 20] || header[slot * 20 + 1] || header[slot * 20 + 2] || header[slot * 20 + 3] ? 1 : 0; }
