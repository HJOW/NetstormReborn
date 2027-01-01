// 설치된 실제 Firefox 에서 웹 앱(PWA) 설정을 확인한다: 한 번 연 뒤 서버 없이 메뉴·미션 실행, 새 판 적용, 배포 중·다른 창·비보안 주소의 동작.
// 사용: node e2e/pwa-firefox.mjs <새 결과 폴더> [firefox.exe 경로]. 결과 폴더에 임시 프로필과 화면을 두며 사용자의 프로필은 읽지도 쓰지도 않는다.
// Playwright 의 Firefox 는 따로 고친 판이라 설치된 Firefox 를 몰 수 없다. 그래서 Firefox 가 직접 여는 WebDriver BiDi 소켓에 명령을 보낸다.
// (2026-12-31 WB04-E3082: 사용자가 Firefox 확인을 허락해 추가)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { launch, newTab, sleep } from './firefox-bidi.mjs';

// 시험 서버 도구를 불러오는 require 와 명령줄 인자(결과 폴더, Firefox 실행 파일)이다.
const { MOUNT, startServer, nextVersion } = createRequire(import.meta.url)('./pwa-server.js');
const output = path.resolve(process.argv[2] || ''), firefox = process.argv[3];
if (!process.argv[2] || fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');

// 오프라인에서 아직 듣지 않은 미션 음악을 요청하면 Firefox 가 콘솔에 남기는 안내다. 소리만 나지 않는 정해진 동작이라 오류로 세지 않는다(Chromium 은 처리되지 않은 오류로 알리지 않는다).
const UNHEARD_MUSIC = /\/data\/music\/[^/]+\.mus'?.*ServiceWorker/su;

// 미션 음악을 뺀 자료가 모두 보관될 때까지 기다린다.
const waitOffline = (tab) => tab.until('배경 저장', async () => {
  const names = await caches.keys(), data = names.find((name) => name.endsWith(':data')); if (!data || !(await navigator.serviceWorker.getRegistration())?.active) return false;
  const { files } = await (await fetch('data/manifest.json')).json(), held = new Set((await (await caches.open(data)).keys()).map((request) => new URL(request.url).search));
  return files.every((file) => file.bundle === 'mission-music' || held.has(`?sha256=${file.sha256}`));
}, 90000);

// 지금 페이지의 번들 표지, 자료의 판, 워커가 맡고 있는지이다.
const state = (tab) => tab.run(async () => ({ bundle: window.netstormTestVersion ?? null, data: (await (await fetch('data/d/xlat.korean')).text()).trimEnd().endsWith('; two'), controlled: Boolean(navigator.serviceWorker.controller) }));

// 확인할 일이다. 이름과 (Firefox, 서버)를 받는 함수로 되어 있으며 하나마다 새 서버(새 포트)를 쓰므로 저장이 서로 섞이지 않는다.
const CHECKS = {
  '한 번 연 뒤 서버가 없어도 한국어 메뉴와 미션이 실행된다': async (browser, server) => {
    const tab = await newTab(browser); await tab.open(`${server.url}?lang=ko`);
    assert.equal(await tab.run(async () => { const link = document.querySelector('link[rel=manifest]'); return (await (await fetch(link.href)).json()).display; }), 'standalone');
    await waitOffline(tab); await tab.reload();
    // 미션 음악은 처음 들을 때 보관한다. 한 곡만 미리 읽어, 들은 곡은 오프라인에서도 읽히고 듣지 않은 곡은 읽히지 않는지 본다.
    const songs = await tab.run(async () => { const { files } = await (await fetch('data/manifest.json')).json(), list = files.filter((file) => file.bundle === 'mission-music').map((file) => `data/${file.path}?sha256=${file.sha256}`); await (await fetch(list[0])).arrayBuffer(); return [list[0], list[1]]; });
    await sleep(1000); await server.close(); await tab.reload();
    assert.deepEqual(await tab.run(async (list) => { const answers = []; for (const song of list) answers.push(await fetch(song).then((response) => response.ok, () => false)); return answers; }, songs), [true, false]);
    assert.deepEqual(await tab.run(() => ({ controlled: Boolean(navigator.serviceWorker.controller), language: window.netstorm.options.language, campaign: window.netstorm._resources.translate('Campaign'), unicode: window.netstorm._resources.fonts.unicode !== null })), { controlled: true, language: 'korean', campaign: '캠페인', unicode: true });
    await tab.click(512, 384); await tab.until('메인 메뉴', () => window.netstorm.state === 'mainMenu'); await sleep(1500); await tab.shot('menu');
    await tab.run(() => { window.netstorm._beginCampaignFromDialog('Tutorial1'); return true; }); await tab.until('미션', () => window.netstorm._campaignDisplayActive() && Boolean(window.netstorm._mainMenu.dialog)); await sleep(1500); await tab.shot('mission');
    const other = await newTab(browser); await other.open(server.url); await other.close(); await tab.close(); // 새 창으로 앱의 시작 주소를 열어도 된다.
  },
  '새 판을 올리면 다음에 열 때 바뀌고 바뀐 자료만 다시 받는다': async (browser, server) => {
    const tab = await newTab(browser); await tab.open(server.url); await waitOffline(tab); await tab.reload(); assert.deepEqual(await state(tab), { bundle: null, data: false, controlled: true });
    server.overlay = nextVersion('two'); server.hits.length = 0; await tab.open(server.url); await tab.until('새 판', () => window.netstorm?.state === 'clickToStart' && window.netstormTestVersion === 'two');
    assert.deepEqual(await state(tab), { bundle: 'two', data: true, controlled: true }); assert.deepEqual([...new Set(server.hits.filter((name) => name.startsWith('data/')))].sort(), ['data/d/xlat.korean', 'data/manifest.json']);
    await server.close(); await tab.reload(); assert.deepEqual(await state(tab), { bundle: 'two', data: true, controlled: true }); await tab.close();
  },
  '배포가 덜 끝난 서버에서는 쓰던 판으로 계속하고 끝나면 바뀐다': async (browser, server) => {
    const tab = await newTab(browser); await tab.open(server.url); await waitOffline(tab);
    const next = nextVersion('two'), bundle = next['dist/netstorm.bundle.js']; delete next['dist/netstorm.bundle.js']; server.overlay = next; // 워커와 자료만 먼저 올라온 상태다.
    await tab.open(server.url); await sleep(1500); await tab.ready(); assert.deepEqual(await state(tab), { bundle: null, data: false, controlled: true });
    next['dist/netstorm.bundle.js'] = bundle; await tab.open(server.url); await tab.until('새 판', () => window.netstorm?.state === 'clickToStart' && window.netstormTestVersion === 'two'); await tab.close();
  },
  '다른 창이 옛 판으로 게임 중이면 바꾸지 않고 닫은 뒤 바꾼다': async (browser, server) => {
    const first = await newTab(browser); await first.open(server.url); await waitOffline(first); await first.reload(); server.overlay = nextVersion('two');
    const other = await newTab(browser); await other.open(server.url); assert.equal((await state(other)).bundle, null); assert.equal((await state(first)).data, false); await first.close();
    await other.run(() => { sessionStorage.clear(); return true; }); // 되풀이 방지 시간(30초)을 기다리는 대신 지운다.
    await browser.call('browsingContext.reload', { context: other.context, wait: 'none' }); await other.until('새 판', () => window.netstorm?.state === 'clickToStart' && window.netstormTestVersion === 'two'); await other.close();
  },
  '비보안 HTTP 주소에서는 워커 없이 시작한다': async (browser, server) => {
    const tab = await newTab(browser); await tab.open(`http://netstorm.example:${server.port}${MOUNT}`); await sleep(1500);
    assert.deepEqual(await tab.run(() => ({ secure: isSecureContext, worker: 'serviceWorker' in navigator })), { secure: false, worker: false }); assert.ok(!server.hits.includes('service-worker.js')); await tab.close();
  },
};

// Firefox 하나로 모든 확인을 차례로 하고 결과를 적는다. 하나가 실패해도 나머지를 이어서 본다.
const browser = await launch(output, firefox), report = { firefox: browser.version, checks: {} };
try {
  for (const [name, check] of Object.entries(CHECKS)) {
    const server = await startServer(), began = Date.now(); browser.errors.length = 0; let problem = null;
    try { await check(browser, server); assert.deepEqual(browser.errors.filter((text) => !UNHEARD_MUSIC.test(text)), []); } catch (error) { problem = error.message.slice(0, 600); } finally { await server.close(); }
    report.checks[name] = problem ?? 'ok'; console.log(`${problem ? '실패' : '통과'} ${name} (${((Date.now() - began) / 1000).toFixed(1)}초)${problem ? `\n  ${problem}` : ''}`);
  }
} finally { await browser.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2)); }
console.log('Firefox', report.firefox); process.exitCode = Object.values(report.checks).every((value) => value === 'ok') ? 0 : 1;
