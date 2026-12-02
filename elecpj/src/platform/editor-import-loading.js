// 같은 메뉴 로딩창을 실제 화면에 출력한 뒤 제한된 이관 배치를 한 단계씩 진행한다. Node API와 파일 경로는 사용하지 않는다.

// 작업 중 다른 메뉴/IME/포인터 입력이 큐에 쌓이거나 명령을 실행하지 못하게 한다. 종료 시 자기 구독만 제거한다.
function holdInput(view) {
    const events = ['pointerdown', 'pointerup', 'pointermove', 'contextmenu', 'keydown', 'keyup', 'keypress', 'wheel', 'beforeinput', 'input', 'compositionstart', 'compositionupdate', 'compositionend'];
    const block = (event) => { event.preventDefault(); event.stopImmediatePropagation(); };
    for (const name of events) view.addEventListener(name, block, { capture: true, passive: false });
    return () => { for (const name of events) view.removeEventListener(name, block, true); };
}

// 두 표시 기회를 기다려 앞선 Canvas 출력이 실제 창에 반영된 뒤 파일 복사를 시작한다. 게임 프레임은 진행하지 않는다.
function painted(view) { return new Promise((resolve) => view.requestAnimationFrame(() => view.requestAnimationFrame(resolve))); }

// 최초0%·실제4파일/잔여 진행·마지막100% 뒤 목록 분류까지 기다린다. 실패/창 종료도 자기 안내와 입력 수명을 반납한다.
export async function runEditorImport(app, host, request) {
    const view = app._view(), release = holdInput(view);
    // 같은 번역과 돌 창만 바꾸며 현재 시계/RNG 시각으로 출력한다.
    const present = async (percent) => { app.showMenuLoading(app._resources.translate('Loading') + '\n' + app._resources.translate('Please Wait') + ` (${percent}%)`); app._render(app._frameSeconds * 1000); await painted(view); };
    try {
        await present(0);
        let result = await host.editorCatalog.startImport(request);
        while (!result.done) {
            if (!Number.isSafeInteger(result.completed) || !Number.isSafeInteger(result.total) || result.total < 1 || result.completed < 1 || result.completed > result.total) throw new Error('편집 이관 진행 응답 범위가 올바르지 않습니다.');
            await present(Math.floor(result.completed * 100 / result.total)); result = await host.editorCatalog.stepImport();
        }
        return result.total;
    } catch (error) { try { await host.editorCatalog.cancelImport(); } catch { /* 최초 복사/표시 오류를 보존하며 앱 종료의 취소 실패로 덮지 않는다. */ } throw error; }
    finally { try { app.closeMenuLoading(); } finally { release(); } }
}
