// 웹/Electron UI 검사에서 시작 관문과 타이틀을 실제 클릭하고 메뉴 진입을 확인한다.
/* global window */

// 로딩 완료는 기다리되 클릭 대기를 자동 시간 경과에 맡기지 않는다. onState는 클릭 전 캡처용이다.
export async function enterMainMenu(page, { timeout = 120000, onState = null } = {}) {
    const trace = []; // 실제로 관찰하고 클릭한 단계만 남긴다.
    const started = Date.now(); // 전체 시작 준비의 단일 시간 예산이다.
    // 최대 두 시작 화면과 자동 전환 경합을 처리하되 임의 메뉴를 반복 클릭하지 않는다.
    for (let attempt = 0; attempt < 5; attempt += 1) {
        const remaining = Math.max(1, timeout - (Date.now() - started)); // 앞선 대기 시간을 다시 허용하지 않는다.
        try {
            await page.waitForFunction(() => ['clickToStart', 'title', 'mainMenu'].includes(window.netstorm?.state), null, { timeout: remaining });
            const state = await page.evaluate(() => window.netstorm.state); // 클릭이 필요한 현재 상태다.
            if (state === 'mainMenu') { trace.push({ state, action: 'ready' }); return trace; }
            await onState?.(state);
            // 캡처 중 자동으로 메뉴가 떴다면 클릭하지 않는다.
            if (await page.evaluate(() => window.netstorm.state) !== state) continue;
            await page.locator('canvas:not([aria-hidden="true"])').click({ position: { x: 1, y: 1 }, timeout: Math.max(1, timeout - (Date.now() - started)) });
            trace.push({ state, action: 'click' });
            await page.waitForFunction(previous => window.netstorm?.state !== previous, state, { timeout: Math.max(1, timeout - (Date.now() - started)) });
        } catch (error) {
            const state = await page.evaluate(() => window.netstorm?.state ?? 'not-created').catch(() => 'page-unavailable'); // 로딩/클릭 대기 실패를 구별하는 관측이다.
            throw new Error(`메뉴 진입 실패: state=${state}, trace=${JSON.stringify(trace)}`, { cause: error });
        }
    }
    throw new Error(`메뉴 진입 단계 반복: ${JSON.stringify(trace)}`);
}
