// 실제 Electron 메인 메뉴에서 출력 관문의 꺼짐·시험용 켜짐·복귀를 검증한다.
// 사용: node elecpj/tools/smoke-adaptive-output.mjs <새 결과 폴더>. 실제 창 실행 전 AGENTS.md의 확인/예외 규칙을 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 Electron과 격리 사용자 자료·새 결과 폴더다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'adaptive-output-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 업스케일 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류, 콘솔 오류, 외부 접속, 판정 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: null }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.waitForFunction(() => window.netstorm?._presenter?.output && window.netstorm._surface && window.netstorm._layout.visible);
    // 메인 메뉴의 출력 장치와 표면, 배치를 이용해 페이지 안에서 출력 관문을 검사한다.
    const result = await page.evaluate(() => {
        const app = window.netstorm, presenter = app._presenter, ctx = app._ctx, surface = app._surface, layout = app._layout;
        // 한 동기 호출에서 같은 색 번호 화면을 세 번 표시해 자연 애니메이션과 비교를 섞지 않는다.
        const snapshot = () => { const bytes = ctx.getImageData(0, 0, layout.canvasWidth, layout.canvasHeight).data; let hash = 2166136261; for (const byte of bytes) hash = Math.imul(hash ^ byte, 16777619) >>> 0; return { hash, png: app.canvas.toDataURL('image/png') }; };
        presenter.present(ctx, surface, layout, true); const before = snapshot(), initialState = presenter.output.state, probed = presenter.output.probe(), allowedSize = presenter.output.supportsOutput(1024, 768), fourK = presenter.output.supportsOutput(3840, 2160), oversized = presenter.output.supportsOutput(2147483647, 1), probedImage = snapshot();
        presenter.output.setSelected(true); presenter.present(ctx, surface, layout, true); const enabled = snapshot(), enabledState = presenter.output.state;
        // 한 픽셀만 변경된 프레임에서 끄더라도 이전 확대 결과 전체가 기본 화면으로 돌아와야 한다.
        presenter.output.setSelected(false); presenter.present(ctx, surface, layout, true, { left: 0, top: 0, right: 1, bottom: 1 }); const restored = snapshot(), finalState = presenter.output.state;
        return { before, enabled, restored, initialState, probed, allowedSize, fourK, oversized, probedHash: probedImage.hash, enabledState, finalState, width: layout.canvasWidth, height: layout.canvasHeight, logicalWidth: surface.width, logicalHeight: surface.height };
    });
    // 큰 PNG는 각 파일에만 남기고 원래 색 화면과 끔 복귀의 해시는 별도 기록한다.
    for (const name of ['before', 'enabled', 'restored']) { const data = result[name].png.split(',', 2)[1]; fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(data, 'base64')); delete result[name].png; }
    report.result = result; assert.equal(result.initialState, 'unprobed'); assert.equal(result.probed, true); assert.equal(result.allowedSize, true); assert.equal(result.oversized, false); assert.equal(result.before.hash, result.probedHash); assert.equal(result.enabledState, 'supported'); assert.equal(result.finalState, 'supported'); assert.notEqual(result.before.hash, result.enabled.hash); assert.equal(result.before.hash, result.restored.hash);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
