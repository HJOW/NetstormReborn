// 웹 메인 메뉴의 Edit를 실제 Chromium에서 본다. 세 선택지, 새 맵, nsmap 불러오기, 거부 안내, 저장(내려받기)을 실제 마우스·키보드·파일 선택 창으로 조작한다.
// 사용(webpj 폴더): npx playwright test map-editor.spec.js. index.html의 번들을 쓴다. (2027-01-01 WB04-E3090, WB-CMAP-4)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

const SAMPLES = path.resolve(__dirname, '../../shared/nsmap'); // 세 판본이 함께 쓰는 nsmap 표본이다.
// 언어별로 보여야 하는 세 단추다.
const CHOICES = { english: ['Create New Map', 'Load Map', 'Cancel'], korean: ['맵 생성', '맵 불러오기', '취소'], japanese: ['マップを作成', 'マップを読み込む', 'キャンセル'], german: ['Neue Karte erstellen', 'Karte laden', 'Abbrechen'], french: ['Créer une carte', 'Charger une carte', 'Annuler'], spanish: ['Crear mapa', 'Cargar mapa', 'Cancelar'] };
test.setTimeout(90000);

// 메인 메뉴까지 연다. 페이지 오류는 errors에 모은다.
async function open(page, language, errors, size = { width: 1024, height: 768 }) {
  page.on('pageerror', (error) => errors.push(error.stack || error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } })));
  await page.setViewportSize(size); await page.goto('/?lang=' + language); const { enterMainMenu } = await import('../../tools/testing/enter-main-menu.mjs'); await enterMainMenu(page);
}
// 창이나 메뉴의 단추를 글자로 찾아 누른다.
async function press(page, label) {
  const handle = await page.waitForFunction((text) => { const app = window.netstorm, point = app._mainMenu?.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return point && { x: rect.left + point.x * rect.width / app._mainMenu.width, y: rect.top + point.y * rect.height / app._mainMenu.height }; }, label, { timeout: 15000 });
  const point = await handle.jsonValue(); await page.mouse.click(point.x, point.y, { delay: 60 });
}
const buttons = (page) => page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.map((button) => button.label) ?? null); // 맨 위 안내 창의 단추 글자다.
const pressEdit = async (page) => { await press(page, await page.evaluate(() => window.netstorm._resources.translate('Edit'))); await expect.poll(() => buttons(page)).toHaveLength(3); }; // 메인 메뉴의 Edit를 누른다.
// 편집 화면이 다 열릴 때까지 기다리고 맵 이름을 준다.
async function editor(page) { await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; }, null, { timeout: 30000 }); return page.evaluate(() => window.netstorm._clientFort.current()); }
// 세 선택지에서 새 맵을 만들어 편집 화면까지 간다.
async function create(page, label, name) {
  await press(page, label); await page.waitForFunction(() => Boolean(window.netstorm.platform.extensions.invoke('input.dialog', () => 0, window.netstorm))); await page.waitForTimeout(100);
  await page.keyboard.type(name, { delay: 30 }); await page.keyboard.press('Enter'); return editor(page);
}
// 세 선택지에서 파일을 골라 준다.
async function choose(page, label, file) { const chooser = page.waitForEvent('filechooser'); await press(page, label); await (await chooser).setFiles(file); }
// 섬이 없는 맵에 처음 뜨는 섬 배치 창이 있으면 Done을 눌러 닫는다.
async function closeIslands(page) {
  if (!(await page.evaluate(() => window.netstorm._clientGump.lifetimeState().currentDialog))) return;
  const handle = await page.waitForFunction(() => { const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog); if (!node?.layout?.done || !node.ready || node.interaction.drag) return null; const box = root.collection().bounds(node.layout.done), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (box.left + box.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (box.top + box.bottom) / 2 * rect.height / app._layout.logicalHeight }; });
  const point = await handle.jsonValue(); await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
}
// 게임 메뉴의 Game > Main Menu로 나가기 창을 연다.
async function leave(page) {
  await closeIslands(page);
  if (!(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()))) await page.locator('[data-netstorm="game-menu-button"]').click();
  const row = async (token, index) => { const point = await page.evaluate(({ token, index }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), box = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), across = (node.menuFlags & 0x40000) !== 0; const x = across ? node.itemWidth * (index + 0.5) : 20, y = across ? (box.bottom - box.top) / 2 : node.offsets[index] + node.heights[index] / 2; return { child: node.items[index].childId ? root.createState().entries[node.items[index].childId] : 0, x: rect.left + (box.left + x) * rect.width / app._layout.logicalWidth, y: rect.top + (box.top + y) * rect.height / app._layout.logicalHeight }; }, { token, index }); await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 }); if (point.child) await page.waitForFunction((child) => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child); return point.child; };
  await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()); const game = await row(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), 0);
  await row(game, await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).findIndex((label) => ['Main Menu', window.netstorm._resources.translate('Main Menu')].includes(label)), game)); await expect.poll(() => buttons(page)).toHaveLength(3); return buttons(page);
}
const atMenu = (page) => page.waitForFunction(() => { const app = window.netstorm; return app.state === 'mainMenu' && !app._campaignWorld && app._clientLocal.state().phase[0] === 4; }); // 편집을 끝내고 메인 메뉴로 돌아왔다.
// 저장할 때마다 달라지는 난수와 목록 순서를 빼고 지도의 내용을 견준다. 판본끼리 맵을 견주는 elecpj/tools/smoke-nsmap.mjs와 같은 방법이다.
function content(fort) { const parts = []; for (let at = 2, index = 0; at < fort.length && index < 35; index++) { const length = fort[at] | fort[at + 1] << 8; parts.push([4, 5, 7, 9].includes(index) || index >= 15 ? Buffer.from(fort.slice(at + 2, at + length).sort()).toString('hex') : length); at += length; } return parts; }

test('세 선택지와 거부 안내가 여섯 언어로 나오고 확인하면 선택지로 돌아온다', async ({ page }) => {
  const errors = []; let started = false;
  for (const [language, labels] of Object.entries(CHOICES)) { // 언어마다 페이지를 새로 연다.
    if (!started) { await open(page, language, errors); started = true; } else { await page.goto('/?lang=' + language); const { enterMainMenu } = await import('../../tools/testing/enter-main-menu.mjs'); await enterMainMenu(page); }
    await pressEdit(page); expect(await buttons(page)).toEqual(labels); await page.waitForTimeout(150); await page.screenshot({ path: test.info().outputPath(language + '.png') });
    await choose(page, labels[1], { name: 'Bad.nsmap', mimeType: 'application/json', buffer: Buffer.from('{broken') }); await expect.poll(() => buttons(page)).toHaveLength(1); await page.waitForTimeout(100); await page.screenshot({ path: test.info().outputPath(language + '-refused.png') });
    const notice = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons[0].label); await press(page, notice); await expect.poll(() => buttons(page)).toEqual(labels); await press(page, labels[2]); await expect.poll(() => page.evaluate(() => window.netstorm._mainMenu.dialog)).toBe(null);
  }
  expect(errors).toEqual([]);
});

test('새 맵을 만들어 저장하면 파일을 내려받고 그 파일을 다시 불러오면 내용이 같다', async ({ page }) => {
  const errors = [], { decodeNsmap } = await import('../www/editor/nsmap-document.js'); await open(page, 'korean', errors); const [make, load] = CHOICES.korean;
  await pressEdit(page); await press(page, make); await page.waitForFunction(() => Boolean(window.netstorm.platform.extensions.invoke('input.dialog', () => 0, window.netstorm))); await press(page, 'Cancel'); await expect.poll(() => buttons(page)).toEqual(CHOICES.korean); // 이름을 취소하면 선택지로 돌아온다.
  expect(await create(page, make, 'WEBMAP')).toBe('WEBMAP'); expect(await leave(page)).toEqual(['예', '아니오', '취소']);
  const saving = page.waitForEvent('download'); await press(page, '예'); const file = await saving; expect(file.suggestedFilename()).toBe('WEBMAP.nsmap'); const first = fs.readFileSync(await file.path()); expect(decodeNsmap(new Uint8Array(first)).texts.get('english').get('title')).toBe('WEBMAP'); await atMenu(page);
  await pressEdit(page); await choose(page, load, { name: 'WEBMAP (1).nsmap', mimeType: 'application/json', buffer: first }); expect(await editor(page)).toBe('WEBMAP'); // 브라우저가 붙인 번호는 맵 이름이 되지 않는다.
  await leave(page); const again = page.waitForEvent('download'); await press(page, '예'); const second = fs.readFileSync(await (await again).path()), before = decodeNsmap(new Uint8Array(first)), after = decodeNsmap(new Uint8Array(second));
  expect(content(after.fort)).toEqual(content(before.fort)); expect(after.scenario).toBe(before.scenario); expect(after.texts).toEqual(before.texts); await atMenu(page);
  await pressEdit(page); expect(await create(page, make, 'WEBMAP')).toBe('WEBMAP'); await leave(page); const nothing = page.waitForEvent('download', { timeout: 2500 }).then(() => true, () => false); await press(page, '아니오'); await atMenu(page); expect(await nothing).toBe(false); // 앞선 이름을 다시 쓸 수 있고, 아니오는 내려받지 않는다.
  expect(errors).toEqual([]);
});

test('섬이 있는 맵을 불러와 편집 화면에 그리고 잘못된 파일은 이유를 알린다', async ({ page }) => {
  const errors = [], { convertNsmap, decodeNsmap, encodeNsmap } = await import('../www/editor/nsmap-document.js'); await open(page, 'english', errors, { width: 1280, height: 720 }); const [, load] = CHOICES.english;
  const text = () => page.evaluate(() => { const body = window.netstorm._mainMenu.dialog.body; return [...body.hardLines, body.pending].flat().map((part) => String.fromCharCode(...(part.bytes ?? []))).join(' '); }); await pressEdit(page);
  const refused = async (file, pattern) => { await choose(page, load, file); await expect.poll(() => buttons(page)).toEqual(['OK']); expect((await text()).replace(/\s+/g, ' ')).toMatch(pattern); await press(page, 'OK'); await expect.poll(() => buttons(page)).toEqual(CHOICES.english); }; // 안내를 확인하면 선택지로 돌아온다.
  await refused({ name: 'OLD.fort', mimeType: 'application/octet-stream', buffer: fs.readFileSync(path.resolve(__dirname, '../www/data/d/sw_m2.fort')) }, /OLD\.fort is not an nsmap/);
  await refused(path.join(SAMPLES, 'invalid/newer-version.nsmap'), /newer/i); await refused({ name: 'BIG.nsmap', mimeType: 'application/json', buffer: Buffer.alloc(4 * 1024 * 1024 + 1, 32) }, /tooLarge/); await refused(path.join(SAMPLES, 'invalid/map-truncated.nsmap'), /BadMap/i);
  const chooser = page.waitForEvent('filechooser'); await press(page, load); await chooser; expect(await buttons(page)).toEqual(CHOICES.english); // 고르지 않아도 선택지가 남아 있다.
  const map = encodeNsmap(convertNsmap(new Uint8Array(fs.readFileSync(path.resolve(__dirname, '../www/data/d/sw_m2.fort'))), new Map([['english', '[Header]\ntitle="Islands"\n[END]\n']])).document);
  await choose(page, load, { name: 'Islands.nsmap', mimeType: 'application/json', buffer: Buffer.from(map) }); expect(await editor(page)).toBe('Islands'); await page.waitForTimeout(600); await page.screenshot({ path: test.info().outputPath('islands.png') });
  const save = async () => { expect(await leave(page)).toEqual(['Yes', 'No', 'Cancel']); const saving = page.waitForEvent('download'); await press(page, 'Yes'); const bytes = fs.readFileSync(await (await saving).path()); await atMenu(page); return bytes; };
  const first = await save(); await pressEdit(page); await choose(page, load, { name: 'Islands.nsmap', mimeType: 'application/json', buffer: first }); expect(await editor(page)).toBe('Islands'); const second = await save(); // 원본의 옛 지도는 처음 저장할 때 객체 종류 표가 지금 형식이 된다. 그 뒤로는 내용이 같아야 한다.
  expect(content(decodeNsmap(new Uint8Array(second)).fort)).toEqual(content(decodeNsmap(new Uint8Array(first)).fort)); expect(decodeNsmap(new Uint8Array(second)).texts.get('english').get('title')).toBe('Islands'); expect(errors).toEqual([]);
});

test('편집을 한 뒤에도 캠페인 미션이 전처럼 시작된다', async ({ page }) => {
  const errors = []; await open(page, 'english', errors); await pressEdit(page); await create(page, CHOICES.english[0], 'AFTER'); await leave(page); await press(page, 'No'); await atMenu(page);
  await press(page, 'Campaign'); await press(page, 'Early Missions'); await press(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin').label));
  await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 50000 }); expect(await page.evaluate(() => window.netstorm._clientGameplay.world.editor)).toBe(0); expect(errors).toEqual([]);
});
