// Native 저장 상태 reader를 실제 Client의 장기 State/Player/Core/이름·고정 사용자 파일에 연결한다.
import { initializePlayerCore } from '../../../webpj/www/core/raw-player-core-records.js';
import { readSavedState } from './saved-state-read.js';
import { makeSavedStateFileReadHooks } from './saved-state-file-reader.js';
import { setPendingFortName } from './fort-selection.js';

// 전체 길이 관문 뒤 선택한 비정렬 Native DWORD만 읽는다.
function imageDword(bytes, offset) { return new DataView(bytes.buffer, bytes.byteOffset, bytes.length).getUint32(offset, true); }
// 검증된 이미지 공개 경계는 실제 경로 고리/전역을 쓰기 전에 Native976BYTE 구조를 검사한다.
function validateImage(image) {
    if (!(image instanceof Uint8Array) || image.length !== 976) throw new TypeError('저장 상태 이미지는 정확976BYTE여야 합니다');
    const owner = imageDword(image, 260); if (imageDword(image, 0) !== 0xa004e || owner < 1 || owner > 8 || !image.subarray(4, 260).includes(0)) throw new Error('저장 상태 이미지의 버전/owner/Fort 이름 오류');
    for (let row = 1; row <= 8; row++) if (imageDword(image, 272 + (row - 1) * 86) !== row) throw new Error('저장 상태 이미지의 Player 순서 오류'); // Native writer의 고정8행이다.
}
// 명시 좁은 문자열을 NUL 포함 BYTE로만 옮겨 기존 실제 pending 부모에 전달한다.
function pendingBytes(name) { return Uint8Array.from(name + '\0', (letter) => letter.charCodeAt(0)); }

// 안내 조회의 출력만 독립 물리에 보관한다. 원문 읽기/부분 실패는 유지하고 현재 Client의 이름·메타데이터는 빌리지 않는다.
function inspectSavedState(scratch, files) {
    const owner = new Uint8Array([255, 255, 255, 255]), subscriber = new Uint8Array(4), previous = new Uint8Array(256), players = new Uint8Array(9 * 180), tail = Array.from({ length: 3 }, () => new Uint8Array(4));
    const globals = { owner: () => owner, subscriber: () => subscriber, previousHandle: () => previous, players: () => players, tail: tail.map((bytes) => () => bytes) };
    // CPP InspectSavedStateWithHooks처럼 선택/장기 장부 쓰기를 예약하지 않고 원문 Core 초기화만 실행한다.
    return readSavedState(scratch, globals, { ...files, pending: () => {}, metadata: () => {}, initializeCore: initializePlayerCore });
}

// Session보다 긴 같은 Client 저장소를 빌린다. 새 Session/reader 생성으로 전역/Player/메타데이터를 초기화하지 않는다.
export function makeClientSavedStateReader({ local, coreData, players, fort, gameplay, fileNames, device, allocationBytes, pendingAssertion = () => console.info('저장 상태 pending 이름 점 진단') }) {
    const globals = { owner: () => local.restoreOwner().bytes(), subscriber: () => local.restoreSubscriber().bytes(), previousHandle: () => local.previousHandle(), players: () => players.records(),
        tail: [() => gameplay.gameAux().savedGeyserCountBytes(), () => local.sourceType().bytes(), () => local.gameTicks().bytes()] }; // 같은 세 전역의 직접 read 대상이다.
    // 실제 Core 초기화와 별도9×16 메타데이터 장부를 사용한다. 현재 Core10BYTE 캐시와 구별한다.
    const apply = (scratch, files) => readSavedState(scratch, globals, { ...files, pending: (name) => setPendingFortName(fort.pendingBytes(), pendingBytes(name), pendingAssertion), initializeCore: initializePlayerCore, metadata: (owner, subscriber, core) => coreData.storeMetadata(owner, subscriber, core) });
    // 검증 사본을 같은 원문 이미지 I/O에 공급하되 출력 목적만 호출자가 선택한다. 경로 고리는 원래 순서대로 소비한다.
    const readImage = (image, consume) => {
        validateImage(image); const stable = Uint8Array.from(image), scratch = new Uint8Array(392); let position = 0;
        const file = { path: () => device.path(), exists: () => 1, open: () => 1,
            read: (token, length) => { if (token !== 1 || position + length > stable.length) throw new Error('저장 상태 이미지의 Native read 범위 위반'); const bytes = stable.subarray(position, position + length); position += length; return bytes; },
            close: () => {} }; // 지역 이미지 대여라 OS fd를 열지 않는다.
        return consume(scratch, makeSavedStateFileReadHooks(scratch, fileNames, file, () => {}));
    };
    return {
        // 실제 파일의 부재/짧은 읽기/부분 효과·반납은 Native 부모가 소유한다.
        read: () => { const scratch = new Uint8Array(392); return apply(scratch, makeSavedStateFileReadHooks(scratch, fileNames, device, allocationBytes)); },
        // 시작 질문용 실제 디스크 조회다. 존재/부분 읽기/파일 반납은 같고 게임 출력만 독립 배열에서 버린다.
        inspect: () => { const scratch = new Uint8Array(392); return inspectSavedState(scratch, makeSavedStateFileReadHooks(scratch, fileNames, device, allocationBytes)); },
        // 검증된 사본은 파일 재조회 없이 같은 Native 출력 순서를 사용한다. 출력이 입력과 겹쳐도 본문이 바뀌지 않는다.
        readImage: (image) => readImage(image, apply),
        // 검증된 전체 이미지의 안내 조회다. 잘못된 구조는 현재 출력/경로 효과보다 먼저 거부한다.
        inspectImage: (image) => readImage(image, inspectSavedState),
    };
}
