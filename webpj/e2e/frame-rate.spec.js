// 메인 메뉴와 실제 미션 메뉴의 출력 모드·잠금·저장 이행을 실제 Chromium 입력으로 확인한다.
const { test, expect } = require('@playwright/test');

// 현재 그려진 활성 조작부를 실제 Canvas 좌표로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 15000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); // 현재 논리/실제 표시 경계다.
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

for (const language of ['english', 'korean', 'japanese']) { // 지원하는 세 언어에서 같은 실제 잠금 입력을 확인한다.
  test(`메인 출력 모드: ${language} 기본 체크·향상 잠금·옛 설정 이행·재실행`, async ({ page }) => {
    test.setTimeout(120000);
    const errors = []; page.on('pageerror', (error) => errors.push(error.message)); // 실제 브라우저의 처리되지 않은 오류다.
    await page.addInitScript(({ language }) => {
      if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, maxFPS: 120, frameQuality: 1, soundVolume: 2, language: ['english', 'korean', 'japanese'].indexOf(language) + 1 } }));
    }, { language });
    await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    const labels = await page.evaluate(() => Object.fromEntries(['Options', 'Frame Output', 'Basic', 'Enhanced (Locked)'].map((key) => [key, window.netstorm._resources.translate(key)]))); // 실제 적재한 번역표다.
    await clickLabel(page, labels.Options); await clickLabel(page, labels['Frame Output']);
    expect(await page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.map((item) => [item.label, item.checked, item.disabled]))).toEqual([[labels.Basic, true, false], [labels['Enhanced (Locked)'], false, true]]);
    // 제어점 API가 제외하는 잠긴 행도 실제 좌표로 눌러 입력 차단을 검증한다.
    const locked = await page.evaluate(() => {
      const app = window.netstorm, list = app._mainMenu.popup.levels.at(-1).list, bounds = list.bounds(), rect = app.canvas.getBoundingClientRect(); // 비활성 행의 실제 표시 위치다.
      return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._mainMenu.width, y: rect.top + (list.y + (list.offsets[1] + list.heights[1] / 2) * list.scale) * rect.height / app._mainMenu.height };
    });
    await page.mouse.click(locked.x, locked.y, { delay: 60 }); await page.keyboard.press('ArrowDown'); await page.keyboard.press('Enter');
    await page.evaluate(() => { window.netstorm._openTell('Patch1101.SetFrameQuality(1)'); window.netstorm._openTell('Patch1101.SetFrameRate(1000)'); });
    const saved = await page.evaluate(() => JSON.parse(localStorage.getItem('netstorm.settings')).values); // 실제 저장소도 기본으로 이행되었는지 확인한다.
    expect(saved.frameQuality).toBe(0); expect(saved.maxFPS).toBeUndefined(); expect(saved.soundVolume).toBe(2);
    await page.screenshot({ path: `extracted/frame-quality-${language}.png` });
    await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    expect(await page.evaluate(() => [window.netstorm._settings.get('frameQuality'), window.netstorm._settings.get('maxFPS')])).toEqual([0, undefined]);
    expect(errors).toEqual([]);
  });
}

test('게임 중 ESC 메뉴 Options 에도 기본/향상 출력과 비활성 잠금이 실제 입력에 적용된다', async ({ page }) => {
  test.setTimeout(120000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await page.addInitScript(() => { localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })); localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneTutorial1: '1' } })); });
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3');
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu'); await clickLabel(page, 'Campaign'); await clickLabel(page, 'Early Missions');
  const first = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin' && item.command.argument === 'Tutorial1')?.label);
  await clickLabel(page, first);
  await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 50000 });
  await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 15000 });
  // 시작 안내 창을 마지막 단추로 차례로 닫는다.
  for (let index = 0; index < 8; index += 1) { const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons.at(-1)?.label ?? null); if (label === null) break; await clickLabel(page, label); }
  await page.waitForFunction(() => !window.netstorm._gameClock.paused() && window.netstorm._campaignProduction?.ui?.gameMenu(), null, { timeout: 20000 });
  // 미션 Options에는 Language·Frame Output이 있으며 향상은 원본 메뉴의 비활성 플래그로 잠긴다.
  await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForTimeout(300);
  const labelsOf = (token) => page.evaluate((current) => window.netstorm._campaignProduction.ui.gameMenu().labels(current), token);
  const rowPoint = (token, row) => page.evaluate(({ current, index }) => {
    const app = window.netstorm, root = app._clientGump, node = root.node(current), bounds = root.collection().bounds(current), rect = app.canvas.getBoundingClientRect();
    const horizontal = (node.menuFlags & 0x40000) !== 0, localX = horizontal ? node.itemWidth * (index + 0.5) : 20, localY = horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[index] + node.heights[index] / 2;
    return { child: node.items[index].childId ? root.createState().entries[node.items[index].childId] : 0, x: rect.left + (bounds.left + localX) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + localY) * rect.height / app._layout.logicalHeight };
  }, { current: token, index: row });
  // 메뉴의 지정 행을 누르고 하위 메뉴가 다 펼쳐질 때까지 기다리는 함수다.
  const clickRow = async (token, row) => {
    const point = await rowPoint(token, row); await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction((child) => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child, { timeout: 10000 });
    return point.child;
  };
  const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), top = await labelsOf(bar);
  const options = await clickRow(bar, top.findIndex((label) => /Options/u.test(label))), optionLabels = await labelsOf(options);
  expect(optionLabels.slice(0, 2)).toEqual(['Language', 'Frame Output']);
  const rates = await clickRow(options, 1), rateLabels = await labelsOf(rates);
  expect(rateLabels).toEqual(['Basic', 'Enhanced (Locked)']);
  expect(await page.evaluate((token) => { const node = window.netstorm._clientGump.node(token); return node.items.slice(0, node.itemCount).map((item) => [Boolean(item.flags & 4), Boolean(item.flags & 0x200)]); }, rates)).toEqual([[true, false], [false, true]]); // 용량의 미사용 칸과 실제 두 행을 구별한다.
  await clickRow(rates, 1); await page.waitForTimeout(200);
  await page.evaluate(() => window.netstorm._openTell('Patch1101.SetFrameQuality(1)'));
  await clickRow(rates, 0); await page.waitForTimeout(200);
  expect(await page.evaluate(() => window.netstorm._settings.get('frameQuality'))).toBe(0);
  expect(errors).toEqual([]);
});
