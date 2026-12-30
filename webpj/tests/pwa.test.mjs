// 웹 앱(PWA) 설정을 브라우저 없이 확인한다: 매니페스트·아이콘, 서비스 워커의 판 번호, 워커의 저장·응답 규칙, 등록 모듈의 환경 판정과 새 판 적용 순서.
// 워커는 가짜 저장소와 가짜 서버를 넣은 별도 문맥에서 실제 소스를 그대로 실행한다. 실제 브라우저 확인은 e2e/pwa.spec.js 가 맡는다.
// (2026-12-31 WB04-E3081: PWA 설정 요청으로 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import crypto from 'node:crypto';
import { createRequire } from 'node:module';
import { REPO_ROOT, WEBPJ_ROOT } from './helpers.mjs';
import { decodePng, expectedIcons } from '../tools/make-pwa-icons.mjs';
import { applyUpdate, installWorker, isControlled, workerContainer } from '../www/platform/pwa.js';

// CommonJS 인 판 번호 도구를 불러오는 require 이다. (2026-12-31 WB04-E3081)
const require = createRequire(import.meta.url);
const { WORKER_FILE, buildWorker } = require('../tools/make-pwa.js');

// 웹 공개 루트와 그 안의 파일을 읽는 함수이다. (2026-12-31 WB04-E3081)
const WWW = path.join(WEBPJ_ROOT, 'www');
const read = (relative) => fs.readFileSync(path.join(WWW, relative));
// 글자나 바이트의 SHA-256 이다. (2026-12-31 WB04-E3081)
const sha256 = (value) => crypto.createHash('sha256').update(value).digest('hex');

test('매니페스트는 하위 경로에서도 맞는 상대 주소만 쓰고 설치에 필요한 값과 아이콘을 갖춘다', () => {
    const manifest = JSON.parse(read('app.webmanifest').toString('utf8'));
    assert.deepEqual([manifest.start_url, manifest.scope, manifest.display], ['./', './', 'standalone']);
    assert.ok(manifest.name && manifest.short_name && manifest.background_color && manifest.theme_color);
    assert.ok(manifest.icons.some((icon) => icon.sizes === '192x192') && manifest.icons.some((icon) => icon.sizes === '512x512' && icon.purpose === 'any'));
    // 선언한 아이콘이 모두 상대 주소이고 실제 크기가 선언과 같은지 본다.
    for (const icon of manifest.icons) {
        assert.doesNotMatch(icon.src, /^(?:\/|[a-z]+:)/iu);
        const image = decodePng(read(icon.src)); assert.equal(`${image.width}x${image.height}`, icon.sizes, icon.src);
    }
    const html = read('index.html').toString('utf8');
    assert.ok(html.includes('<link rel="manifest" href="app.webmanifest">')); assert.ok(!read('debug.html').toString('utf8').includes('webmanifest'));
});

test('아이콘은 기존 게임 아이콘을 정수 배로 키운 그림과 픽셀까지 같다', () => {
    // 저장된 PNG 를 원본 아이콘에서 다시 그린 그림과 비교한다.
    for (const { file, image } of expectedIcons()) assert.ok(Buffer.from(decodePng(read(file)).rgba).equals(Buffer.from(image.rgba)), `${file}: node webpj/tools/make-pwa-icons.mjs`);
});

test('서비스 워커의 판 번호는 현재 배포 파일과 맞고, 파일이 바뀌면 바뀌며 줄바꿈에는 바뀌지 않는다', () => {
    const { source, updated, version } = buildWorker();
    assert.equal(source.replaceAll('\r\n', '\n'), updated.replaceAll('\r\n', '\n'), 'service-worker.js 가 낡았습니다: npm --prefix webpj run build');
    // 파일 하나만 바꾼 배포의 판 번호를 구한다.
    const changed = (name, edit) => buildWorker((relative) => (relative === name ? Buffer.from(edit(read(relative).toString('latin1')), 'latin1') : read(relative))).version;
    // 판에 들어가는 파일마다 내용이 바뀌면 판도 바뀐다.
    for (const name of ['index.html', 'favicon.ico', 'dist/netstorm.bundle.js', 'data/manifest.json', WORKER_FILE]) assert.notEqual(changed(name, (text) => `${text} `), version, name);
    // 체크아웃마다 다를 수 있는 줄바꿈은 판에 영향을 주지 않는다.
    for (const name of ['index.html', WORKER_FILE]) {
        assert.equal(changed(name, (text) => text.replaceAll('\r\n', '\n')), version, name);
        assert.equal(changed(name, (text) => text.replaceAll('\r\n', '\n').replaceAll('\n', '\r\n')), version, name);
    }
});

test('배포 스크립트의 축소판은 서비스 워커를 남기고 elecpj 소스 배포판은 PWA 파일을 뺀다', () => {
    const script = (relative) => fs.readFileSync(path.join(REPO_ROOT, relative), 'utf8');
    assert.ok(script('webpj/package-webpj.ps1').includes("$Relative -ne 'service-worker.js'")); assert.ok(script('webpj/package-webpj.sh').includes('dist/*|service-worker.js) ;;'));
    // 웹 전용 파일마다 두 스크립트의 제외 목록을 확인한다.
    for (const file of ['app.webmanifest', 'service-worker.js']) for (const name of ['ps1', 'sh']) assert.ok(script(`elecpj/package-source-elecpj.${name}`).includes(`webpj/www/${file}`), `${name} ${file}`);
    for (const { file } of expectedIcons()) assert.ok(script('elecpj/package-source-elecpj.ps1').includes(`webpj/www/${file}`), file);
});

// 시험용 워커 범위 주소와 게임 페이지이다. (2026-12-31 WB04-E3081)
const SCOPE = 'https://game.example/etc/netstorm/', PAGE = { id: 'page', url: `${SCOPE}?lang=ko` };

// 배포 한 벌(범위 기준 경로 → 글자)을 만든다. data 는 경로 → [묶음, 내용] 이다. (2026-12-31 WB04-E3081)
function deployment(bundle, data, extra = {}) {
    const files = Object.entries(data).map(([name, [group, text]]) => ({ path: name, bundle: group, size: text.length, sha256: sha256(text) }));
    return { '': `<script src="dist/netstorm.bundle.js"></script>${bundle}`, 'favicon.ico': 'icon', 'dist/netstorm.bundle.js': bundle, 'dist/homepage.js': 'home', 'data/manifest.json': JSON.stringify({ files }), ...Object.fromEntries(Object.entries(data).map(([name, [, text]]) => [`data/${name}`, text])), ...extra };
}

// 브라우저의 Cache Storage 를 흉내 낸 저장소이다. 여러 판의 워커가 함께 쓴다. (2026-12-31 WB04-E3081)
class FakeCaches {
    // 보관함 이름 → (주소 → 응답) 이다.
    stores = new Map();
    // 보관함을 열어 준다(없으면 만든다).
    async open(name) {
        if (!this.stores.has(name)) this.stores.set(name, new Map());
        const store = this.stores.get(name), key = (request) => (typeof request === 'string' ? request : request.url);
        return { match: async (request) => store.get(key(request))?.clone(), put: async (request, response) => { store.set(key(request), response); }, delete: async (request) => store.delete(key(request)), keys: async () => [...store.keys()].map((url) => ({ url })) };
    }
    // 지정한 보관함에서만 찾는다(워커는 항상 cacheName 을 준다).
    async match(request, { cacheName }) { return this.stores.has(cacheName) ? (await this.open(cacheName)).match(request) : undefined; }
    async delete(name) { return this.stores.delete(name); }
    async keys() { return [...this.stores.keys()]; }
}

// 실제 워커 소스를 가짜 서버·저장소와 함께 실행한다. server.files 를 바꾸면 배포가 바뀐 것이고 null 이면 네트워크가 끊긴 것이다. (2026-12-31 WB04-E3081)
function startWorker(server, caches, { pages = [PAGE] } = {}) {
    const files = server.files, blob = { [WORKER_FILE]: read(WORKER_FILE), 'index.html': Buffer.from(files['']), 'favicon.ico': Buffer.from(files['favicon.ico']), 'dist/netstorm.bundle.js': Buffer.from(files['dist/netstorm.bundle.js']), 'data/manifest.json': Buffer.from(files['data/manifest.json']) };
    const { updated, version } = buildWorker((relative) => blob[relative]), listeners = {}, calls = { skipWaiting: 0, update: 0 };
    const fetch = async (request) => {
        const url = typeof request === 'string' ? request : request.url; server.requests.push(url);
        if (!server.files) throw new TypeError('Failed to fetch');
        const text = url.startsWith(SCOPE) ? server.files[decodeURIComponent(new URL(url).pathname.slice(new URL(SCOPE).pathname.length))] : server.files[url];
        return text === undefined ? new Response('', { status: 404 }) : new Response(text, { headers: { 'Content-Type': 'text/x-test', Vary: 'User-Agent' } });
    };
    const self = { registration: { scope: SCOPE, update: async () => { calls.update += 1; } }, clients: { get: async (id) => pages.find((page) => page.id === id), matchAll: async () => pages }, skipWaiting: async () => { calls.skipWaiting += 1; }, addEventListener: (type, listener) => { listeners[type] = listener; } };
    vm.runInNewContext(updated, { self, caches, fetch, crypto: globalThis.crypto, URL, Response, TextDecoder, AbortSignal, TypeError });
    // 수명 사건을 보내고 waitUntil 이 끝나기를 기다린다.
    const emit = async (type, extra = {}) => { let work; listeners[type]({ ...extra, waitUntil: (promise) => { work = promise; } }); await work; };
    // 페이지의 요청을 보낸다. 워커가 맡지 않으면 null, 맡으면 { status, text } 이다.
    const request = async (url, { mode = 'no-cors', clientId = PAGE.id, method = 'GET', range = false } = {}) => {
        let work = null; listeners.fetch({ request: { url, mode, method, referrer: '', headers: { has: (name) => range && name === 'range' } }, clientId, respondWith: (promise) => { work = promise; } });
        if (!work) return null;
        const response = await work; return { status: response.status, type: response.type, text: response.type === 'error' ? null : await response.text() };
    };
    // 응답 통로가 있는 메시지를 보내고 첫 답을 돌려준다.
    const message = async (data) => { let answer; await emit('message', { data, ports: [{ postMessage: (value) => { answer = value; } }] }); return answer; };
    return { version, calls, emit, request, message };
}

// 자료 묶음 네 가지를 가진 첫 판이다. (2026-12-31 WB04-E3081)
const DATA = { 'd/menu.dat': ['menu', 'menu-1'], '!odd name.dat': ['menu', 'odd'], 'sound/a.wav': ['mission-sound', 'wave-1'], 'music/big.mus': ['mission-music', 'music-1'] };
// 보관된 자료의 경로 목록이다. (2026-12-31 WB04-E3081)
const heldData = (caches) => [...(caches.stores.get('netstorm:/etc/netstorm/:data') ?? new Map()).keys()].map((url) => decodeURIComponent(new URL(url).pathname.split('/data/')[1])).sort();

test('워커: 설치는 메뉴까지 갖추고, 배경 저장은 큰 미션 음악만 남기며, 네트워크 없이 같은 내용으로 답한다', async () => {
    const server = { files: deployment('one', DATA), requests: [] }, caches = new FakeCaches(), worker = startWorker(server, caches);
    await worker.emit('install'); await worker.emit('activate');
    assert.deepEqual(heldData(caches), ['!odd name.dat', 'd/menu.dat']);
    assert.deepEqual({ ...await worker.message({ type: 'netstorm:warm', japanese: null }) }, { stored: 1, failed: 0 });
    assert.deepEqual(heldData(caches), ['!odd name.dat', 'd/menu.dat', 'sound/a.wav']);
    const online = server.files; server.files = null;
    // 끊긴 상태에서 시작 문서(주소 인자 포함)와 실행 파일·자료를 보관본으로 답한다.
    for (const [url, text, options] of [[`${SCOPE}?lang=ja`, online[''], { mode: 'navigate' }], [`${SCOPE}index.html`, online[''], { mode: 'navigate' }], [`${SCOPE}dist/netstorm.bundle.js`, 'one'], [`${SCOPE}dist/homepage.js`, 'home'], [`${SCOPE}data/d/menu.dat`, 'menu-1'], [`${SCOPE}data/!odd%20name.dat`, 'odd'], [`${SCOPE}data/sound/a.wav`, 'wave-1']]) assert.deepEqual(await worker.request(url, options), { status: 200, type: 'default', text }, url);
    assert.equal((await worker.request(`${SCOPE}data/music/big.mus`)).type, 'error', '받아 두지 않은 음악은 네트워크 오류다');
    server.files = online;
    assert.equal((await worker.request(`${SCOPE}data/music/big.mus`)).text, 'music-1'); server.files = null;
    assert.equal((await worker.request(`${SCOPE}data/music/big.mus`)).text, 'music-1', '한 번 쓴 음악은 보관된다');
});

test('워커: 게임 페이지가 아닌 곳과 다른 주소는 건드리지 않는다', async () => {
    const debug = { id: 'debug', url: `${SCOPE}debug.html` }, server = { files: deployment('one', DATA), requests: [] }, caches = new FakeCaches(), worker = startWorker(server, caches, { pages: [PAGE, debug] });
    await worker.emit('install');
    // 워커가 답하지 않고 브라우저에 맡기는 요청이다.
    for (const [url, options] of [[`${SCOPE}debug.html`, { mode: 'navigate' }], [`${SCOPE}netstorm.js`], ['https://game.example/other/app.js'], ['https://other.example/x'], [`${SCOPE}data/d/menu.dat`, { range: true }], [`${SCOPE}data/d/menu.dat`, { method: 'POST' }]]) assert.equal(await worker.request(url, options), null, url);
    server.files['data/d/menu.dat'] = 'edited'; server.requests.length = 0;
    assert.equal((await worker.request(`${SCOPE}data/d/menu.dat`, { clientId: 'debug' })).text, 'edited', '디버그 페이지는 서버의 현재 파일을 읽는다');
    assert.equal((await worker.request(`${SCOPE}data/d/menu.dat`)).text, 'menu-1'); assert.equal(server.requests.length, 1);
});

test('워커: homepage.js 는 서버의 현재 파일을 따르고 끊겼을 때만 보관본을 쓴다', async () => {
    const server = { files: deployment('one', DATA), requests: [] }, worker = startWorker(server, new FakeCaches()), url = `${SCOPE}dist/homepage.js`;
    await worker.emit('install'); server.files['dist/homepage.js'] = 'edited';
    assert.equal((await worker.request(url)).text, 'edited'); const online = server.files; server.files = null; assert.equal((await worker.request(url)).text, 'edited');
    delete online['dist/homepage.js']; server.files = online; assert.equal((await worker.request(url)).status, 404); server.files = null; assert.equal((await worker.request(url)).type, 'error', '서버에서 지운 파일은 되살아나지 않는다');
});

test('워커: 새 판은 바뀐 자료만 다시 받고 옛 판을 지우며, 배포가 덜 끝났으면 설치에 실패해 쓰던 판이 남는다', async () => {
    const server = { files: deployment('one', DATA), requests: [] }, caches = new FakeCaches(), first = startWorker(server, caches);
    await first.emit('install'); await first.emit('activate'); await first.message({ type: 'netstorm:warm' });
    const next = deployment('two', { ...DATA, 'd/menu.dat': ['menu', 'menu-2'], 'sound/a.wav': ['mission-sound', 'wave-2'] });
    server.files = next; const second = startWorker(server, caches); assert.notEqual(second.version, first.version);
    // 번들이 아직 옛것인 서버이다.
    server.files = { ...next, 'dist/netstorm.bundle.js': 'one' }; await assert.rejects(second.emit('install'), /dist\/netstorm\.bundle\.js/u);
    assert.ok(![...caches.stores.keys()].some((name) => name.endsWith(second.version))); assert.equal((await first.request(`${SCOPE}dist/netstorm.bundle.js`)).text, 'one'); assert.equal((await first.request(`${SCOPE}data/d/menu.dat`)).text, 'menu-1');
    // 자료 하나가 아직 옛것이어도 마찬가지다.
    server.files = { ...next, 'data/d/menu.dat': 'menu-1' }; await assert.rejects(second.emit('install'), /menu\.dat/u); assert.equal((await first.request(`${SCOPE}data/d/menu.dat`)).text, 'menu-1');
    server.files = next; server.requests.length = 0; const third = startWorker(server, caches); await third.emit('install');
    assert.equal((await first.request(`${SCOPE}data/d/menu.dat`)).text, 'menu-1', '바뀌기 전까지 옛 판은 옛 자료를 쓴다');
    await third.emit('activate'); server.files = null;
    assert.deepEqual([(await third.request(`${SCOPE}dist/netstorm.bundle.js`)).text, (await third.request(`${SCOPE}data/d/menu.dat`)).text, (await third.request(`${SCOPE}data/sound/a.wav`)).text], ['two', 'menu-2', 'wave-2']);
    assert.ok(!server.requests.some((url) => url.includes('odd')), '바뀌지 않은 자료는 다시 받지 않는다'); assert.deepEqual(heldData(caches), ['!odd name.dat', 'd/menu.dat', 'sound/a.wav']);
    assert.deepEqual([...caches.stores.keys()].filter((name) => name.includes(':shell:')).length, 1);
});

test('워커: 옛 판이 받지 않은 자료를 서버의 새 판 내용으로 채우지 않는다', async () => {
    const server = { files: deployment('one', DATA), requests: [] }, worker = startWorker(server, new FakeCaches());
    await worker.emit('install'); server.files = deployment('two', { ...DATA, 'music/big.mus': ['mission-music', 'music-2'] });
    assert.equal((await worker.request(`${SCOPE}data/music/big.mus`)).status, 409); assert.equal(worker.calls.update, 1);
});

test('워커: 시작 문서가 아닌 응답이나 메뉴 자료 불일치로는 설치하지 않고, 같은 출처의 다른 앱 보관함은 남긴다', async () => {
    const caches = new FakeCaches(); await caches.open('other-app'); await caches.open('netstorm:/etc/:shell:x');
    const files = deployment('one', DATA), good = startWorker({ files, requests: [] }, caches);
    // 호스트가 덧붙인 스크립트는 받아들이고, 다른 문서와 잘못된 자료는 거부한다.
    for (const [change, ok] of [[{ '': `${files['']}<script>analytics</script>` }, true], [{ '': '<p>login</p>' }, false], [{ 'data/d/menu.dat': 'broken' }, false]]) {
        const server = { files, requests: [] }, worker = startWorker(server, caches); server.files = { ...files, ...change }; caches.stores.delete('netstorm:/etc/netstorm/:data');
        if (ok) await worker.emit('install'); else await assert.rejects(worker.emit('install'));
        assert.equal(caches.stores.has(`netstorm:/etc/netstorm/:shell:${worker.version}`), ok);
    }
    await good.emit('install'); await good.emit('activate'); assert.ok(caches.stores.has('other-app') && caches.stores.has('netstorm:/etc/:shell:x'));
});

test('워커: 일본어 글꼴은 페이지가 쓰는 스타일시트와 그 글꼴만 보관한다', async () => {
    const css = 'https://fonts.googleapis.com/css2?family=Noto', font = 'https://fonts.gstatic.com/s/a.woff2', other = 'https://evil.example/b.woff2';
    const server = { files: deployment('one', DATA, { [css]: `@font-face{src:url(${font})} @font-face{src:url(${other})}`, [font]: 'glyphs', [other]: 'no' }), requests: [] }, worker = startWorker(server, new FakeCaches());
    await worker.emit('install'); await worker.message({ type: 'netstorm:warm', japanese: 'https://evil.example/style.css' }); assert.ok(!server.requests.some((url) => url.includes('evil') || url.includes('fonts.')));
    await worker.message({ type: 'netstorm:warm', japanese: css }); assert.ok(!server.requests.includes(other)); await worker.emit('activate'); server.files = null;
    assert.equal((await worker.request(font, { mode: 'cors' })).text, 'glyphs'); assert.match((await worker.request(css)).text, /a\.woff2/u);
});

test('워커: 게임 창이 하나일 때만 새 판으로 바로 바꾼다', async () => {
    // 디버그 페이지는 워커의 파일을 쓰지 않으므로 창 수에 넣지 않는다.
    for (const [pages, answer] of [[[PAGE], 'ok'], [[PAGE, { id: 'debug', url: `${SCOPE}debug.html` }], 'ok'], [[PAGE, { id: 'second', url: SCOPE }], 'busy']]) {
        const worker = startWorker({ files: deployment('one', DATA), requests: [] }, new FakeCaches(), { pages });
        assert.equal(await worker.message({ type: 'netstorm:activate' }), answer); assert.equal(worker.calls.skipWaiting, answer === 'ok' ? 1 : 0);
    }
});

// 등록 모듈이 쓰는 브라우저 창의 최소 대역이다. 시간 대기는 바로 끝내지 않고 짧게 줄인다. (2026-12-31 WB04-E3081)
function fakeView({ protocol = 'https:', secure = true, controller = {}, registration = null, reply = 'ok' } = {}) {
    const storage = new Map(), log = [], container = new EventTarget();
    // 대기 워커는 요청을 받으면 정한 답을 보낸다.
    const waiting = { state: 'installed', postMessage: (data, [port]) => { log.push(data.type); port.postMessage(reply); if (reply === 'ok') container.dispatchEvent(new Event('controllerchange')); } };
    Object.assign(container, { controller, getRegistration: async () => registration?.(waiting), register: async (url, options) => { log.push([url, options]); return { url }; } });
    container.ready = Promise.resolve({ active: { postMessage: (data, [port]) => { log.push(data); port.postMessage({ stored: 2, failed: 0 }); } } });
    const view = { isSecureContext: secure, MessageChannel, setTimeout, clearTimeout, document: { baseURI: `${SCOPE}?lang=ko` }, location: { protocol, reload: () => log.push('reload') }, navigator: { serviceWorker: container, onLine: true }, sessionStorage: { getItem: (key) => storage.get(key) ?? null, setItem: (key, value) => storage.set(key, value) } };
    return { view, log, storage };
}

test('등록 모듈: 파일 주소·비보안 HTTP·앱 전용 주소·미지원 브라우저에서는 아무 일도 하지 않는다', async () => {
    // 워커를 쓸 수 없는 창마다 관리자가 없고 등록을 시도하지 않는다.
    for (const options of [{ protocol: 'file:' }, { protocol: 'http:', secure: false }, { protocol: 'netstorm-app:' }]) { const { view, log } = fakeView(options); assert.equal(workerContainer(view), null); assert.equal(isControlled(view), false); assert.equal(await installWorker(view, { state: 'mainMenu' }), null); assert.deepEqual(log, []); }
    const missing = fakeView().view; missing.navigator = {}; assert.equal(isControlled(missing), false); assert.equal(await applyUpdate(missing), false);
    const blocked = fakeView().view; Object.defineProperty(blocked.navigator, 'serviceWorker', { get() { throw new Error('SecurityError'); } }); assert.equal(workerContainer(blocked), null);
});

test('등록 모듈: 시작 화면이 준비된 뒤 문서 폴더 범위로 등록하고 배경 저장을 요청한다', async () => {
    const { view, log } = fakeView({ controller: null }), app = { state: 'loading' }, done = installWorker(view, app, () => 'https://fonts.googleapis.com/x');
    await new Promise((resolve) => { setTimeout(resolve, 50); }); assert.deepEqual(log, []); app.state = 'clickToStart';
    assert.deepEqual(await done, { stored: 2, failed: 0 });
    assert.deepEqual(log, [[`${SCOPE}service-worker.js`, { scope: '/etc/netstorm/', updateViaCache: 'none' }], { type: 'netstorm:warm', japanese: 'https://fonts.googleapis.com/x' }]);
    const refused = fakeView({ controller: null }); refused.view.navigator.serviceWorker.register = async () => undefined; assert.equal(await installWorker(refused.view, { state: 'mainMenu' }), null);
    const failing = fakeView({ controller: null }); failing.view.navigator.serviceWorker.register = async () => { throw new Error('no'); }; assert.equal(await installWorker(failing.view, { state: 'mainMenu' }), null);
});

test('등록 모듈: 새 판이 있으면 바꾸고 한 번만 새로고침하며, 없거나 다른 창이 쓰는 중이면 그대로 시작한다', async () => {
    const current = fakeView({ registration: () => ({ update: async () => {} }) }); assert.equal(await applyUpdate(current.view), false); assert.deepEqual(current.log, []);
    const ready = fakeView({ registration: (waiting) => ({ waiting }) }); assert.equal(await applyUpdate(ready.view), true); assert.deepEqual(ready.log, ['netstorm:activate', 'reload']);
    assert.equal(await applyUpdate(ready.view), false, '방금 바꿨으면 되풀이하지 않는다');
    const busy = fakeView({ registration: (waiting) => ({ waiting }), reply: 'busy' }); assert.equal(await applyUpdate(busy.view), false); assert.deepEqual(busy.log, ['netstorm:activate']);
    // 확인 중에 새 판의 설치가 시작되면 끝나기를 기다린다. 실패한 설치는 지금 판으로 시작한다.
    for (const [state, expected] of [['installed', true], ['redundant', false]]) {
        const worker = Object.assign(new EventTarget(), { state: 'installing' }); let notices = 0;
        const updating = fakeView({ registration: (waiting) => { const result = { waiting: null, installing: null, update: async () => { result.installing = worker; setTimeout(() => { worker.state = state; if (expected) result.waiting = waiting; worker.dispatchEvent(new Event('statechange')); }, 5); } }; return result; } });
        assert.equal(await applyUpdate(updating.view, () => { notices += 1; }), expected); assert.equal(notices, 1);
    }
    const broken = fakeView({ registration: () => { throw new Error('x'); } }); assert.equal(await applyUpdate(broken.view), false);
});
