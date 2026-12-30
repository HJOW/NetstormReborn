// 같은 실제 manager의35개 섹션 직렬화와 원문 파일 저장 부모·보호 writer를 연결한다.
import { saveDataManagerFile } from './raw-data-manager-file-save.js';
import { templateDataManagerFileName } from '../../../webpj/www/core/raw-template-load.js';
import { decodeEditorManagerName } from './new-fort-manager-devices.js';

// 이번 호출의 로컬 MarkStream에서만 쓰는 이미지 토큰이다. 호스트 포인터가 아니며 중첩 호출도 서로 독립이다.
const IMAGE_TOKEN = 1;
// 물리 header/MarkStream의 정확한 DWORD만 읽고 쓴다.
const read = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 지정 위치의 DWORD를 리틀 엔디언으로 쓰는 함수이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 선택된 파일 장치만 실제 저장 관문 뒤 요구한다.
function need(file, name, ...args) { if (typeof file?.[name] !== 'function') throw new Error('Template 실제 파일 장치 미연결: ' + name); return file[name](...args); }

// 현재 slot의 manager를 한 번 고정하고 실제 이미지/상태/같은 보호 파일 장치로 저장한다. 월드 snapshot은 상위가 먼저 수행한다.
export function saveTemplateFile(storage, slot, state, imageHooks, file) {
    if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('Template 파일 저장의 실제9슬롯 범위');
    const token = read(storage.headers(), slot * 20); if (!token) throw new Error('Template 파일 저장의 현재 manager 누락');
    const manager = storage.managerBytes(token); let image = null; // 헤더가 바뀌어도 같은 manager/호출별 이미지 수명을 유지한다.
    saveDataManagerFile(manager, state, {
        image: (source, stream) => {
            if (source !== manager) throw new Error('Template 저장의 실제 manager 불일치');
            image = storage.saveManagerImage(token, imageHooks); put(stream, 0, IMAGE_TOKEN); put(stream, 4, 0); put(stream, 8, image.end); put(stream, 12, image.storage.length);
        },
        fileName: (source) => decodeEditorManagerName(templateDataManagerFileName(source)),
        permissions: (name, mode) => need(file, 'permissions', name, mode),
        write: (name, pointer, length) => { if (pointer !== IMAGE_TOKEN || !image || length > image.storage.length) throw new RangeError('Template 파일 저장의 실제 이미지 포인터/길이 범위'); need(file, 'write', name, image.storage.subarray(0, length)); },
        release: (pointer) => { if (pointer !== IMAGE_TOKEN || !image) throw new Error('Template 저장 이미지 할당 반납 불일치'); image.storage = new Uint8Array(0); image = null; },
    });
}
