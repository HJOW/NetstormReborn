// 21차 캠페인에서 사용자가 제보한 규칙을 실제 Chromium 에서 확인한다: 덱에서 놓은 Arc Spire 의 청구액, 신전에 닿은 적의 폭발, 승리 창이 떠 있어도 흐르는 게임. (2026-12-30 E3070)
const { test, expect } = require('@playwright/test');
const { passTitleScreens } = require('./start-screens');

test('Twisted Tide: Arc Spire 는 800이 나가고, 이긴 뒤에도 게임이 멈추지 않는다', async ({ page }) => {
  test.setTimeout(300000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/debug.html?fixed=25&aspect=4:3&title=1&lang=english', { timeout: 120000 }); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 }); await page.locator('canvas').click();
  const step = (frames) => page.evaluate((count) => window.netstorm.stepFixedFrames(count), frames);
  // 메인 메뉴가 나올 때까지 고정 시각 프레임을 하나씩 진행한다.
  while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await step(1); await step(1);
  // 승리 창만 보려고 1번 스테이지를 적 두 마리짜리 한 웨이브로 바꿔 읽게 한다. 실제 스테이지를 깨는 시험이 아니다.
  await page.evaluate(() => {
    const files = window.netstorm._gameData.files, read = files.read.bind(files);
    files.read = (name) => { const bytes = read(name); if (!/keepIslandStages/iu.test(name)) return bytes; const data = JSON.parse(new TextDecoder().decode(bytes)); data.stages[0].waves = [[{ unit: 'windWalker', tier: 0, count: 2, gap: 1, delay: 0, path: 0 }]]; return new TextEncoder().encode(JSON.stringify(data)); };
    window.netstorm._beginCampaignFromDialog('KeepIsland1');
  });
  for (let index = 0; index < 300 && !(await page.evaluate(() => Boolean(window.netstorm._mainMenu?.controlPoint('Start Mission')))); index += 1) { await step(5); await page.waitForTimeout(20); }
  // 논리 좌표로 마우스를 옮기고 누른다.
  const move = async (x, y) => { const at = await page.evaluate(([left, top]) => { const rect = window.netstorm.canvas.getBoundingClientRect(); return [rect.left + left * rect.width / 1024, rect.top + top * rect.height / 768]; }, [x, y]); await page.mouse.move(...at); await step(3); return at; };
  const press = async (x, y, button = 'left') => { const at = await move(x, y); await page.mouse.click(...at, { button }); await step(8); };
  const start = await page.evaluate(() => window.netstorm._mainMenu.controlPoint('Start Mission')); await press(start.x, start.y); await step(20);
  await page.evaluate(async () => { const { GameAgentHost } = await import('./platform/game-agent-host.js'); window.agent = new GameAgentHost(window.netstorm); });
  const view = () => page.evaluate(() => window.agent.view({ limit: 1000 }));
  // 썬더 워크샾에서 생산에 넣고, 덱에서 집어 처음 허용되는 자리에 놓는다.
  const shop = (await view()).objects.find((item) => item.type === 'thunderFactory'); await press(shop.x, shop.y, 'right');
  // 워크샾 메뉴에서 지식 생산 항목과 Arc Spire를 차례로 누른다.
  for (const label of ['Put Knowledge into Production', 'Arc Spire']) { const row = (await view()).menus.flatMap((menu) => menu.items).find((item) => item.label === label); expect(row, label).toBeTruthy(); await press(row.x, row.y); }
  await page.keyboard.press('Escape'); await step(10); await page.keyboard.press('Escape'); await step(400);
  // 섬 옆에 제네레이터를 하나 두어 지을 수 있게 한다.
  await page.evaluate(() => { const app = window.netstorm; app._campaignWorld.session().runScriptBody((owner) => { const sid = owner.world.create(app._gameAssets.typeTable.find('thunderBattery'), 0); owner.ownership.setOwner(sid, 1); owner.world.pop(sid, 144, 152, 0); }); }); await step(60);
  const card = (await view()).deck.find((item) => item.type === 'thunderFence'); expect(card.cost).toBe(800); await press(card.x, card.y); let place = null;
  // 후보 위치를 차례로 시험해 Arc Spire를 놓을 수 있는 자리를 찾는다.
  for (const [x, y] of [[600, 220], [700, 300], [560, 160], [500, 500], [600, 600]]) { await move(x, y); place = (await page.evaluate(() => window.agent.placementCandidates({ radius: 9, limit: 50 }))).candidates[0] ?? null; if (place) break; }
  expect(place).toBeTruthy(); await press(place.x, place.y); await step(20); expect((await view()).stormPower).toBe(1200);
  // 첫 웨이브를 바로 시작하고 두 적이 신전에 닿을 때까지 둔다.
  await page.evaluate(() => window.netstorm._campaignWorld.session().keepIsland().startNow());
  const temple = (await view()).objects.find((item) => item.type === 'rainVortex'); let shots = 0;
  // 승리 창이 뜰 때까지 진행하며 신전에 닿는 순간을 캡처한다.
  for (let index = 0; index < 600 && !(await view()).dialogOpen; index += 1) {
    const enemies = (await view()).objects.filter((item) => item.relation === 'enemy'); await step(enemies.some((item) => item.cellY > 157) ? 3 : 10);
    if (enemies.some((item) => item.cellY > 159) && shots < 8) { await page.screenshot({ path: test.info().outputPath(`hit${shots}.png`), clip: { x: temple.x - 130, y: temple.y - 130, width: 260, height: 210 } }); shots += 1; }
  }
  const before = await view(); expect(before.dialogOpen).toBe(true); expect(before.paused).toBe(false); await step(200); const after = await view(); await page.screenshot({ path: test.info().outputPath('won.png') });
  expect(after.dialogOpen).toBe(true); expect(after.gameSeconds - before.gameSeconds).toBeGreaterThan(4); expect(errors).toEqual([]);
});
