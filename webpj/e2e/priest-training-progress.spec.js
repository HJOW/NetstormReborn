// 사제 훈련의 성공 조건을 공유 사제 상태에 공급해 실제 판정·Tell·저장·목록·새로고침을 검사한다. 자연 플레이 완주 검사는 아니다(WB04-E1505).
const { test, expect } = require('@playwright/test');

// 실제 메뉴 좌표를 찾아 브라우저의 같은 캔버스 입력으로 누른다.
async function clickLabel(page, label) {
    await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
    const point = await page.evaluate((text) => {
        const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); // 논리 화면과 브라우저 표시 영역이다.
        return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
    }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 저장값을 미리 채우지 않고 실제 캠페인 메뉴에서 사제 훈련 목록을 연다.
async function trainingMenu(page, korean) {
    await clickLabel(page, korean ? '캠페인' : 'Campaign');
    await clickLabel(page, korean ? '사제 훈련' : 'Priest Training');
}

// 언어마다 첫 두 단계의 새 완료 기록과 재실행 후 목록 표시를 독립된 브라우저 저장소에서 확인한다.
for (const language of ['en', 'ko']) {
    test(`사제 훈련 ${language}: 첫 두 단계의 성공 기록과 목록 체크가 새로고침 후에도 유지된다`, async ({ page }) => {
        test.setTimeout(240000);
        const korean = language === 'ko', errors = []; // 언어별 메뉴 이름과 실제 브라우저 예외 기록이다.
        page.on('pageerror', (error) => errors.push(error.message));
        await page.addInitScript(() => {
            // 최초 적재에만 옵션을 쓰며 새로고침에서 진행값을 덮어쓰지 않는다.
            if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } }));
        });
        await page.setViewportSize({ width: 1024, height: 768 });
        await page.goto(`/?lang=${language}&mute`);
        await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
        await page.locator('canvas').click();
        await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
        expect(await page.evaluate(() => window.netstorm.progress.snapshot())).toEqual({});

        // 각 단계의 성공 조건만 공급한다. 완료 키나 성공 안내 본문은 검사에서 직접 쓰지 않는다.
        for (const [name, owner] of [['bc1menu76', 3], ['bc2bridging76', 2]]) {
            if (name === 'bc1menu76') await page.evaluate((mission) => window.netstorm._beginCampaignFromDialog(mission), name);
            await page.waitForFunction((mission) => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.script.name.toLowerCase() === mission && window.netstorm._clientGuide.current().runtime.gate.started === 1, name, { timeout: 120000 });
            await page.evaluate((captured) => {
                const app = window.netstorm; // 현재 실제 Session과 같은 승패 판정기가 읽는 공유 상태다.
                app._mainMenu.setDialog(null);
                app._surfaceStorage.priestOwnerState[captured] = 1;
                app._campaignWorld.session().checkMissionOutcome();
            }, owner);
            await expect.poll(() => page.evaluate((mission) => window.netstorm.progress.get(`Done${mission}`), name)).toBe('1');
            if (name === 'bc1menu76') {
                const next = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.find((button) => button.command.name === 'MissionBegin' && button.command.argument.toLowerCase() === 'bc2bridging76')?.label); // 성공 안내가 제공한 실제 다음 훈련 버튼이다.
                expect(next).toBeTruthy();
                await clickLabel(page, next);
            } else await page.evaluate(() => window.netstorm._leaveCampaignMission());
        }
        await trainingMenu(page, korean);
        const checked = () => page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.slice(0, 2).map((item) => item.checked)); // 실제 목록의 첫 두 체크 표시다.
        expect(await checked()).toEqual([true, true]);
        await page.screenshot({ path: test.info().outputPath(`priest-training-${language}.png`) });
        await page.reload();
        await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
        await page.locator('canvas').click();
        await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
        await trainingMenu(page, korean);
        expect(await checked()).toEqual([true, true]);
        expect(errors).toEqual([]);
    });
}
