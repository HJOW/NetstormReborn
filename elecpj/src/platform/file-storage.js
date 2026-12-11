// preload의 제한된 파일 저장 API를 웹의 getItem/setItem/removeItem 계약으로 연결한다. Node/파일 경로는 받지 않는다.
// 실제 저장/오류는 메인 프로세스의 동기 응답으로 확정되며 성공을 메모리 값으로 대신하지 않는다.
export function createFileStorage(host) {
    const storage = host?.storage;
    if (!storage || !['getItem', 'setItem', 'removeItem'].every((name) => typeof storage[name] === 'function')) throw new Error('파일 저장 호스트 API가 없습니다.');
    return Object.freeze({
        // 선택하지 않은 길게 누르기 키의 부재와 기존 원문을 파일에 보존한다.
        selectiveLongPressWrites: true,
        // 없는 항목의 null과 호스트 읽기 예외를 그대로 전달한다.
        getItem: (key) => storage.getItem(key),
        // 호스트의 게시가 완료된 뒤에만 정상 복귀한다.
        setItem: (key, value) => storage.setItem(key, value),
        // 지정한 게임 키만 삭제하며 실패를 숨기지 않는다.
        removeItem: (key) => storage.removeItem(key),
    });
}
