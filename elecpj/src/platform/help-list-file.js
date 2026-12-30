// 원본 지역 BaseFile의 생성/열기/쓰기/닫기/소멸 수명을 고정 preload 파일에 연결한다.

// 한 IPC의 상한이며 경로·파일명은 메인 프로세스만 알고 있다.
const WRITE_CHUNK_BYTES = 65536;

// 조각 목록 파일을 쓰는 지역 writer를 만든다.
export function createHelpListWriter(host) {
    const device = host?.pieceList;
    if (!device || !['open', 'write', 'close'].every(name => typeof device[name] === 'function')) throw new TypeError('조각 목록의 실제 파일 호스트 필요');
    let token = null, destroyed = false; // 생성 자체는 FILE을 열지 않고 지역 소멸 뒤 재사용을 금지한다.
    // 선택된 현재 FILE만 요구하며 닫힌 파일을 다시 만들지 않는다.
    const current = () => { if (destroyed || token === null) throw new Error('조각 목록 파일이 열려 있지 않습니다'); return token; };
    return {
        // 원문 Open의 고정 이름/모드1/create1은 메인 장치에 고정되어 있다.
        open() { if (destroyed || token !== null) throw new Error('조각 목록 파일 열기 수명 오류'); token = device.open(); },
        // Unicode 도움말은 UTF-8로 저장하며 원문의 쓰기 호출 사이에 출력 버퍼를 숨기지 않는다.
        write(text) {
            const active = current(); if (typeof text !== 'string') throw new TypeError('조각 목록 원문 문자열 필요');
            const bytes = new TextEncoder().encode(text);
            for (let offset = 0; offset < bytes.length; offset += WRITE_CHUNK_BYTES) device.write(active, bytes.subarray(offset, offset + WRITE_CHUNK_BYTES)); // 긴 한 호출도 순서대로 한정된 바이트만 전달한다.
        },
        // Close는 명시 한 번이고 지역 소멸은 닫힌 FILE을 중복 반납하지 않는다.
        close() { const active = current(); token = null; device.close(active); },
        // 실패 전의 실제 파일 접두는 유지하며 현재 FILE만 반납한다.
        dispose() { if (destroyed) return; const active = token; token = null; destroyed = true; if (active !== null) device.close(active); },
    };
}
