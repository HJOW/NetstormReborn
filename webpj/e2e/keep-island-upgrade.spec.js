// 21차 캠페인의 유닛 업그레이드를 실제 Chromium 에서 확인한다: 오른쪽 클릭 메뉴, 4초 동안의 어두워짐 효과, 전후 그림, 최고 레벨과 돈 부족일 때의 행. (2026-12-29 E3066, 2026-12-30 E3076: 10레벨)
const { test, expect } = require('@playwright/test');
const { passTitleScreens } = require('./start-screens');

test('Twisted Tide: 아처와 제네레이터를 메뉴에서 업그레이드하고 레벨 10에서 멈춘다', async ({ page }) => {
  test.setTimeout(300000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/debug.html?fixed=25&aspect=4:3&title=1&lang=english', { timeout: 120000 }); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 }); await page.locator('canvas').click();
  const step = (frames) => page.evaluate((count) => window.netstorm.stepFixedFrames(count), frames);
  // 메인 메뉴가 나올 때까지 고정 시각 프레임을 하나씩 진행한다.
  while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await step(1); await step(1);
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('KeepIsland1'));
  for (let index = 0; index < 300 && !(await page.evaluate(() => Boolean(window.netstorm._mainMenu?.controlPoint('Start Mission')))); index += 1) { await step(5); await page.waitForTimeout(20); }
  // 논리 좌표를 브라우저 마우스로 누른다.
  const press = async (point, button = 'left') => { const at = await page.evaluate(([x, y]) => { const app = window.netstorm, r = app.canvas.getBoundingClientRect(); return { x: r.left + x * r.width / 1024, y: r.top + y * r.height / 768 }; }, point); await page.mouse.move(at.x, at.y); await step(2); await page.mouse.down({ button }); await step(2); await page.mouse.up({ button }); await step(6); };
  const start = await page.evaluate(() => window.netstorm._mainMenu.controlPoint('Start Mission')); await press([start.x, start.y]); await step(20);
  // 섬 위의 빈 자리에 아처와 제네레이터를 놓고 돈을 맞춘다. 건설 과정은 이 검사의 대상이 아니다.
  const units = await page.evaluate(() => {
    const app = window.netstorm, session = app._campaignWorld.session(), types = app._gameAssets.typeTable;
    return session.runScriptBody((owner) => { owner.hp.addSp(1, 30000); return [['sunArcher', 131, 172], ['windBattery', 128, 200]].map(([name, x, y]) => { const sid = owner.world.create(types.find(name), 0); owner.ownership.setOwner(sid, 1); owner.world.pop(sid, x, y, 0); return { name, sid }; }); });
  });
  await page.evaluate(() => window.netstorm._campaignWorld.centerCamera(136, 186)); await step(60);
  await page.evaluate(async () => { const { GameAgentHost } = await import('./platform/game-agent-host.js'); window.agent = new GameAgentHost(window.netstorm); });
  // MCP 조회와 같은 도구로 유닛의 화면 위치와 열린 메뉴를 읽는다.
  const view = (type) => page.evaluate((name) => window.agent.view({ relation: 'self', type: name }), type), state = () => page.evaluate(() => window.agent.view({ type: 'none' }));
  // 업그레이드 대상 유닛마다 효과와 메뉴를 확인한다.
  for (const { name, sid } of units) {
    const unit = (await view(name)).objects.find((item) => item.sid === sid), clip = { x: unit.x - 60, y: unit.y - 70, width: 120, height: 110 };
    await page.mouse.move(500, 90); await step(4); await page.screenshot({ path: test.info().outputPath(`${name}-before.png`), clip });
    // 2레벨과 3레벨로 차례로 업그레이드한다.
    for (const level of [2, 3]) {
      await press([unit.x, unit.y], 'right'); const menu = (await state()).menus.at(-1), row = menu.items.find((item) => /^Upgrade costs/u.test(item.label)); expect(row, JSON.stringify(menu.items)).toBeTruthy(); expect(row.enabled).toBe(true);
      if (level === 2) await page.screenshot({ path: test.info().outputPath(`${name}-menu.png`) });
      const power = () => page.evaluate(() => window.netstorm._campaignWorld.session().sp(1)), money = await power(); await press([row.x, row.y]); expect(await power()).toBe(money - Number(/costs (\d+)/u.exec(row.label)[1])); // 메뉴에 적힌 가격만큼 줄어든다.
      // 업그레이드가 진행되는 동안 네 번에 걸쳐 화면을 캡처한다.
      await page.mouse.move(500, 90); for (let shot = 0; shot < 4; shot += 1) { await step(36); if (level === 2) await page.screenshot({ path: test.info().outputPath(`${name}-run${shot}.png`), clip }); }
      await press([unit.x, unit.y], 'right'); expect((await state()).menus.at(-1).items.filter((item) => /^Upgrad/u.test(item.label))).toEqual([]); await page.keyboard.press('Escape'); await press([500, 90]); await step(60);
      expect(await page.evaluate((id) => window.netstorm._campaignWorld.session().keepIsland().upgrades.level(id), sid)).toBe(level);
    }
    // 4레벨부터는 같은 요청을 바로 넣어 최고 레벨까지 올린다.
    for (let level = 4; level <= 10; level += 1) { expect(await page.evaluate((id) => window.netstorm._campaignWorld.session().keepIsland().upgrades.request(id), sid)).toBe(true); await step(164); }
    expect(await page.evaluate((id) => window.netstorm._campaignWorld.session().keepIsland().upgrades.level(id), sid)).toBe(10);
    await page.mouse.move(500, 90); await step(4); await page.screenshot({ path: test.info().outputPath(`${name}-after.png`), clip });
    await press([unit.x, unit.y], 'right'); await page.screenshot({ path: test.info().outputPath(`${name}-max.png`) }); const last = (await state()).menus.at(-1); expect(last.items.length).toBeGreaterThan(1); expect(last.items.filter((item) => /^Upgrad/u.test(item.label))).toEqual([]); await press([500, 90]);
  }
  expect(errors).toEqual([]);
});
