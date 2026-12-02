// CPP SavedStateFilePath/DeleteSavedStateFile의 이름 고리 소비와 고정 사용자 파일 삭제를 연결한다.
export function deleteClientSavedState(fileNames, device) {
    const logical = fileNames.format([{ kind: -2, text: '' }, { kind: -2, text: 'd' }, { kind: -3, text: '!state.dat' }]); // 같은 Client의10칸 고리 한 칸만 소비한다.
    if (!logical.text.startsWith('.\\')) throw new Error('저장 상태 삭제의 원문 상대 이름 접두 불일치');
    if (typeof device?.path !== 'function' || typeof device.remove !== 'function') throw new Error('저장 상태 삭제의 고정 사용자 파일 장치 미연결');
    device.path(); return device.remove(); // 경로 선택은 원문 위치에서 실행하되 파일명/경로 인수를 IPC로 보내지 않는다.
}
