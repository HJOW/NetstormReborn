// 메인 메뉴와 도움말 화면을 마우스 없이 쓸 수 있는지, 접근성 트리의 이름·역할·상태가 맞는지, 마우스와 그림은 그대로인지 확인한다. (2026-12-30 WB04-E3074)
const { test, expect } = require('@playwright/test');

// 번들 페이지가 기본이고 NETSTORM_A11Y_PAGE=debug.html 이면 번들 없이 확인한다.
const PAGE = `/${process.env.NETSTORM_A11Y_PAGE ?? ''}`;
// 기본 설정에 지정 값을 덮어써 저장용 JSON 문자열을 만든다.
const settings = (values = {}) => JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, ...values } });
// 게임을 열고 시작 화면까지 기다린다. 돌려주는 배열에는 페이지 오류가 쌓인다.
async function open(page, { lang = 'english', aspect = '4:3', size = { width: 1024, height: 768 }, values = {}, homepage = null } = {}) {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  if (homepage) await page.route('**/dist/homepage.js', (route) => route.fulfill({ contentType: 'text/javascript; charset=utf-8', body: homepage }));
  await page.addInitScript((saved) => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', saved); }, settings(values));
  await page.setViewportSize(size); await page.goto(`${PAGE}?aspect=${aspect}&lang=${lang}`); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); return errors;
}
// 지금 초점을 가진 요소의 역할·이름·상태다.
const focus = (page) => page.evaluate(() => { const element = document.activeElement, tag = element.tagName.toLowerCase(); return `${element.getAttribute('role') ?? tag}:${(element.getAttribute('aria-label') ?? element.textContent).trim()}`; });
// 받은 키를 차례로 누르고 매번 잠깐 기다리는 함수다.
const press = async (page, ...keys) => { for (const key of keys) { await page.keyboard.press(key); await page.waitForTimeout(60); } };
// Enter를 눌러 메인 메뉴가 열릴 때까지 기다리는 함수다.
const enter = async (page) => { await press(page, 'Enter'); await page.waitForFunction(() => window.netstorm.state === 'mainMenu'); await page.waitForTimeout(100); };

test('키보드만으로 시작해 버튼·펼침 메뉴를 쓰고 돌아온다', async ({ page }) => {
  const errors = await open(page); expect(await focus(page)).toBe('button:NetStorm. Press Enter to start.');
  await enter(page); expect(await focus(page)).toBe('button:Campaign');
  // Tab을 여섯 번 눌러 초점이 옮겨 가는 순서를 모은다.
  const order = []; for (let index = 0; index < 6; index += 1) { order.push(await focus(page)); await press(page, 'Tab'); }
  expect(order).toEqual(['button:Campaign', 'button:Demo', 'button:Help', 'button:Edit', 'button:Credits', 'button:Options']); await press(page, 'Shift+Tab');
  await page.getByRole('button', { name: 'Options' }).focus(); await page.screenshot({ path: 'test-results/a11y-focus.png' });
  await expect(page.getByRole('button', { name: 'Options' })).toHaveAttribute('aria-expanded', 'false');
  await press(page, 'Enter'); await expect(page.getByRole('menu', { name: 'Options' })).toHaveCount(1); await expect(page.getByRole('button', { name: 'Options' })).toHaveAttribute('aria-expanded', 'true');
  const first = await focus(page); await press(page, 'ArrowDown'); const second = await focus(page); expect(second).not.toBe(first); await press(page, 'ArrowUp'); expect(await focus(page)).toBe(first); await press(page, 'ArrowUp'); await press(page, 'ArrowDown'); expect(await focus(page)).toBe(first);
  // 체크 항목은 상태를 알려 주고, 누르면 바뀐다.
  const check = page.getByRole('menuitemcheckbox').first(), name = await check.textContent(), before = await check.getAttribute('aria-checked'); await check.focus(); await press(page, 'Space');
  expect(await focus(page)).toBe('button:Options'); await press(page, 'Enter'); expect(await page.getByRole('menuitemcheckbox', { name }).getAttribute('aria-checked')).toBe(before === 'true' ? 'false' : 'true');
  // 하위 메뉴는 오른쪽으로 열고 왼쪽으로 닫는다.
  const parent = page.locator('[role=menuitem][aria-haspopup=menu]').first(), parentName = (await parent.textContent()).trim(); await parent.focus(); await press(page, 'ArrowRight'); await expect(page.getByRole('menu', { name: parentName })).toHaveCount(1);
  await page.screenshot({ path: 'test-results/a11y-submenu.png' }); await press(page, 'ArrowLeft'); await expect(page.getByRole('menu')).toHaveCount(1); expect(await focus(page)).toBe(`menuitem:${parentName}`);
  await press(page, 'Escape'); await expect(page.getByRole('menu')).toHaveCount(0); expect(await focus(page)).toBe('button:Options'); expect(errors).toEqual([]);
});

test('도움말 창의 본문을 읽고 링크·뒤로·확인을 키보드로 쓴다', async ({ page }) => {
  const errors = await open(page, { lang: 'korean' }); await enter(page); await page.getByRole('button', { name: '도움말' }).focus(); await press(page, 'Enter', 'Enter');
  await expect(page.getByRole('dialog', { name: '도움말' })).toHaveCount(1); expect(await focus(page)).toMatch(/^document:/u);
  const text = await page.locator('[role=document]').textContent(); expect(text.length).toBeGreaterThan(200); expect(text).toMatch(/[가-힣]/u);
  await press(page, 'Tab'); const link = await focus(page); expect(link).toMatch(/^link:/u); await page.screenshot({ path: 'test-results/a11y-help-link.png' });
  // 모든 링크가 초점을 받으면 본문 안에 보인다.
  const outside = await page.evaluate(async () => { const box = document.querySelector('[role=document]').getBoundingClientRect(), bad = []; for (const element of document.querySelectorAll('[role=link]')) { element.focus({ preventScroll: true }); await new Promise((done) => setTimeout(done, 30)); const rect = element.getBoundingClientRect(); if (rect.top < box.top - 1 || rect.bottom > box.bottom + 1 || rect.width < 4) bad.push(element.textContent); } return bad; });
  expect(outside).toEqual([]); const count = await page.getByRole('link').count(); expect(count).toBeGreaterThan(3); await page.screenshot({ path: 'test-results/a11y-help-last-link.png' });
  await page.getByRole('link').first().focus(); await press(page, 'Enter'); const topic = await page.locator('[role=document]').textContent(); expect(topic).not.toBe(text); expect(await focus(page)).toMatch(/^document:/u);
  await press(page, 'Shift+Tab'); expect(await focus(page)).toBe('button:확인'); await press(page, 'Shift+Tab'); const back = await focus(page); expect(back).toBe('button:뒤로'); await press(page, 'Enter'); expect(await page.locator('[role=document]').textContent()).toBe(text);
  const scroll = () => page.evaluate(() => window.netstorm._mainMenu.dialog.body.scroll); await press(page, 'PageDown'); expect(await scroll()).toBeGreaterThan(0);
  await press(page, 'Shift+Tab', 'Enter'); await expect(page.getByRole('dialog')).toHaveCount(0); expect(await focus(page)).toBe('button:도움말'); expect(errors).toEqual([]);
});

test('지식 창의 유닛을 키보드로 고르고 뒤로 돌아온다', async ({ page }) => {
  const errors = await open(page, { lang: 'korean' }); await enter(page); await page.getByRole('button', { name: '도움말' }).focus(); await press(page, 'Enter', 'ArrowDown'); expect(await focus(page)).toBe('menuitem:지식'); await press(page, 'Enter');
  await expect(page.getByRole('dialog', { name: '지식' })).toHaveCount(1); const names = await page.getByRole('dialog').getByRole('button').allTextContents(); expect(names).toEqual(expect.arrayContaining(['썬', '윈드', '레인', '썬더', '닫기'])); expect(names).toHaveLength(await page.evaluate(() => window.netstorm._mainMenu.dialog.cards().length) + 5); expect(names.every((name) => name.trim())).toBe(true);
  await press(page, 'Tab', 'Tab', 'Tab'); const card = await focus(page); await page.screenshot({ path: 'test-results/a11y-knowledge.png' }); await press(page, 'Enter'); await expect(page.getByRole('dialog', { name: '도움말' })).toHaveCount(1); await page.screenshot({ path: 'test-results/a11y-unit-help.png' });
  await page.getByRole('button', { name: '뒤로' }).focus(); await press(page, 'Enter'); expect(await focus(page)).toBe(card);
  await page.getByRole('button', { name: '닫기' }).focus(); await page.screenshot({ path: 'test-results/a11y-close.png' }); await press(page, 'Tab'); expect(await focus(page)).toBe(`button:${names[0]}`); await press(page, 'Escape'); await expect(page.getByRole('dialog')).toHaveCount(0); expect(await focus(page)).toBe('button:도움말'); expect(errors).toEqual([]);
});

test('범위 밖의 안내 창은 초점을 게임으로 돌리고 닫는 법을 알린다', async ({ page }) => {
  await open(page, { lang: 'korean' }); await enter(page); await press(page, 'Enter'); expect(await focus(page)).toMatch(/^img:넷스톰\. 게임 그림 안에 안내 창/u); await expect(page.getByRole('status')).toContainText('Escape');
  await expect(page.getByRole('navigation')).toHaveCount(0); await page.screenshot({ path: 'test-results/a11y-notice.png' }); await press(page, 'Escape'); expect(await focus(page)).toBe('button:캠페인');
  await press(page, 'F1'); expect(await focus(page)).toMatch(/^document:/u); await press(page, 'F1'); await expect(page.getByRole('dialog')).toHaveCount(1);
});

// 여섯 언어마다 문서 언어와 접근성 이름 검사를 만든다.
for (const [lang, code, menu] of [['english', 'en', 'Main menu'], ['korean', 'ko', '메인 메뉴'], ['japanese', 'ja', 'メインメニュー'], ['german', 'de', 'Hauptmenü'], ['french', 'fr', 'Menu principal'], ['spanish', 'es', 'Menú principal']]) {
  test(`${lang}: 문서 언어와 접근성 트리의 이름·역할`, async ({ page }) => {
    const errors = await open(page, { lang }); await enter(page); expect(await page.evaluate(() => document.documentElement.lang)).toBe(code);
    const shown = await page.evaluate(() => window.netstorm._mainMenu.buttons.map((button) => button.text)); expect(await page.getByRole('navigation', { name: menu }).getByRole('button').allTextContents()).toEqual(expect.arrayContaining(shown));
    await expect(page.getByRole('heading', { level: 1, name: 'NetStorm' })).toHaveCount(1);
    // Help와 Options 펼침 메뉴를 차례로 열어 행을 검사한다.
    for (const target of ['Help', 'Options']) {
      const label = await page.evaluate((key) => window.netstorm._mainMenu.buttons.find((button) => button.label === key).text, target); await page.getByRole('button', { name: label, exact: true }).focus(); await press(page, 'Enter');
      const rows = await page.locator('[role=menuitem], [role=menuitemcheckbox]').allTextContents(); expect(rows.length).toBeGreaterThan(2); expect(rows.every((row) => row.trim() && !/[~�]/u.test(row))).toBe(true); test.info().annotations.push({ type: lang, description: rows.join(' | ') });
      await press(page, 'Escape');
    }
    expect(errors).toEqual([]);
  });
}

test('마우스 조작과 화면 픽셀은 접근성 층이 없을 때와 같다', async ({ page }) => {
  await open(page); await page.mouse.click(512, 400); await page.waitForFunction(() => window.netstorm.state === 'mainMenu');
  const click = async (label) => { const point = await page.evaluate((text) => window.netstorm._mainMenu.controlPoint(text), label); await page.mouse.click(point.x, point.y, { delay: 60 }); await page.mouse.move(5, 5); await page.waitForTimeout(150); };
  // 같은 화면을 층이 있을 때와 숨겼을 때 찍어 비교한다. 배경 구름이 움직이지 않게 게임 프레임은 멈춘다.
  const compare = async (name) => {
    const layer = (display) => page.evaluate((value) => { const app = window.netstorm; if (value === '') app._stopFrameLoop(); app._accessibility.element.style.display = value; }, display); await layer(''); const shown = await page.screenshot(); await layer('none'); const hidden = await page.screenshot(); await page.evaluate(() => { window.netstorm._accessibility.element.style.display = ''; window.netstorm._startFrameLoop(); });
    expect(shown.equals(hidden), name).toBe(true); expect(await page.evaluate(() => document.activeElement === window.netstorm.canvas), name).toBe(true); expect(await page.evaluate(() => document.elementFromPoint(424, 320) === window.netstorm.canvas), name).toBe(true);
  };
  await compare('메뉴'); await click('Help'); await compare('펼침 메뉴'); expect(await page.evaluate(() => window.netstorm._mainMenu.popup.name)).toBe('help'); await click('General Help - F1'); await compare('도움말'); await click('OK'); await compare('닫은 뒤');
  await click('Options'); await press(page, 'ArrowDown'); expect(await focus(page)).toMatch(/^menuitem/u); // 마우스로 연 메뉴도 방향키로 이어서 쓴다.
});

test('homepage.js 의 버튼·2차 메뉴와 모드 관리 창에서 초점이 이어진다', async ({ page }) => {
  await open(page, { homepage: `window.picked = []; window.netstormHomepage = { setup(menu) { menu.addButton({ id: 'more', label: 'More', row: 1, items: [{ label: 'Notice', onClick() { window.picked.push('notice'); } }, { separator: true }, { label: 'Closed', enabled: false, onClick() {} }] }); menu.addButton({ id: 'news', label: 'News', onClick() { window.picked.push('news'); } }); } };` });
  await enter(page); const more = page.getByRole('button', { name: 'More' }); await expect(more).toHaveAttribute('aria-haspopup', 'menu'); await expect(page.getByRole('button', { name: 'News' })).not.toHaveAttribute('aria-haspopup', 'menu');
  const order = await page.getByRole('navigation').getByRole('button').allTextContents(); expect(order.indexOf('More')).toBeLessThan(order.indexOf('Credits')); // 문서 순서가 화면 순서와 같다.
  await more.focus(); await press(page, 'Enter', 'ArrowDown'); expect(await focus(page)).toBe('menuitem:Closed'); await expect(page.getByRole('menuitem', { name: 'Closed' })).toHaveAttribute('aria-disabled', 'true'); await press(page, 'Enter'); expect(await focus(page)).toBe('menuitem:Closed'); await press(page, 'n'); await press(page, 'Enter');
  expect(await focus(page)).toBe('button:More'); await page.getByRole('button', { name: 'News' }).focus(); await press(page, 'Enter'); expect(await page.evaluate(() => window.picked)).toEqual(['notice', 'news']); expect(await focus(page)).toBe('button:News');
});

test('누르고 있는 Enter 는 새로 열린 메뉴의 줄까지 누르지 않는다', async ({ page }) => {
  await open(page); await enter(page); await page.getByRole('button', { name: 'Help' }).focus(); await page.keyboard.down('Enter'); await page.keyboard.down('Enter'); await page.keyboard.down('Enter'); await page.waitForTimeout(100); await page.keyboard.up('Enter');
  await expect(page.getByRole('menu')).toHaveCount(1); await expect(page.getByRole('dialog')).toHaveCount(0);
});

test('초점이 메뉴에 있으면 자동 데모가 시작되지 않는다', async ({ page }) => {
  await open(page, { values: { autoDemo: 1 } }); await enter(page); await page.evaluate(() => { const app = window.netstorm, state = app._mainMenuActivity; window.beganDemo = 0; app._beginCampaignDemo = () => { window.beganDemo += 1; }; window.expire = () => { state.deadline = -1; }; });
  await page.evaluate(() => window.expire()); await page.waitForTimeout(300); expect(await page.evaluate(() => window.beganDemo)).toBe(0);
  await page.evaluate(() => window.netstorm.canvas.focus()); await page.waitForTimeout(100); await page.evaluate(() => window.expire()); await page.waitForTimeout(300); expect(await page.evaluate(() => window.beganDemo)).toBeGreaterThan(0); // 마우스 사용자의 자동 데모는 그대로다.
});

test('시스템 고대비에서는 메뉴 글자와 배경을 보이고 마우스도 받는다', async ({ page }) => {
  await page.emulateMedia({ forcedColors: 'active' }); await open(page, { lang: 'korean' }); await enter(page); await page.screenshot({ path: 'test-results/a11y-forced-menu.png' });
  await page.getByRole('button', { name: '도움말' }).click(); await page.screenshot({ path: 'test-results/a11y-forced-popup.png' }); await press(page, 'Escape'); await page.getByRole('button', { name: '옵션' }).click(); await page.screenshot({ path: 'test-results/a11y-forced-options.png' }); await expect(page.getByRole('menuitemcheckbox', { name: '소리 켜기' })).toHaveCount(1); await press(page, 'Escape'); await page.getByRole('button', { name: '도움말' }).click(); await page.getByRole('menuitem').first().click(); await page.screenshot({ path: 'test-results/a11y-forced-help.png' });
  await page.getByRole('link').first().click(); await page.getByRole('button', { name: '확인' }).click(); await expect(page.getByRole('dialog')).toHaveCount(0);
});

test('게임을 해제하면 층과 문서 언어를 되돌린다', async ({ page }) => {
  await open(page, { lang: 'korean' }); await enter(page); expect(await page.evaluate(() => { window.netstorm.destroy(); return [document.querySelectorAll('[data-netstorm=accessible-menu]').length, document.documentElement.lang]; })).toEqual([0, 'en']);
});
