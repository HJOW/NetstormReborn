// 웹 커스텀 맵(Edit)의 브라우저 시험이 함께 쓰는 조작이다. 실제 마우스·키보드·파일 선택 창만 쓰고, 게임 안은 좌표와 상태를 읽을 때만 본다.
// 사용: const { open, pressEdit, create, bar } = require('./map-editor-common'); (2027-01-01 WB04-E3091: map-editor.spec.js에서 나누고 편집 화면 조작을 더함)
const { expect } = require('@playwright/test');

// 언어별로 보여야 하는 세 단추다.
const CHOICES = { english: ['Create New Map', 'Load Map', 'Cancel'], korean: ['맵 생성', '맵 불러오기', '취소'], japanese: ['マップを作成', 'マップを読み込む', 'キャンセル'], german: ['Neue Karte erstellen', 'Karte laden', 'Abbrechen'], french: ['Créer une carte', 'Charger une carte', 'Annuler'], spanish: ['Crear mapa', 'Cargar mapa', 'Cancelar'] };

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
const atMenu = (page) => page.waitForFunction(() => { const app = window.netstorm; return app.state === 'mainMenu' && !app._campaignWorld && !app._clientGuide.current() && [0, 4].includes(app._clientLocal.state().phase[0]) && app._clientLocal.state().next[0] === 0; }, null, { timeout: 15000 }); // 편집이나 전투를 끝내고 메인 메뉴로 돌아왔다. 전투에서 바로 나오면 상태가 0이다.
// 저장할 때마다 달라지는 난수와 목록 순서를 빼고 지도의 내용을 견준다. 판본끼리 맵을 견주는 elecpj/tools/smoke-nsmap.mjs와 같은 방법이다.
function content(fort) { const parts = []; for (let at = 2, index = 0; at < fort.length && index < 35; index++) { const length = fort[at] | fort[at + 1] << 8; parts.push([4, 5, 7, 9].includes(index) || index >= 15 ? Buffer.from(fort.slice(at + 2, at + length).sort()).toString('hex') : length); at += length; } return parts; }

// 게임 화면의 논리 좌표를 누른다. find(app, 값)은 누를 자리 { x, y }를 주며, 아직 없으면 null을 준다.
async function tap(page, find, value, options = {}) {
  const handle = await page.waitForFunction(([source, value]) => { const app = window.netstorm, point = (0, eval)('(' + source + ')')(app, value), rect = app.canvas.getBoundingClientRect(); return point && { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, [find.toString(), value], { timeout: 15000 });
  const point = await handle.jsonValue(); await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60, ...options }); return point;
}
// 위쪽 메뉴에서 차례로 고른다. 글자는 영어로 주면 화면 언어로 바꿔 찾는다.
async function bar(page, ...names) {
  const open = () => page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()); if (!await open()) await page.locator('[data-netstorm="game-menu-button"]').click(); await expect.poll(open).toBe(true);
  for (const name of names) await tap(page, (app, name) => { // 펼쳐진 목록을 안쪽부터 보고, 없으면 가로 막대에서 찾는다.
    const label = app._resources.translate(name), menu = app._campaignProduction.ui.gameMenu(), root = app._clientGump, entries = root.createState().entries, place = (token, row) => { const node = root.node(token), box = root.collection().bounds(token), flat = Boolean(node.menuFlags & 0x40000); return node.expanding ? null : { x: box.left + (flat ? node.itemWidth * (row + 0.5) : 20), y: box.top + (flat ? (box.bottom - box.top) / 2 : node.offsets[row] + node.heights[row] / 2) }; };
    const shown = (token) => token && root.node(token)?.items && (root.node(token).flags & 1) && !(root.node(token).flags & 0x10000), seek = (token) => { const node = root.node(token); for (const row of node.items.slice(0, node.itemCount)) { const child = row.childId ? entries[row.childId] : 0; if (shown(child)) { const found = seek(child); if (found) return found; } } const at = menu.labels(token).findIndex((text) => text === label || text === name); return at < 0 ? null : place(token, at); };
    return menu.token() ? seek(menu.token()) : null;
  }, name);
}
// 시나리오 창에서 글자로 시작하는 행을 차례로 고른다.
async function pick(page, ...labels) { for (const label of labels) await tap(page, (app, label) => app.platform.extensions.invoke('editor.scenarioView', () => null, app, label), label); }
const rows = (page) => page.evaluate(() => window.netstorm.platform.extensions.invoke('editor.scenarioView', () => [], window.netstorm)); // 시나리오 창에 보이는 행이다.
const typing = (page) => page.waitForFunction(() => window.netstorm.platform.extensions.invoke('input.dialog', () => 0, window.netstorm) !== 0); // 글자를 받는 창이 떴다.
// 시나리오의 글자 창에 새로 쓰고 확인을 누른다. 확인 단추는 모든 언어에서 OK다.
async function write(page, text, { accept = true } = {}) {
  await typing(page); await page.waitForTimeout(150); await page.keyboard.press('Control+Backspace'); const drained = () => page.waitForFunction(() => window.netstorm._clientInputQueue.empty);
  for (const [index, line] of text.split('\n').entries()) { if (index) await page.keyboard.press('Enter'); for (let at = 0; at < line.length; at += 10) { await drained(); await page.keyboard.insertText(line.slice(at, at + 10)); } } // 40칸 입력 큐를 넘지 않게 나눠 보낸다.
  await drained(); if (accept) await pick(page, 'OK');
}
// 이름 창에 이름을 쓰고 Enter로 확인한다.
async function rename(page, name) { await typing(page); await page.waitForTimeout(150); await page.keyboard.press('Home'); await page.keyboard.press('Shift+End'); await page.keyboard.type(name, { delay: 30 }); await page.keyboard.press('Enter'); }
// 미션 안내가 뜰 때까지 기다려 첫 안내의 본문을 준다.
async function briefing(page) { await page.waitForFunction(() => { const app = window.netstorm, button = app._mainMenu.dialog?.buttons?.[0]?.label; return app._clientGuide.current()?.runtime.mode64 === 1 && app._campaignWorld?.session().loaded && !app._clientGameplay.world.editor && button && app._mainMenu.dialog === app._tellDialog; }, null, { timeout: 30000 }); await page.waitForTimeout(300); return page.evaluate(() => window.netstorm._clientGuide.current().script.section('A.').replace(/\r/gu, '')); }
// 지금 탭을 닫으려 하면 게임이 확인을 청하는지다. 실제 탭은 그대로 둔다.
const guarded = (page) => page.evaluate(() => { const event = new Event('beforeunload', { cancelable: true }); window.dispatchEvent(event); return event.defaultPrevented; });
// 저장을 일으키는 조작을 하고 내려받은 파일의 이름과 바이트를 준다.
async function saving(page, act) { const wait = page.waitForEvent('download', { timeout: 15000 }); await act(); const file = await wait; return { name: file.suggestedFilename(), bytes: require('node:fs').readFileSync(await file.path()) }; }

module.exports = { CHOICES, atMenu, bar, briefing, buttons, choose, closeIslands, content, create, editor, guarded, leave, open, pick, press, pressEdit, rename, rows, saving, tap, typing, write };
