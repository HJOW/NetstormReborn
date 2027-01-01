// 12차 스커미시 설정 화면을 실제 Chromium 에서 확인한다: Campaign 목록의 Skirmish 항목(켠 판본만), 설정 화면 흐름, 설정 저장, 한국어 화면. 월드 생성은 아직 연결 전이라 시작 호출까지만 본다. (2026-11-20 WB04-E1102)
const { test, expect } = require('@playwright/test');

// 실제 돌 버튼·메뉴 항목의 논리 좌표를 브라우저 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 현재 대화상자의 목록 항목·버튼 라벨이다.
const menuLabels = (page) => page.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items.map((item) => item.label) ?? []);
const PANEL = '[data-netstorm-panel=skirmish]'; // 스커미시 설정 창이다. (2027-01-01 WB04-E3095: 안내 창 네 쪽 대신 웹 창)
const saved = (page) => page.evaluate(() => JSON.parse(localStorage.getItem('netstorm.settings')).values); // 저장된 설정이다.

// 지정 주소를 열어 시작 화면을 누르고 메인 메뉴까지 진행한다.
async function openMain(page, url) {
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto(url);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
}

test.beforeEach(async ({ page }) => {
  await page.addInitScript(() => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })); });
});

test('주소에 ?skirmish=0 이 있으면 Campaign 목록에 Skirmish 항목이 없다', async ({ page }) => {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await openMain(page, '/?skirmish=0&aspect=4:3'); await clickLabel(page, 'Campaign');
  expect(await menuLabels(page)).not.toContain('Skirmish'); expect(await menuLabels(page)).toContain('Early Missions');
  expect(await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.at(-1).kind)).not.toBe('separator');
  expect(errors).toEqual([]);
});

test('설정 창에서 상대·동맹·난이도·금지 유닛을 고르고 저장하며 취소하면 캠페인 목록으로 돌아간다', async ({ page }) => {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await openMain(page, '/?aspect=4:3'); await clickLabel(page, 'Campaign');
  expect(await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.at(-2).kind)).toBe('separator');
  await clickLabel(page, 'Skirmish'); const panel = page.locator(PANEL); await expect(panel.getByRole('dialog', { name: 'Skirmish' })).toBeVisible();
  await expect(panel.locator('[data-action=start]')).toBeFocused(); await expect(panel.locator('[data-action=remove-1]')).toBeDisabled(); // 상대는 한 명 이상이어야 한다.
  await panel.locator('[data-action=add-enemy]').click(); await panel.locator('[data-action=add-ally]').click();
  await expect(panel.locator('.nsp-versus')).toHaveText('2 vs 2'); await expect(panel.locator('[data-side=ally] [data-ai="3"]')).toBeVisible();
  await panel.locator('[data-ai="2"]').getByRole('button', { name: 'Hard' }).click(); await panel.locator('[data-action=side-2]').click();
  await expect(panel.locator('[data-side=ally] [data-ai="2"]').getByRole('button', { name: 'Hard' })).toHaveAttribute('aria-pressed', 'true');
  // 그림과 이름은 게임 자료와 같다. 다섯 개를 채우면 나머지는 눌리지 않는다.
  for (const [type, name] of [['windBattery', 'Wind Generator'], ['sunCannon', 'Sun Cannon'], ['outpost', 'Outpost'], ['sunWalker', 'Golem'], ['bulf', 'Bulf']]) { const tile = panel.locator(`[data-unit=${type}]`); await expect(tile).toHaveAccessibleName(name); await expect(tile.locator('img')).toBeVisible(); await tile.click(); }
  await expect(panel.locator('[data-bans="5"]')).toHaveText('Banned units: 5/5'); await expect(panel.locator('[data-unit=sunArcher]')).toBeDisabled(); await expect(panel.locator('[data-unit=bulf]')).toBeFocused(); // 누른 칸에 초점이 남는다.
  await panel.locator('[data-unit=bulf]').click(); await expect(panel.locator('[data-unit=sunArcher]')).toBeEnabled(); await page.screenshot({ path: test.info().outputPath('skirmish-panel.png') });
  const values = await saved(page); expect([values.skirmishAiCount, values.skirmishAi3Diff, values.skirmishAi3Ally, values.skirmishAi4Ally, values.skirmishBans]).toEqual([3, 3, 1, 1, 'windBattery,sunCannon,outpost,sunWalker']); // 화면의 'AI 2'는 소유자 3이다.
  await panel.locator('[data-action=remove-1]').click(); expect([(await saved(page)).skirmishAiCount, (await saved(page)).skirmishAi2Diff, (await saved(page)).skirmishAi2Ally]).toEqual([2, 3, 1]); await expect(panel.locator('.nsp-error')).toBeVisible(); // 빼면 뒤의 번호를 당기고, 적이 없으면 알린다.
  await page.keyboard.press('Escape'); await expect(panel).toHaveCount(0); expect(await menuLabels(page)).toContain('Early Missions');
  await clickLabel(page, 'Skirmish'); await expect(panel.locator('[data-side=ally] [data-ai]')).toHaveCount(2); await panel.locator('[data-action=cancel]').click(); expect(await menuLabels(page)).toContain('Early Missions'); // 마지막 설정을 기억한다.
  expect(errors).toEqual([]);
});

test('키보드만으로 설정하고 초점과 입력이 창 밖으로 나가지 않는다', async ({ page }) => {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await openMain(page, '/?aspect=4:3'); await page.evaluate(() => window.netstorm._openTell('Patch1101.Skirmish')); const panel = page.locator(PANEL), seen = new Set();
  await page.evaluate(() => { window.leaked = []; for (const name of ['keydown', 'pointerdown', 'wheel', 'paste']) window.addEventListener(name, (event) => window.leaked.push(event.type)); });
  for (let step = 0; step < 60; step += 1) { await page.keyboard.press('Tab'); seen.add(await page.evaluate(() => { const node = document.activeElement; return node.closest('[data-netstorm-panel]') ? node.dataset.key ?? node.dataset.action : 'outside'; })); } // 한 바퀴 넘게 돈다.
  expect(seen.has('outside')).toBe(false); expect(seen.has('add-enemy') && seen.has('unit-outpost') && seen.has('start') && seen.has('close')).toBe(true);
  await panel.locator('[data-action=add-enemy]').focus(); await page.keyboard.press('Enter'); await page.keyboard.press('Space'); await expect(panel.locator('[data-side=enemy] [data-ai]')).toHaveCount(3); await page.mouse.wheel(0, 100);
  expect(await page.evaluate(() => window.leaked)).toEqual([]); expect(errors).toEqual([]);
});

for (const [language, title, unit] of [['ko', '스커미시', '윈드 제네레이터'], ['ja', 'スカーミッシュ', null], ['de', 'Gefecht', null], ['fr', 'Escarmouche', null], ['es', 'Escaramuza', null], ['en', 'Skirmish', 'Wind Generator']]) test(`세 화면 크기에서 잘리지 않는다: ${language}`, async ({ page }) => {
  await openMain(page, `/?lang=${language}&aspect=4:3`); await page.evaluate(() => { for (const [key, value] of Object.entries({ skirmishAiCount: 7, skirmishAi3Ally: 1, skirmishAi5Ally: 1 })) window.netstorm._settings.set(key, value); window.netstorm._openTell('Patch1101.Skirmish'); });
  const panel = page.locator(PANEL); await expect(panel.locator('h2')).toHaveText(title); if (unit) await expect(panel.locator('[data-unit=windBattery]')).toHaveAccessibleName(unit);
  for (const [width, height] of [[1280, 720], [640, 480], [390, 844]]) { // 넓은 화면, 가장 작은 게임 화면, 세로 휴대폰이다.
    await page.setViewportSize({ width, height }); await page.waitForTimeout(300); await page.screenshot({ path: test.info().outputPath(`skirmish-${language}-${width}.png`) });
    const clipped = await panel.evaluate((root) => { const box = root.getBoundingClientRect(), bad = []; for (const node of root.querySelectorAll('button,h2,h3,p,strong')) { const rect = node.getBoundingClientRect(); if (rect.left < box.left - 1 || rect.right > box.right + 1 || node.scrollWidth > node.clientWidth + 1 && node.clientWidth) bad.push(node.textContent.slice(0, 30)); } const body = root.querySelector('.nsp-body'); return { bad, sideways: body.scrollWidth > body.clientWidth + 1 }; });
    expect(clipped, `${width}x${height}`).toEqual({ bad: [], sideways: false }); await expect(panel.locator('[data-action=start]')).toBeInViewport();
  }
});

test('큰 화면에서는 게임 그림처럼 창도 커지고 누름 위치가 맞는다', async ({ page }) => {
  await openMain(page, '/?aspect=4:3'); await page.evaluate(() => window.netstorm._openTell('Patch1101.Skirmish')); const panel = page.locator(PANEL), width = () => panel.getByRole('dialog').evaluate((node) => Math.round(node.getBoundingClientRect().width)), widths = [];
  for (const [across, down] of [[1280, 720], [1920, 1080], [3840, 2160]]) { await page.setViewportSize({ width: across, height: down }); await page.waitForTimeout(200); widths.push(await width()); await panel.locator('[data-action=add-enemy]').click(); const body = await panel.locator('.nsp-body').evaluate((node) => node.scrollWidth > node.clientWidth + 1); expect(body).toBe(false); await expect(panel.locator('[data-action=start]')).toBeInViewport(); }
  expect(widths).toEqual([1120, 1680, 3360]); await expect(panel.locator('[data-side=enemy] [data-ai]')).toHaveCount(4);
});

test('WebMCP의 창 조회와 누르기가 설정 창에서도 된다', async ({ page }) => {
  await openMain(page, '/?aspect=4:3'); await page.evaluate(() => window.netstorm._openTell('Patch1101.Skirmish'));
  await page.evaluate(async () => { const { GameAgentHost } = await import('./platform/game-agent-host.js'); window.host = new GameAgentHost(window.netstorm); }); // WebMCP가 없는 브라우저에서도 같은 어댑터를 시험한다.
  const dialog = await page.evaluate(() => window.host.dialog()); expect([dialog.open, dialog.dialogs[0].kind, dialog.dialogs[0].title]).toEqual([true, 'panel', 'Skirmish']); expect(dialog.dialogs[0].buttons.some((button) => button.key === 'add-enemy' && button.enabled)).toBe(true);
  await page.evaluate(() => window.host.dialogClick({ key: 'add-enemy' })); await expect(page.locator(PANEL + ' [data-side=enemy] [data-ai]')).toHaveCount(2);
  await page.evaluate(() => { const { host } = window, button = host.dialog().dialogs[0].buttons.find((item) => item.key === 'side-2'); host.input({ type: 'pointer', action: 'click', x: button.x, y: button.y }); }); await expect(page.locator(PANEL + ' [data-side=ally] [data-ai="2"]')).toHaveCount(1); // 좌표로도 누를 수 있다.
  await page.evaluate(() => window.host.input({ type: 'key', key: 'Escape' })); await expect(page.locator(PANEL)).toHaveCount(0);
});
