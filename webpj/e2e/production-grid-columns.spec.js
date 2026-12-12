// 실제 웹 스커미시의 많은 생산 항목이 두 열로 배치되는지 검사한다.
const { test, expect } = require('@playwright/test');

// 실제 돌 단추와 메뉴 항목을 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction(text => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
  const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._mainMenu.width, y: rect.top + p.y * rect.height / app._mainMenu.height }; }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

test('스커미시의 많은 생산 항목은 두 열로 표시된다', async ({ page }) => {
  test.setTimeout(150000); const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })));
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3');
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu'); await clickLabel(page, 'Campaign'); await clickLabel(page, 'Skirmish'); await clickLabel(page, 'Start');
  await page.waitForFunction(() => window.netstorm?._clientGuide?.current()?.script.name === 'Skirmish' && window.netstorm._clientGuide.current().runtime.gate.started === 1, null, { timeout: 90000 });
  await clickLabel(page, 'Go!'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
  // 많은 항목 조건을 만드는 시험 입력이다. 실제 Deck API와 생산 동기화·Gump 부착은 제품 본문을 실행한다.
  const result = await page.evaluate(() => {
    const app = window.netstorm, session = app._campaignWorld.session(), production = session.production(), deck = production.deck, owner = app._clientGameplay.player.templateOwner, token = deck.get(owner);
    app._clientGameplay.fullDeck().value = 1; deck.clearEntries(token);
    // 실제 편집기 전체 덱에서 관측한 48종을 같은 순서로 추가한다.
    for (const type of [71, 72, 75, 76, 77, 78, 79, 111, 113, 114, 115, 116, 117, 118, 119, 120, 122, 128, 129, 131, 133, 135, 136, 137, 139, 140, 141, 142, 143, 145, 146, 147, 148, 149, 154, 156, 158, 168, 171, 172, 173, 175, 178, 179, 180, 181, 182, 183]) deck.append(token, type, 1);
    app._campaignProduction.ui.handleHudMode(1); app._campaignProduction.ui.refresh(3);
    const root = app._clientGump, node = root.node(app._campaignProduction.ui.node().teleport), items = [];
    // 실제 내용물 슬롯과 배치된 셀 좌표를 읽는다.
    for (let current = node.child; current; current = root.node(current).next) { const item = root.node(current), raw = session.core().pool.physical(item.content); items.push({ slot: raw[23], x: item.x, y: item.y }); }
    return { width: node.width, cellWidth: node.cellWidth, cellHeight: node.cellHeight, items };
  });
  expect(result.items.length).toBe(48); expect(result.cellWidth).toBe(result.width / 2);
  expect(new Set(result.items.map(item => item.x)).size).toBe(2);
  for (const item of result.items) { expect(item.x).toBe((item.slot % 2) * result.cellWidth); expect(item.y).toBe(Math.fround(Math.floor(item.slot / 2) * result.cellHeight)); }
  await page.screenshot({ path: test.info().outputPath('production-grid.png') }); expect(errors).toEqual([]);
});
