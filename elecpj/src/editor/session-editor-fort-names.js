// 실제 Client Fort 이름/Config와 같은 Session의 snapshot/Notify·보호 작업 경로를 기존 전체 이름 부모에 연결한다.
import { ClientFortGlobals } from '../../../webpj/www/core/client-fort-globals.js';
import { setCurrentFortName } from '../../../webpj/www/core/raw-fort-current-name.js';
import { compareDataManagerSectionNames } from '../../../webpj/www/core/raw-data-manager-selection.js';
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { encodeOriginalText, decodeWindows1252 } from '../../../webpj/www/assets/text-encoding.js';
import { normalizeEditorGamePath } from './editor-fort-file-devices.js';
import { snapshotSessionInstallingFort } from './session-installation-snapshot.js';

// 첫 NUL까지의 실제 좁은 BYTE 뷰다. 뒤의 미작성 내용은 해독하지 않는다.
function terminated(bytes) { const end = bytes.indexOf(0); if (end < 0) throw new RangeError('편집 이름 장치의 NUL 물리 범위'); return bytes.subarray(0, end); }
// 이미 원문 바이트를 담은 문자열을 같은 BYTE로만 바꾸며 Unicode를 재부호화하지 않는다.
function rawBytes(value) { return value instanceof Uint8Array ? value : Uint8Array.from(String(value) + '\0', (letter) => letter.charCodeAt(0)); }
// 현재 이식 범위의 원본 좁은 이름을 NUL 포함 입력으로 만든다. Unicode 작업 폴더는 아래 UTF-8 경로 장치와 구별한다.
function nameBytes(value) { const bytes = encodeOriginalText(value), output = new Uint8Array(bytes.length + 1); output.set(bytes); return output; }
// 경로는 표시 부호화와 구별한 UTF-8/NUL이며 실제 파일 장치에서만 해독한다.
function pathBytes(value) { return new TextEncoder().encode(value + '\0'); }
// NUL로 끝나는 UTF-8 경로 바이트를 문자열로 해독한다.
function pathText(value) { return new TextDecoder('utf-8', { fatal: true }).decode(terminated(value)); }
// checkpoint의 std::string_view 값은 NUL이 없는 명시 길이도 유효하다. Config에 넣기 전에만 표시 부호화를 푼다.
function configText(value) { const bytes = rawBytes(value), end = bytes.indexOf(0); return displayTextCodec.decode(end < 0 ? bytes : bytes.subarray(0, end)); }
// 원문 CRT의 ASCII 대소문자만 접는다. Unicode 대소문자를 새로 바꾸지 않는다.
function lower(value) { return value.replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }

// checkpoint 이전에는 manager 없는 이름 선택을, 정상 World 뒤에는 실제 전체 snapshot/파일 이름 변경을 허용한다.
export class SessionEditorFortNames {
    // 같은 실제 소유자와 외곽 수명·파일 경계이며 별도 현재 이름/manager를 소유하지 않는다.
    #owner; #names; #data; #checkpoint; #files; #effects; #session;
    // title/진단은 호스트 장치이며 이름/저장 계산은 이 같은 실제 owner로 고정한다.
    constructor(owner, names, data, checkpoint, files, effects) {
        if (!(names instanceof ClientFortGlobals) || !checkpoint.owns(owner) || owner.headers !== owner.templateStorage.headers() || typeof effects?.refreshTitle !== 'function') throw new Error('편집 이름의 같은 실제 Client/Template/Session 계약');
        this.#owner = owner; this.#names = names; this.#data = data; this.#checkpoint = checkpoint; this.#files = files; this.#effects = { ...effects }; this.#session = owner.gameplayGlobals.requireSession(); this.#live();
    }
    // 다음 세대의 같은 Client 전역이나 반납된 Session에 쓰지 않는다.
    #live() { const owner = this.#owner; if (owner.gameplayGlobals.requireSession() !== this.#session || this.#session.world() !== owner.world) throw new Error('편집 이름의 같은 실제 Session 수명 계약'); }
    // 같은9개 Template의 지정20BYTE 헤더만 빌린다.
    #header(slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('편집 이름의 Template9 범위'); return this.#owner.templateStorage.headers().subarray(slot * 20, (slot + 1) * 20); }
    // 실제 현재 owner를 각 snapshot 요청 시 다시 읽고 정상 설치 범위 또는 공개 부모를 사용한다.
    #snapshot() { this.#live(); const owner = this.#owner, slot = owner.playerState.templateOwner; if (owner.loaded) owner.snapshotFort(slot); else { if (!this.#checkpoint.state.ready) throw new Error('편집 이름 snapshot의 정상 checkpoint 계약'); snapshotSessionInstallingFort(owner, this.#checkpoint.world.state, slot); } }
    // 원본 좁은 이름을 같은 현재 버퍼에 쓰는 전체 부모에 전달한다.
    set(value) { this.setBytes(nameBytes(value)); }
    // 이미 원문 부호화된 같은 이름 주소와 선택 scratch를 사용한다. snapshot·Notify·삭제는 원문 부모 순서다.
    setBytes(value, scratch = new Uint8Array(256)) {
        this.#live(); const owner = this.#owner, names = this.#names, data = this.#data, files = this.#files;
        const globals = { owner: () => owner.playerState.templateOwner, fort: () => Number(owner.core.ownerMode.fort), editor: () => owner.globals.editor, mission: () => Number(owner.core.bridgeState.mission), get dirty() { return names.catalogDirty().value; }, set dirty(value) { names.catalogDirty().value = value; } };
        const hooks = { ...this.#effects, header: (slot) => this.#header(slot), managerName: (token) => owner.templateStorage.managerBytes(token).subarray(12, 268), currentName: () => names.currentBytes(), selectFileSpec: () => names.selectFileSpec(),
            pathSpec: (name) => { const configured = data.pathSpec(names.selectedFileSpec(), decodeWindows1252(terminated(name))), absolute = /^[A-Za-z]:[\\/]|^\\\\|^\//u.test(configured), selected = this.#effects.resolve ? this.#effects.resolve(configured) : absolute ? configured : normalizeEditorGamePath(configured); return pathBytes(files.resolvePath(selected)); },
            samePath: (first, second) => lower(pathText(first)) === lower(pathText(second)), deleteRequest: (path) => files.remove(pathText(path)), config: (key, bytes) => data.set(key, displayTextCodec.decode(terminated(bytes))),
            snapshot: () => this.#snapshot(), notify: (slot) => { this.#live(); owner.templateState.changed(slot); }, state: (slot) => owner.templateState.get(slot) };
        setCurrentFortName(value, scratch, globals, hooks);
    }
    // CPP UberEditor의 이름/기본 이름/종류/Guide 해제를 같은 실제 장치에 조립한다. Mission 요청은 상위 State 장치가 제공한다.
    checkpointEffects(catalog, guide) {
        const names = this.#names, data = this.#data;
        return { currentName: () => names.current(), pendingName: () => names.pending(), compare: compareDataManagerSectionNames,
            setName: (value) => this.setBytes(rawBytes(value)), defaultName: () => this.set(data.pathSpec('newFort')), missionName: (value) => catalog.kind(decodeWindows1252(terminated(rawBytes(value)))),
            closeGuide: () => guide.close(), setConfig: (key, value) => data.set(key, configText(value)) };
    }
    // 손상 파일 분기의 Config.PathSpec 뒤 현재 이름과 비교하는 실제 CRT ASCII 관문이다.
    isDefaultName() { const configured = this.#data.pathSpec('newFort'), current = this.#names.current(); return lower(current) === lower(configured) ? 1 : 0; }
}
