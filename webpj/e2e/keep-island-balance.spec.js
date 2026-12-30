// 21차 캠페인의 난이도별 시작 자금, 아크 스파이어 업그레이드, 업그레이드한 유닛의 회수를 실제 Chromium 의 메뉴로 확인한다. (2026-12-30 E3080)
const { test, expect } = require('@playwright/test');
const { passTitleScreens } = require('./start-screens');

// 고정 시각으로 메인 메뉴까지 가고 도우미를 돌려준다. difficulty 는 옵션 값(1 쉬움, 2 보통, 3 어려움, 4 아주 쉬움, 5 아주 어려움)이다.
async function open(page, difficulty) {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript((value) => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, difficulty: value } })), difficulty);
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/debug.html?fixed=25&aspect=4:3&title=1&lang=english', { timeout: 120000 }); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 }); await page.locator('canvas').click();
  const step = (frames) => page.evaluate((count) => window.netstorm.stepFixedFrames(count), frames);
  // 메인 메뉴가 나올 때까지 고정 시각 프레임을 하나씩 진행한다.
  while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await step(1); await step(1);
  const press = async (point, button = 'left') => { const at = await page.evaluate(([x, y]) => { const app = window.netstorm, r = app.canvas.getBoundingClientRect(); return { x: r.left + x * r.width / 1024, y: r.top + y * r.height / 768 }; }, point); await page.mouse.click(at.x, at.y, { button }); await step(12); };
  // 이름이 보일 때까지 진행한 뒤 그 단추를 누른다.
  const button = async (label) => { for (let index = 0; index < 300 && !(await page.evaluate((text) => Boolean(window.netstorm._mainMenu?.controlPoint(text)), label)); index += 1) { await step(5); await page.waitForTimeout(20); } const at = await page.evaluate((text) => window.netstorm._mainMenu.controlPoint(text), label); await press([at.x, at.y]); };
  const power = () => page.evaluate(() => window.netstorm._campaignWorld.session().sp(1));
  return { errors, step, press, button, power };
}

test('Twisted Tide: 시작 자금은 난이도를 따르고, 다시 시작하면 그때의 난이도를 쓴다', async ({ page }) => {
  test.setTimeout(240000); const { errors, step, button, power } = await open(page, 4);
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('KeepIsland1')); await button('Start Mission'); await step(20); expect(await power()).toBe(3000);
  // 진행 중에 난이도를 바꿔도 지금 판은 그대로이고, 다시 시작하면 바뀐다.
  for (const [value, money] of [[5, 1000], [3, 1500], [1, 2500], [2, 2000]]) {
    const before = await power(); await page.evaluate((next) => window.netstorm._settings.set('difficulty', next), value); await step(20); expect(await power()).toBe(before);
    await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'MissionRestart', argument: '' })); await button('Start Mission'); await step(20); expect(await power()).toBe(money);
    expect(await page.evaluate(() => window.netstorm._keepIslandPlan.difficulty)).toBe([1, 2, 3, 0, 4][value - 1]); // 적 HP 도 같은 난이도를 쓴다.
  }
  expect(errors).toEqual([]);
});

test('Twisted Tide: 아크 스파이어를 메뉴에서 올리고, 올린 유닛을 회수하면 들어간 돈의 25%를 받는다', async ({ page }) => {
  test.setTimeout(240000); const { errors, step, press, button, power } = await open(page, 2);
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('KeepIsland1')); await button('Start Mission'); await step(20);
  // 섬의 빈 자리에 스파이어 두 기와 아처를 놓는다. 건설 과정은 이 검사의 대상이 아니다.
  const units = await page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.typeTable; return app._campaignWorld.session().runScriptBody((owner) => { owner.hp.addSp(1, 30000); return [['thunderFence', 128, 172], ['thunderFence', 134, 172], ['sunArcher', 128, 200]].map(([name, x, y]) => { const sid = owner.world.create(types.find(name), 0); owner.ownership.setOwner(sid, 1); owner.world.pop(sid, x, y, 0); return { name, sid }; }); }); });
  await page.evaluate(() => window.netstorm._campaignWorld.centerCamera(136, 186)); await step(60);
  await page.evaluate(async () => { const { GameAgentHost } = await import('./platform/game-agent-host.js'); window.agent = new GameAgentHost(window.netstorm); });
  // 유닛을 오른쪽 클릭해 열린 메뉴에서 이름이 맞는 행을 돌려준다.
  const menu = async ({ name, sid }) => { const unit = (await page.evaluate((type) => window.agent.view({ relation: 'self', type }), name)).objects.find((item) => item.sid === sid); await press([unit.x, unit.y], 'right'); const items = (await page.evaluate(() => window.agent.view({ type: 'none' }))).menus.at(-1).items; return (pattern) => items.find((item) => pattern.test(item.label)); };
  const number = (row) => Number(/(\d+)/u.exec(row.label)[1]);
  // 두 기 모두 메뉴에 보이는 가격대로 한 레벨씩 올린다. 진행 중에 연 메뉴의 회수 금액에는 방금 낸 값이 없다.
  for (const unit of units) {
    const row = await menu(unit), up = row(/^Upgrade costs/u), cost = unit.name === 'sunArcher' ? 200 : 800; expect(number(up)).toBe(cost); expect(number(row(/^Salvage gains/u))).toBe(cost / 4);
    if (unit === units[0]) await page.screenshot({ path: test.info().outputPath('arc-spire-menu.png') });
    const money = await power(); await press([up.x, up.y]); expect(money - await power()).toBe(cost);
    const busy = await menu(unit); expect(number(busy(/^Salvage gains/u))).toBe(cost / 4); expect(busy(/^Upgrade costs/u)).toBeUndefined(); await page.keyboard.press('Escape'); await press([500, 90]); await step(170);
  }
  await page.screenshot({ path: test.info().outputPath('arc-spire-level2.png') });
  // 실제 게임의 정기로 두 스파이어 사이의 적이 한 번에 받는 피해다. 둘 다 2레벨이면 45의 105%, 한쪽만 3레벨이어도 그대로, 둘 다 3레벨이면 110%다.
  const enemy = await page.evaluate(() => { const app = window.netstorm; return app._campaignWorld.session().runScriptBody((owner) => { const sid = owner.world.create(app._gameAssets.typeTable.find('bulf'), 0); owner.ownership.setOwner(sid, 2); owner.world.pop(sid, 131, 172, 0); return sid; }); });
  const zap = async () => { const hp = () => page.evaluate((sid) => window.netstorm._campaignWorld.session().runScriptBody((owner) => { const raw = owner.core.pool.slot(sid); return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getInt32(26, true); }), enemy), start = await hp(); for (let frame = 0; frame < 120; frame += 1) { await step(1); const now = await hp(); if (now < start) return start - now; } return 0; };
  const raise = async (unit) => { expect(await page.evaluate((sid) => window.netstorm._campaignWorld.session().keepIsland().upgrades.request(sid), unit.sid)).toBe(true); await step(170); };
  expect(await zap()).toBe(47); await raise(units[0]); expect(await zap()).toBe(47); await raise(units[1]); expect(await zap()).toBe(49);
  await page.evaluate((sid) => window.netstorm._campaignWorld.session().runScriptBody((owner) => owner.world.destroy(sid, 0)), enemy);
  // 끝난 뒤에는 들어간 돈의 25%를 메뉴에 적힌 그대로 받고 유닛이 사라진다.
  for (const unit of [units[0], units[2]]) {
    const row = (await menu(unit))(/^Salvage gains/u), refund = unit.name === 'sunArcher' ? 100 : 640; expect(number(row)).toBe(refund); const money = await power(); await press([row.x, row.y]); await step(30); expect(await power() - money).toBe(refund); // 아처 200+200, 스파이어 800+800+960의 25%다.
    expect(await page.evaluate((sid) => window.netstorm._campaignWorld.session().world().objects().some((item) => item.sid === sid), unit.sid)).toBe(false);
  }
  expect(errors).toEqual([]);
});
