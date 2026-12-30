// 메인 메뉴 도움말의 「지식」 창과 시작 팁을 실제 브라우저에서 확인한다: 메뉴 순서, 모든 유닛 활성, 유닛 도움말 왕복, 바깥 클릭·ESC, 뒤 버튼 차단, 미션 F6 과의 구분. (2026-12-30 WB04-E3072)
const { test, expect } = require('@playwright/test');

// 메인 메뉴까지 들어간다. errors 에는 페이지·콘솔 오류가 쌓인다.
async function start(page, { language = 'english', aspect = '4:3', width = 1024, height = 768, settings = {} } = {}) {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript((values) => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values })), { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, ...settings });
  await page.setViewportSize({ width, height }); await page.goto(`/?aspect=${aspect}&lang=${language}`);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').first().click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
  return errors;
}
// 논리 좌표를 실제 마우스로 누른다.
async function clickAt(page, x, y) {
  const at = await page.evaluate(([left, top]) => { const app = window.netstorm, rect = app.canvas.getBoundingClientRect(); return { x: rect.left + left * rect.width / app._mainMenu.width, y: rect.top + top * rect.height / app._mainMenu.height }; }, [x, y]);
  await page.mouse.move(at.x, at.y); await page.mouse.click(at.x, at.y, { delay: 60 });
}
// 도움말 메뉴의 두 번째 행(지식)을 눌러 연다.
async function openKnowledge(page) {
  const help = await page.evaluate(() => { const rect = window.netstorm._mainMenu.buttons.find((button) => button.label === 'Help').bounds(); return [(rect.left + rect.right) / 2, (rect.top + rect.bottom) / 2]; }); await clickAt(page, ...help);
  const rows = await page.evaluate(() => { const list = window.netstorm._mainMenu.popup.levels[0].list, bounds = list.bounds(); return list.items.map((item, index) => ({ label: item.label, x: bounds.left + 20, y: list.y + list.offsets[index] + list.heights[index] / 2 })); });
  await clickAt(page, rows[1].x, rows[1].y); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.cards?.().length > 0); return rows.map((row) => row.label);
}
// 지식 창의 카드마다 타입, 이름, 활성 여부, 화면 영역을 읽어 온다.
const cards = (page) => page.evaluate(() => window.netstorm._mainMenu.dialog?.cards?.().map(({ type, name, enabled, bounds }) => ({ type, name, enabled, bounds })) ?? null);
// 현재 대화상자의 클래스 이름을 읽어 온다.
const dialogKind = (page) => page.evaluate(() => window.netstorm._mainMenu.dialog?.constructor.name ?? null);

// 언어·화면비 세 조합마다 지식 창 검사를 만든다.
for (const [language, aspect, width, height, label] of [['english', '4:3', 1024, 768, 'Knowledge'], ['korean', '16:9', 1280, 720, '지식'], ['japanese', '16:10', 1280, 800, '知識']]) {
  test(`${language} ${aspect}: 모든 유닛이 활성이고 도움말로 갔다가 돌아온다`, async ({ page }) => {
    const errors = await start(page, { language, aspect, width, height });
    expect((await openKnowledge(page))[1]).toBe(label); const opened = await cards(page), size = await page.evaluate(() => [window.netstorm._mainMenu.width, window.netstorm._mainMenu.height]);
    expect(opened).toHaveLength(25); expect(opened.every((card) => card.enabled)).toBe(true); expect(new Set(opened.map((card) => card.type)).size).toBe(25);
    // 모든 카드의 영역이 화면 안에 있는지 확인한다.
    for (const { bounds } of opened) { expect(bounds.left).toBeGreaterThanOrEqual(0); expect(bounds.top).toBeGreaterThanOrEqual(0); expect(bounds.right).toBeLessThanOrEqual(size[0]); expect(bounds.bottom).toBeLessThanOrEqual(size[1]); }
    await page.mouse.move(5, 5); await page.waitForTimeout(200); await page.screenshot({ path: `test-results/main-knowledge-${language}.png` });
    const { bounds } = opened[3]; await clickAt(page, (bounds.left + bounds.right) / 2, (bounds.top + bounds.bottom) / 2); expect(await dialogKind(page)).toBe('HelpWindow');
    const back = await page.evaluate(() => { const rect = window.netstorm._mainMenu.dialog.backButton.bounds(); return [(rect.left + rect.right) / 2, (rect.top + rect.bottom) / 2]; }); await clickAt(page, ...back);
    expect(await cards(page)).toEqual(opened); // 뒤로 가면 같은 지식 창이다.
    await clickAt(page, 10, size[1] - 10); expect(await dialogKind(page)).toBe(null);
    await openKnowledge(page); await page.keyboard.press('Escape'); expect(await dialogKind(page)).toBe(null); expect(errors).toEqual([]);
  });
}

test('지식 창이 떠 있으면 뒤의 메뉴 버튼은 눌리지 않고, F1 은 일반 도움말로 바꾼다', async ({ page }) => {
  const errors = await start(page); const spots = await page.evaluate(() => window.netstorm._mainMenu.buttons.map((button) => { const rect = button.bounds(); return [(rect.left + rect.right) / 2, (rect.top + rect.bottom) / 2]; }));
  // 뒤의 메뉴 버튼 위치를 하나씩 눌러 메뉴가 열리지 않는지 확인한다.
  for (const spot of spots) { await openKnowledge(page); await clickAt(page, ...spot); expect([null, 'HelpWindow']).toContain(await dialogKind(page)); expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.popup))).toBe(false); await page.evaluate(() => window.netstorm._mainMenu.setDialog(null)); }
  await openKnowledge(page); await page.keyboard.press('F1'); expect(await dialogKind(page)).toBe('HelpWindow'); expect(errors).toEqual([]);
});

test('창 크기를 바꾸면 카드를 새 크기에 맞춰 다시 놓는다', async ({ page }) => {
  await start(page, { aspect: '16:9', width: 1280, height: 720 }); await openKnowledge(page); const before = await cards(page);
  await page.evaluate(() => window.netstorm.setAspect('4:3')); await page.waitForFunction(() => window.netstorm._mainMenu.width / window.netstorm._mainMenu.height < 1.4);
  const after = await cards(page); expect(after.map((card) => card.type)).toEqual(before.map((card) => card.type)); expect(after[0].bounds).not.toEqual(before[0].bounds);
});

test('미션에 다녀온 뒤에도 모두 활성이고, 미션 안 F6 은 보유하지 않은 유닛을 흐리게 둔다', async ({ page }) => {
  const errors = await start(page); await openKnowledge(page); const before = await cards(page); await page.keyboard.press('Escape');
  await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'MissionBegin', argument: 'TheWarBegins' }));
  await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog !== null, null, { timeout: 60000 });
  await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'DoNothing', argument: '0' })); expect(await page.evaluate(() => window.netstorm._openMainMenuKnowledge())).toBe(false);
  await page.keyboard.press('F6'); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.knowledge().isOpen());
  const dim = await page.evaluate(() => { const app = window.netstorm; return app._campaignProduction.ui.knowledge().tokens().slice(4).filter((token) => app._clientGump.node(token).items[1].flags & 0x200).length; }); expect(dim).toBe(22);
  await page.evaluate(() => window.netstorm._runDialogCommand({ name: 'MissionAbort', argument: '1' })); await page.waitForFunction(() => !window.netstorm._campaignWorld && window.netstorm.state === 'mainMenu' && !window.netstorm._campaignDisplayActive(), null, { timeout: 20000 });
  await page.evaluate(() => window.netstorm._mainMenu.setDialog(null)); await openKnowledge(page); expect(await cards(page)).toEqual(before); expect(errors).toEqual([]);
});

test('첫 팁은 F2 다리 연결이고 지원 주소가 없다. 이전 판본의 번호 39 로 시작해도 처음으로 돌아간다', async ({ page }) => {
  await start(page, { language: 'korean', settings: { tellTips: 1, tipNumber: 39 } }); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog));
  const body = () => page.evaluate(() => { const app = window.netstorm; return { number: app._gameData.get('tipNumber'), text: app._gameData.substitute('{@tell.tip0}') }; });
  expect((await body()).number).toBe('0'); expect((await body()).text).toContain('F2'); expect((await body()).text).not.toContain('HJOW');
});
