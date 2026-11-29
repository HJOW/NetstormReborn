// 유럽어 실제 F1 도움말과 본문/글꼴을 세 화면비에서 확인한다. 미션 플레이는 하지 않는다.
const { test, expect } = require('@playwright/test');

for (const language of ['german','french','spanish']) {
    // 첫 설치 안내 대신 해당 언어의 일반 메뉴에서 시작한다.
    test(`${language} F1 도움말·세화면비`, async ({ page }, info) => {
        test.setTimeout(180000);
        const errors = []; page.on('pageerror', (error) => errors.push(error.message));
        await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
        await page.goto(`/?lang=${language}`);
        await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 });
        await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
        await page.keyboard.press('F1'); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog));
        for (const [width, height] of [[1024,768],[1280,720],[1280,800]]) {
            // 창 내부 배치가 바뀐 실제 논리 해상도를 확인한 뒤 캡처한다.
            await page.setViewportSize({ width, height });
            await page.waitForFunction(({ width, height }) => window.netstorm._layout.logicalWidth === width && window.netstorm._layout.logicalHeight === height, { width, height });
            const state = await page.evaluate(() => { const app = window.netstorm, dialog = app._mainMenu.dialog; return { language: app._gameData.language, x: dialog.x, width: dialog.width, screen: app._layout.logicalWidth }; });
            expect(state.language).toBe(language); expect(state.x).toBeGreaterThanOrEqual(0); expect(state.x + state.width).toBeLessThanOrEqual(state.screen);
            await page.screenshot({ path: info.outputPath(`help-${width}-${height}.png`) });
        }
        expect(errors).toEqual([]);
    });
}
