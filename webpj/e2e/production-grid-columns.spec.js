// 실제 웹 스커미시의 많은 생산 항목이 두 열로 배치되는지 검사한다.
const { test, expect } = require('@playwright/test');

// 실제 돌 단추와 메뉴 항목을 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction(text => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
  const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._mainMenu.width, y: rect.top + p.y * rect.height / app._mainMenu.height }; }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 네 화면비·크기에서 같은 생산 패널 경계와 실제 클릭을 각각 검사한다.
for (const [width, height, aspect] of [[800, 600, '4:3'], [1024, 768, '4:3'], [1280, 720, '16:9'], [1280, 800, '16:10'], [1280, 1024, '4:3']]) {
test(`스커미시 생산 항목의 열과 클릭 ${width}x${height}`, async ({ page }) => {
  test.setTimeout(150000); const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })));
  await page.setViewportSize({ width, height }); await page.goto(`/?aspect=${width === 1024 ? 'auto' : aspect}`);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu'); await clickLabel(page, 'Campaign'); await clickLabel(page, 'Skirmish'); await page.click('[data-netstorm-panel=skirmish] [data-action=start]');
  await page.waitForFunction(() => window.netstorm?._clientGuide?.current()?.script.name === 'Skirmish' && window.netstorm._clientGuide.current().runtime.gate.started === 1, null, { timeout: 90000 });
  await clickLabel(page, 'Start'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
  // 많은 항목 조건을 만드는 시험 입력이다. 실제 Deck API와 생산 동기화·Gump 부착은 제품 본문을 실행한다.
  // 24개에서 25개, 48개, 다시 24개로 변경해 같은 제품 패널을 재부착한다.
  for (const count of [24, 25, 48, 24, 48]) {
    const result = await page.evaluate(count => {
    const app = window.netstorm, session = app._campaignWorld.session(), production = session.production(), deck = production.deck, owner = app._clientGameplay.player.templateOwner, token = deck.get(owner);
    app._clientGameplay.fullDeck().value = 0; deck.clearEntries(token);
    // 실제 편집기 전체 덱에서 관측한 48종을 같은 순서로 추가한다.
    for (const type of [71, 72, 75, 76, 77, 78, 79, 111, 113, 114, 115, 116, 117, 118, 119, 120, 122, 128, 129, 131, 133, 135, 136, 137, 139, 140, 141, 142, 143, 145, 146, 147, 148, 149, 154, 156, 158, 168, 171, 172, 173, 175, 178, 179, 180, 181, 182, 183].slice(0, count)) deck.append(token, type, 1);
    app._campaignProduction.ui.handleHudMode(1); app._campaignProduction.ui.refresh(3);
    const root = app._clientGump, node = root.node(app._campaignProduction.ui.node().teleport), items = [];
    // 실제 내용물 슬롯과 배치된 셀 좌표를 읽는다.
    for (let current = node.child; current; current = root.node(current).next) { const item = root.node(current), raw = session.core().pool.physical(item.content); items.push({ slot: raw[23], x: item.x, y: item.y }); }
    return { width: node.width, baseWidth: node.baseWidth, baseHeight: node.baseHeight, cellWidth: node.cellWidth, cellHeight: node.cellHeight, items };
    }, count);
    const originalColumns = Math.max(1, Math.ceil(result.baseWidth / result.baseHeight * Math.fround(Math.sqrt(Math.fround(count)))));
    const columns = count > 24 ? Math.max(2, originalColumns) : originalColumns;
    expect(result.items.length).toBe(count); expect(result.cellWidth).toBe(result.width / columns);
    expect(new Set(result.items.map(item => item.x)).size).toBe(columns);
    // 각 항목의 실제 슬롯 번호에 맞춰 위치를 확인한다.
    for (const item of result.items) { expect(item.x).toBe((item.slot % columns) * result.cellWidth); expect(item.y).toBe(Math.fround(Math.floor(item.slot / columns) * result.cellHeight)); }
  }
  // 두 번째 열의 실제 아이콘을 클릭하고 커서를 취소해 같은 재고를 돌려놓는다.
  const target = await page.evaluate(() => {
    const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), node = root.node(app._campaignProduction.ui.node().teleport), pool = session.core().pool;
    let token = node.child;
    // 두 번째 열의 첫 번째 유닛을 실제 슬롯 번호로 찾는다.
    while (token && pool.slot(root.node(token).content)[23] !== 1) token = root.node(token).next;
    if (!token) throw new Error('두 번째 열의 생산 항목 누락');
    const item = root.node(token); let image = item.child;
    // 아이콘 픽셀 적중을 위해 그림 자식의 화면 경계를 사용한다.
    while (image && root.node(image).command !== 3) image = root.node(image).next;
    if (!image) throw new Error('생산 항목의 실제 그림 누락');
    const bounds = root.collection().bounds(image), rect = app.canvas.getBoundingClientRect();
    return { sid: item.content, stock: pool.slot(item.content)[30], x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight };
  });
  await page.mouse.click(target.x, target.y, { delay: 60 });
  await expect.poll(() => page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview), { timeout: 15000 }).toBe(target.sid);
  await page.keyboard.press('Escape');
  await expect.poll(() => page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview)).toBe(0);
  expect(await page.evaluate(sid => window.netstorm._campaignWorld.session().core().pool.slot(sid)[30], target.sid)).toBe(target.stock);
  if (width === 1024) {
    // 시험 옵션을 바꾼 뒤 실제 패널의 고정 다리 격자 2/4/6칸을 각각 재부착한다.
    for (const option of [0, 1, 2]) {
      const bridge = await page.evaluate(option => {
        const app = window.netstorm, ui = app._campaignProduction.ui, root = app._clientGump;
        app._clientGameplay.battleOptionsOwner()[1] = option; ui.syncBridgeSlots();
        const panel = ui.node(), node = root.node(panel.bridge);
        return { slots: panel.panel.slots, columns: node.minimumColumns, rows: node.minimumRows, fixed: node.fixed, width: node.width, cellWidth: node.cellWidth, height: node.height, cellHeight: node.cellHeight };
      }, option);
      const slots = option * 2 + 2;
      expect(bridge.slots).toBe(slots); expect(bridge.columns).toBe(2); expect(bridge.rows).toBe(slots / 2); expect(bridge.fixed).toBe(1);
      expect(bridge.cellWidth).toBe(bridge.width / 2); expect(bridge.height).toBe(slots * 18); expect(bridge.cellHeight).toBe(36);
    }
    // 같은 실제 세션을 유지하며 창 크기와 화면비만 바꾼다.
    for (const [nextWidth, nextHeight, logicalHeight] of [[1366, 768, 720], [1280, 800, 800], [1024, 768, 768]]) {
      await page.setViewportSize({ width: nextWidth, height: nextHeight });
      await page.waitForFunction(height => window.netstorm._layout.logicalHeight === height, logicalHeight);
      const resized = await page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump, pool = app._campaignWorld.session().core().pool, node = root.node(app._campaignProduction.ui.node().teleport), items = [];
        // 크기 변경 뒤의 실제 슬롯과 좌표를 새 격자에서 읽는다.
        for (let token = node.child; token; token = root.node(token).next) { const item = root.node(token); items.push({ slot: pool.slot(item.content)[23], x: item.x, y: item.y }); }
        return { width: node.width, baseWidth: node.baseWidth, baseHeight: node.baseHeight, cellWidth: node.cellWidth, cellHeight: node.cellHeight, items };
      });
      const columns = Math.max(2, Math.ceil(resized.baseWidth / resized.baseHeight * Math.fround(Math.sqrt(48))));
      expect(resized.items).toHaveLength(48); expect(resized.cellWidth).toBe(Math.fround(resized.width / columns));
      // 바뀐 화면의 좌표도 실제 슬롯 순서와 일치해야 한다.
      for (const item of resized.items) { expect(item.x).toBe(Math.fround((item.slot % columns) * resized.cellWidth)); expect(item.y).toBe(Math.fround(Math.floor(item.slot / columns) * resized.cellHeight)); }
    }
  }
  await page.screenshot({ path: test.info().outputPath('production-grid.png') }); expect(errors).toEqual([]);
});
}
