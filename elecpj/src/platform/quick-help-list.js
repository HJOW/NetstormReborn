// 원본 QuickHelpList의 현재 TYPE 조회/Show/파일·창 반납 순서를 보존한다.

// context는 실제 현재 TYPE/파일·Cleanup/Tell, window는 같은 살아 있는 Help 창을 빌린다.
export function createQuickHelpList(context, window) {
    const help = window.openEmpty(); if (!help) return false;
    const file = context.construct(); let attached = false; // 파일 생성이 성공한 뒤부터 지역 소멸 경계가 유효하다.
    try {
        file.open(); window.attachStream(help, text => file.write(text)); attached = true;
        file.write('<html>'); let type = 0;
        if (context.typeCount() > 0) do { // 제외 여부/이름/개수는 각 원문 위치에서 현재 표를 다시 읽는다.
            if (context.flags2(type)) {
                const name = context.typeName(type).split('\0', 1)[0];
                if (new TextEncoder().encode(name).length > 251) throw new RangeError('CreateHelpList의256BYTE 이름 서식 범위');
                window.show(help, type, name + 'Type'); file.write('<p>');
            }
            context.cleanup(); type = (type + 1) >>> 0;
        } while ((type | 0) < context.typeCount());
        file.write('</html>'); window.detachStream(help); attached = false;
        file.close(); window.kill(help); context.tell('pieceDump');
    } catch (error) {
        try { if (attached) window.abandonStream(help); } catch (cleanup) { console.error('조각 목록 실패 뒤 스트림 반납 실패:', cleanup); }
        try { file.dispose(); } catch (cleanup) { console.error('조각 목록 실패 뒤 파일 반납 실패:', cleanup); }
        throw error; // 앞선 쓰기/Show/Cleanup을 롤백하거나 정상 완료로 바꾸지 않는다.
    }
    file.dispose(); return true;
}
