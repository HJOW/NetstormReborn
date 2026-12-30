// elecpj 구조·보안 기본값·경로 규칙을 고정하는 Node 검사다. Electron 을 실행하지 않으므로 창이 뜨지 않는다.
// 사용(elecpj 폴더에서): `npm test` 또는 `node --test tests/structure.test.mjs`. webpack 설정 검사는 webpj 의존성이 설치돼 있어야 한다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// elecpj 폴더의 절대 경로와 CommonJS 모듈을 읽는 require 다. (2026-12-01 WB04-E1506)
const ELECPJ_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(import.meta.url);
// elecpj 루트 기준 상대 경로의 파일을 UTF-8 글자로 읽는다.
const read = (relative) => fs.readFileSync(path.join(ELECPJ_ROOT, relative), 'utf8');
// main 프로세스의 앱 경로 규칙 모듈이다.
const paths = require('../main/app-paths.js');

test('package.json 의 진입 파일이 있고 Electron 판은 정확한 버전으로 고정한다', () => {
    const manifest = JSON.parse(read('package.json'));
    assert.equal(manifest.productName, 'Netstorm');
    assert.ok(fs.existsSync(path.join(ELECPJ_ROOT, manifest.main)), manifest.main);
    assert.match(manifest.devDependencies.electron, /^\d+\.\d+\.\d+$/);
});

test('창의 webPreferences 는 Node 노출을 끈 보안 기본값이다', () => {
    const main = read('main/main.js');
    // 보안 기본값 하나하나가 그대로 적혀 있는지 확인한다. (2026-12-01 WB04-E1506)
    for (const setting of ['contextIsolation: true', 'nodeIntegration: false', 'nodeIntegrationInWorker: false', 'nodeIntegrationInSubFrames: false', 'sandbox: true', 'webviewTag: false']) {
        assert.ok(main.includes(setting), setting);
    }
    assert.doesNotMatch(main, /\bautoUpdater\b|\bcrashReporter\b/);
});

test('main 과 preload 의 IPC 통로 이름이 같다', () => {
    const channels = (text) => new Set([...text.matchAll(/'(netstorm:[a-z-]+)'/g)].map((match) => match[1]));
    assert.deepEqual(channels(read('preload/preload.js')), channels(read('main/main.js')));
    assert.ok(channels(read('main/main.js')).size >= 2);
});

test('앱 전용 주소는 화면·자료·글꼴 폴더 안의 파일로만 해석된다', () => {
    const roots = { app: path.resolve('/x/app'), data: path.resolve('/x/data'), fonts: path.resolve('/x/fonts') };
    const base = `${paths.APP_SCHEME}://${paths.APP_HOST}`;
    assert.equal(paths.resolveRequestFile(`${base}/`, roots), path.join(roots.app, 'index.html'));
    assert.equal(paths.resolveRequestFile(`${base}/dist/netstorm-electron.bundle.js`, roots), path.join(roots.app, 'dist', 'netstorm-electron.bundle.js'));
    assert.equal(paths.resolveRequestFile(`${base}/data/d/tutorial1.fort`, roots), path.join(roots.data, 'd', 'tutorial1.fort'));
    assert.equal(paths.resolveRequestFile(`${base}/data/fonts/Galmuri11.woff2`, roots), path.join(roots.fonts, 'Galmuri11.woff2'));
    // URL 파서가 점 조각(%2e%2e 포함)을 먼저 정규화하므로 주소 최상위('/')에서 멈추고 화면 폴더 안으로만 해석된다. (2026-12-01 WB04-E1506)
    assert.equal(paths.resolveRequestFile(`${base}/data/%2e%2e/%2e%2e/secret`, roots), path.join(roots.app, 'secret'));
    // 디코딩 뒤 폴더 밖으로 나가거나 다른 호스트·체계를 쓰는 주소는 모두 거부한다. (2026-12-01 WB04-E1506)
    for (const bad of [`${base}/%2e%2e%2fsecret`, `${base}/data/%2e%2e%2f%2e%2e%2fsecret`, `${base}/data/..%5c..%5csecret`, `${base}/data/`, `${paths.APP_SCHEME}://other/index.html`, 'file:///x/app/index.html', `${base}/a%00b`, 'not a url']) {
        assert.equal(paths.resolveRequestFile(bad, roots), null, bad);
    }
});

test('패키징 실행의 글꼴 폴더는 실행 파일 옆(맥은 Resources)이다', () => {
    const windows = paths.contentRoots({ isPackaged: true, resourcesPath: path.resolve('/game/resources'), execPath: path.resolve('/game/Netstorm.exe'), platform: 'win32', appPath: path.resolve('/game/resources/app.asar') });
    assert.equal(windows.fonts, path.join(path.resolve('/game'), 'fonts'));
    assert.equal(windows.data, path.join(path.resolve('/game/resources'), 'data'));
    const mac = paths.contentRoots({ isPackaged: true, resourcesPath: path.resolve('/N.app/Contents/Resources'), execPath: path.resolve('/N.app/Contents/MacOS/Netstorm'), platform: 'darwin', appPath: path.resolve('/N.app/Contents/Resources/app.asar') });
    assert.equal(mac.fonts, path.join(path.resolve('/N.app/Contents/Resources'), 'fonts'));
    const development = paths.contentRoots({ isPackaged: false });
    assert.equal(development.data, path.join(paths.REPO_ROOT, 'webpj', 'www', 'data'));
});

test('사용자 데이터 루트는 AGENTS 5차 경로다', () => {
    assert.equal(paths.userDataRoot({ platform: 'win32', env: { USERPROFILE: 'C:\\Users\\Player' }, readSavedGames: () => '' }), 'C:\\Users\\Player\\Saved Games\\Netstorm');
    assert.equal(paths.userDataRoot({ platform: 'linux', env: {}, homedir: '/home/player' }), '/home/player/.netstorm');
    assert.equal(paths.userDataRoot({ platform: 'darwin', env: {}, homedir: '/Users/player' }), '/Users/player/.netstorm');
});

test('webpack 출력은 elecpj/app/dist 에만 쓰고 index.html 이 같은 번들을 부른다', { skip: !fs.existsSync(path.join(ELECPJ_ROOT, '..', 'webpj', 'node_modules', 'webpack')) && 'webpj 의존성 미설치' }, () => {
    const config = require('../webpack.config.js');
    const resolved = config({}, { mode: 'production' });
    assert.equal(resolved.output.path, path.join(ELECPJ_ROOT, 'app', 'dist'));
    assert.ok(path.relative(config.WEBPJ_ROOT, resolved.output.path).startsWith('..'), 'webpj 폴더 밖이어야 한다');
    assert.equal(resolved.entry['netstorm-electron'], path.join(ELECPJ_ROOT, 'src', 'bootstrap-electron.js'));
    assert.ok(read('app/index.html').includes(`dist/${config.BUNDLE_NAME}`));
});

// homepage.js 는 번들에 묶지 않고 원본과 같은 바이트로 옆에 두며, 화면 문서가 번들과 따로 불러온다. (2026-12-30 WB04-E3071, EL-HOME-1)
test('homepage.js 원본과 빌드 사본이 같고 index.html 이 따로 불러온다', () => {
    const html = read('app/index.html'); assert.ok(html.includes('src="dist/homepage.js" async')); assert.ok(html.includes("'netstorm-homepage'"));
    assert.ok(!read('src/bootstrap-electron.js').includes('homepage.js'));
    const built = path.join(ELECPJ_ROOT, 'app', 'dist', 'homepage.js');
    if (fs.existsSync(path.join(ELECPJ_ROOT, 'app', 'dist', 'netstorm-electron.bundle.js'))) assert.ok(fs.readFileSync(built).equals(fs.readFileSync(path.join(ELECPJ_ROOT, 'app', 'homepage.js'))), '빌드 사본이 다릅니다: npm --prefix elecpj run build');
});

// 서비스 워커와 웹 앱 설정은 웹 페이지 전용이다. elecpj 는 로컬 파일로 도므로 등록 코드가 번들에 들어가거나 앱 주소가 워커를 허용하면 안 된다. (2026-12-31 WB04-E3081)
test('elecpj 에는 웹 판의 서비스 워커 등록이 들어가지 않는다', () => {
    // 진입 모듈·화면 문서·메인 프로세스에 웹 전용 진입점과 워커 허용이 없는지 본다.
    for (const file of ['src/bootstrap-electron.js', 'app/index.html', 'main/main.js']) assert.doesNotMatch(read(file), /webpj\/www\/bootstrap|platform\/pwa|webmanifest|serviceWorker|allowServiceWorkers/u, file);
    const shared = path.join(ELECPJ_ROOT, '..', 'webpj', 'www');
    // 공유 소스에서 등록 모듈을 부르는 곳은 웹 진입 모듈 하나뿐이어야 한다.
    const users = fs.readdirSync(shared, { recursive: true }).map((name) => String(name).replaceAll('\\', '/')).filter((name) => name.endsWith('.js') && !/^(?:data|dist)\//u.test(name) && /from '[^']*platform\/pwa\.js'|from '\.\/pwa\.js'/u.test(fs.readFileSync(path.join(shared, name), 'utf8')));
    assert.deepEqual(users, ['bootstrap.js']);
    const bundle = path.join(ELECPJ_ROOT, 'app', 'dist', 'netstorm-electron.bundle.js');
    if (fs.existsSync(bundle)) assert.ok(!fs.readFileSync(bundle, 'utf8').includes('netstorm:warm'));
});
