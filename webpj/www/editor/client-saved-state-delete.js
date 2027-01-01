// CPP SavedStateFilePath/DeleteSavedStateFile의 이름 고리 소비와 고정 사용자 파일 삭제를 연결한다.
// recovery가 있으면 Native 삭제와 별도 기록 삭제를 같은 거래 잠금으로 묶는다(CPP LanRecoveryStore::DeleteCheckpoint 대응).
// recovery = { deleteCheckpoint(nativeFile, deleteNative), retireRecovery?, clearPrepared? } | null.
// rendering 번들 안전을 위해 별도 기록 거래 모듈을 직접 import하지 않고 주입으로만 사용한다. 없으면 원래 직접 삭제를 유지한다.
// (2026-12-09 WB04-E1870: EL-9e2c3d 삭제 거래)
export function deleteClientSavedState(fileNames, device, recovery = null) {
    if (typeof device?.path !== 'function' || typeof device.remove !== 'function') throw new Error('저장 상태 삭제의 고정 사용자 파일 장치 미연결');
    if (recovery !== null && typeof recovery !== 'object') throw new TypeError('저장 상태 삭제의 복구 거래 계약 위반');
    if (typeof recovery?.retireRecovery === 'function') recovery.retireRecovery();
    if (typeof recovery?.clearPrepared === 'function') recovery.clearPrepared();
    const logical = fileNames.format([{ kind: -2, text: '' }, { kind: -2, text: 'd' }, { kind: -3, text: '!state.dat' }]); // 반납 뒤 같은 Client의10칸 고리 한 칸만 소비한다.
    if (!logical.text.startsWith('.\\')) throw new Error('저장 상태 삭제의 원문 상대 이름 접두 불일치');
    if (typeof recovery?.deleteCheckpoint === 'function') {
        const nativeFile = device.path(); // 실제 Native 절대 경로를 한 번만 조회한다.
        return recovery.deleteCheckpoint(nativeFile, () => device.remove()); // Native가 남으면 같은 복구 구성도 보존한다.
    }
    device.path(); return device.remove(); // 경로 선택은 원문 위치에서 실행하되 파일명/경로 인수를 IPC로 보내지 않는다.
}
