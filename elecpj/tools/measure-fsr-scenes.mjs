// 캠페인 1-1의 대기·전투 장면을 검사 전용 아군 AI로 만들고 FSR 4K 연속 프레임의 표시 간격·GPU 완료 시간을 잰다(8차 EL-6-02·04, 2026-12-17 E2760).
// 사용: node elecpj/tools/measure-fsr-scenes.mjs <새 결과 폴더>. 장면 원본 PNG를 저장하며 C++ 대조는 compare-fsr-scenes.mjs가 한다.
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다. 아군 AI는 허용된 1-1에만 쓴다.
/* global window, requestAnimationFrame, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { RawMissionAiSettings, MISSION_AI_SETTINGS_SIZE } from '../../webpj/www/core/raw-mission-ai-settings.js';
import { AI_SETTINGS_ALLY_MASK_OFFSET } from '../../webpj/www/core/ai-alliance-side.js';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 아군 AI 설정은 smoke-ally-campaign.mjs와 같은 제품 초기화기로 만든다.
const settings = new Uint8Array(MISSION_AI_SETTINGS_SIZE);
new RawMissionAiSettings({ stuffRefreshRate: 3, startingSp: 2500 }, { get: () => '' }).initialize(settings);
// 이 도구의 상위 폴더(elecpj)와 그 패키지 기준의 require 함수를 준비한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
// webpj의 Playwright에서 Electron 실행기를, elecpj에서 옵션 파일 저장소를 불러온다.
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
// 측정 결과 폴더와 그 안의 격리된 사용자 데이터 폴더 경로다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'fsr-scenes-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 오류, 외부 접속, 장면, 성능 측정값을 모으는 보고서와 실행한 Electron 앱 참조다.
const report = { errors: [], external: [], scenes: [], performance: [] }; let application;

// 현재 대화상자의 실제 버튼 위치를 마우스로 누르고 고정 프레임을 조금 진행한다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
}

// 게임 메뉴의 실제 행과 하위 메뉴를 마우스로 누른다.
async function clickRow(page, token, row) {
    assert.ok(row >= 0, '게임 메뉴 행');
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    await page.evaluate(() => window.netstorm.stepFixedFrames(4));
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// 표시기에 들어오는 논리 화면을 다음 프레임에서 PNG로 보관한다.
async function captureScene(page, name) {
    const url = await page.evaluate(async () => {
        const output = window.netstorm._presenter.output; window.capturedScene = null;
        if (!window.sceneHooked) { const original = output.present.bind(output); output.present = (context, source, layout) => { if (window.captureRequest) { window.captureRequest = false; window.capturedScene = source.toDataURL('image/png'); } return original(context, source, layout); }; window.sceneHooked = true; }
        window.captureRequest = true; window.netstorm._displayDirty = true; await window.netstorm.stepFixedFrames(1); return window.capturedScene;
    });
    assert.ok(url, '표시기 원본 캡처');
    fs.writeFileSync(path.join(output, name + '.png'), Buffer.from(url.slice(url.indexOf(',') + 1), 'base64'));
    const state = await page.evaluate(() => ({ time: window.netstorm._gameClock.gameSeconds(), logical: [window.netstorm._layout.logicalWidth, window.netstorm._layout.logicalHeight] }));
    report.scenes.push({ name, ...state });
}

// rAF마다 게임 한 프레임을 진행·표시하고 2D 화면 1픽셀 읽기로 GPU 완료까지 기다려 시간을 모은다.
async function measure(page, label) {
    const row = await page.evaluate(async () => {
        const app = window.netstorm, context = app.canvas.getContext('2d'), frames = [], work = []; let previous = 0;
        // 연속 300프레임을 한 프레임씩 그리며 작업 시간과 표시 간격을 모은다.
        for (let index = 0; index < 300; index++) {
            await new Promise(resolve => requestAnimationFrame(async now => {
                const start = performance.now(); await app.stepFixedFrames(1); context.getImageData(0, 0, 1, 1);
                work.push(performance.now() - start); if (previous) frames.push(now - previous); previous = now; resolve();
            }));
        }
        const summary = values => { const sorted = [...values].sort((a, b) => a - b), at = q => sorted[Math.min(sorted.length - 1, Math.floor(q * sorted.length))]; return { count: values.length, mean: values.reduce((sum, value) => sum + value, 0) / values.length, p50: at(0.5), p95: at(0.95), p99: at(0.99), max: sorted.at(-1) }; };
        const renderer = document.createElement('canvas').getContext('webgl2'), info = renderer?.getExtension('WEBGL_debug_renderer_info');
        return { interval: summary(frames), stepAndGpu: summary(work), adapter: info ? renderer.getParameter(info.UNMASKED_RENDERER_WEBGL) : null, canvas: [app._layout.canvasWidth, app._layout.canvasHeight], selected: app._presenter.output.selected, state: app._presenter.output.state, gameSeconds: app._gameClock.gameSeconds() };
    });
    report.performance.push({ label, ...row }); console.log(label, JSON.stringify(row.interval), JSON.stringify(row.stepAndGpu));
}

try {
    // 첫 안내와 팁, 자동 데모, 소리를 끈 설정을 미리 써서 측정 조건을 고정한다.
    const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 긴 측정을 견디도록 기본 제한 시간을 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(180000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=16:9'); await enterMainMenu(page);
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); });
    // 실제 미션 Start가 끝난 직후 아군 AI를 붙인다(이름·동맹·자금·기술은 바꾸지 않는다).
    await page.evaluate(({ defaults, allyOffset }) => {
        const app = window.netstorm, prepare = app._prepareCampaignMissionStart;
        app._prepareCampaignMissionStart = function (...args) {
            const start = prepare.apply(this, args), original = start.start;
            start.start = function (...values) {
                const result = original.apply(this, values), current = app._clientGuide?.current();
                if (current?.script.name.toLowerCase() !== 'thewarbegins') throw new Error('아군 AI 검사 미션 범위 오류');
                const session = app._campaignWorld.session(), owner = session.localOwner(), records = session.playerRecords();
                const players = new DataView(records.buffer, records.byteOffset, records.byteLength), name = records.subarray(owner * 180 + 12, owner * 180 + 44), nul = name.indexOf(0), length = Math.min(nul < 0 ? name.length : nul, 29);
                if (!session.participation().brain(owner)) {
                    const bytes = new Uint8Array(defaults), view = new DataView(bytes.buffer); bytes.fill(0, 0, 30); bytes.set(name.subarray(0, length), 0); bytes[0x1e] = 0;
                    view.setFloat32(0x224, session.missionAiSettings().stuffRefreshRate, true); view.setUint32(0x22c, Math.max(0, Math.min(0x7fffffff, Math.trunc(session.sp(owner)))), true); view.setUint32(allyOffset, players.getUint32(owner * 180 + 0x54, true), true);
                    session.createAi(owner, bytes);
                }
                window.allyActivated = true; return result;
            };
            return start;
        };
    }, { defaults: Array.from(settings), allyOffset: AI_SETTINGS_ALLY_MASK_OFFSET });
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
    // 브리핑이 뜰 때까지 원래 고정 프레임으로 진행한다.
    let briefing = false;
    // Play Mission 단추가 있는 브리핑 창이 뜰 때까지 고정 프레임을 최대 1200번 진행한다.
    for (let frame = 0; frame < 1200 && !briefing; frame++) briefing = await page.evaluate(async () => { await window.netstorm.stepFixedFrames(1); return window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission') ?? false; });
    assert.equal(briefing, true, '1-1 브리핑 준비'); await clickLabel(page, 'Play Mission');
    assert.equal(await page.evaluate(() => window.allyActivated), true);
    await page.evaluate(() => window.netstorm.stepFixedFrames(300)); await captureScene(page, 'scene-start');
    // 전투가 벌어질 때까지 표시를 미루고 고정 프레임만 진행하며 중간 장면을 남긴다.
    for (const target of [4000, 8000, 12000]) {
        await page.evaluate(async count => { const app = window.netstorm, original = app._presenter.present; app._presenter.present = () => {}; try { await app.stepFixedFrames(count); } finally { app._presenter.present = original; app._presenter.present(app._ctx, app._surface, app._layout, true); } }, 4000);
        await captureScene(page, 'scene-' + target);
    }
    // 게임 Options → Resolution에서 3840×2160(FSR)을 고른 뒤 전투 장면의 연속 프레임을 잰다.
    await measure(page, 'base-1280x720');
    await page.locator('[data-netstorm="game-menu-button"]').click(); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    // 게임 메뉴 막대를 식별하는 토큰을 얻고 Options에 해당하는 줄을 눌러 하위 메뉴를 연다.
    const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), options = await clickRow(page, bar, 2);
    // 옵션 메뉴에서 번역된 Resolution 항목의 줄 번호를 찾는다.
    const resolution = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(window.netstorm._resources.translate('Resolution')), options);
    // 해상도 목록을 열고 3840 by 2160 항목의 줄 번호를 찾는다.
    const list = await clickRow(page, options, resolution), row = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(window.netstorm._resources.translate('3840 by 2160')), list);
    await clickRow(page, list, row);
    await page.waitForFunction(() => window.netstormHost.display.read().width === 3840 && window.netstorm._presenter.output.selected);
    await measure(page, 'fsr-3840x2160');
    await captureScene(page, 'scene-4k-source');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ scenes: report.scenes, errors: report.errors, failure: report.failure ?? null }, null, 2)); }
