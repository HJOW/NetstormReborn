// 웹 메인 메뉴의 Edit를 실제 Chromium에서 본다. 세 선택지, 새 맵, nsmap 불러오기, 거부 안내, 저장(내려받기)을 실제 마우스·키보드·파일 선택 창으로 조작한다.
// 사용(webpj 폴더): npx playwright test map-editor.spec.js. index.html의 번들을 쓴다. (2027-01-01 WB04-E3090, WB-CMAP-4)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { CHOICES, atMenu, buttons, choose, content, create, editor, leave, open, press, pressEdit } = require('./map-editor-common');

const SAMPLES = path.resolve(__dirname, '../../shared/nsmap'); // 세 판본이 함께 쓰는 nsmap 표본이다.
test.setTimeout(90000);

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
  await refused({ name: 'OLD.fort', mimeType: 'application/octet-stream', buffer: fs.readFileSync(path.resolve(__dirname, '../../assets/game-data/d/sw_m2.fort')) }, /OLD\.fort is not an nsmap/);
  await refused(path.join(SAMPLES, 'invalid/newer-version.nsmap'), /newer/i); await refused({ name: 'BIG.nsmap', mimeType: 'application/json', buffer: Buffer.alloc(4 * 1024 * 1024 + 1, 32) }, /tooLarge/); await refused(path.join(SAMPLES, 'invalid/map-truncated.nsmap'), /BadMap/i);
  const chooser = page.waitForEvent('filechooser'); await press(page, load); await chooser; expect(await buttons(page)).toEqual(CHOICES.english); // 고르지 않아도 선택지가 남아 있다.
  const map = encodeNsmap(convertNsmap(new Uint8Array(fs.readFileSync(path.resolve(__dirname, '../../assets/game-data/d/sw_m2.fort'))), new Map([['english', '[Header]\ntitle="Islands"\n[END]\n']])).document);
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
