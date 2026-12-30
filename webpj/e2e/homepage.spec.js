// 번들 밖 homepage.js 가 실제 브라우저의 메인 메뉴에 버튼을 더하고 클릭을 바꾸는지, 없거나 깨지거나 늦어도 게임이 정상인지 확인한다. (2026-12-30 WB04-E3071)
const { test, expect } = require('@playwright/test');

// 버튼 추가 두 개와 클릭 변경 두 개를 하는 시험용 스크립트다.
const SCRIPT = `window.homepageLog = []; window.netstormHomepage = { setup(menu) {
  window.homepageLog.push('setup:' + menu.language);
  menu.addButton({ id: 'news', label: { english: 'News', korean: '소식' }, row: 2, onClick() { window.homepageLog.push('news'); } });
  menu.addButton({ id: 'forum', label: 'Forum', row: 1, onClick() { throw new Error('forum failed'); } });
  menu.overrideButton('Credits', () => { window.homepageLog.push('credits'); });
  menu.overrideButton('Help', (runDefault) => { window.homepageLog.push('help'); runDefault(); });
} };`;

// homepage.js 의 응답을 바꾸고 메인 메뉴까지 들어간다. 돌려주는 목록에는 페이지 오류와 콘솔 오류가 쌓인다.
async function start(page, { reply = null, url = '/?aspect=4:3&lang=english' } = {}) {
  const errors = { page: [], console: [] };
  page.on('pageerror', (error) => errors.page.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.console.push(message.text()); });
  if (reply) await page.route('**/dist/homepage.js', reply);
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })));
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto(url, { waitUntil: 'commit' }); // 늦은 homepage.js 가 load 사건을 미루어도 게임은 먼저 시작한다.
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').first().click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu'); return errors;
}
// 화면의 버튼을 라벨(추가한 버튼은 고유 이름)로 찾아 누른다.
async function clickLabel(page, label) {
  const point = await page.evaluate((text) => { const app = window.netstorm, at = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return at && { x: rect.left + at.x * rect.width / app._mainMenu.width, y: rect.top + at.y * rect.height / app._mainMenu.height }; }, label);
  expect(point, label).toBeTruthy(); await page.mouse.click(point.x, point.y, { delay: 60 });
}
const labels = (page) => page.evaluate(() => window.netstorm._mainMenu.buttons.map((button) => button.text));
const script = (body) => (route) => route.fulfill({ contentType: 'text/javascript; charset=utf-8', body });
const DEFAULT = ['Campaign', 'Demo', 'Help', 'Credits', 'Options'];

test('기본 템플릿은 메뉴를 바꾸지 않는다', async ({ page }) => {
  const errors = await start(page);
  expect(await page.evaluate(() => typeof window.netstormHomepage?.setup)).toBe('function'); expect(await labels(page)).toEqual(DEFAULT); expect(errors).toEqual({ page: [], console: [] });
});

for (const [name, url] of [['번들', '/?aspect=4:3&lang=english'], ['디버그 페이지', '/debug.html?aspect=4:3&lang=english']]) {
  test(`${name}: 버튼을 추가하고 기존 클릭을 바꾼다`, async ({ page }) => {
    const errors = await start(page, { reply: script(SCRIPT), url });
    await page.waitForFunction(() => window.netstorm._mainMenu.buttons.length === 7);
    expect(await labels(page)).toEqual([...DEFAULT, 'News', 'Forum']);
    await page.screenshot({ path: `test-results/homepage-${name === '번들' ? 'bundle' : 'debug'}.png` });
    await clickLabel(page, 'news'); await clickLabel(page, 'forum'); await clickLabel(page, 'Credits');
    expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog))).toBe(false); // 바꾼 Credits 는 원래 창을 열지 않는다.
    await clickLabel(page, 'Help'); expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.popup))).toBe(true); // 원래 동작까지 실행한다.
    await page.keyboard.press('Escape'); await clickLabel(page, 'Campaign'); expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog))).toBe(true);
    expect(await page.evaluate(() => window.homepageLog)).toEqual(['setup:english', 'news', 'credits', 'help']);
    expect(errors.page).toEqual([]); expect(errors.console).toHaveLength(1); expect(errors.console[0]).toContain("homepage.js: 버튼 'forum'");
  });
}

test('한국어 문구를 쓴다', async ({ page }) => {
  await start(page, { reply: script(SCRIPT), url: '/?aspect=16:9&lang=korean' }); await page.waitForFunction(() => window.netstorm._mainMenu.buttons.length === 7);
  expect(await labels(page)).toContain('소식'); await page.screenshot({ path: 'test-results/homepage-korean.png' });
});

test('메인 메뉴가 먼저 떠도 늦게 도착한 파일을 적용한다', async ({ page }) => {
  let release; const gate = new Promise((resolve) => { release = resolve; });
  await start(page, { reply: async (route) => { await gate; await script(SCRIPT)(route); } });
  expect(await labels(page)).toEqual(DEFAULT); release();
  await page.waitForFunction(() => window.netstorm._mainMenu.buttons.length === 7); await clickLabel(page, 'news');
  expect(await page.evaluate(() => window.homepageLog)).toEqual(['setup:english', 'news']);
});

test('파일이 없으면 404 로그만 남고 정상 동작한다', async ({ page }) => {
  const errors = await start(page, { reply: (route) => route.fulfill({ status: 404, contentType: 'text/plain', body: '404 Not Found' }) });
  expect(await labels(page)).toEqual(DEFAULT); await clickLabel(page, 'Credits'); expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog))).toBe(true);
  expect(errors.page).toEqual([]); expect(errors.console).toHaveLength(1); expect(errors.console[0]).toContain('404');
});

test('파일에 문법 오류가 있어도 게임은 정상 동작한다', async ({ page }) => {
  const errors = await start(page, { reply: script('window.netstormHomepage = {{') });
  expect(await labels(page)).toEqual(DEFAULT); await clickLabel(page, 'Credits'); expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog))).toBe(true);
  expect(errors.page).toHaveLength(1); // 깨진 스크립트 자체의 오류 하나뿐이다.
});
