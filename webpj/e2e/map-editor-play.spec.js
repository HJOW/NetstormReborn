// 웹 커스텀 맵의 편집 화면을 실제 Chromium에서 끝까지 쓴다: 탭 닫기 경고, 섬·건물·다리·소유자, 시나리오와 번역, 다른 이름으로 저장, Test Battle과 복귀.
// 사용(webpj 폴더): npx playwright test map-editor-play.spec.js. elecpj/tools/smoke-nsmap.mjs와 smoke-editor-menus.mjs의 웹 판에 해당한다. (2027-01-01 WB04-E3091, WB-CMAP-5)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { CHOICES, atMenu, bar, briefing, buttons, choose, closeIslands, content, create, editor, guarded, leave, open, pick, press, pressEdit, rename, rows, saving, tap, typing, write } = require('./map-editor-common');

const WIDE = { width: 1280, height: 720 }; // 좌표를 쓰는 시험의 화면 크기다.
// 전투에서 메인 메뉴로 바로 나왔을 때 묻는 창의 세 단추다.
const LEFT = { english: ['Save', 'Keep Editing', 'Discard'], korean: ['저장', '계속 편집', '저장 안 함'], japanese: ['保存', '編集を続ける', '保存しない'], german: ['Speichern', 'Weiter bearbeiten', 'Nicht speichern'], french: ['Enregistrer', 'Continuer', 'Ne pas enregistrer'], spanish: ['Guardar', 'Seguir editando', 'No guardar'] };
test.setTimeout(90000);

// 섬·건물·다리가 있는 원본 맵을 기본 시나리오의 nsmap으로 바꿔 불러온다.
async function load(page, label) {
  const { convertNsmap, encodeNsmap, normalizeNsmapNewlines } = await import('../www/editor/nsmap-document.js'), { createDefaultEditorScenario } = await import('../www/editor/scenario-document.js');
  const map = encodeNsmap(convertNsmap(new Uint8Array(fs.readFileSync(path.resolve(__dirname, '../www/data/d/sw_m2.fort'))), new Map([['english', normalizeNsmapNewlines(createDefaultEditorScenario('Islands').text)]])).document);
  await choose(page, label, { name: 'Islands.nsmap', mimeType: 'application/json', buffer: Buffer.from(map) }); expect(await editor(page)).toBe('Islands'); await page.waitForTimeout(400);
}
const reopen = async (page, label, file) => { await pressEdit(page); await choose(page, label, { name: file.name, mimeType: 'application/json', buffer: file.bytes }); return editor(page); }; // 내려받은 파일을 다시 연다.
// 지도에 있는 객체를 종류와 소유자별로 센다. 순서와 SID는 저장할 때마다 달라진다.
const objects = (page) => page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.types(), total = {}; for (const { object } of app._campaignWorld.session().world().objects()) { const name = types[object.type - 70]?.assetName + '/' + object.owner; total[name] = (total[name] ?? 0) + 1; } return total; });
// 새 맵의 섬 배치 창에서 첫 섬을 골라 지도 가운데에 놓는다.
async function addIsland(page) {
  await tap(page, (app) => { const root = app._clientGump, token = root.lifetimeState().currentDialog, node = token && root.node(token); if (!node?.layout?.list || !node.ready) return null; const list = root.node(node.layout.list), box = root.collection().bounds(node.layout.list); return { x: box.left + list.cellWidth / 2, y: box.top + list.cellHeight / 2 }; });
  await page.waitForFunction(() => { const root = window.netstorm._clientGump; return root.node(root.lifetimeState().currentDialog)?.interaction.drag; }); const middle = (app) => { const root = app._clientGump, box = root.collection().bounds(root.node(root.lifetimeState().currentDialog).layout.map); return { x: (box.left + box.right) / 2, y: (box.top + box.bottom) / 2 }; };
  const islands = () => page.evaluate(() => { const bytes = window.netstorm._surfaceStorage.islands; return new DataView(bytes.buffer, bytes.byteOffset, 4).getUint32(0, true); }), before = await islands(); await tap(page, middle); await expect.poll(islands).toBe(before + 1); await closeIslands(page); await page.waitForTimeout(300);
}

test('저장하지 않은 변경이 있을 때만 탭을 닫기 전에 묻는다', async ({ page }) => {
  const errors = []; await open(page, 'english', errors, WIDE); expect(await guarded(page)).toBe(false); await pressEdit(page); expect(await guarded(page)).toBe(false);
  await create(page, CHOICES.english[0], 'GUARD'); await page.waitForTimeout(400); expect(await guarded(page)).toBe(false); await addIsland(page); expect(await guarded(page)).toBe(true); // 아무것도 하지 않은 새 맵은 묻지 않는다.
  const asked = []; page.on('dialog', (dialog) => { asked.push(dialog.type()); void dialog.dismiss(); }); await page.evaluate(() => { window.stillHere = true; setTimeout(() => window.location.reload(), 0); }); await expect.poll(() => asked).toEqual(['beforeunload']); await page.waitForTimeout(500); // 실제 새로 고침을 브라우저가 묻는다.
  expect(await page.evaluate(() => window.stillHere && window.netstorm._clientGameplay.world.editor)).toBeTruthy(); await leave(page); const file = await saving(page, () => press(page, 'Yes')); expect(file.name).toBe('GUARD.nsmap'); await atMenu(page); expect(await guarded(page)).toBe(false);
  await reopen(page, CHOICES.english[1], file); await page.waitForTimeout(300); expect(await guarded(page)).toBe(false); // 내려받은 파일을 연 직후에도 묻지 않는다.
  await bar(page, 'Edit', 'Scenario...'); await pick(page, 'Player start', 'myStartMoney'); await write(page, '6000'); await pick(page, 'Back'); expect(await guarded(page)).toBe(true); await pick(page, 'Discard'); await expect.poll(() => guarded(page)).toBe(false); // 보류한 시나리오도 변경이고, 버리면 사라진다.
  await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); expect(asked).toEqual(['beforeunload']); expect(errors).toEqual([]); // 바꾼 것이 없으면 그냥 새로 고친다.
});

test('건물을 놓고 다리의 강도와 소유자를 바꿔 저장한 맵을 다시 연다', async ({ page }) => {
  const errors = []; await open(page, 'english', errors, WIDE); await pressEdit(page); await load(page, CHOICES.english[1]); const before = await objects(page);
  for (const [x, y, toX, toY] of [[60, 145, 600, 420], [21, 188, 700, 440]]) { await page.mouse.click(x, y, { delay: 60 }); await page.waitForTimeout(300); await page.mouse.move(toX, toY, { steps: 4 }); await expect.poll(() => page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().legal)).toBe(1); await page.mouse.click(toX, toY, { delay: 60 }); await page.waitForTimeout(600); } // 왼쪽 도구판에서 골라 섬 위에 놓는다.
  await expect.poll(() => objects(page)).toMatchObject({ 'sunAviary/1': (before['sunAviary/1'] ?? 0) + 1, 'thunderBattery/1': (before['thunderBattery/1'] ?? 0) + 1 });
  const bridges = () => page.evaluate(() => { const app = window.netstorm, core = app._campaignWorld.session().core(), list = []; for (let sid = 2; sid < core.pool.capacity; sid++) { const raw = core.pool.physical(sid); if (!(raw[11] & 3) && raw[10] === core.bridgeState.bridgeType) { const code = core.frames[raw[10]].codes[new DataView(raw.buffer, raw.byteOffset + 36, 4).getInt32(0, true)]; list.push([raw[34], code.side, code.flags & 0x40]); } } return list; }), started = await bridges(); expect(started.length).toBeGreaterThan(20);
  await bar(page, 'Edit', 'Set All Bridge', 'Hard'); await page.waitForTimeout(300); const hard = await bridges(); expect(hard.length).toBe(started.length); expect(started.some((bridge) => !bridge[2])).toBe(true); expect(hard.every((bridge) => bridge[2])).toBe(true);
  const sid = await page.evaluate(() => { const app = window.netstorm, world = app._campaignWorld, core = world.session().core(), box = world.mapView(); for (let y = box.top + 20; y < box.bottom; y += 4) for (let x = box.left + 20; x < box.right; x += 4) { const sid = world.pick(x, y, 0); if (sid > 1 && core.pool.physical(sid)[10] === core.bridgeState.bridgeType && core.pool.physical(sid)[34] === 1 && world.pick(x + 3, y + 3, 0) === sid) { window.bridgePoint = { x: x + 1, y: y + 1 }; return sid; } } return 0; }); expect(sid).toBeGreaterThan(0);
  await tap(page, () => window.bridgePoint, null, { button: 'right' }); await tap(page, (app) => { const root = app._clientGump; for (const token of root.createState().entries) { const node = token && root.node(token), row = node?.items?.findIndex((item) => item.command === 0x02000095) ?? -1; if (row >= 0 && (node.flags & 1) && !node.expanding) { const box = root.collection().bounds(token); return { x: box.left + 20, y: box.top + node.offsets[row] + node.heights[row] / 2 }; } } return null; });
  await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'setowner')); await page.waitForTimeout(200); await page.screenshot({ path: test.info().outputPath('owner.png') }); await press(page, 'Computer #2'); await expect.poll(() => page.evaluate((sid) => window.netstorm._campaignWorld.session().core().pool.physical(sid)[34], sid)).not.toBe(1);
  const changed = (await bridges()).map(String).sort(), placed = await objects(page); await page.keyboard.press('Escape'); await page.screenshot({ path: test.info().outputPath('edited.png') }); await leave(page); const file = await saving(page, () => press(page, 'Yes')); await atMenu(page);
  await reopen(page, CHOICES.english[1], file); await page.waitForTimeout(500); expect((await bridges()).map(String).sort()).toEqual(changed); const again = await objects(page); for (const name of ['sunAviary/1', 'thunderBattery/1', 'bridge/1', 'bridge/2', 'temple/1']) expect(again[name], name).toBe(placed[name]); await page.screenshot({ path: test.info().outputPath('reopened.png') }); expect(errors).toEqual([]);
});

test('시나리오와 번역을 고쳐 저장하고 Test Battle에서 본 뒤 그대로 돌아온다', async ({ page }) => {
  const errors = [], downloads = [], { decodeNsmap } = await import('../www/editor/nsmap-document.js'); page.on('download', (file) => downloads.push(file.suggestedFilename())); await open(page, 'korean', errors, WIDE); await pressEdit(page); await load(page, CHOICES.korean[1]);
  await bar(page, 'Edit', 'Scenario...'); await pick(page, '메시지', '미션 브리핑', '본문', '문구 편집'); await write(page, '<h2>시험 섬</h2>\n한국어 안내입니다.'); await pick(page, '이전', '이전', '메시지 추가', '승리', '버튼 추가', '지식 보기'); expect((await rows(page)).filter((row) => row.startsWith('버튼:'))).toEqual(['버튼: 미션 나가기 [MissionAbort,1]', '버튼: 지식 보기 [ShowTechnology,55]']);
  await pick(page, '이전', '메시지 추가', '시작하고 몇 초 뒤'); await write(page, '45'); await expect.poll(async () => (await rows(page))[0]).toContain('45'); await pick(page, '이전', '이전', '언어와 번역', '편집: English', '이전', '메시지', '미션 브리핑', '본문', '문구 편집'); await write(page, '<h2>Test Isle</h2>\nEnglish briefing.');
  await pick(page, '이전', '이전', '이전', '플레이어 시작 설정', 'myStartMoney'); await write(page, '7777'); await pick(page, '이전'); await page.screenshot({ path: test.info().outputPath('scenario.png') });
  const file = await saving(page, () => pick(page, '변경 저장')), saved = decodeNsmap(new Uint8Array(file.bytes)); expect(file.name).toBe('Islands.nsmap'); expect(saved.scenario).toMatch(/myStartMoney="7777"/u); expect([...saved.texts.get('korean').values()]).toContain('<h2>시험 섬</h2>\n한국어 안내입니다.'); expect([...saved.texts.get('english').values()]).toContain('<h2>Test Isle</h2>\nEnglish briefing.'); expect(await guarded(page)).toBe(false); // 시나리오의 저장도 파일을 내려받는다.
  const before = await objects(page); await bar(page, 'Game', 'Test Battle'); expect(await briefing(page)).toContain('<h2>시험 섬</h2>\n한국어 안내입니다.'); await page.screenshot({ path: test.info().outputPath('battle.png') }); expect(await guarded(page)).toBe(false); await press(page, 'Go!'); await expect.poll(() => page.evaluate(() => !window.netstorm._mainMenu.dialog)).toBe(true);
  expect(await page.evaluate(() => window.netstorm._campaignWorld.session().sp(1))).toBe(7777); await page.waitForTimeout(1500); await page.evaluate(() => { window.oldWorld = window.netstorm._campaignWorld; }); await bar(page, 'Game', 'Restart Mission'); await page.waitForFunction(() => window.netstorm._campaignWorld && window.netstorm._campaignWorld !== window.oldWorld, null, { timeout: 20000 }); expect(await briefing(page)).toContain('한국어 안내입니다.'); await press(page, 'Go!'); await page.waitForTimeout(800); await bar(page, 'Game', 'Return to Editing'); expect(await editor(page)).toBe('Islands'); await page.waitForTimeout(500); expect(await guarded(page)).toBe(false); expect(downloads).toEqual(['Islands.nsmap']); // 전투를 다녀와도 새로 내려받지 않고, 바뀐 것도 없다.
  const after = await objects(page); for (const name of ['bridge/1', 'bridge/2', 'sunAviary/1', 'temple/1', 'priest/1']) expect(after[name], name).toBe(before[name]); await leave(page); const last = await saving(page, () => press(page, '예')); await atMenu(page); const kept = decodeNsmap(new Uint8Array(last.bytes)); expect(content(kept.fort)).toEqual(content(saved.fort)); expect(kept.scenario).toBe(saved.scenario); expect(kept.texts).toEqual(saved.texts);
  await page.goto('/?lang=english'); const { enterMainMenu } = await import('../../tools/testing/enter-main-menu.mjs'); await enterMainMenu(page); await reopen(page, CHOICES.english[1], last); await page.waitForTimeout(400); await bar(page, 'Game', 'Test Battle'); expect(await briefing(page)).toContain('<h2>Test Isle</h2>\nEnglish briefing.'); expect(errors).toEqual([]); // 영어 화면에서는 영어 안내가 나온다.
});

test('다른 이름으로 저장하면 새 파일을 내려받고 있는 이름은 거부한다', async ({ page }) => {
  const errors = []; await open(page, 'korean', errors, WIDE); await pressEdit(page); await create(page, CHOICES.korean[0], 'FIRST'); await page.waitForTimeout(300); await addIsland(page);
  await bar(page, 'Edit', 'Save as...'); const file = await saving(page, () => rename(page, 'SECOND')); expect(file.name).toBe('SECOND.nsmap'); await expect.poll(() => page.evaluate(() => window.netstorm._clientFort.current())).toBe('SECOND'); expect(await guarded(page)).toBe(false);
  await bar(page, 'Edit', 'Save as...'); await rename(page, 'FIRST'); await page.waitForFunction(() => window.netstorm._mainMenu.controlPoint('확인')); await page.waitForTimeout(200); await page.screenshot({ path: test.info().outputPath('taken.png') }); await press(page, '확인'); await typing(page); expect(await page.evaluate(() => window.netstorm._clientFort.current())).toBe('SECOND'); await press(page, 'Cancel'); // 이 세션에서 만든 이름이라 거부하고 창을 남긴다.
  await leave(page); await press(page, '아니오'); await atMenu(page); await reopen(page, CHOICES.korean[1], file); await closeIslands(page); expect(await page.evaluate(() => { const bytes = window.netstorm._surfaceStorage.islands; return new DataView(bytes.buffer, bytes.byteOffset, 4).getUint32(0, true); })).toBeGreaterThan(0); expect(errors).toEqual([]);
});

// 여섯 언어에서 전투를 떠난 뒤의 창을 보고, 언어마다 한 단추씩 눌러 본다.
for (const [language, labels] of Object.entries(LEFT)) test(`전투에서 바로 나가면 저장하지 않은 맵을 묻는다: ${language}`, async ({ page }) => {
  const errors = []; await open(page, language, errors, WIDE); await pressEdit(page); await create(page, CHOICES[language][0], 'LEFT'); await page.waitForTimeout(300); await addIsland(page); await bar(page, 'Game', 'Test Battle'); await briefing(page); expect(await guarded(page)).toBe(true); await press(page, (await buttons(page))[0]); await page.waitForTimeout(400);
  await bar(page, 'Game', 'Leave Mission'); await expect.poll(async () => (await buttons(page))?.length ?? 0).toBeGreaterThan(1); await press(page, (await buttons(page))[0]); await atMenu(page); await expect.poll(() => buttons(page)).toEqual(labels); await page.waitForTimeout(200); await page.screenshot({ path: test.info().outputPath('left.png') }); expect(await guarded(page)).toBe(true);
  const turn = Object.keys(LEFT).indexOf(language) % 3;
  if (turn === 0) { const file = await saving(page, () => press(page, labels[0])); expect(file.name).toBe('LEFT.nsmap'); }
  else if (turn === 1) { await press(page, labels[1]); expect(await editor(page)).toBe('LEFT'); await page.waitForTimeout(400); expect(await guarded(page)).toBe(true); await leave(page); await press(page, (await buttons(page))[1]); await atMenu(page); } // 계속 편집하면 아직 저장하지 않은 것으로 남는다.
  else { await page.keyboard.press('Escape'); await page.waitForTimeout(200); if (await buttons(page)) await press(page, labels[2]); else { await press(page, await page.evaluate(() => window.netstorm._resources.translate('Edit'))); await expect.poll(() => buttons(page)).toEqual(labels); await press(page, labels[2]); } } // ESC로 닫아도 Edit를 누르면 다시 묻는다.
  await expect.poll(() => guarded(page)).toBe(false); await page.waitForTimeout(300); expect(await buttons(page)).toBe(null); await pressEdit(page); expect(await buttons(page)).toEqual(CHOICES[language]); expect(errors).toEqual([]);
});
