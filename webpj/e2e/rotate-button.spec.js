// 터치 화면(hasTouch)에서 다리를 집으면 우측 하단에 회전 버튼이 나타나고, 탭마다 한 번 회전하며, 취소·배치 뒤에는 사라지는지 실제 Chromium 에서 확인한다. (2026-12-22 E2933)
const { test, expect } = require('@playwright/test');

test.use({ hasTouch: true, viewport: { width: 1024, height: 768 }, deviceScaleFactor: 1 });

// 실제 돌 버튼의 논리 좌표를 탭한다.
async function tapLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 15000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// Tutorial1 진입 → 안내 닫기 → 생산 격자 준비까지 진행한다.
async function startTutorial(page) {
  await page.addInitScript(() => { localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } }));
    localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneTutorial1: '1' } })); });
  await page.goto('/?aspect=4:3');
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu'); await tapLabel(page, 'Campaign'); await tapLabel(page, 'Early Missions');
  const first = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin' && item.command.argument === 'Tutorial1')?.label);
  await tapLabel(page, first);
  await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 50000 });
  await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 15000 });
  // 떠 있는 안내 창의 마지막 단추를 탭해 차례로 닫는다.
  for (let index = 0; index < 8; index += 1) {
    const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons.at(-1)?.label ?? null);
    if (label === null) break; await tapLabel(page, label);
  }
  await page.waitForFunction(() => !window.netstorm._gameClock.paused() && window.netstorm._campaignProduction?.ui?.knowledge(), null, { timeout: 20000 });
}

// 커서의 현재 집은 상태를 읽는다.
const cursorState = (page) => page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { preview: d.preview, direction: d.direction, legal: d.legal }; });

// 생산 격자에 다리가 채워지면 첫 다리 칸을 탭해 집는다.
async function takeBridge(page) {
  await page.waitForFunction(() => { const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node(); const token = root.node(panel.bridge)?.child; return Boolean(token && root.node(token).content); }, null, { timeout: 30000 });
  const item = await page.evaluate(() => {
    const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node();
    const token = root.node(panel.bridge).child, bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight };
  });
  await page.touchscreen.tap(item.x, item.y);
  await expect.poll(async () => (await cursorState(page)).preview, { timeout: 15000 }).toBeGreaterThan(0);
}

test('다리를 집으면 회전 버튼이 보이고 탭마다 한 번 돌며 취소하면 사라진다', async ({ page }, testInfo) => {
  test.setTimeout(150000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await startTutorial(page);
  const button = page.locator('[data-netstorm="rotate-button"]');
  await expect(button).toBeHidden();
  await takeBridge(page);
  await expect(button).toBeVisible();
  const start = (await cursorState(page)).direction;
  await button.tap(); await expect.poll(async () => (await cursorState(page)).direction).toBe((start + 2) % 8);
  await button.tap(); await expect.poll(async () => (await cursorState(page)).direction).toBe((start + 4) % 8);
  expect((await cursorState(page)).preview).toBeGreaterThan(0);
  const box = await button.boundingBox(), canvas = await page.locator('canvas').boundingBox();
  expect(Math.round(canvas.x + canvas.width - box.x - box.width)).toBe(16);
  expect(Math.round(canvas.y + canvas.height - box.y - box.height)).toBe(40);
  await page.screenshot({ path: testInfo.outputPath('rotate-button.png') });
  await page.keyboard.press('Escape');
  await expect(button).toBeHidden();
  expect(errors).toEqual([]);
});

test('회전한 다리를 탭으로 배치하면 버튼이 사라진다', async ({ page }) => {
  test.setTimeout(150000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await startTutorial(page);
  const button = page.locator('[data-netstorm="rotate-button"]');
  await takeBridge(page);
  // 놓을 수 있는 화면 위치를 커서의 같은 판정으로 페이지 안에서 찾는다. 회전 방향마다 맞는 곳이 달라 최대 네 방향을 시도한다.
  let spot = null;
  // 자리를 찾을 때까지 다리를 최대 네 방향 돌려 가며 시도한다.
  for (let turn = 0; turn < 4 && !spot; turn += 1) {
    spot = await page.evaluate(() => {
      const app = window.netstorm, session = app._campaignWorld.session(), rect = app.canvas.getBoundingClientRect();
      // 화면 세로 위치를 8픽셀 간격으로 훑는다.
      for (let y = 40; y < app._layout.logicalHeight - 100; y += 8) {
        // 같은 행을 가로로 훑어 배치 가능한 첫 위치를 찾는다.
        for (let x = 110; x < app._layout.logicalWidth - 100; x += 8) {
          session.cursor().update(x, y);
          if (session.cursorDropSettings().legal) return { sx: x, sy: y, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight };
        }
      }
      return null;
    });
    if (!spot) await button.tap();
  }
  expect(spot).not.toBeNull();
  // 게임 포인터는 브라우저 좌표와 커서 기준점만큼 어긋나므로 한 번 움직여 차이를 재고 그만큼 보정한다.
  await page.mouse.move(spot.x, spot.y);
  await page.waitForTimeout(500);
  const moved = await page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { sx: d.screenX, sy: d.screenY }; });
  spot.x += spot.sx - moved.sx; spot.y += spot.sy - moved.sy;
  await page.mouse.move(spot.x, spot.y);
  await expect.poll(async () => (await cursorState(page)).legal).toBeTruthy();
  await page.touchscreen.tap(spot.x, spot.y);
  await expect.poll(async () => (await cursorState(page)).preview, { timeout: 15000 }).toBe(0);
  await expect(button).toBeHidden();
  expect(errors).toEqual([]);
});
