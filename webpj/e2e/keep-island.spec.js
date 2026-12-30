// 21차 캠페인 "Twisted Tide" 를 실제 Chromium 에서 처음부터 끝까지 확인한다: 캠페인 창 → 스테이지 목록(순서 잠금) → 시작 배치·카운트다운 → Game 메뉴의 다음 웨이브 → 승리 창·진행 저장 → 다음 스테이지.
// 웨이브 수만 자료 응답에서 하나로 줄인다. 그 밖의 규칙과 화면은 배포 자료 그대로다. (2026-12-29 E3057)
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

// 첫 웨이브의 앞 한 무리만 남긴 자료로 게임을 열고 메인 메뉴까지 간다. 오류 목록을 돌려준다.
async function openGame(page) {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript(() => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })); });
  await page.route('**/keepIslandStages.json', async (route) => {
    const response = await route.fetch(), data = await response.json(), length = (await response.body()).length;
    // 각 스테이지를 적 한 마리짜리 한 웨이브로 줄인다.
    for (const stage of data.stages) stage.waves = [stage.waves[0].slice(0, 1)];
    await route.fulfill({ response, body: JSON.stringify(data).padEnd(length) });
  });
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3&lang=english');
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
  return errors;
}

// 이 스테이지가 시작되어 화면이 나올 때까지 기다린다.
async function waitStage(page, name) {
  await page.waitForFunction((stage) => { const app = window.netstorm, current = app?._clientGuide?.current(); return current?.script.name === stage && app._campaignDisplayActive() && current.runtime.gate.started === 1; }, name, { timeout: 60000 });
}

test('Twisted Tide: 목록에서 시작해 이기고 다음 스테이지가 열린다', async ({ page }) => {
  test.setTimeout(180000);
  const errors = await openGame(page);
  await clickLabel(page, 'Campaign');
  // 캠페인 창의 맨 아래 항목이며 바로 위는 구분선이다.
  const body = await page.evaluate(() => { const app = window.netstorm; return app._gameData.presentTellBody('UCampaign', app._gameData.findTellSection('UCampaign')).split('\n').filter((line) => line.startsWith('$Menu=')); });
  expect(body.at(-1)).toContain('KeepIsland'); expect(body.at(-2)).toContain('offical5sep');
  await clickLabel(page, 'Twisted Tide');
  // 아직 아무것도 깨지 않았으므로 둘째 스테이지부터는 고를 수 있는 항목이 아니다.
  await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.controlPoint('1 First Footsteps')), null, { timeout: 30000 });
  expect(await page.evaluate(() => window.netstorm._mainMenu.controlPoint('2 The Winding Road') ?? null)).toBeNull();
  await clickLabel(page, '1 First Footsteps'); await waitStage(page, 'KeepIsland1');
  await clickLabel(page, 'Start Mission'); await page.waitForTimeout(1500);
  const started = await page.evaluate(() => { const app = window.netstorm, session = app._campaignWorld.session(), types = app._gameAssets.typeTable, allowed = session.runScriptBody((owner) => owner).production; return {
    text: app._keepIslandGump.text(), sp: session.sp(1), banned: ['rainFence', 'rainWalker', 'sunAviary', 'sunBlocker', 'windBlocker', 'thunderBlocker', 'rainBlocker', 'sunFence'].map((name) => allowed.allowed(types.find(name))), open: allowed.allowed(types.find('thunderFence')),
    minimum: app._clientGameplay.camera().target().minimumY, hidden: app._keepIslandPlan.stage.hiddenRows }; });
  expect(started.text).toMatch(/^Wave 1 of 1\nNext wave in 2:5\d$/u); expect(started.sp).toBe(2000); expect(started.banned).toEqual(Array(8).fill(false)); expect(started.open).toBe(true); expect(started.minimum).toBe(started.hidden * 11);
  // 위로 끝까지 올려도 가려진 구역이 보이지 않는다.
  const top = await page.evaluate(() => { const app = window.netstorm; app._campaignWorld.centerCamera(136, 1); return new Promise((resolve) => setTimeout(() => resolve(app._clientGameplay.camera().snapshot().pixels.y + app._campaignWorld.mapView().top), 1500)); });
  expect(top).toBeGreaterThanOrEqual(started.minimum);
  // ESC 로 연 Game 메뉴의 마지막 행으로 첫 카운트다운을 건너뛴다.
  await page.keyboard.press('Escape'); await page.waitForTimeout(700); await page.mouse.click(108, 8); await page.waitForTimeout(700); await page.mouse.click(130, 106);
  await page.waitForFunction(() => window.netstorm._keepIslandStatus?.phase === 'wave', null, { timeout: 10000 });
  // 보이는 곳까지 나온 적을 실제 피해로 없앤다. 가려진 구역에서는 같은 피해가 듣지 않는다.
  await page.waitForFunction(() => { const app = window.netstorm, session = app._campaignWorld.session(), island = session.keepIsland(); session.runScriptBody((owner) => { for (const sid of island.enemies) owner.developerDamage(sid, 100000, 1, 0); }); return island.waves.phase === 'won' && Boolean(app._mainMenu.dialog); }, null, { timeout: 90000 });
  const won = await page.evaluate(() => { const app = window.netstorm, island = app._campaignWorld.session().keepIsland(); return { kills: island.waves.kills, body: app._presentTellBody('Succeeded', app._clientGuide.current().script.section('Succeeded')), done: app._gameData.getInt('DoneKeepIsland1'), stored: localStorage.getItem('netstorm.progress') }; });
  expect(won.kills).toBeGreaterThan(0); expect(won.body).toContain(String(won.kills)); expect(won.body).not.toContain('%KEEP_'); expect(won.done).toBe(1); expect(won.stored).toMatch(/DoneKeepIsland1/iu);
  await clickLabel(page, 'Next Mission'); await waitStage(page, 'KeepIsland2');
  expect(errors).toEqual([]);
});

test('Twisted Tide: 지식 목록에 금지 유닛이 없고, 패배 뒤 다시 시작하며, 초기화하면 진행이 지워진다', async ({ page }) => {
  test.setTimeout(240000);
  const errors = await openGame(page);
  await page.evaluate(() => { window.netstorm._gameData.set('DoneKeepIsland1', 1); window.netstorm._gameData.set('DoneKeepIsland2', 1); });
  await clickLabel(page, 'Campaign'); await clickLabel(page, 'Twisted Tide'); await clickLabel(page, '3 The Long March'); await waitStage(page, 'KeepIsland3');
  await clickLabel(page, 'Start Mission'); await page.waitForTimeout(1000);
  // 워크샾과 신전 메뉴가 읽는 플레이어의 실제 지식 목록이다.
  const labels = await page.evaluate(() => {
    const app = window.netstorm, session = app._campaignWorld.session(), types = app._gameAssets.typeTable;
    return session.runScriptBody((owner) => { const names = [];
      // 보유한 기술의 TYPE 이름을 소문자로 모은다.
      for (const definition of types.definitions) if (definition && owner.core.types.length > types.find(definition.name) && types.find(definition.name) > 0 && owner.technology.find(1, types.find(definition.name))) names.push(definition.name.toLowerCase()); return names; });
  });
  expect(labels).toContain('windbattery'); expect(labels).toContain('thunderfence');
  // 금지된 유닛 이름이 생산 목록에 없는지 확인한다.
  for (const name of ['rainfence', 'rainwalker', 'sunaviary', 'sunblocker', 'windblocker', 'thunderblocker', 'rainblocker', 'sunfence']) expect(labels).not.toContain(name);
  // 화면은 신전에서 시작하고, 고향 보기(H)와 사제 보기(P)는 사제가 없어도 오류 없이 신전 근처에 머문다.
  const centre = () => page.evaluate(() => { const app = window.netstorm, pixels = app._clientGameplay.camera().snapshot().pixels, view = app._campaignWorld.mapView(), temple = app._keepIslandPlan.stage.temple; return Math.abs(pixels.y + (view.top + view.bottom) / 2 - temple[1] * 11) < 120 && Math.abs(pixels.x + (view.left + view.right) / 2 - temple[0] * 16) < 120; });
  expect(await centre()).toBe(true); await page.keyboard.press('h'); await page.waitForTimeout(300); expect(await centre()).toBe(true); await page.keyboard.press('p'); await page.waitForTimeout(300);
  // 신전이 무너지면 바로 패배 창이 열리고 진행 값은 생기지 않는다.
  await page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), island = session.keepIsland(); session.runScriptBody((owner) => owner.developerDamage(island.temple, 1000000, 1, 0)); });
  await clickLabel(page, 'Continue'); await page.waitForTimeout(700);
  expect(await page.evaluate(() => window.netstorm._gameData.getInt('DoneKeepIsland3'))).toBe(0);
  const retry = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.map((button) => button.label)); test.info().annotations.push({ type: 'retry', description: retry.join('|') });
  await clickLabel(page, retry[0]);
  await page.waitForFunction(() => { const app = window.netstorm; return app._campaignDisplayActive() && app._keepIslandStatus?.phase === 'countdown' && app._campaignWorld.session().keepIsland().temple > 0 && app._mainMenu.dialog; }, null, { timeout: 60000 });
  await clickLabel(page, 'Start Mission'); await page.waitForTimeout(1000);
  expect(await page.evaluate(() => { const app = window.netstorm; return [app._keepIslandStatus.wave, app._campaignWorld.session().sp(1), app._keepIslandGump.text().split('\n').length]; })).toEqual([1, 2000, 2]);
  // 미션을 떠나면 표시 줄이 사라지고 다른 미션에는 이 캠페인의 규칙이 남지 않는다.
  await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'MissionBegin', argument: 'Tutorial1' })); await waitStage(page, 'Tutorial1');
  expect(await page.evaluate(() => { const app = window.netstorm, session = app._campaignWorld.session(); return [app._keepIslandPlan, app._keepIslandGump, session.keepIsland(), app._clientGameplay.camera().target().minimumY]; })).toEqual([null, null, null, 0]);
  // Reset All 은 이 캠페인의 진행도 지운다.
  await page.evaluate(() => { window.netstorm._openTell('Patch1101.ResetAll'); window.netstorm._openTell('Patch1101.ResetAllConfirmed'); });
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' && !/KeepIsland/iu.test(localStorage.getItem('netstorm.progress') ?? ''), null, { timeout: 60000 });
  expect(errors).toEqual([]);
});

// 여섯 스테이지에 들어가 조정한 시작 자금·먼 간헐천·두 배 경로와 적의 이동을 본다. 승리나 패배까지 가지 않는다. (2026-12-29 E3065)
test('Twisted Tide: 여섯 스테이지의 시작 자금·간헐천·경로와 첫 적의 이동', async ({ page }) => {
  test.setTimeout(600000);
  const errors = await openGame(page), stages = require('../../assets/keep-your-island/stages.json').stages;
  // 스테이지마다 시작해 신전·간헐천 배치를 읽는다.
  for (const stage of stages) {
    await page.evaluate((name) => window.netstorm._beginCampaignFromDialog(name), stage.id); await waitStage(page, stage.id); await clickLabel(page, 'Start Mission'); await page.waitForTimeout(800);
    const found = await page.evaluate(() => {
      const app = window.netstorm, session = app._campaignWorld.session(), types = app._gameAssets.typeTable, objects = session.world().objects().map((row) => row.object);
      const temple = objects.find((item) => item.type === types.find('rainVortex')), geysers = objects.filter((item) => item.type === types.find('geyser'));
      return { sp: session.sp(1), geysers: geysers.map((item) => Math.hypot(item.x - 1 - temple.x + 3.5, item.y - 1 - temple.y + 3.5)), hidden: app._keepIslandPlan.stage.hiddenRows };
    });
    expect(found.sp).toBe(2000); expect(found.geysers.length).toBe(stage.geysers.length); expect(Math.min(...found.geysers)).toBeGreaterThanOrEqual(48);
    await page.screenshot({ path: test.info().outputPath(stage.id + '-start.png') });
    // 간헐천 하나를 화면에 놓고 찍은 뒤, 카운트다운을 건너뛰어 첫 적이 가려진 구역을 벗어나 다리를 걷는 것까지 본다.
    await page.evaluate(([x, y]) => window.netstorm._campaignWorld.centerCamera(x, y), stage.geysers[0]); await page.waitForTimeout(700); await page.screenshot({ path: test.info().outputPath(stage.id + '-geyser.png') });
    await page.evaluate(() => { const island = window.netstorm._campaignWorld.session().keepIsland(); island.startNow(); });
    await page.waitForFunction((rows) => { const session = window.netstorm._campaignWorld.session(), core = session.core(); return session.keepIsland().enemies.some((sid) => { const raw = core.pool.slot(sid); return new DataView(raw.buffer, raw.byteOffset).getFloat32(18, true) > rows + 2; }); }, stage.hiddenRows, { timeout: 60000 });
    const enemy = await page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), raw = session.core().pool.slot(session.keepIsland().enemies[0]), view = new DataView(raw.buffer, raw.byteOffset); const at = [view.getFloat32(14, true), view.getFloat32(18, true)]; window.netstorm._campaignWorld.centerCamera(...at); return at; });
    await page.waitForTimeout(600); await page.screenshot({ path: test.info().outputPath(stage.id + '-enemy.png') }); console.log(stage.id, JSON.stringify(found), enemy.map(Math.round));
    await page.evaluate(() => window.netstorm._leaveCampaignMission()); await page.waitForTimeout(500);
  }
  expect(errors).toEqual([]);
});
