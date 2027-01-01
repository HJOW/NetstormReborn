// 웹 판의 서비스 워커이다. 한 번 받은 게임을 네트워크 없이 다시 열 수 있게 하고, 새 판과 옛 판의 파일이 섞이지 않게 한다.
// 등록은 `platform/pwa.js` 가 하며 번들에 묶지 않는 단독 스크립트다. 범위를 하위 경로에 맞추려고 `index.html` 과 같은 폴더에 둔다.
//  - 설치: 번들·자료 목록을 SHA-256 으로 대조해 받고 메뉴 묶음까지 갖춘 뒤에만 끝난다. 하나라도 다르면(배포 중 등) 설치가 실패하고 쓰던 판이 남는다.
//  - 자료(`data/`): 내용 해시를 붙여 보관한다. 같은 내용은 판이 바뀌어도 다시 받지 않고, 다른 판의 내용은 돌려주지 않는다.
//  - `dist/homepage.js`: 배포자가 직접 고치는 파일이라 항상 네트워크를 먼저 쓰고 끊겼을 때만 보관본을 쓴다.
//  - 그 밖(debug.html, 낱개 모듈, 다른 출처): 손대지 않고 브라우저에 맡긴다.
// 근거와 갱신 방법: docs/webpj-pwa-3081-20261231.md (2026-12-31 WB04-E3081: PWA 설정 요청으로 추가)
'use strict';

// 아래 세 값은 `tools/make-pwa.js` 가 `npm run build` 때 다시 쓴다. 직접 고치지 않는다.
// <생성>
const VERSION = '25b93e88b06bebef';
const BUNDLE_SHA256 = '5d9f36cc777c042c6c1a51de3fd1eb138960991fa11975f9465a06e353661520';
const MANIFEST_SHA256 = '7991dd1a021af06bb91155213f27e271f975199d655dc005af8598cf7958d09c';
// </생성>

// 이 워커가 맡는 폴더 주소이다(예: https://…/etc/netstorm/). (2026-12-31 WB04-E3081)
const SCOPE = new URL(self.registration.scope);
// 같은 출처의 다른 앱·다른 하위 경로의 보관함과 섞이지 않게 하는 이름 앞부분이다. (2026-12-31 WB04-E3081)
const PREFIX = `netstorm:${SCOPE.pathname}:`;
// 판마다 새로 만드는 실행 파일 보관함, 판이 바뀌어도 이어 쓰는 자료 보관함, 일본어 CDN 글꼴 보관함이다. (2026-12-31 WB04-E3081)
const SHELL_CACHE = `${PREFIX}shell:${VERSION}`, DATA_CACHE = `${PREFIX}data`, FONT_CACHE = `${PREFIX}font`;
// 실행 파일의 경로(범위 기준)이다. (2026-12-31 WB04-E3081)
const PAGE = 'index.html', BUNDLE = 'dist/netstorm.bundle.js', DATA_MANIFEST = 'data/manifest.json', HOMEPAGE = 'dist/homepage.js', FAVICON = 'favicon.ico';
// 설치 때 반드시 갖추는 자료 묶음과, 커서(약 108MB) 처음 쓸 때만 받는 묶음이다. 나머지는 시작 뒤 배경에서 받는다. (2026-12-31 WB04-E3081)
const REQUIRED_BUNDLE = 'menu', LAZY_BUNDLE = 'mission-music';
// 일본어를 고르면 페이지가 이미 쓰는 Google Fonts 의 스타일시트·글꼴 출처이다. 이 밖의 바깥 주소는 다루지 않는다. (2026-12-31 WB04-E3081)
const FONT_STYLE_ORIGIN = 'https://fonts.googleapis.com';
const FONT_FILE_ORIGIN = 'https://fonts.gstatic.com';
// 배경에서 동시에 받는 파일 수이다. 플레이 중인 페이지의 요청을 밀어내지 않게 적게 둔다. (2026-12-31 WB04-E3081)
const CONCURRENCY = 3;
// 보관된 글꼴 스타일시트가 있을 때 네트워크 응답을 기다리는 한도(밀리초)이다. (2026-12-31 WB04-E3081)
const FONT_STYLE_TIMEOUT_MS = 5000;

// 범위 기준 경로를 절대 주소로 바꾼다. 적재기(asset-loader.js)와 같은 방식으로 조각마다 인코딩한다. (2026-12-31 WB04-E3081)
const address = (relative) => new URL(relative.split('/').map(encodeURIComponent).join('/'), SCOPE).href;
// 자료 파일의 보관 열쇠이다. 내용 해시가 들어 있어 판이 다르면 다른 항목이 된다. (2026-12-31 WB04-E3081)
const dataKey = (file) => `${address(`data/${file.path}`)}?sha256=${file.sha256}`;

// 주소가 이 범위 안이면 범위 기준 경로를, 아니면 null 을 돌려준다. (2026-12-31 WB04-E3081)
function relativePath(url) {
    if (url.origin !== SCOPE.origin || !url.pathname.startsWith(SCOPE.pathname)) return null;
    try { return decodeURIComponent(url.pathname.slice(SCOPE.pathname.length)); } catch { return null; }
}

// 주소가 번들로 도는 게임 페이지(폴더 주소나 index.html)인지 본다. debug.html 은 개발용이라 제외한다. (2026-12-31 WB04-E3081)
function isGamePage(page) {
    if (!page) return false;
    const relative = relativePath(new URL(page));
    return relative === '' || relative === PAGE;
}

// 바이트의 SHA-256 을 16진수로 구한다. (2026-12-31 WB04-E3081)
async function digest(bytes) {
    return Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', bytes)), (value) => value.toString(16).padStart(2, '0')).join('');
}

// 받은 바이트를 보관용 응답으로 만든다. 넘겨받은 응답의 전환(redirect) 표시와 Vary 를 버려야 어떤 요청에도 다시 쓸 수 있다. (2026-12-31 WB04-E3081)
function storedResponse(bytes, source) {
    return new Response(bytes, { headers: { 'Content-Type': source.headers.get('Content-Type') ?? 'application/octet-stream', 'Content-Length': String(bytes.byteLength) } });
}

// 같은 출처 파일을 받아 해시를 대조한다. HTTP 캐시의 내용이 다르면 서버에서 다시 한 번 받는다.
// 돌려주는 값은 { bytes, response } 이며 서버 오류면 bytes 가 null, 내용이 이 판과 다르면 오류를 던진다. (2026-12-31 WB04-E3081)
async function fetchVerified(relative, sha256) {
    // HTTP 캐시를 쓰는 요청과 건너뛰는 요청을 차례로 시도한다.
    for (const cache of ['default', 'reload']) {
        const response = await fetch(address(relative), { cache });
        if (!response.ok) return { bytes: null, response };
        const bytes = await response.arrayBuffer();
        if (await digest(bytes) === sha256) return { bytes, response };
    }
    throw new Error(`이 판(${VERSION})의 파일과 내용이 다릅니다: ${relative}`);
}

// 목록의 항목을 정해진 수만큼 동시에 처리한다. 처리 함수가 오류를 던지면 남은 항목을 시작하지 않고 그 오류를 올린다. (2026-12-31 WB04-E3081)
async function forEachLimited(items, work) {
    let next = 0;
    // 일꾼 하나가 남은 항목을 차례로 집는다.
    const worker = async () => {
        while (next < items.length) {
            const item = items[next]; next += 1;
            try { await work(item); } catch (error) { next = items.length; throw error; }
        }
    };
    await Promise.all(Array.from({ length: Math.min(CONCURRENCY, items.length) }, worker));
}

// 읽어 둔 자료 목록(경로 → 항목)이다. 워커가 다시 깨어나면 보관함에서 다시 읽는다. (2026-12-31 WB04-E3081)
let dataIndex = null;
// 이 판의 자료 목록을 보관함에서 읽는다. 보관함이 지워졌으면 null 이다. (2026-12-31 WB04-E3081)
async function readDataIndex() {
    if (dataIndex) return dataIndex;
    const response = await caches.match(address(DATA_MANIFEST), { cacheName: SHELL_CACHE });
    if (!response) return null;
    dataIndex = new Map((await response.json()).files.map((file) => [file.path, file]));
    return dataIndex;
}

// 받는 중인 자료(보관 열쇠 → Promise)이다. 배경 저장과 게임이 같은 파일을 두 번 받지 않게 한다. (2026-12-31 WB04-E3081)
const pending = new Map();
// 자료 하나를 받아 대조하고 보관한다. 저장 공간이 모자라 보관하지 못하면 stored 가 false 이고 바이트는 그대로 돌려준다. (2026-12-31 WB04-E3081)
function fetchData(file) {
    const key = dataKey(file);
    if (!pending.has(key)) {
        pending.set(key, (async () => {
            const result = await fetchVerified(`data/${file.path}`, file.sha256);
            if (!result.bytes) return { ...result, stored: false };
            try { await (await caches.open(DATA_CACHE)).put(key, storedResponse(result.bytes, result.response)); } catch { return { ...result, stored: false }; }
            return { ...result, stored: true };
        })().finally(() => pending.delete(key)));
    }
    return pending.get(key);
}

// 새 판을 설치한다. 실행 파일과 필수 자료를 모두 갖춰야 끝나며, 실패하면 이 판의 보관함을 지우고 오류를 올려 쓰던 판을 그대로 둔다. (2026-12-31 WB04-E3081)
async function install() {
    try {
        const shell = await caches.open(SHELL_CACHE);
        // 내용이 이 판과 정확히 같아야 하는 번들과 자료 목록이다.
        for (const [relative, sha256] of [[BUNDLE, BUNDLE_SHA256], [DATA_MANIFEST, MANIFEST_SHA256]]) {
            const { bytes, response } = await fetchVerified(relative, sha256);
            if (!bytes) throw new Error(`${relative} (${response.status})`);
            await shell.put(address(relative), storedResponse(bytes, response));
        }
        // 시작 문서는 호스트가 분석 스크립트 등을 덧붙일 수 있어 해시 대신 번들을 부르는 문서인지만 본다. 폴더 주소로 받아 index.html 전환을 피한다.
        const page = await fetch(SCOPE.href, { cache: 'no-cache' }), html = await page.arrayBuffer();
        if (!page.ok || !new TextDecoder().decode(html).includes(BUNDLE)) throw new Error(`시작 문서를 받지 못했습니다 (${page.status}).`);
        await shell.put(address(PAGE), storedResponse(html, page));
        // 없어도 게임이 도는 파일은 실패해도 넘어간다.
        for (const relative of [FAVICON, HOMEPAGE]) {
            const response = await fetch(address(relative), { cache: 'no-cache' }).catch(() => null);
            if (response?.ok) await shell.put(address(relative), storedResponse(await response.arrayBuffer(), response));
        }
        // 메뉴 묶음과, 이전 판에서 이미 받아 둔 파일의 새 내용을 함께 받는다. 그래야 갱신 직후 네트워크가 끊겨도 전과 같이 쓸 수 있다.
        dataIndex = null;
        const index = await readDataIndex(), keys = (await (await caches.open(DATA_CACHE)).keys()).map((request) => request.url), known = new Set(keys);
        const held = new Set(keys.map((key) => relativePath(new URL(key))?.slice('data/'.length)));
        const required = [...index.values()].filter((file) => !known.has(dataKey(file)) && (file.bundle === REQUIRED_BUNDLE || (file.bundle !== LAZY_BUNDLE && held.has(file.path))));
        await forEachLimited(required, async (file) => { if (!(await fetchData(file)).stored) throw new Error(`자료를 보관하지 못했습니다: ${file.path}`); });
    } catch (error) {
        await caches.delete(SHELL_CACHE);
        throw error;
    }
}

// 이 판이 쓰이기 시작하면 옛 판의 실행 파일과 더 쓰지 않는 자료·글꼴을 지운다. 열린 페이지는 가져오지 않는다(다음에 열 때부터 맡는다). (2026-12-31 WB04-E3081)
async function activate() {
    // 이 앱의 옛 실행 파일 보관함만 지운다.
    for (const name of await caches.keys()) if (name.startsWith(`${PREFIX}shell:`) && name !== SHELL_CACHE) await caches.delete(name);
    const index = await readDataIndex(), data = await caches.open(DATA_CACHE);
    if (index) {
        const wanted = new Set([...index.values()].map(dataKey));
        // 이 판의 목록에 없는 자료를 지운다.
        for (const request of await data.keys()) if (!wanted.has(request.url)) await data.delete(request);
    }
    const fonts = await caches.open(FONT_CACHE), requests = await fonts.keys(), used = new Set();
    // 보관한 스타일시트가 가리키는 글꼴을 모은 뒤 나머지 글꼴을 지운다.
    for (const request of requests) if (request.url.startsWith(`${FONT_STYLE_ORIGIN}/`)) for (const url of fontFiles(await (await fonts.match(request)).text())) used.add(url);
    // 어느 스타일시트도 가리키지 않는 글꼴이다.
    for (const request of requests) if (request.url.startsWith(`${FONT_FILE_ORIGIN}/`) && !used.has(request.url)) await fonts.delete(request);
}

// 스타일시트 본문에서 글꼴 파일 주소를 뽑는다. 정해진 글꼴 출처만 받는다. (2026-12-31 WB04-E3081)
const fontFiles = (css) => [...css.matchAll(/url\(\s*["']?([^"')\s]+)["']?\s*\)/gu)].map((match) => match[1]).filter((url) => url.startsWith(`${FONT_FILE_ORIGIN}/`));

// 일본어 글꼴의 스타일시트나 글꼴 파일을 받아 보관한다. 바깥 주소는 페이지가 이미 요청하는 것뿐이고 자격 증명을 보내지 않는다. (2026-12-31 WB04-E3081)
async function fetchFont(url, options = {}) {
    const response = await fetch(url, { mode: 'cors', credentials: 'omit', ...options });
    if (!response.ok) return response;
    const bytes = await response.arrayBuffer();
    try { await (await caches.open(FONT_CACHE)).put(url, storedResponse(bytes, response)); } catch { /* 공간이 모자라면 보관 없이 돌려준다. */ }
    return storedResponse(bytes, response);
}

// 일본어 글꼴 요청에 답한다. 글꼴 파일은 주소가 내용마다 달라 보관본을 바로 쓰고, 스타일시트는 새것을 먼저 받아 본다. (2026-12-31 WB04-E3081)
async function fontResponse(event, url) {
    if (!await fromGamePage(event)) return fetch(event.request);
    const stored = await caches.match(url.href, { cacheName: FONT_CACHE });
    if (stored && url.origin === FONT_FILE_ORIGIN) return stored;
    try {
        const response = await fetchFont(url.href, stored ? { signal: AbortSignal.timeout(FONT_STYLE_TIMEOUT_MS) } : {});
        if (response.ok || !stored) return response;
    } catch (error) { if (!stored) return Response.error(); }
    return stored;
}

// 요청을 보낸 페이지가 게임 페이지인지 확인한다. 알 수 없으면 참조 주소로 판단한다. (2026-12-31 WB04-E3081)
async function fromGamePage(event) {
    const client = event.clientId ? await self.clients.get(event.clientId) : null;
    return isGamePage(client?.url ?? event.request.referrer);
}

// 배포자가 고치는 homepage.js 에 답한다. 서버의 결과(없음 포함)를 그대로 따르고 끊겼거나 서버 오류일 때만 보관본을 쓴다. (2026-12-31 WB04-E3081)
async function homepageResponse(request) {
    const key = address(HOMEPAGE), shell = await caches.open(SHELL_CACHE);
    try {
        const response = await fetch(request);
        if (response.ok) { const bytes = await response.arrayBuffer(); await shell.put(key, storedResponse(bytes, response)).catch(() => {}); return storedResponse(bytes, response); }
        if (response.status < 500) { await shell.delete(key); return response; }
    } catch { /* 네트워크가 끊겼다. 아래에서 보관본을 쓴다. */ }
    return await shell.match(key) ?? Response.error();
}

// 게임 자료 요청에 답한다. 이 판의 목록에 있는 파일은 보관본 또는 해시가 맞는 새 응답만 돌려준다. (2026-12-31 WB04-E3081)
async function dataResponse(request, name) {
    const file = (await readDataIndex())?.get(name);
    if (!file) return fetch(request);
    const stored = await caches.match(dataKey(file), { cacheName: DATA_CACHE });
    if (stored) return stored;
    try {
        const { bytes, response } = await fetchData(file);
        return bytes ? storedResponse(bytes, response) : new Response(null, { status: response.status, statusText: response.statusText });
    } catch (error) {
        // 서버에 다른 판이 올라왔다. 섞어 쓰지 않도록 다시 시도하지 않는 상태(409)로 알리고 새 판을 확인한다.
        if (error instanceof TypeError) return Response.error();
        self.registration.update().catch(() => {});
        return new Response(null, { status: 409, statusText: 'Different game version' });
    }
}

// 게임 페이지가 부르는 같은 출처 파일에 답한다. (2026-12-31 WB04-E3081)
async function fileResponse(event, relative) {
    if (!await fromGamePage(event)) return fetch(event.request);
    if (relative === HOMEPAGE) return homepageResponse(event.request);
    const stored = await caches.match(address(relative), { cacheName: SHELL_CACHE });
    if (stored) return stored;
    return relative.startsWith('data/') ? dataResponse(event.request, relative.slice('data/'.length)) : fetch(event.request);
}

// 게임 페이지 이동에 답한다. 주소의 ?lang 같은 인자는 페이지 스크립트가 읽으므로 문서는 하나다. (2026-12-31 WB04-E3081)
async function pageResponse(request) {
    return await caches.match(address(PAGE), { cacheName: SHELL_CACHE }) ?? fetch(request);
}

// 시작 뒤 배경에서 나머지 자료(미션 음악 제외)를 받는다. 실패한 파일은 넘어가고 다음 시작 때 다시 시도한다. japanese 는 페이지가 쓰는 글꼴 스타일시트 주소다. (2026-12-31 WB04-E3081)
async function warm({ japanese }) {
    const index = await readDataIndex(), result = { stored: 0, failed: 0 };
    if (!index) return result;
    const known = new Set((await (await caches.open(DATA_CACHE)).keys()).map((request) => request.url));
    await forEachLimited([...index.values()].filter((file) => file.bundle !== LAZY_BUNDLE && !known.has(dataKey(file))), async (file) => {
        const { stored } = await fetchData(file).catch(() => ({ stored: false }));
        result[stored ? 'stored' : 'failed'] += 1;
    });
    if (typeof japanese !== 'string' || !japanese.startsWith(`${FONT_STYLE_ORIGIN}/`)) return result;
    const style = await fetchFont(japanese).catch(() => null);
    if (!style?.ok) return result;
    // 페이지가 방금 받은 글꼴이라 대개 HTTP 캐시에서 나온다.
    await forEachLimited([...new Set(fontFiles(await style.text()))], async (url) => { if (!await caches.match(url, { cacheName: FONT_CACHE })) await fetchFont(url).catch(() => {}); });
    return result;
}

// 기다리는 새 판을 바로 쓰라는 요청에 답한다. 다른 창이 옛 판으로 게임 중이면 'busy' 로 미룬다. (2026-12-31 WB04-E3081)
async function takeOver(port) {
    const pages = (await self.clients.matchAll({ type: 'window', includeUncontrolled: true })).filter((client) => isGamePage(client.url));
    if (pages.length > 1) { port.postMessage('busy'); return; }
    port.postMessage('ok');
    await self.skipWaiting();
}

self.addEventListener('install', (event) => event.waitUntil(install()));
self.addEventListener('activate', (event) => event.waitUntil(activate()));
self.addEventListener('message', (event) => {
    if (event.data?.type === 'netstorm:warm') event.waitUntil(warm(event.data).then((result) => event.ports[0]?.postMessage(result)));
    if (event.data?.type === 'netstorm:activate' && event.ports[0]) event.waitUntil(takeOver(event.ports[0]));
});
self.addEventListener('fetch', (event) => {
    const { request } = event;
    if (request.method !== 'GET' || request.headers.has('range')) return;
    const url = new URL(request.url);
    if (url.origin === FONT_STYLE_ORIGIN || url.origin === FONT_FILE_ORIGIN) { event.respondWith(fontResponse(event, url)); return; }
    const relative = relativePath(url);
    if (relative === null) return;
    if (request.mode === 'navigate') { if (relative === '' || relative === PAGE) event.respondWith(pageResponse(request)); return; }
    if ([BUNDLE, HOMEPAGE, FAVICON].includes(relative) || relative.startsWith('data/')) event.respondWith(fileResponse(event, relative));
});
