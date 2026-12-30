// 같은 메뉴 로딩창을 실제 화면에 출력한 뒤 제한된 이관 배치를 한 단계씩 진행한다. Node API와 파일 경로는 사용하지 않는다.

// 작업 중 다른 메뉴/IME/포인터 입력이 큐에 쌓이거나 명령을 실행하지 못하게 한다. 종료 시 자기 구독만 제거한다.
function holdInput(view) {
    const events = ['pointerdown', 'pointerup', 'pointermove', 'contextmenu', 'keydown', 'keyup', 'keypress', 'wheel', 'beforeinput', 'input', 'compositionstart', 'compositionupdate', 'compositionend'];
    const block = (event) => { event.preventDefault(); event.stopImmediatePropagation(); };
    // 이관 중 입력 사건을 가로채는 처리기를 모두 등록한다.
    for (const name of events) view.addEventListener(name, block, { capture: true, passive: false });
    // 등록한 입력 차단 처리기를 모두 해제한다.
    return () => { for (const name of events) view.removeEventListener(name, block, true); };
}

// 두 표시 기회를 기다려 앞선 Canvas 출력이 실제 창에 반영된 뒤 파일 복사를 시작한다. 게임 프레임은 진행하지 않는다.
function painted(view) { return new Promise((resolve) => view.requestAnimationFrame(() => view.requestAnimationFrame(resolve))); }

// 현재 언어의 `불러오는 중/잠시 기다려 주세요`를 메뉴 안내창에 내고 실제 화면에 출력할 때까지 기다린다. suffix는 진행률처럼 뒤에 붙일 글이다.
async function presentLoading(app, view, suffix = '') { app.showMenuLoading(app._resources.translate('Loading') + '\n' + app._resources.translate('Please Wait') + suffix); app._render(app._frameSeconds * 1000); await painted(view); }

// 진행률이 없는 동기 작업(이관 뒤의 지도 목록 다시 읽기) 앞에 안내창을 먼저 화면에 남긴다. 작업 중에는 화면이 멈추므로 마지막으로 그린 안내가 계속 보인다.
// 사용: await runWithMenuLoading(app, () => app._openTell('LoadEditable')). open 앞에서 안내 수명을 닫아 새 목록 창의 기존 설치 경로를 그대로 쓴다.
// 멈춘 동안 쌓인 입력은 다음 표시 기회까지 막아 새 목록이 눌리지 않게 한다. (2026-12-20 E2809: 두 번째 Edit 진입이 안내 없이 멈추던 문제)
export async function runWithMenuLoading(app, open) {
    const view = app._view(), release = holdInput(view);
    try {
        await presentLoading(app, view);
        app.closeMenuLoading(); // 다음 화면 출력 전에 곧바로 동기 작업을 시작해 안내 그림이 남는다.
        const result = await open();
        await painted(view);
        return result;
    } finally { try { app.closeMenuLoading(); } finally { release(); } }
}

// 최초0%·실제4파일/잔여 진행·마지막100% 뒤 목록 분류까지 기다린다. 실패/창 종료도 자기 안내와 입력 수명을 반납한다.
export async function runEditorImport(app, host, request) {
    const view = app._view(), release = holdInput(view);
    // 같은 번역과 돌 창만 바꾸며 현재 시계/RNG 시각으로 출력한다.
    const present = (percent) => presentLoading(app, view, ` (${percent}%)`);
    try {
        await present(0);
        let result = await host.editorCatalog.startImport(request);
        // 이관이 끝날 때까지 진행률을 그리며 한 단계씩 진행한다.
        while (!result.done) {
            if (!Number.isSafeInteger(result.completed) || !Number.isSafeInteger(result.total) || result.total < 1 || result.completed < 1 || result.completed > result.total) throw new Error('편집 이관 진행 응답 범위가 올바르지 않습니다.');
            await present(Math.floor(result.completed * 100 / result.total)); result = await host.editorCatalog.stepImport();
        }
        return result.total;
    } catch (error) { try { await host.editorCatalog.cancelImport(); } catch { /* 최초 복사/표시 오류를 보존하며 앱 종료의 취소 실패로 덮지 않는다. */ } throw error; }
    finally { try { app.closeMenuLoading(); } finally { release(); } }
}
