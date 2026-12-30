// 실제 Electron의 1280×720 게임 화면을 세 목표 크기로 별도 Canvas에 확대한다.
// 사용: node elecpj/tools/smoke-upscale-sizes.mjs <새 결과 폴더>. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 제품 실행과 저장 설정을 검사 전용 사용자 루트에 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'upscale-sizes-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 확대 크기 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류, 콘솔 오류, 외부 접속, 판정 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: null }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(() => window.netstorm._applyDisplaySize(1280, 720));
    await page.waitForFunction(() => window.netstorm._layout.logicalWidth === 1280 && window.netstorm._layout.logicalHeight === 720 && window.netstorm._surface?.width === 1280 && window.netstorm._surface?.height === 720);
    // 메인 메뉴의 출력 장치와 표면, 배치를 이용해 페이지 안에서 출력 관문을 검사한다.
    const result = await page.evaluate(() => {
        const app = window.netstorm, presenter = app._presenter, output = presenter.output, surface = app._surface, original = output.present.bind(output), calls = [];
        output.present = (...args) => { const handled = original(...args); calls.push(handled); return handled; }; output.setSelected(true);
        const rows = [];
        // 현재 게임 색표·동일 화면을 각 목표의 실제 GPU 텍스처와 출력 Canvas에 그린다.
        for (const [width, height] of [[1920, 1080], [2560, 1440], [3840, 2160]]) {
            const target = document.createElement('canvas'); target.width = width; target.height = height; const context = target.getContext('2d'), start = performance.now();
            presenter.present(context, surface, { canvasWidth: width, canvasHeight: height }, true); const pixel = Array.from(context.getImageData(Math.floor(width / 2), Math.floor(height / 2), 1, 1).data), elapsedMs = performance.now() - start;
            rows.push({ width, height, allowed: output.supportsOutput(width, height), handled: calls.at(-1), state: output.state, pixel, elapsedMs, png: width === 3840 ? target.toDataURL('image/png') : null });
        }
        output.present = original; output.setSelected(false); return { logicalWidth: surface.width, logicalHeight: surface.height, rows };
    });
    // 큰 PNG는 파일로만 남기고 진단 JSON에는 넣지 않는다.
    for (const row of result.rows) { if (row.png) { fs.writeFileSync(path.join(output, 'menu-3840x2160.png'), Buffer.from(row.png.split(',', 2)[1], 'base64')); delete row.png; } else delete row.png; }
    report.result = result; assert.equal(result.logicalWidth, 1280); assert.equal(result.logicalHeight, 720);
    // 목표 크기별 결과가 허용·처리·지원 상태이고 픽셀이 불투명한지 확인한다.
    for (const row of result.rows) { assert.equal(row.allowed, true); assert.equal(row.handled, true); assert.equal(row.state, 'supported'); assert.equal(row.pixel[3], 255); }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
