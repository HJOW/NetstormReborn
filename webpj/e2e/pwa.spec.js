// 웹 앱(PWA) 설정을 실제 Chromium 에서 확인한다: 설치 조건, 한 번 연 뒤 서버 없이 메뉴·미션 실행, 새 판 적용, 배포 중·다른 창·비보안 주소의 동작.
// 시험마다 하위 경로의 전용 서버를 띄우고, 새 판은 저장소를 고치지 않고 서버가 겹쳐 내주는 파일(overlay)로 만든다. 끊김은 서버를 실제로 닫아 만든다.
// (2026-12-31 WB04-E3081: PWA 설정 요청으로 추가)
const { test, expect, chromium } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { once } = require('node:events');
const { createStaticServer } = require('../server.js');
const { WORKER_FILE, buildWorker } = require('../tools/make-pwa.js');

test.use({ serviceWorkers: 'allow', viewport: { width: 1024, height: 768 }, locale: 'en-US' });

// 게임을 올릴 하위 경로와 웹 공개 루트이다.
const MOUNT = '/etc/netstorm/', WWW = path.join(__dirname, '..', 'www');

// 전용 서버를 띄운다. overlay(범위 기준 경로 → 바이트)가 있으면 그 파일을 먼저 내준다. hits 는 실제로 서버에 온 경로 목록이다.
async function startServer() {
  const state = { overlay: {}, hits: [], port: 0, server: null };
  const base = createStaticServer(MOUNT);
  state.open = async () => {
    state.server = require('node:http').createServer((req, res) => {
      const name = decodeURIComponent(req.url.split('?')[0]).slice(MOUNT.length); state.hits.push(name);
      const bytes = state.overlay[name === '' ? 'index.html' : name];
      if (!bytes) { base.emit('request', req, res); return; }
      res.writeHead(200, { 'Content-Type': name.endsWith('.js') ? 'text/javascript' : name.endsWith('.json') ? 'application/json' : name === '' || name.endsWith('.html') ? 'text/html; charset=utf-8' : 'application/octet-stream', 'Cache-Control': 'no-cache' }); res.end(bytes);
    });
    state.server.listen(state.port, '127.0.0.1'); await once(state.server, 'listening'); state.port = state.server.address().port;
  };
  state.close = async () => { if (!state.server?.listening) return; state.server.closeAllConnections(); await new Promise((resolve) => { state.server.close(resolve); }); };
  await state.open(); state.url = `http://127.0.0.1:${state.port}${MOUNT}`; return state;
}

// 번들 표지와 자료 한 파일을 바꾼 새 판의 파일을 만든다. 자료 목록과 워커의 판 번호도 실제 도구와 같은 방법으로 맞춘다.
function nextVersion(mark) {
  const read = (name) => fs.readFileSync(path.join(WWW, name)), manifest = JSON.parse(read('data/manifest.json')), entry = manifest.files.find((file) => file.path === 'd/xlat.korean');
  const text = Buffer.concat([read(`data/${entry.path}`), Buffer.from(`\n; ${mark}\n`)]); entry.size = text.length; entry.sha256 = crypto.createHash('sha256').update(text).digest('hex');
  const overlay = { 'dist/netstorm.bundle.js': Buffer.concat([read('dist/netstorm.bundle.js'), Buffer.from(`\n;window.netstormTestVersion=${JSON.stringify(mark)};`)]), 'data/manifest.json': Buffer.from(JSON.stringify(manifest)), [`data/${entry.path}`]: text };
  overlay[WORKER_FILE] = Buffer.from(buildWorker((name) => overlay[name] ?? read(name)).updated); return overlay;
}

// 첫 실행 안내와 소리를 끈 설정으로 페이지를 열고 시작 화면까지 기다린다.
async function open(page, url) {
  await page.addInitScript(() => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } })); });
  await page.goto(url); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
}

// 배경 저장까지 끝나기를 기다린다. 미션 음악을 뺀 자료 가운데 아직 보관하지 않은 수가 0 이어야 한다.
async function waitOffline(page) {
  await expect.poll(() => page.evaluate(async () => {
    const names = await caches.keys(), data = names.find((name) => name.endsWith(':data')); if (!data || !(await navigator.serviceWorker.getRegistration())?.active) return -1;
    const { files } = await (await fetch('data/manifest.json')).json(), held = new Set((await (await caches.open(data)).keys()).map((request) => new URL(request.url).search));
    return files.filter((file) => file.bundle !== 'mission-music' && !held.has(`?sha256=${file.sha256}`)).length;
  }), { timeout: 60000 }).toBe(0);
}

// 메인 메뉴에 들어가 Tutorial1 을 시작하고 게임 화면이 돌 때까지 기다린다.
async function playMission(page) {
  await page.locator('canvas').first().click(); await page.waitForFunction(() => window.netstorm.state === 'mainMenu');
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial1'));
  await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 60000 });
}

// 지금 페이지가 쓰는 번들의 표지이다(원래 판은 null).
const version = (page) => page.evaluate(() => window.netstormTestVersion ?? null);

// 각 시험이 띄운 서버이다.
let server;
test.beforeEach(async () => { server = await startServer(); });
test.afterEach(async () => { await server.close(); });

test('설치 조건을 갖추고, 한 번 연 뒤 서버가 없어도 한국어 메뉴와 미션이 실행된다', async ({ page, context }) => {
  test.setTimeout(180000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await open(page, `${server.url}?lang=ko`);
  const cdp = await context.newCDPSession(page), manifest = await cdp.send('Page.getAppManifest');
  expect(manifest.url).toBe(`${server.url}app.webmanifest`); expect(manifest.errors).toEqual([]); expect((await cdp.send('Page.getInstallabilityErrors')).installabilityErrors).toEqual([]);
  await waitOffline(page); expect(await page.evaluate(() => navigator.serviceWorker.controller)).toBe(null); // 첫 방문의 페이지는 워커가 끼어들지 않는다.
  await server.close(); await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
  expect(await page.evaluate(() => ({ controlled: Boolean(navigator.serviceWorker.controller), language: window.netstorm.options.language, campaign: window.netstorm._resources.translate('Campaign'), unicode: window.netstorm._resources.fonts.unicode !== null, music: window.netstorm._musicStatus }))).toEqual({ controlled: true, language: 'korean', campaign: '캠페인', unicode: true, music: 'loaded' });
  await playMission(page); await page.screenshot({ path: 'test-results/pwa-offline-mission.png' });
  // 새 창으로 앱의 시작 주소를 열어도 된다.
  const other = await context.newPage(); await open(other, server.url); expect(errors).toEqual([]);
});

test('새 판을 올리면 다음에 열 때 바뀐 판으로 시작하고 바뀐 자료만 다시 받는다', async ({ page }) => {
  test.setTimeout(180000);
  await open(page, server.url); await waitOffline(page); await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); expect(await version(page)).toBe(null);
  await page.evaluate(() => window.netstorm._gameData.set('soundVolume', 3));
  server.overlay = nextVersion('two'); server.hits.length = 0; let loads = 0; page.on('load', () => { loads += 1; });
  await page.goto(server.url); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' && window.netstormTestVersion === 'two', null, { timeout: 60000 });
  expect(loads).toBe(2); // 옛 판으로 열린 문서가 새 판을 받아 한 번 새로고침한다.
  const read = () => page.evaluate(async () => ({ data: (await (await fetch('data/d/xlat.korean')).text()).trimEnd().endsWith('; two'), shells: (await caches.keys()).filter((name) => name.includes(':shell:')).length, volume: window.netstorm._settings.get('soundVolume') }));
  expect(await read()).toEqual({ data: true, shells: 1, volume: 3 });
  expect([...new Set(server.hits.filter((name) => name.startsWith('data/')))].sort()).toEqual(['data/d/xlat.korean', 'data/manifest.json']);
  await server.close(); await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); expect(await version(page)).toBe('two'); expect((await read()).data).toBe(true);
});

test('배포가 덜 끝난 서버에서는 쓰던 판으로 계속하고, 끝나면 바뀐다', async ({ page }) => {
  test.setTimeout(180000);
  await open(page, server.url); await waitOffline(page);
  const next = nextVersion('two'), bundle = next['dist/netstorm.bundle.js']; delete next['dist/netstorm.bundle.js']; server.overlay = next; // 워커와 자료만 먼저 올라온 상태다.
  await page.goto(server.url); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); expect(await version(page)).toBe(null);
  expect(await page.evaluate(async () => (await (await fetch('data/d/xlat.korean')).text()).includes('; two'))).toBe(false);
  next['dist/netstorm.bundle.js'] = bundle; await page.goto(server.url); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' && window.netstormTestVersion === 'two', null, { timeout: 60000 });
});

test('다른 창이 옛 판으로 게임 중이면 바꾸지 않고, 그 창을 닫은 뒤 바꾼다', async ({ page, context }) => {
  test.setTimeout(180000);
  await open(page, server.url); await waitOffline(page); await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
  server.overlay = nextVersion('two'); const other = await context.newPage(); await open(other, server.url); expect(await version(other)).toBe(null);
  expect(await page.evaluate(async () => (await (await fetch('data/d/xlat.korean')).text()).includes('; two'))).toBe(false); await page.close();
  await other.evaluate(() => sessionStorage.clear()); // 되풀이 방지 시간(30초)을 기다리는 대신 지운다.
  await other.reload(); await other.waitForFunction(() => window.netstorm?.state === 'clickToStart' && window.netstormTestVersion === 'two', null, { timeout: 60000 });
});

test('디버그 페이지는 워커가 있어도 서버의 현재 파일을 읽고, homepage.js 수정은 바로 보인다', async ({ page }) => {
  test.setTimeout(180000);
  await open(page, server.url); await waitOffline(page); server.overlay = { 'data/d/xlat.korean': Buffer.from('edited'), 'dist/homepage.js': Buffer.from('window.homepageEdited = true;') };
  await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' && window.homepageEdited === true); expect(await page.evaluate(async () => (await (await fetch('data/d/xlat.korean')).text()) === 'edited')).toBe(false);
  await page.goto(`${server.url}debug.html`); expect(await page.evaluate(async () => (await fetch('data/d/xlat.korean')).text())).toBe('edited');
});

test('비보안 HTTP 주소에서는 워커 없이 지금처럼 시작한다', async () => {
  test.setTimeout(120000);
  // localhost 가 아닌 이름을 이 PC 로 돌려 실제 비보안 문맥을 만든다.
  const browser = await chromium.launch({ args: ['--host-resolver-rules=MAP netstorm.example 127.0.0.1'] });
  try {
    const page = await browser.newPage(), errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (['error', 'warning'].includes(message.type())) errors.push(message.text()); });
    await open(page, `http://netstorm.example:${server.port}${MOUNT}`); await page.waitForTimeout(1500);
    expect(await page.evaluate(() => ({ secure: isSecureContext, worker: 'serviceWorker' in navigator }))).toEqual({ secure: false, worker: false }); expect(server.hits).not.toContain(WORKER_FILE); expect(errors).toEqual([]);
  } finally { await browser.close(); }
});
