// Add Island 명령의 뗌 관문 뒤 실제 전용 창 생성을 호출한다(cpppj EditorIslandDialog).
// 호출자는 같은 편집 Session의 생성→부착→controlled 장치를 제공한다.
export const ADD_ISLAND_COMMAND = 0x02000022; // 10.78의 현재 Add Island 명령 번호다.

// 다른 명령은 넘기고 뗌은 소비만 한다. 생성 장치는 실제 누름에 도달했을 때만 요구한다.
export function dispatchEditorIslandDialog(event, createAttachControlled) {
    if ((event.code & 0x03ffffff) !== ADD_ISLAND_COMMAND) return false;
    if (!(event.code & 0x80000000)) {
        if (typeof createAttachControlled !== 'function') throw new Error('Add Island의 실제 전용 창 생성 장치 미연결');
        createAttachControlled();
    }
    return true;
}
