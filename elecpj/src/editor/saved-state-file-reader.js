// 같은 Client 파일명 고리와 고정 사용자 파일의 실제 읽기 lease를 Native reader의 장치에 연결한다.
import { currentAllocationBytes } from '../../../webpj/www/core/current-allocation-bytes.js';

// NUL 포함 UTF-8 경로 BYTE다. 원문 ANSI 대신 CPP의 Unicode 경로 호환 정책을 따른다.
function pathBytes(value) { return new TextEncoder().encode(value + '\0'); }
// 원문 FileSpec이 실제 open 전에 소비하는 Device 한 칸을 같은 고리에 쓴다. '/'로 시작하는 Linux·맥 절대 경로도 완성된 이름으로 본다.
function readDevice(fileNames, name) { const text = name.split('\0')[0], spec = /^\/|[\\:]/u.test(text) ? text : '.\\' + text; fileNames.device(spec.replace(/\//gu, '\\')); }

// scratch의 현재 할당 입력은 존재할 때만 빌린다. device는 Node가 없는 고정 API이며 파일명/쓰기 인수를 받지 않는다.
export function makeSavedStateFileReadHooks(scratch, fileNames, device, allocationBytes = currentAllocationBytes) {
    return {
        // 논리 이름 한 칸을 소비한 뒤 고정 장치가 정한 실제 사용자 경로를 NUL BYTE로 빌린다.
        path: () => { fileNames.format([{ kind: -2, text: '' }, { kind: -2, text: 'd' }, { kind: -3, text: '!state.dat' }]); return pathBytes(device.path()); },
        // 부재는 scratch를 건드리지 않으며 존재할 때만 현재 할당 입력을 요청한다.
        exists: () => { const exists = device.exists(); if (exists) allocationBytes(scratch); return exists; },
        // Native reader의24BYTE object/읽기 모드 계약 뒤 실제 현재 lease를 연다.
        open: (name, object, mode, create) => { if (object.length !== 24 || mode || create) throw new Error('저장 상태 파일의 실제 reader 열기 계약'); readDevice(fileNames, name); return device.open(); },
        // 요청한 같은 target에 응답한 부분만 쓰고 남은 BYTE는 보존한다.
        read: (token, target, offset) => { if (offset !== 0xffffffff) throw new Error('저장 상태 파일의 순차 읽기 계약'); const bytes = device.read(token, target.length); if (!(bytes instanceof Uint8Array) || bytes.length > target.length) throw new Error('저장 상태 파일의 부분 읽기 응답 계약'); target.set(bytes); return bytes.length; },
        // 같은 현재 토큰을 한 번 반납한다. 부모가 예외/정상 경로를 구별한다.
        close: (token) => device.close(token),
    };
}
