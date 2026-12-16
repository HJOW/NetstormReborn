// 실제 캠페인 선택에서 진행 창을 먼저 그린 후 미션 초기화와 진입이 이어지는지 확인한다.
const { test, expect } = require('@playwright/test');

// 표시된 돌 메뉴의 논리 좌표를 실제 브라우저 좌표로 바꿔 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 튜토리얼과 캠페인의 실제 메뉴 입력과 시작 순서를 각각 확인한다.
for (const [group, mission] of [['Early Missions', 'Tutorial1'], ['Struggle For Freedom', 'TheWarBegins']]) {
  test(`${mission} 선택은 진행 창을 먼저 표시한다`, async ({ page }) => {
    test.setTimeout(90000); const errors = []; page.on('pageerror', (error) => errors.push(error.message));
    await page.addInitScript(() => {
      localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } }));
      localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneTutorial1: '1', DoneTutorial2: '1', DoneTutorial3: '1', DoneTutorial4: '1', DoneTutorial5: '1', DoneTutorial6: '1' } }));
    });
    await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?mute&aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu'); await clickLabel(page, 'Campaign'); await clickLabel(page, group);
    const label = await page.evaluate((name) => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin' && item.command.argument === name)?.label, mission);
    expect(label).toBeTruthy();
    await page.evaluate(() => {
      const app = window.netstorm, render = app._render.bind(app), begin = app._beginCampaignFromDialog.bind(app); window.missionStartTrace = [];
      app._render = (now) => { if (app._missionStartPending && app._mainMenu.dialog === app._missionLoadingWindow) window.missionStartTrace.push('draw'); return render(now); };
      app._beginCampaignFromDialog = (name) => { window.missionStartTrace.push('begin'); return begin(name); };
    });
    await clickLabel(page, label);
    await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 60000 });
    expect(await page.evaluate(() => window.missionStartTrace.slice(0, 2))).toEqual(['draw', 'begin']); expect(errors).toEqual([]);
  });
}
