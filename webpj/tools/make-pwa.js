// 서비스 워커(`www/service-worker.js`)의 판 번호와 파일 해시를 현재 배포 파일에서 계산해 다시 쓰는 도구이다.
// 브라우저는 워커 파일의 바이트가 바뀌어야 새 판으로 알아보므로, 번들·자료·시작 문서가 바뀌면 이 값도 반드시 바뀌어야 한다.
// 사용(webpj 폴더에서): `node tools/make-pwa.js` 는 달라졌을 때만 다시 쓰고, `--check` 는 쓰지 않고 검사만 한다(다르면 종료 코드 1).
// `npm run build`·`build:dev` 와 tools/ensure-bundle.js(서버 시작·e2e·배포 스크립트)가 번들을 만든 뒤 부른다.
// (2026-12-31 WB04-E3081: PWA 설정 요청으로 추가)
'use strict';

// 파일·경로·해시 모듈이다.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

// 웹 공개 루트의 절대 경로이다. (2026-12-31 WB04-E3081)
const WWW_ROOT = path.join(__dirname, '..', 'www');

// 다시 쓸 워커 파일의 이름과, 그 안에서 이 도구가 쓰는 구역이다. (2026-12-31 WB04-E3081)
const WORKER_FILE = 'service-worker.js';
const BLOCK = /(\/\/ <생성>\r?\n)[\s\S]*?(\/\/ <\/생성>)/u;

// 바이트나 글자의 SHA-256 을 16진수로 구한다. (2026-12-31 WB04-E3081)
const sha256 = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');

// 글자 파일은 체크아웃의 줄바꿈(CRLF/LF)과 관계없이 같은 판 번호가 나오게 LF 로 맞춘다. (2026-12-31 WB04-E3081)
const normalized = (bytes) => bytes.toString('utf8').replaceAll('\r\n', '\n');

// 배포 폴더의 파일을 읽어 다시 쓴 워커 본문과 값을 돌려준다. read(범위 기준 경로) → Buffer 를 넘기면 다른 파일 묶음(시험의 새 판)도 계산한다.
// 판 번호에는 워커 코드 자체도 들어가 코드만 바뀌어도 새 보관함을 쓴다. (2026-12-31 WB04-E3081)
function buildWorker(read = (relative) => fs.readFileSync(path.join(WWW_ROOT, relative))) {
    const source = read(WORKER_FILE).toString('utf8');
    if (!BLOCK.test(source)) throw new Error(`${WORKER_FILE} 에 생성 구역이 없습니다.`);
    const bundle = sha256(read('dist/netstorm.bundle.js')), manifest = sha256(read('data/manifest.json'));
    const version = sha256([normalized(Buffer.from(source)).replace(BLOCK, '$1$2'), normalized(read('index.html')), sha256(read('favicon.ico')), bundle, manifest].join('\n')).slice(0, 16);
    const newline = source.includes('\r\n') ? '\r\n' : '\n';
    const lines = [`const VERSION = '${version}';`, `const BUNDLE_SHA256 = '${bundle}';`, `const MANIFEST_SHA256 = '${manifest}';`];
    return { version, source, updated: source.replace(BLOCK, (match, open, close) => open + lines.map((line) => line + newline).join('') + close) };
}

// 워커 파일이 현재 배포 파일과 맞는지 확인하고, write 면 달라졌을 때 다시 쓴다. 맞거나 다시 썼으면 참이다. (2026-12-31 WB04-E3081)
function updateWorker({ write = true } = {}) {
    const { version, source, updated } = buildWorker();
    if (source === updated) { console.log(`[PWA] 판 ${version}: 최신입니다.`); return true; }
    if (!write) { console.error('[PWA] service-worker.js 가 현재 파일과 다릅니다: npm --prefix webpj run build'); return false; }
    fs.writeFileSync(path.join(WWW_ROOT, WORKER_FILE), updated);
    console.log(`[PWA] 판 ${version} 으로 service-worker.js 를 갱신했습니다.`);
    return true;
}

if (require.main === module) process.exit(updateWorker({ write: !process.argv.includes('--check') }) ? 0 : 1);
module.exports = { WORKER_FILE, buildWorker, updateWorker };
