// 21차 캠페인 "Twisted Tide" 의 승패 창 실적, 패배 연출, 무한 모드를 실제 Chromium 에서 본다.
// 사용(webpj 폴더): npx playwright test keep-island-endless.spec.js. 웨이브를 기다리지 않도록 보이는 적과 신전에 실제 피해를 주어 진행한다. (2027-01-01 WB04-E3093)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

// 언어별 목록 대본의 문구를 읽는다. 게임이 쓰는 공통 자료 그대로다.
function words(language) { const text = fs.readFileSync(path.resolve(__dirname, `../../assets/keep-your-island/${language}/KeepIsland.${language}`), 'utf8'); return Object.fromEntries([...text.matchAll(/^(text\w+) = "(.*)"$/gmu)].map((match) => [match[1], match[2]])); }
const fill = (template, value) => template.replace('%1', String(value)); // 문구의 %1 을 채운다.
// 메인 메뉴까지 연다. 진행 값(progress)을 미리 넣을 수 있다.
async function open(page, language, progress = {}) {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript((values) => { if (localStorage.getItem('netstorm.settings')) return; localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } })); localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values })); }, progress);
  await page.setViewportSize({ width: 1280, height: 720 }); await page.goto('/?lang=' + language); const { enterMainMenu } = await import('../../tools/testing/enter-main-menu.mjs'); await enterMainMenu(page); return errors;
}
// 단추나 목록 행을 글자로 찾아 누른다.
async function press(page, label) {
  const handle = await page.waitForFunction((text) => { const app = window.netstorm, point = app._mainMenu?.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return point && { x: rect.left + point.x * rect.width / app._mainMenu.width, y: rect.top + point.y * rect.height / app._mainMenu.height }; }, label, { timeout: 20000 });
  const point = await handle.jsonValue(); await page.mouse.click(point.x, point.y, { delay: 60 });
}
const rows = (page) => page.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items.map((item) => ({ label: (item.fragments ?? []).map((part) => part.picture ? '' : String.fromCharCode(...(part.bytes ?? []))).join('').trim(), name: item.command?.argument ?? null, disabled: Boolean(item.disabled) })) ?? []); // 떠 있는 창의 목록 행이다.
const list = async (page) => { await press(page, await page.evaluate(() => window.netstorm._resources.translate('Campaign'))); const title = await page.evaluate(() => { const app = window.netstorm, name = app._gameData.files.read(`\\D\\KeepIsland.${app._gameData.language}`); return /title = "(.*?)"/u.exec(new TextDecoder().decode(name))[1]; }); await press(page, title); await expect.poll(async () => (await rows(page)).length).toBeGreaterThan(5); await page.waitForTimeout(200); }; // 스테이지 목록 창을 연다.
// 스테이지를 시작하고 첫 안내를 닫는다.
async function start(page, name) {
  await page.evaluate((stage) => window.netstorm._beginCampaignFromDialog(stage), name); await page.waitForFunction((stage) => { const app = window.netstorm, current = app._clientGuide?.current(); return current?.script.name === stage && app._campaignDisplayActive() && current.runtime.gate.started === 1 && app._mainMenu.dialog?.buttons?.length; }, name, { timeout: 60000 });
  await press(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons[0].label)); await page.waitForTimeout(600);
}
const wreck = (page) => page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), island = session.keepIsland(); session.runScriptBody((owner) => owner.developerDamage(island.temple, 1000000, 1, 0)); return island.waves.money; }); // 신전을 무너뜨리고 그 순간의 금액을 준다.
const waves = (page) => page.evaluate(() => { const { phase, wave, kills, money, elapsed } = window.netstorm._campaignWorld.session().keepIsland().waves; return { phase, wave, kills, money, elapsed }; });
const body = (page) => page.evaluate(() => { const text = window.netstorm._mainMenu.dialog.body; return [...text.hardLines, text.pending].flat().map((part) => part.picture ? '' : String.fromCharCode(...(part.bytes ?? []))).join('\n'); }); // 떠 있는 창의 본문 글자다.
// 카운트다운을 건너뛰고 나온 적을 모두 지워 다음 웨이브로 넘어간다.
async function clearWave(page) { await page.evaluate(() => window.netstorm._openTell('Patch1101.KeepIslandNextWave')); await page.waitForFunction(() => { const session = window.netstorm._campaignWorld.session(), island = session.keepIsland(); if (island.waves.phase === 'countdown') return true; if (island.waves.elapsed >= 0) island.waves.advance(200); session.runScriptBody((owner) => { for (const sid of island.enemies) owner.world.destroy(sid, 0); }); return false; }, null, { polling: 50, timeout: 30000 }); }
test.setTimeout(120000);

test('패배하면 유닛이 모두 부서진 뒤 실적이 든 창이 뜬다', async ({ page }) => {
  const errors = await open(page, 'english'), text = words('english'); await start(page, 'KeepIsland1');
  const units = () => page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), core = session.core(); let count = 0; for (let sid = 2; sid < core.pool.capacity; sid += 1) { const raw = core.pool.slot(sid); if (!(raw[11] & 3) && raw[34] === 1 && raw[10] !== 70 && raw[10] !== 82 && core.types[raw[10]]?.maxHitPoints > 0) count += 1; } return count; });
  await page.evaluate(() => window.netstorm._campaignWorld.session().runScriptBody((owner) => { const types = window.netstorm._gameAssets.typeTable, [x, y] = window.netstorm._keepIslandPlan.stage.temple; for (const [name, left, top] of [['sunArcher', -12, 6], ['thunderCannon', -2, 9], ['windBattery', 4, 6]]) { const sid = owner.world.create(types.find(name), 0); owner.ownership.setOwner(sid, 1); owner.world.pop(sid, x + left, y + top, 0); } })); await page.waitForTimeout(400);
  expect(await units()).toBe(8); const money = await wreck(page); expect(money).toBe(2000); await page.waitForTimeout(900); expect(await page.evaluate(() => window.netstorm._mainMenu.dialog)).toBe(null); await page.screenshot({ path: test.info().outputPath('falling.png') });
  await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 9000 }); expect(await units()).toBe(0); await page.waitForTimeout(300); await page.screenshot({ path: test.info().outputPath('failed.png') });
  const shown = await body(page), last = await waves(page); expect(last).toMatchObject({ phase: 'lost', wave: 0, kills: 0, money: 2000 }); for (const line of [fill(text.textKills, 0), fill(text.textMoney, 2000), fill(text.textReached, 1)]) expect(shown).toContain(line); expect(shown).toMatch(/Play time: 0:\d\d/u); expect(shown).not.toContain(text.textBest.slice(0, 9));
  await press(page, 'Continue'); await page.waitForTimeout(500); const retry = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.map((button) => button.label)); await press(page, retry[0]); // 다시 시작하면 연출이 남지 않는다.
  await page.waitForFunction(() => { const app = window.netstorm, island = app._campaignDisplayActive() && app._campaignWorld?.session().keepIsland(); return island && island.waves.phase === 'countdown' && island.temple > 0 && app._mainMenu.dialog; }, null, { timeout: 60000 }); await press(page, 'Start Mission'); await page.waitForTimeout(2500); expect(await waves(page)).toMatchObject({ phase: 'countdown', money: null }); expect(await units()).toBe(5); expect(errors).toEqual([]);
});

test('승리 창에 이긴 순간의 스톰파워가 나온다', async ({ page }) => {
  await page.route('**/keepIslandStages.json', async (route) => { const response = await route.fetch(), data = await response.json(), length = (await response.body()).length; for (const stage of data.stages) stage.waves = [stage.waves[0].slice(0, 1)]; await route.fulfill({ response, body: JSON.stringify(data).padEnd(length) }); }); // 한 웨이브만 남긴다.
  const errors = await open(page, 'korean'), text = words('korean'); await start(page, 'KeepIsland1'); await page.evaluate(() => window.netstorm._openTell('Patch1101.KeepIslandNextWave'));
  await page.waitForFunction(() => { const session = window.netstorm._campaignWorld.session(), island = session.keepIsland(); session.runScriptBody((owner) => { for (const sid of island.enemies) owner.developerDamage(sid, 100000, 1, 0); }); return island.waves.phase === 'won' && Boolean(window.netstorm._mainMenu.dialog); }, null, { timeout: 70000 }); await page.waitForTimeout(300);
  const last = await waves(page), shown = await body(page); expect(last.money).toBeGreaterThan(2000); expect(shown).toContain(fill(text.textMoney, last.money)); expect(shown).toContain(fill(text.textKills, last.kills)); await page.screenshot({ path: test.info().outputPath('won.png') }); expect(errors).toEqual([]);
});

test('무한 모드는 1스테이지를 깨면 열리고 40번째를 넘어 이어지며 최고 웨이브를 기억한다', async ({ page }) => {
  const errors = await open(page, 'english', {}), text = words('english'); await list(page); let row = (await rows(page)).at(-1); expect(row.label).toContain(text.textEndless); expect(row.disabled || !row.name).toBe(true); await page.screenshot({ path: test.info().outputPath('locked.png') });
  await page.evaluate(() => { window.netstorm._mainMenu.setDialog(null); window.netstorm._gameData.set('DoneKeepIsland1', 1); }); await list(page); row = (await rows(page)).at(-1); expect(row).toMatchObject({ disabled: false, name: 'KeepIsland7' }); await press(page, text.textEndless);
  await page.waitForFunction(() => { const app = window.netstorm; return app._clientGuide?.current()?.script.name === 'KeepIsland7' && app._campaignDisplayActive() && app._mainMenu.dialog?.buttons?.length; }, null, { timeout: 60000 }); await page.waitForTimeout(400); await page.screenshot({ path: test.info().outputPath('briefing.png') }); await press(page, 'Start Mission'); await page.waitForTimeout(800);
  expect(await page.evaluate(() => window.netstorm._keepIslandGump.text())).toMatch(/^Wave 1\nNext wave in (?:3:00|2:5\d)$/u); await page.screenshot({ path: test.info().outputPath('start.png') });
  for (let wave = 1; wave <= 43; wave += 1) await clearWave(page); await page.waitForTimeout(300); expect(await page.evaluate(() => [window.netstorm._keepIslandGump.text().split('\n')[0], window.netstorm._gameData.getInt('DoneKeepIsland7')])).toEqual(['Wave 44', 43]); // 기록은 시작한 웨이브까지다.
  await page.evaluate(() => window.netstorm._openTell('Patch1101.KeepIslandNextWave')); await page.waitForFunction(() => window.netstorm._campaignWorld.session().keepIsland().enemies.length > 3, null, { timeout: 30000 }); await page.waitForTimeout(500); expect(await page.evaluate(() => window.netstorm._keepIslandGump.text())).toMatch(/^Wave 44\nEnemies left: \d+$/u);
  await wreck(page); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 9000 }); await page.waitForTimeout(300); const shown = await body(page); for (const line of [fill(text.textReached, 44), fill(text.textBest, 44)]) expect(shown).toContain(line); await page.screenshot({ path: test.info().outputPath('endless-failed.png') });
  await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'LeaveBattle', argument: '0' })); await page.waitForFunction(() => !window.netstorm._campaignWorld); await list(page); expect((await rows(page)).at(-1).label).toContain(fill(text.textEndlessBest, 44)); await page.screenshot({ path: test.info().outputPath('best.png') });
  await page.reload(); const { enterMainMenu } = await import('../../tools/testing/enter-main-menu.mjs'); await enterMainMenu(page); expect(await page.evaluate(() => window.netstorm._gameData.getInt('DoneKeepIsland7'))).toBe(44); expect(errors).toEqual([]);
});

// 여섯 언어에서 목록, 시작 안내, 패배 창을 그린다.
for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) test(`무한 모드의 글자: ${language}`, async ({ page }) => {
  const errors = await open(page, language, { DoneKeepIsland1: '1', DoneKeepIsland7: '12' }); await list(page); await page.screenshot({ path: test.info().outputPath('list.png') }); await page.evaluate(() => window.netstorm._mainMenu.setDialog(null));
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('KeepIsland7')); await page.waitForFunction(() => { const app = window.netstorm; return app._clientGuide?.current()?.script.name === 'KeepIsland7' && app._campaignDisplayActive() && app._mainMenu.dialog?.buttons?.length; }, null, { timeout: 60000 }); await page.waitForTimeout(400); await page.screenshot({ path: test.info().outputPath('briefing.png') });
  await press(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons[0].label)); await page.waitForTimeout(600); await page.screenshot({ path: test.info().outputPath('status.png') }); await wreck(page); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 9000 }); await page.waitForTimeout(300); await page.screenshot({ path: test.info().outputPath('failed.png') }); expect(errors).toEqual([]);
});
