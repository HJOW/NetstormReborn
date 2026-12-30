// 격리된 Electron 캠페인 1-1에서 Ctrl+F7과 실제 기록 읽기·송신을 확인한다.
// 사용: node elecpj/tools/smoke-build-replay.mjs 새결과폴더. AGENTS 창 실행 규칙을 먼저 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 Electron과 Playwright 및 테스트 전용 사용자 루트다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
const { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'build-replay-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 사용자 데이터 폴더와 건설 기록 파일 폴더 경로다.
const user = path.join(output, 'UserData'), directory = path.join(user, 'Captures', 'BuildRecords', 'd');
fs.mkdirSync(directory, { recursive: true });
fs.writeFileSync(path.join(directory, '0.rec'), 'sunCannon (10.5, 10.5) canon=0 rotation=0 delta=0\r\n');
// 오류, 외부 접속, 결과를 모으는 보고서와 앱·페이지 참조다.
const report = { errors: [], external: [], result: null }; let application, page;

// 현재 안내 창의 실제 버튼을 화면 좌표로 클릭한다.
async function clickLabel(label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
}

try {
    // 첫 안내와 팁, 자동 데모, 소리를 끈 설정을 미리 써서 측정 조건을 고정한다.
    const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3'); await enterMainMenu(page);
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); window.netstorm._beginCampaignFromDialog('TheWarBegins'); });
    // 브리핑 창까지 도달했는지 나타낸다.
    let briefing = false;
    // 같은 고정 프레임을 계속 실행해 자연 브리핑을 기다린다.
    for (let frame = 0; frame < 1200; frame += 1) {
        briefing = await page.evaluate(async () => { await window.netstorm.stepFixedFrames(1); return window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission') ?? false; });
        if (briefing) break;
    }
    assert.equal(briefing, true); await clickLabel('Play Mission'); await page.evaluate(() => window.netstorm.stepFixedFrames(10));
    // 원본 개발자 키의 보조 특수 관문만 켜고 같은 Session 송신 결과를 복사해 관찰한다.
    report.before = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), send = session.sendLocalPacket;
        app._clientGameplay.writeDebugWord(0x55a484, 1); window.replayPackets = [];
        session.sendLocalPacket = function (target, packet) { if (packet[1] === 0x3e) window.replayPackets.push({ target, bytes: [...packet] }); return send.call(this, target, packet); };
        return { mission: app._clientGuide.current().script.name, owner: app._clientGameplay.player.battleOwner, type: app._clientGameplay.gameAux().buildReplayProcessType, cannonType: app._surfaceStorage.types.findIndex(type => String(type.name).toLowerCase() === 'suncannon'), server: app._surfaceStorage.pool.isServer, playing: app._clientTrace.buildReplay.playing };
    });
    await page.keyboard.down('Control'); await page.keyboard.press('F7'); await page.keyboard.up('Control');
    await page.evaluate(() => window.netstorm.stepFixedFrames(4));
    report.result = await page.evaluate(() => ({ playing: window.netstorm._clientTrace.buildReplay.playing, packets: window.replayPackets, dialog: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [] }));
    await page.screenshot({ path: path.join(output, 'scene.png') });
    assert.equal(report.before.mission.toLowerCase(), 'thewarbegins'); assert.equal(report.before.type, 49); assert.equal(report.before.playing, 0);
    assert.equal(report.result.playing, 0); assert.equal(report.result.packets.length, 1); assert.equal(report.result.packets[0].target, 9);
    // 재생으로 보낸 첫 패킷 바이트를 DataView로 읽을 준비를 한다.
    const packet = Uint8Array.from(report.result.packets[0].bytes), view = new DataView(packet.buffer);
    assert.deepEqual([...packet.subarray(0, 5)], [1, 0x3e, 25, 0, report.before.cannonType]);
    assert.equal(view.getFloat32(5, true), 10.5); assert.equal(view.getFloat32(9, true), 10.5);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) {
    report.failure = error.stack || String(error); process.exitCode = 1;
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ output, result: report.result, failure: report.failure, errors: report.errors }));
}
