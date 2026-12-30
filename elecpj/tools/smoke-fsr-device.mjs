// 실제 Electron 창에서 독립 FSR Canvas 장치와 C++ 기준 픽셀을 대조한다.
// 사용: node elecpj/tools/smoke-fsr-device.mjs <새 결과 폴더>.
/* global document */
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 앱의 저장 상태를 새 결과 폴더에 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json')), webRequire = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = webRequire('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'fsr-device-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 격리된 사용자 폴더, 결과 보고서, 앱·서버 핸들을 준비한다.
const user = path.join(output, 'UserData'), report = { errors: [], external: [], results: {} }; let application, server;
try {
    // 로컬 시험 전용 서버는 두 모듈과 빈 화면만 제공한다.
    const sources = new Map(['/fsr-upscaler.js', '/fsr-headers.generated.js'].map(name => [name, fs.readFileSync(path.join(root, 'src', 'platform', name.slice(1)))]));
    server = http.createServer((request, response) => { const source = sources.get(request.url); if (source) { response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' }); response.end(source); } else { response.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }); response.end('<!doctype html><title>FSR 검사</title>'); } });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창 페이지를 얻어 페이지 오류를 보고서에 모은다.
    const game = await application.firstWindow(); game.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    game.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); }); await enterMainMenu(game);
    // 실제 앱과 같은 Electron의 별도 격리 렌더러에서 로컬 시험 모듈을 불러온다.
    const pending = application.waitForEvent('window');
    await application.evaluate(({ BrowserWindow }, url) => { const window = new BrowserWindow({ show: false, webPreferences: { sandbox: true, contextIsolation: true, nodeIntegration: false } }); window.loadURL(url); }, `http://127.0.0.1:${server.address().port}/`);
    // 숨김 창의 페이지를 받아 로딩을 기다리고 오류를 보고서에 모은다.
    const page = await pending; await page.waitForLoadState('load'); page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    // 새 창에서 FSR 확대기를 실행해 결과 픽셀을 가져온다.
    const images = await page.evaluate(async () => {
        const { createFsrUpscaler } = await import('/fsr-upscaler.js');
        const device = createFsrUpscaler(document); if (!device) throw new Error('Electron WebGL2 미지원');
        const source = document.createElement('canvas'); source.width = 8; source.height = 6;
        const context = source.getContext('2d'), pixels = context.createImageData(8, 6), result = {};
        // C++ 기준 생성기의 네 화면을 하나의 장치로 순차 처리한다.
        for (const name of ['flat', 'quadrants', 'gradient', 'diagonal']) {
            // 위쪽 행부터 합성 입력을 작성한다.
            for (let y = 0; y < 6; y++) for (let x = 0; x < 8; x++) {
                let rgb;
                if (name === 'flat') rgb = [127, 31, 191];
                else if (name === 'quadrants') rgb = [x < 4 ? 240 : 10, y < 3 ? 220 : 20, (x < 4) === (y < 3) ? 35 : 230];
                else if (name === 'gradient') rgb = [(x * 31 + y * 11) & 255, (x * 7 + y * 43) & 255, (x * 23 + y * 17) & 255];
                else rgb = x >= y + 1 ? [245, 100, 25] : [15, 180, 210];
                pixels.data.set([...rgb, 255], (y * 8 + x) * 4);
            }
            context.putImageData(pixels, 0, 0); const outputCanvas = device.render(source, 48, 36);
            const preview = document.createElement('canvas'); preview.width = 48; preview.height = 36; const draw = preview.getContext('2d');
            draw.drawImage(outputCanvas, 0, 0); result[name] = Array.from(draw.getImageData(0, 0, 48, 36).data);
        }
        device.dispose(); return result;
    });
    // 기준과 모든 바이트를 비교하고 원본 출력도 별도 폴더에 기록한다.
    for (const [name, values] of Object.entries(images)) {
        // WebGL2 결과 바이트와 CPP 기준 픽셀 파일의 바이트이다.
        const actual = Buffer.from(values), expected = fs.readFileSync(path.join(root, 'tests', 'fixtures', 'fsr-cpp-2111', name + '.rgba'));
        if (actual.length !== expected.length) throw new Error('픽셀 수 불일치: ' + name);
        // 채널 오차의 합과 최댓값을 누적한다.
        let sum = 0, max = 0;
        // 각 채널의 최대·평균 오차를 계산한다.
        for (let i = 0; i < actual.length; i++) { const difference = Math.abs(actual[i] - expected[i]); sum += difference; max = Math.max(max, difference); }
        report.results[name] = { meanAbsoluteError: sum / actual.length, maxAbsoluteError: max }; fs.writeFileSync(path.join(output, name + '.rgba'), actual);
        if (max > 8 || sum / actual.length > 0.5) process.exitCode = 1;
    }
    if (report.errors.length || report.external.length) process.exitCode = 1;
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); if (server) await new Promise(resolve => server.close(resolve)); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
