// Players ▸ 상대 ▸ Send Money ▸ Send All(모두 보내기)을 실제 Chromium 에서 메뉴 클릭으로 실행해, 확인 창의 Yes 뒤에 SP 전액이 상대 AI 지갑으로 가는지 확인한다.
// 미션의 이 항목은 다른 송금 항목과 달리 `Tell` 명령(0x02000095)에 Player 메뉴의 정적 asksend 토큰을 싣는다. 토큰을 해석하지 않아 확인 창이 열리지 않던 사용자 제보(2026-12-10)의 회귀 시험이다. (2026-12-10 WB04-E1875)
const { test, expect } = require('@playwright/test');

// 실제 돌 버튼의 논리 좌표를 브라우저 마우스 좌표로 바꿔 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => { const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height }; }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 메뉴 토큰의 항목을 [번호, 하위 토큰, 명령, 인자] 로 읽는다.
const rowsOf = (page, token) => page.evaluate((current) => {
  const root = window.netstorm._clientGump, node = root.node(current);
  return node.items.slice(0, node.itemCount).map((item, index) => ({ index, child: item.childId ? root.createState().entries[item.childId] : 0, command: item.command >>> 0, parameter: item.parameter >>> 0 }));
}, token);

// 메뉴 한 줄을 눌러 하위 메뉴가 있으면 펼쳐질 때까지 기다리고 그 토큰을 돌려준다(가로 막대는 항목 폭×번호, 세로 메뉴는 저장된 offset).
async function clickRow(page, token, index) {
  const point = await page.evaluate(({ current, row }) => {
    const app = window.netstorm, root = app._clientGump, node = root.node(current), bounds = root.collection().bounds(current), rect = app.canvas.getBoundingClientRect();
    const horizontal = (node.menuFlags & 0x40000) !== 0, localX = horizontal ? node.itemWidth * (row + 0.5) : 20, localY = horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2;
    return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + localX) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + localY) * rect.height / app._layout.logicalHeight };
  }, { current: token, row: index });
  await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
  if (point.child) await page.waitForFunction((child) => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child, { timeout: 10000 });
  return point.child;
}

// 안내 창이 3초 동안 새로 열리지 않을 때까지 마지막 단추를 눌러 닫는다.
async function closeDialogs(page) {
  // 안내 창이 연속 여섯 번 확인에서 없을 때까지 닫는다.
  for (let quiet = 0; quiet < 6;) {
    const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null);
    if (label === null) { quiet += 1; await page.waitForTimeout(500); continue; }
    quiet = 0; await clickLabel(page, label); await page.waitForTimeout(400);
  }
}

// 현재 로컬 SP 와 시험 중 AI 지갑에 가산된 금액 목록이다.
const state = (page) => page.evaluate(() => ({ sp: window.netstorm._campaignWorld.session().moneyInputHooks().money(), wallet: window.__wallet }));

// 메뉴 막대에서 Players ▸ 첫 AI ▸ Send Money ▸ All 을 실제로 눌러 확인 창의 두 단추 라벨을 돌려준다.
async function openSendAll(page) {
  await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForTimeout(300);
  const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token());
  const players = await clickRow(page, bar, 3); expect(players, 'Players 하위 메뉴').toBeTruthy();
  // 첫 줄은 자기 자신이고 둘째 줄부터 상대다.
  const rival = await clickRow(page, players, (await rowsOf(page, players)).filter((row) => row.child)[1].index); expect(rival, '상대 Player 하위 메뉴').toBeTruthy();
  // 상대 메뉴의 하위 메뉴 가운데 300 보내기(0x02000120) 항목을 가진 것이 Send Money 다.
  let send = -1;
  // 하위 메뉴를 열어 보며 300 보내기 항목이 있는 행을 찾는다.
  for (const row of (await rowsOf(page, rival)).filter((item) => item.child)) {
    if ((await rowsOf(page, row.child)).some((item) => item.command === 0x02000120)) { send = row.index; break; }
  }
  expect(send, 'Send Money 줄').toBeGreaterThanOrEqual(0); const money = await clickRow(page, rival, send);
  const rows = (await rowsOf(page, money)).filter((row) => row.command);
  expect(rows.length, '송금 다섯 항목').toBe(5);
  await clickRow(page, money, rows[4].index);
  await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.length === 2, null, { timeout: 10000 });
  return page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.map((button) => button.label));
}

// 지정 언어로 미션(또는 스커미시)에 들어가 안내를 닫고 지갑 관측을 건다.
async function enter(page, language, skirmish) {
  await page.addInitScript((value) => {
    localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0, language: value } }));
    // Tutorial 여섯 개를 완료 상태로 만들 진행 값을 채운다.
    const done = {}; for (let index = 1; index <= 6; index += 1) done[`DoneTutorial${index}`] = '1'; localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: done }));
  }, language === 'ko' ? 2 : 0);
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto(`/debug.html?mute&aspect=4:3&lang=${language}`);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
  await clickLabel(page, language === 'ko' ? '캠페인' : 'Campaign');
  const items = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.map((item) => item.label));
  if (skirmish) { await clickLabel(page, items.find((label) => /Skirmish|스커미시/u.test(label))); const buttons = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.map((button) => button.label)); await clickLabel(page, buttons.find((label) => /Start|시작/u.test(label))); }
  else {
    await clickLabel(page, items.find((label) => /Struggle|투쟁/u.test(label)));
    const war = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin' && item.command.argument === 'TheWarBegins')?.label);
    await clickLabel(page, war);
  }
  await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 120000 });
  await closeDialogs(page);
  await page.evaluate(() => {
    const session = window.netstorm._campaignWorld.session(), original = session.moneyInputHooks.bind(session); window.__wallet = [];
    session.moneyInputHooks = () => { const hooks = original(), wallet = hooks.wallet; hooks.wallet = (owner, amount) => { window.__wallet.push([owner, amount]); wallet(owner, amount); }; return hooks; };
  });
}

// 언어·진입 경로 조합마다 No 는 아무것도 보내지 않고 Yes 는 SP 의 정수 부분 전액을 보낸다.
for (const { name, language, skirmish } of [{ name: '영어 TheWarBegins', language: 'en', skirmish: false }, { name: '한국어 TheWarBegins', language: 'ko', skirmish: false }, { name: '영어 스커미시', language: 'en', skirmish: true }]) {
  test(`${name}: 모두 보내기는 확인 창의 Yes 뒤에 SP 전액을 AI 에게 보낸다`, async ({ page }) => {
    test.setTimeout(300000); const errors = [];
    page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (['error', 'warning'].includes(message.type())) errors.push(message.text()); });
    await enter(page, language, skirmish);
    let labels = await openSendAll(page);
    const before = await state(page);
    await clickLabel(page, labels[1]); await page.waitForTimeout(800);
    const declined = await state(page);
    expect(declined.wallet).toEqual([]); expect(declined.sp).toBeGreaterThanOrEqual(before.sp);
    labels = await openSendAll(page);
    const confirmed = await state(page);
    await clickLabel(page, labels[0]); await page.waitForFunction(() => window.__wallet.length === 1, null, { timeout: 10000 });
    const sent = await state(page);
    // 확인 순간의 SP 정수 부분이 전부 나간다. 시간에 따른 SP 증가가 있는 경로를 위해 작은 오차만 허용한다.
    expect(sent.wallet[0][1]).toBeGreaterThanOrEqual(Math.trunc(confirmed.sp)); expect(sent.wallet[0][1]).toBeLessThan(Math.trunc(confirmed.sp) + 25);
    expect(sent.sp).toBeLessThan(25);
    expect(await page.evaluate(() => window.netstorm._clientInputQueue.peek()?.code ?? null)).toBeNull();
    expect(errors).toEqual([]);
  });
}
