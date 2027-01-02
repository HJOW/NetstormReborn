// 시나리오 편집 웹 창을 실제 Chromium에서 쓴다: 일곱 탭의 값과 저장, 거부와 취소, 미리보기, 키보드와 초점, 여섯 언어와 세 화면 크기, 맵에서 온 글자를 HTML로 해석하지 않는지다.
// 사용(webpj 폴더): npx playwright test scenario-panel.spec.js (2027-01-01 WB04-E3095, WB-PANEL-3·4)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { CHOICES, choose, editor, guarded, open, pressEdit, saving, scenario } = require('./map-editor-common');

const WIDE = { width: 1280, height: 720 }; // 기본 화면 크기다.
test.setTimeout(90000);

// 섬이 있는 원본 맵에 이 시나리오를 붙여 불러오고 시나리오 창을 연다.
async function start(page, { language = 'english', script = null, size = WIDE, errors = [] } = {}) {
  const { convertNsmap, encodeNsmap, normalizeNsmapNewlines } = await import('../www/editor/nsmap-document.js'), { createDefaultEditorScenario } = await import('../www/editor/scenario-document.js');
  const map = encodeNsmap(convertNsmap(new Uint8Array(fs.readFileSync(path.resolve(__dirname, '../../assets/game-data/d/sw_m2.fort'))), new Map([['english', normalizeNsmapNewlines(script ?? createDefaultEditorScenario('Islands').text)]])).document);
  await open(page, language, errors, WIDE); await pressEdit(page); await choose(page, CHOICES[language][1], { name: 'Islands.nsmap', mimeType: 'application/json', buffer: Buffer.from(map) }); expect(await editor(page)).toBe('Islands'); await page.waitForTimeout(400);
  const panel = await scenario(page); if (size !== WIDE) { await page.setViewportSize(size); await page.waitForTimeout(300); } return panel;
}
const decode = async (file) => (await import('../www/editor/nsmap-document.js')).decodeNsmap(new Uint8Array(file.bytes)); // 내려받은 파일의 문서다.

test('일곱 탭에서 고친 값이 한 번에 저장되고 다시 열어도 그대로다', async ({ page }) => {
  const errors = [], panel = await start(page, { errors }); await expect(panel.locator('[data-tab=General]')).toBeFocused();
  await panel.locator('[data-key=title]').fill('Panel Map'); await panel.locator('[data-action=denySalvage]').click(); await panel.locator('[data-action=moreGeysers]').click(); await expect(panel.locator('[data-action=moreGeysers]')).toHaveAttribute('aria-pressed', 'true'); await page.screenshot({ path: test.info().outputPath('general.png') });
  await panel.tab('PlayerTab'); await panel.locator('[data-key=myStartMoney]').fill('7500'); await expect(panel.locator('[data-key=myStartMoney-range]')).toHaveValue('7500'); await panel.locator('[data-unit=bulf]').click(); await expect(panel.locator('[data-unit=bulf]')).toHaveAttribute('aria-pressed', 'false'); await expect(panel.locator('[data-unit=sunArcher]')).toHaveAttribute('aria-pressed', 'true'); await page.screenshot({ path: test.info().outputPath('player.png') }); // 모두(all)에서 하나만 끈다.
  await panel.tab('Units'); await panel.locator('[data-unit=rainFence]').click(); await panel.locator('[data-unit=bombHeal]').click(); await panel.locator('[data-unit=bombHeal]').click(); await expect(panel.locator('[data-unit=rainFence]')).toHaveAttribute('data-state', 'banned'); await page.screenshot({ path: test.info().outputPath('units.png') });
  await panel.tab('AiTab'); await panel.locator('[data-key=aiStartMoney]').fill('3000'); await panel.locator('[data-key=ai2Name]').fill('Nimbus'); await expect(panel.locator('[data-key=ai3StartMoney]')).toHaveAttribute('placeholder', '3000'); // 공통값을 물려받는 칸이 바로 바뀐다.
  await panel.locator('[data-key=ai2Color]').selectOption('red'); await panel.locator('[data-key=ai3Off]').selectOption('1'); await page.screenshot({ path: test.info().outputPath('ai.png') });
  await panel.locator('[data-action=ai2Ability]').click(); await panel.locator('[data-action=BUILD_DAIS]').click(); await expect(panel.locator('[data-key=ai2Ability]')).toHaveValue('!BUILD_DAIS'); await page.screenshot({ path: test.info().outputPath('ability.png') }); await panel.locator('[data-action=back]').click();
  await panel.locator('[data-action=ai2Tech]').click(); await panel.locator('[data-unit=outpost]').click(); await expect(panel.locator('[data-unit=outpost]')).toHaveAttribute('aria-pressed', 'true'); await panel.locator('[data-action=back]').click();
  await panel.tab('Allies'); await panel.locator('[data-action=ally-2-3]').click(); await expect(panel.locator('[data-action=ally-3-2]')).toHaveAttribute('aria-pressed', 'true'); await panel.locator('[data-action=mutual]').click(); await panel.locator('[data-action=ally-3-2]').click(); await expect(panel.locator('[data-action=ally-2-3]')).toHaveAttribute('aria-pressed', 'true'); await panel.locator('[data-action=ally-2-1]').click(); await page.screenshot({ path: test.info().outputPath('allies.png') }); // 한쪽만 동맹인 상태도 만들 수 있다.
  await panel.tab('Messages'); await panel.locator('[data-item="0"] textarea').fill('<h2>Isle</h2>\nHold on.'); await panel.locator('[data-key=new-message]').selectOption('victory'); await panel.locator('[data-action=add-message]').click(); await expect(panel.locator('.nsp-list button')).toHaveCount(2); await panel.locator('[data-key=new-button]').selectOption('Knowledge'); await panel.locator('[data-action=add-button]').click(); await expect(panel.locator('[data-item]')).toHaveCount(3); await expect(panel.locator('[data-preview] canvas')).toBeVisible(); await page.screenshot({ path: test.info().outputPath('messages.png') });
  await panel.locator('[data-key=language]').selectOption('korean'); await panel.tab('Translate'); await expect(panel.locator('.nsp-base').first()).toBeVisible(); const body = panel.locator('textarea').first(); await body.fill('<h2>섬</h2>\n버티세요.'); await panel.locator('h3[data-text=title] ~ input').first().fill('한국어 맵'); await page.screenshot({ path: test.info().outputPath('translate.png') });
  expect(await guarded(page)).toBe(true); const file = await saving(page, () => panel.save()), saved = await decode(file); await expect(panel).toHaveCount(0); expect(await guarded(page)).toBe(false);
  expect(saved.scenario).toMatch(/denySalvage="1"/u); expect(saved.scenario).toMatch(/moreGeysers="1"/u); expect(saved.scenario).toMatch(/myStartMoney="7500"/u); expect(saved.scenario).toMatch(/myTech="sunArcher;(?!.*bulf).*"/u); expect(saved.scenario).toMatch(/techAllowed="deny;rainFence"/u);
  expect(saved.scenario).toMatch(/aiStartMoney="3000"/u); expect(saved.scenario).toMatch(/ai2Color="red"/u); expect(saved.scenario).toMatch(/ai3Off="1"/u); expect(saved.scenario).toMatch(/ai2Ability="!BUILD_DAIS"/u); expect(saved.scenario).toMatch(/ai2Tech=".*;outpost"/u); expect(saved.scenario).toMatch(/ai2AllyList="3;1"/u); expect(saved.scenario).toMatch(/ai3AllyList=""/u); expect(saved.scenario).toMatch(/,ShowTechnology,55/u);
  expect([...saved.texts.get('english').values()]).toEqual(expect.arrayContaining(['Panel Map', 'Nimbus', '<h2>Isle</h2>\nHold on.'])); expect([...saved.texts.get('korean').values()]).toEqual(expect.arrayContaining(['한국어 맵', '<h2>섬</h2>\n버티세요.']));
  await scenario(page); await expect(panel.locator('[data-key=title]')).toHaveValue('Panel Map'); await panel.tab('Allies'); await expect(panel.locator('[data-action=ally-2-3]')).toHaveAttribute('aria-pressed', 'true'); await expect(panel.locator('[data-action=ally-3-2]')).toHaveAttribute('aria-pressed', 'false'); await panel.locator('[data-action=cancel]').click(); await expect(panel).toHaveCount(0); expect(errors).toEqual([]); // 바꾼 것이 없으면 묻지 않고 닫는다.
});

test('쓸 수 없는 값은 저장을 막고 알려 주며, 취소하면 아무것도 바뀌지 않는다', async ({ page }) => {
  const errors = [], panel = await start(page, { errors }); await panel.tab('PlayerTab'); const money = panel.locator('[data-key=myStartMoney]'); await money.fill('12abc'); await expect(money).toHaveAttribute('aria-invalid', 'true'); await expect(panel.locator('[data-tab=PlayerTab]')).toHaveAttribute('aria-invalid', 'true');
  await panel.tab('General'); await panel.locator('[data-action=save]').click(); await expect(money).toBeVisible(); await expect(money).toHaveValue('12abc'); await expect(money).toBeFocused(); await page.screenshot({ path: test.info().outputPath('invalid.png') }); // 저장하려 하면 고칠 칸으로 데려간다.
  await money.fill('900'); await expect(money).not.toHaveAttribute('aria-invalid', 'true'); await panel.tab('AiTab'); await panel.locator('[data-key=ai2Collectors]').fill('1.5'); await expect(panel.locator('[data-key=ai2Collectors]')).toHaveAttribute('aria-invalid', 'true'); await panel.locator('[data-key=ai2Collectors]').fill('');
  await page.keyboard.press('Escape'); await expect(panel.getByRole('alertdialog')).toBeVisible(); await page.keyboard.press('Escape'); await expect(panel.getByRole('alertdialog')).toHaveCount(0); await expect(panel).toBeVisible(); // 묻는 중의 ESC는 계속 편집이다.
  await panel.locator('[data-action=cancel]').click(); await panel.locator('[data-action=discard]').click(); await expect(panel).toHaveCount(0); expect(await guarded(page)).toBe(false); await scenario(page); await panel.tab('PlayerTab'); await expect(money).toHaveValue('5000'); expect(errors).toEqual([]);
});

test('계산식과 모르는 항목을 지키고 맵의 글자를 HTML로 해석하지 않는다', async ({ page }) => {
  const script = '[Header]\nmissionType="Tutorial"\ntitle="<img src=x onerror=window.hacked=1>"\nmyStartMoney="{mission.base}"\nbase=1200\nmyTech="sunArcher;priest"\ntechAllowed="deny;all;allow;sunArcher"\nmyAllyList="2"\nai2AllyList="1"\n\n[A.]\n<h2><img src=x onerror=window.hacked=1></h2>\n<script>window.hacked=1</script>Body\n$Button=Go!,DoNothing,0\n$Checked=Row,Tell,Extra,1,1\n\n[Extra]\nMore\n$Button=Ok,DoNothing,0\n\n[END]\n';
  const errors = [], panel = await start(page, { errors, script }); await expect(panel.locator('[data-key=title]')).toHaveValue(/^<img/u); await panel.tab('PlayerTab'); await expect(panel.locator('[data-key=myStartMoney]')).toHaveValue('{mission.base}'); await expect(panel.locator('[data-key=myStartMoney-range]')).toHaveCount(0);
  await panel.locator('[data-unit=sunCannon]').click(); await panel.tab('Units'); await expect(panel.locator('[data-unit=sunArcher]')).not.toHaveAttribute('data-state', 'banned'); await expect(panel.locator('[data-unit=bulf]')).toHaveAttribute('data-state', 'banned'); await panel.locator('[data-unit=bulf]').click();
  await panel.tab('Messages'); await expect(panel.locator('.nsp-list button')).toHaveCount(2); await panel.locator('[data-action=message-0]').click(); await page.waitForTimeout(500); await panel.tab('Translate'); expect(await page.evaluate(() => [window.hacked, document.querySelectorAll('[data-netstorm-panel] img[src=x], [data-netstorm-panel] script').length])).toEqual([undefined, 0]);
  const saved = await decode(await saving(page, () => panel.save())); for (const kept of ['{mission.base}', 'base=1200', 'myAllyList="2"', '$Checked=']) expect(saved.scenario).toContain(kept); expect(saved.scenario).toContain('myTech="sunArcher;priest;sunCannon"'); expect(saved.scenario).toContain('techAllowed="deny;all;allow;sunArcher;bulf"'); expect(errors).toEqual([]);
});

test('한글 조합과 키가 게임에 새지 않고 초점이 창 안에 머문다', async ({ page }) => {
  const errors = [], panel = await start(page, { errors, language: 'korean' }); await page.evaluate(() => { window.leaked = []; for (const name of ['keydown', 'keyup', 'pointerdown', 'wheel', 'paste', 'compositionstart', 'compositionend']) window.addEventListener(name, (event) => window.leaked.push(event.type)); });
  const title = panel.locator('[data-key=title]'); await title.focus(); await title.press('Control+a'); const cdp = await page.context().newCDPSession(page); for (const text of ['ㅅ', '서', '섬']) await cdp.send('Input.imeSetComposition', { text, selectionStart: text.length, selectionEnd: text.length }); await page.waitForTimeout(400); await cdp.send('Input.insertText', { text: '섬' }); await expect(title).toHaveValue('섬');
  const seen = new Set(); for (let step = 0; step < 40; step += 1) { await page.keyboard.press('Tab'); seen.add(await page.evaluate(() => document.activeElement.closest('[data-netstorm-panel]') ? document.activeElement.dataset.key ?? document.activeElement.dataset.action : 'outside')); } expect(seen.has('outside')).toBe(false); expect(seen.has('title') && seen.has('save') && seen.has('denySalvage')).toBe(true);
  await panel.locator('[data-tab=General]').focus(); for (let step = 0; step < 3; step += 1) await page.keyboard.press('ArrowRight'); await expect(panel.locator('[data-tab=AiTab]')).toBeFocused(); await expect(panel.locator('table')).toBeVisible(); // 화살표로 탭을 옮긴다.
  expect(await page.evaluate(() => [window.leaked, window.netstorm._clientInputQueue.empty])).toEqual([[], true]); expect(errors).toEqual([]);
});

for (const language of Object.keys(CHOICES)) test(`세 화면 크기에서 잘리지 않는다: ${language}`, async ({ page }) => {
  const errors = [], panel = await start(page, { errors, language });
  for (const [width, height] of [[1280, 720], [640, 480], [390, 844]]) { // 넓은 화면, 가장 작은 게임 화면, 세로 휴대폰이다.
    await page.setViewportSize({ width, height }); await page.waitForTimeout(250);
    for (const tab of ['General', 'PlayerTab', 'Units', 'AiTab', 'Allies', 'Messages', 'Translate']) { await panel.tab(tab); await page.waitForTimeout(60); if (language === 'korean' || language === 'german') await page.screenshot({ path: test.info().outputPath(`${width}-${tab}.png`) });
      const clipped = await panel.evaluate((root) => { const box = root.getBoundingClientRect(), bad = []; for (const node of root.querySelectorAll('button,h2,h3,p,label>span,code')) { if (node.closest('.nsp-scroll,.nsp-list')) continue; const rect = node.getBoundingClientRect(); if (rect.left < box.left - 1 || rect.right > box.right + 1 || node.clientWidth && node.scrollWidth > node.clientWidth + 1) bad.push(node.textContent.slice(0, 40)); } const body = root.querySelector('.nsp-body'); return { bad, sideways: body.scrollWidth > body.clientWidth + 1 }; });
      expect(clipped, `${width}x${height} ${tab}`).toEqual({ bad: [], sideways: false }); await expect(panel.locator('[data-action=save]')).toBeInViewport(); }
  }
  expect(errors).toEqual([]);
});
