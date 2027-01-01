// 커스텀 맵의 창들을 WebMCP 도구만으로 읽고 누를 수 있는지 실제 Chromium에서 본다.
// 사용(webpj 폴더): npx playwright test map-editor-webmcp.spec.js. 도구의 응답 형식은 docs/mcp-dialog-play-contract-20261229.md를 따른다. (2027-01-01 WB04-E3092, WB-CMAP-6)
const { test, expect, chromium } = require('@playwright/test');
const { editor, open } = require('./map-editor-common');

// 브라우저에 등록된 실제 도구를 실행한다.
const call = (page, name, input = {}) => page.evaluate(async ({ name, input }) => { const tool = (await document.modelContext.getTools()).find((item) => item.name === name); return JSON.parse(await document.modelContext.executeTool(tool, input)); }, { name, input });
// 맨 위 창의 단추 글자를 화면의 왼쪽부터 준다. 창이 없으면 빈 배열이다.
const labels = async (page) => (await call(page, 'netstorm_dialog')).dialogs[0]?.buttons.toSorted((left, right) => left.x - right.x).map((button) => button.label) ?? [];

test('세 선택지에서 맵을 만들고 나가기까지 WebMCP로 한다', async () => {
  test.setTimeout(90000); const browser = await chromium.launch({ args: ['--enable-features=WebMCP'] });
  try {
    const page = await browser.newPage({ baseURL: test.info().project.use.baseURL ?? 'http://localhost:9803', acceptDownloads: true, serviceWorkers: 'block' }), errors = []; await open(page, 'korean', errors, { width: 1280, height: 720 }); await page.waitForFunction(() => window.netstorm._agentBridge?.supported === true);
    const edit = await page.evaluate(() => window.netstorm._mainMenu.controlPoint(window.netstorm._resources.translate('Edit'))); await call(page, 'netstorm_input', { type: 'pointer', action: 'click', x: edit.x, y: edit.y }); await expect.poll(() => labels(page)).toEqual(['맵 생성', '맵 불러오기', '취소']);
    const choice = (await call(page, 'netstorm_dialog')).dialogs[0]; expect(choice.text).toContain('nsmap'); expect(new Set(choice.buttons.map((button) => button.key)).size).toBe(3); await page.waitForTimeout(200); await call(page, 'netstorm_dialog_click', { label: '맵 생성' }); // 단추마다 언어와 무관한 이름이 있다.
    await page.waitForFunction(() => window.netstorm.platform.extensions.invoke('input.dialog', () => 0, window.netstorm) !== 0); await page.waitForTimeout(200); const naming = await call(page, 'netstorm_dialog'); expect(naming.dialogs[0]).toMatchObject({ kind: 'saveName', inputs: [{}] }); expect(naming.dialogs[0].buttons.map((button) => button.key).sort()).toEqual(['cancel', 'ok']);
    await call(page, 'netstorm_input', { type: 'text', text: 'AGENT' }); await page.waitForTimeout(300); await call(page, 'netstorm_input', { type: 'key', key: 'Enter' }); expect(await editor(page)).toBe('AGENT'); await page.waitForTimeout(500); expect(await labels(page)).toEqual(['Done']); await call(page, 'netstorm_dialog_click', { label: 'Done' }); await expect.poll(async () => (await call(page, 'netstorm_dialog')).open).toBe(false);
    expect((await call(page, 'netstorm_view', { limit: 1 })).deck.length).toBeGreaterThan(20); await call(page, 'netstorm_input', { type: 'key', key: 'Escape' }); // 놓을 수 있는 유닛 목록과 게임 메뉴다.
    const row = async (label) => { let item = null; await expect.poll(async () => { const { menus } = await call(page, 'netstorm_view', { limit: 1 }); item = menus.flatMap((menu) => menu.items).find((entry) => entry.label.trim() === label) ?? null; return Boolean(item); }, { message: label }).toBe(true); await page.waitForTimeout(250); await call(page, 'netstorm_input', { type: 'pointer', action: 'click', x: item.x, y: item.y }); };
    await row('편집'); await row('시나리오...'); await expect.poll(async () => (await call(page, 'netstorm_dialog')).dialogs[0]?.kind).toBe('panel'); await call(page, 'netstorm_dialog_click', { key: 'tab-PlayerTab' }); // 시나리오 창도 조회하고 누른다. (2027-01-01 WB04-E3095)
    const money = (await call(page, 'netstorm_dialog')).dialogs[0].inputs.find((input) => input.key === 'myStartMoney'); expect(money.value).toBe('5000'); await call(page, 'netstorm_input', { type: 'pointer', action: 'click', x: money.x, y: money.y }); await call(page, 'netstorm_input', { type: 'text', text: '7' }); await expect.poll(async () => (await call(page, 'netstorm_dialog')).dialogs[0].inputs.find((input) => input.key === 'myStartMoney').value).toMatch(/^(?:75000|50007)$/u); // 글자도 그 칸에 들어간다.
    await call(page, 'netstorm_dialog_click', { key: 'cancel' }); await call(page, 'netstorm_dialog_click', { key: 'discard' }); await expect.poll(async () => (await call(page, 'netstorm_dialog')).open).toBe(false); await page.waitForTimeout(400); if (!(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()))) await call(page, 'netstorm_input', { type: 'key', key: 'Escape' }); await row('게임'); await row('메인 메뉴'); // 시나리오 창의 행도 읽힌다.
    await expect.poll(() => labels(page)).toEqual(['예', '아니오', '취소']); await page.waitForTimeout(200); await call(page, 'netstorm_dialog_click', { label: '아니오' }); await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._clientGameplay.world.editor); expect(errors).toEqual([]);
  } finally { await browser.close(); }
});
