// 실제 브라우저의 고정 시각 프레임으로 메뉴 시간 감시의 기한과 일반 제출을 확인한다.
const { test, expect } = require('@playwright/test');
const { passTitleScreens } = require('./start-screens');

// 시작 화면을 클릭하고 실제 설정에 감시를 켜 180초 전후의 동작을 관측한다.
test('메뉴 시간 감시는 기한에 일반 채팅 경로를 실행한다', async ({ page }) => {
  const logs = [], errors = [];
  page.on('console', (message) => { if (message.type() === 'info') logs.push(message.text()); if (message.type() === 'error') errors.push(message.text()); });
  page.on('pageerror', (error) => errors.push(error.message));
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
  await page.goto('/debug.html?fixed=1000&title=1'); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
  await page.locator('canvas').click();
  // 시작 그림은 같은 고정 프레임을 진행해 정상 메뉴로 들어간다.
  for (let frame = 0; frame < 30 && await page.evaluate(() => window.netstorm.state) !== 'mainMenu'; frame += 1) await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  expect(await page.evaluate(() => window.netstorm.state)).toBe('mainMenu');
  const before = await page.evaluate(async () => {
    const app = window.netstorm; app._gameData.set('monitor', '1'); app._syncClientMonitorOptions();
    await app.stepFixedFrames(1); const state = app._clientLocal.monitorTime();
    return { deadline: state.deadline, front: Array.from(app._clientChatManager.bytes(app._clientChatManager.current().value).subarray(20, 80)) };
  });
  await page.evaluate(() => window.netstorm.stepFixedFrames(178));
  expect(logs.some((line) => line.includes('No transceiver on which to chat'))).toBe(false);
  await page.evaluate(() => window.netstorm.stepFixedFrames(3));
  const after = await page.evaluate(() => { const app = window.netstorm; return { deadline: app._clientLocal.monitorTime().deadline, front: Array.from(app._clientChatManager.bytes(app._clientChatManager.current().value).subarray(20, 80)) }; });
  expect(logs.some((line) => line.includes('No transceiver on which to chat'))).toBe(true);
  expect(after.deadline).toBeGreaterThan(before.deadline); expect(after.front).toEqual(before.front); expect(errors).toEqual([]);
});
