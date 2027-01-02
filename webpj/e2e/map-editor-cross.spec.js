// 웹과 다른 판본이 서로의 커스텀 맵을 열 수 있는지 실제 Chromium에서 본다. 폴더를 주지 않으면 건너뛴다.
// 사용(webpj 폴더): NETSTORM_MAPS_OUT=<새 폴더>를 주면 웹에서 만든 맵 두 개를 그 폴더에 저장한다. NETSTORM_MAPS_IN=<맵 폴더;맵 폴더>를 주면 그 안의 맵을 모두 열어 다시 저장하고 내용을 견준다.
// 다른 판본은 tools/mcp_cpp_nsmap_smoke.py, tools/mcp_dn_nsmap_smoke.py, elecpj/tools/smoke-nsmap.mjs의 cross로 같은 폴더를 연다. (2027-01-01 WB04-E3092, WB-CMAP-6)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { CHOICES, atMenu, bar, choose, closeIslands, content, create, editor, leave, open, press, pressEdit, saving, scenario, tap } = require('./map-editor-common');

const { NETSTORM_MAPS_OUT: output, NETSTORM_MAPS_IN: inputs } = process.env; // 내보낼 폴더와 견줄 폴더들이다.
const WIDE = { width: 1280, height: 720 }; // 좌표를 쓰는 조작의 화면 크기다.
test.setTimeout(170000);

test('웹에서 고친 맵과 새 맵을 저장한다', async ({ page }) => {
  test.skip(!output, 'NETSTORM_MAPS_OUT가 없다'); fs.mkdirSync(output, { recursive: true }); const errors = [], { convertNsmap, encodeNsmap, normalizeNsmapNewlines } = await import('../www/editor/nsmap-document.js'), { createDefaultEditorScenario } = await import('../www/editor/scenario-document.js');
  const map = encodeNsmap(convertNsmap(new Uint8Array(fs.readFileSync(path.resolve(__dirname, '../../assets/game-data/d/sw_m2.fort'))), new Map([['english', normalizeNsmapNewlines(createDefaultEditorScenario('Web Islands').text)]])).document), keep = (file) => fs.writeFileSync(path.join(output, file.name), file.bytes);
  await open(page, 'korean', errors, WIDE); await pressEdit(page); await choose(page, CHOICES.korean[1], { name: 'WEBMAP.nsmap', mimeType: 'application/json', buffer: Buffer.from(map) }); await editor(page); await page.waitForTimeout(400);
  await page.mouse.click(60, 145, { delay: 60 }); await page.waitForTimeout(300); await page.mouse.move(600, 420, { steps: 4 }); await expect.poll(() => page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().legal)).toBe(1); await page.mouse.click(600, 420, { delay: 60 }); await page.waitForTimeout(1500); await bar(page, 'Edit', 'Set All Bridge', 'Hard'); // 건물 하나와 단단한 다리다.
  const panel = await scenario(page); await panel.tab('Messages'); await panel.locator('[data-item="0"] textarea').fill('<h2>웹에서 만든 섬</h2>\n한국어 안내입니다.'); await panel.locator('[data-key=new-message]').selectOption({ label: '승리' }); await panel.locator('[data-action=add-message]').click(); await panel.tab('PlayerTab'); await panel.locator('[data-key=myStartMoney]').fill('6500'); keep(await saving(page, () => panel.save()));
  await leave(page); await press(page, '아니오'); await atMenu(page); await pressEdit(page); await create(page, CHOICES.korean[0], 'WEBNEW'); await page.waitForTimeout(300);
  await tap(page, (app) => { const root = app._clientGump, token = root.lifetimeState().currentDialog, node = token && root.node(token); if (!node?.layout?.list || !node.ready) return null; const list = root.node(node.layout.list), box = root.collection().bounds(node.layout.list); return { x: box.left + list.cellWidth / 2, y: box.top + list.cellHeight / 2 }; }); await page.waitForTimeout(400);
  await tap(page, (app) => { const root = app._clientGump, box = root.collection().bounds(root.node(root.lifetimeState().currentDialog).layout.map); return { x: (box.left + box.right) / 2, y: (box.top + box.bottom) / 2 }; }); await page.waitForTimeout(500); await closeIslands(page); await leave(page); keep(await saving(page, () => press(page, '예'))); expect(fs.readdirSync(output).sort()).toEqual(['WEBMAP.nsmap', 'WEBNEW.nsmap']); expect(errors).toEqual([]);
});

test('다른 판본이 저장한 맵을 열어 다시 저장해도 내용이 같다', async ({ page }) => {
  test.skip(!inputs, 'NETSTORM_MAPS_IN이 없다'); const errors = [], { decodeNsmap, encodeNsmap } = await import('../www/editor/nsmap-document.js'); await open(page, 'korean', errors, WIDE);
  const files = inputs.split(';').flatMap((folder) => fs.readdirSync(folder).filter((name) => name.endsWith('.nsmap')).map((name) => path.join(folder, name))); expect(files.length).toBeGreaterThan(0);
  for (const file of files) { // 맵마다 메인 메뉴에서 새로 불러온다.
    const before = decodeNsmap(new Uint8Array(fs.readFileSync(file))); await pressEdit(page); await choose(page, CHOICES.korean[1], file); expect((await editor(page)).toLowerCase(), file).toBe(path.basename(file, '.nsmap').toLowerCase()); await page.waitForTimeout(300); await leave(page); const after = decodeNsmap(new Uint8Array((await saving(page, () => press(page, '예'))).bytes)); await atMenu(page);
    expect(content(after.fort), file).toEqual(content(before.fort)); expect(Buffer.from(encodeNsmap({ ...after, fort: before.fort })).equals(Buffer.from(encodeNsmap(before))), file).toBe(true); console.log('통과', file);
  }
  expect(errors).toEqual([]);
});
