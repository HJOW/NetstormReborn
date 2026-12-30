// PWA 확인이 쓰는 전용 서버와 새 판 만들기이다. Chromium 시험(pwa.spec.js)과 Firefox 확인 도구(pwa-firefox.mjs)가 함께 쓴다.
// 사용: const server = await startServer(); server.url 을 열고, server.overlay = nextVersion('two') 로 새 판을 올린 뒤 server.close() 로 끊는다.
// (2026-12-31 WB04-E3082: Firefox 확인을 더하며 pwa.spec.js 에서 옮겼다)
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { once } = require('node:events');
const { createStaticServer } = require('../server.js');
const { WORKER_FILE, buildWorker } = require('../tools/make-pwa.js');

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

module.exports = { MOUNT, startServer, nextVersion };
