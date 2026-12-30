// 실제 게임 메뉴의 1280×720 화면을 독립 FSR 장치로 세 해상도에 확대한다.
// 사용: node elecpj/tools/smoke-fsr-sizes.mjs <새 결과 폴더>.
/* global window, document, Image */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 제품과 시험 렌더러의 설정·결과는 새 폴더와 루프백 서버에 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json')), webRequire = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = webRequire('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'fsr-sizes-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 격리된 사용자 폴더, 결과 보고서, 앱·서버 핸들을 준비한다.
const user = path.join(output, 'UserData'), report = { errors: [], external: [], result: null }; let application, server;
try {
    // 시험용 HTTP 서버가 내려줄 FSR 소스 두 개를 경로별로 읽어 둔다.
    const sources = new Map(['/fsr-upscaler.js', '/fsr-headers.generated.js'].map(name => [name, fs.readFileSync(path.join(root, 'src', 'platform', name.slice(1)))]));
    server = http.createServer((request, response) => { const source = sources.get(request.url); if (source) { response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' }); response.end(source); } else { response.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }); response.end('<!doctype html><title>FSR 크기 검사</title>'); } });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창 페이지를 얻어 조작 제한 시간을 90초로 늘린다.
    const game = await application.firstWindow(); game.setDefaultTimeout(90000);
    game.on('pageerror', error => report.errors.push(error.stack ?? error.message)); game.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(game); await game.evaluate(() => window.netstorm._applyDisplaySize(1280, 720));
    await game.waitForFunction(() => window.netstorm._surface?.width === 1280 && window.netstorm._surface?.height === 720);
    // 게임 표시기를 이용해 실제 메뉴의 논리 화면을 PNG로 가져온다.
    const menu = await game.evaluate(() => {
        const app = window.netstorm, canvas = document.createElement('canvas'); canvas.width = 1280; canvas.height = 720;
        app._presenter.present(canvas.getContext('2d'), app._surface, { canvasWidth: 1280, canvasHeight: 720 }, true);
        return canvas.toDataURL('image/png');
    });
    fs.writeFileSync(path.join(output, 'menu-source.png'), Buffer.from(menu.split(',', 2)[1], 'base64'));
    // 앱 보안 출처와 분리된 sandbox 렌더러에서 같은 Electron GPU를 사용한다.
    const pending = application.waitForEvent('window');
    await application.evaluate(({ BrowserWindow }, url) => { const window = new BrowserWindow({ show: false, webPreferences: { sandbox: true, contextIsolation: true, nodeIntegration: false } }); window.loadURL(url); }, `http://127.0.0.1:${server.address().port}/`);
    // 숨김 창의 페이지를 받아 로딩을 기다리고 오류를 보고서에 모은다.
    const page = await pending; await page.waitForLoadState('load'); page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    // 새 창에서 메뉴 화면을 FSR 장치로 여러 해상도에 확대해 결과를 가져온다.
    const result = await page.evaluate(async data => {
        const { createFsrUpscaler } = await import('/fsr-upscaler.js'), device = createFsrUpscaler(document);
        if (!device) throw new Error('Electron WebGL2 미지원');
        const image = new Image(); image.src = data; await image.decode();
        const source = document.createElement('canvas'); source.width = 1280; source.height = 720; source.getContext('2d').drawImage(image, 0, 0);
        const rows = [];
        // 각 출력 크기에서 세 프레임을 GPU 동기화하여 소요 시간을 관측한다.
        for (const [width, height] of [[1920, 1080], [2560, 1440], [3840, 2160]]) {
            const allowed = device.supportsOutput(width, height), target = document.createElement('canvas'); target.width = width; target.height = height; const draw = target.getContext('2d'), elapsedMs = [];
            if (!allowed) { rows.push({ width, height, allowed }); continue; }
            let pixel;
            // 재사용 프레임까지 포함하며 읽기 동기화 비용도 측정에 포함한다.
            for (let frame = 0; frame < 3; frame++) { const start = performance.now(); const canvas = device.render(source, width, height); draw.drawImage(canvas, 0, 0); pixel = Array.from(draw.getImageData(Math.floor(width / 2), Math.floor(height / 2), 1, 1).data); elapsedMs.push(performance.now() - start); }
            rows.push({ width, height, allowed, pixel, elapsedMs, png: width === 3840 ? target.toDataURL('image/png') : null });
        }
        device.dispose(); return { source: [source.width, source.height], rows };
    }, menu);
    // 출력 이미지와 수치 기록을 분리한다.
    for (const row of result.rows) { if (row.png) { fs.writeFileSync(path.join(output, 'menu-fsr-3840x2160.png'), Buffer.from(row.png.split(',', 2)[1], 'base64')); delete row.png; } else delete row.png; }
    report.result = result; assert.deepEqual(result.source, [1280, 720]);
    // 각 해상도 결과가 허용 상태이고 불투명 픽셀이며 측정값이 3개인지 확인한다.
    for (const row of result.rows) { assert.equal(row.allowed, true); assert.equal(row.pixel[3], 255); assert.equal(row.elapsedMs.length, 3); }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); if (server) await new Promise(resolve => server.close(resolve)); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
