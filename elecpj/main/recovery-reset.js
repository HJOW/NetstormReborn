// 확인된 Reset All의 메인 경계다. 자기 FILE/복구 권한을 먼저 닫고 같은 저장소의 전체 삭제 거래를 수행한다.
'use strict';

// 실패한 초기화 시도도 C++ DisposeLanRecovery처럼 이전 Native 게시 권한을 되살리지 않는다. 다른 프로세스 잠금은 Store가 거절한다.
function createRecoveryResetBoundary({ store, service, file }) {
    let requested = false; // 같은 앱 프로세스가 확정된 초기화를 한 번이라도 시도했는지 보관한다.
    return {
        // 실제 초기화 오류를 숨기지 않으며 성공 뒤 종료는 기존 Reset IPC caller가 맡는다.
        resetAll() { requested = true; service.dispose(); file.dispose(); store.resetAll(); },
        // 초기화 뒤 같은 세대의 반복 종료만 허용하고 새 Client/guard/완료 게시를 차단한다.
        allowsRecovery(op) { return op === 'dispose' || (!requested && !store.isReset()); },
        // 고정 경로/존재 조회는 진단용으로 남긴다. 옛 직접 FILE callback도 삭제 뒤 파일을 만들 수 없다.
        allowsNative(op) { return op === 'path' || op === 'exists' || (!requested && !store.isReset()); },
    };
}

module.exports = { createRecoveryResetBoundary };
