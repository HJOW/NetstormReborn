// 원본 NewFort manager 부모를 같은 실제 Template 저장소와 보호된 EditorFiles namespace에 연결한다.
import { createNewFortManager } from './raw-new-fort.js';
import { templateDataManagerFileName } from '../../../webpj/www/core/raw-template-load.js';

// C++ std::string의 UTF-8 경로 BYTE와 공유 Template의1문자1BYTE 문자열 사이 변환 장치다.
const encoder = new TextEncoder(), decoder = new TextDecoder('utf-8', { fatal: true });

// 원본 manager의 고정 BYTE 이름만 실제 파일 경로의 Unicode 문자열로 푼다. 일반 UI 문자열에 쓰지 않는다.
export function decodeEditorManagerName(raw) { return decoder.decode(raw instanceof Uint8Array ? raw : Uint8Array.from(String(raw), (letter) => letter.charCodeAt(0))); }

// 사용자 루트의 한글/공백 경로는 UTF-8 BYTE로 보존하며 원문256BYTE manager 필드 계약은 공유 ctor가 검사한다.
function managerName(name) { return String.fromCharCode(...encoder.encode(name)); }

// 파일/manager를 미리 Clear하지 않는다. 원문 진단/두 헤더 쓰기/존재 조회 뒤 실제 선택 장치가 실행된다.
export function createNewEditorFortManager(storage, files, slot, fileName, argument, diagnostics = {}) {
    if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('NewFort의 실제 Template9 슬롯 범위');
    const lifetime = storage.managerLifetime();
    createNewFortManager(storage.headers().subarray(slot * 20, (slot + 1) * 20), fileName, argument, {
        assertion: diagnostics.templateAssertion,
        exists: (name) => files.existsReadable(name),
        allocate: (bytes) => storage.allocateEmptyManager(bytes),
        construct: (token, name) => storage.constructEmptyManager(token, managerName(name)),
        fileName: (token) => decodeEditorManagerName(templateDataManagerFileName(storage.managerBytes(token))),
        erase: (name) => files.remove(files.resolvePath(name)),
        destroy: lifetime.destroy, release: lifetime.release,
        initialize: (token) => storage.initializeEmptyManager(token, diagnostics.initializeAssertion),
    });
}
