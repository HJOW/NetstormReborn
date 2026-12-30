// Electron 실제 캠페인 1-1의 검사 전용 아군 AI와 선택적 자연 승리·저장을 확인한다.
// 사용: node elecpj/tools/smoke-ally-campaign.mjs <새 결과 폴더> [short|victory]. 허용된 1-1만 실행한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { RawMissionAiSettings, MISSION_AI_SETTINGS_SIZE } from '../../webpj/www/core/raw-mission-ai-settings.js';
import { AI_SETTINGS_ALLY_MASK_OFFSET } from '../../webpj/www/core/ai-alliance-side.js';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// 기본 AI 설정 바이트는 제품과 같은 초기화기로 만들며 사용자와 적 설정은 바꾸지 않는다.
const settings = new Uint8Array(MISSION_AI_SETTINGS_SIZE);
new RawMissionAiSettings({ stuffRefreshRate: 3, startingSp: 2500 }, { get: () => '' }).initialize(settings);
// elecpj 최상위 폴더 경로다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
// elecpj와 webpj 각각의 패키지 기준 require 함수다.
const require = createRequire(path.join(root, 'package.json')), webRequire = createRequire(path.join(root, '../webpj/package.json'));
// webpj의 Playwright에서 Electron 실행기를 가져오고 옵션 저장소를 불러온다.
const { _electron: electron } = webRequire('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
// 결과 폴더이며 인자가 없으면 시각이 붙은 새 경로를 쓴다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'ally-campaign-' + Date.now()));
// short는 짧은 확인, victory는 자연 승리와 저장까지 확인하는 검사 모드다.
const mode = process.argv[3] || 'short'; if (!['short', 'victory'].includes(mode)) throw new Error('지원하지 않는 검사 모드입니다.');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 격리된 사용자 폴더, 선택적 배포판 경로, 결과 보고서를 준비한다.
const user = path.join(output, 'UserData'), packageDirectory = process.env.NETSTORM_TEST_PACKAGE || '', report = { mode, packageDirectory: packageDirectory || null, errors: [], external: [], result: null }; let application;

// 지정된 배포판 또는 개발 실행을 같은 격리 사용자 경로로 연다.
async function launch() {
    return packageDirectory ? launchPackagedTest(packageDirectory, user) : electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
}

// 현재 대화상자의 실제 버튼 위치를 마우스로 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.options.fixedFrameMs > 0 ? window.netstorm.stepFixedFrames(2) : undefined);
}

try {
    // 첫 안내와 팁, 자동 데모, 소리를 끈 설정을 미리 써서 측정 조건을 고정한다.
    const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await launch();
    // 첫 창을 받아 긴 게임 진행을 견디도록 제한 시간을 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3'); await enterMainMenu(page);
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); });
    report.beforeProgress = store.getItem('netstorm.progress');
    // 실제 미션 Start 생성만 감싸고 원래 Start가 끝난 직후 아군 AI를 연결한다.
    await page.evaluate(({ defaults, allyOffset }) => {
        const app = window.netstorm, prepare = app._prepareCampaignMissionStart;
        app._prepareCampaignMissionStart = function (...args) {
            const start = prepare.apply(this, args), original = start.start;
            start.start = function (...values) {
                const result = original.apply(this, values), current = app._clientGuide?.current();
                if (current?.script.name.toLowerCase() !== 'thewarbegins') throw new Error('아군 AI 검사 미션 범위 오류');
                const session = app._campaignWorld.session(), owner = session.localOwner(), records = session.playerRecords();
                if (owner < 1 || owner > 8 || session.editor() || !this.findLivePriest(owner)) throw new Error('아군 AI 생성 전제 오류');
                const players = new DataView(records.buffer, records.byteOffset, records.byteLength), name = records.subarray(owner * 180 + 12, owner * 180 + 44), nul = name.indexOf(0), length = Math.min(nul < 0 ? name.length : nul, 29);
                // 생성 전후 이름·동맹·자금·기술을 읽어 변경 여부를 확인한다.
                const snapshot = () => ({ money: session.sp(owner), allies: players.getUint32(owner * 180 + 0x54, true), name: Array.from(records.subarray(owner * 180 + 12, owner * 180 + 12 + length)), technology: Array.from({ length: session.core().types.length - 1 }, (_, index) => Boolean(session.findTechnology(owner, index + 1))) });
                const before = snapshot(), existing = session.participation().brain(owner); let token = existing;
                if (!token) {
                    const bytes = new Uint8Array(defaults), view = new DataView(bytes.buffer); bytes.fill(0, 0, 30); bytes.set(name.subarray(0, length), 0); bytes[0x1e] = 0;
                    view.setFloat32(0x224, session.missionAiSettings().stuffRefreshRate, true); view.setUint32(0x22c, Math.max(0, Math.min(0x7fffffff, Math.trunc(before.money))), true); view.setUint32(allyOffset, before.allies, true);
                    token = session.createAi(owner, bytes);
                }
                window.netstormAllyObservation = { owner, token, reused: Boolean(existing), before, after: snapshot(), brain: session.participation().brain(owner) };
                return result;
            };
            return start;
        };
    }, { defaults: Array.from(settings), allyOffset: AI_SETTINGS_ALLY_MASK_OFFSET });
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
    // 비동기 World 준비와 실제 브리핑 표시를 원래 고정 프레임으로 진행한다.
    let briefing = false;
    // 브리핑의 Play Mission 단추가 뜰 때까지 고정 프레임을 진행한다.
    for (let frame = 0; frame < 1200; frame++) {
        // 한 프레임 진행하고 브리핑 단추가 떴는지 확인한다.
        const ready = await page.evaluate(async () => { await window.netstorm.stepFixedFrames(1); return window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission') ?? false; });
        if (ready) { briefing = true; break; }
    }
    assert.equal(briefing, true, '1-1 브리핑 준비'); await clickLabel(page, 'Play Mission');
    // 아군 AI 활성화 때 남긴 관측값을 읽는다.
    const activation = await page.evaluate(() => window.netstormAllyObservation);
    assert.ok(activation?.token); assert.equal(activation.brain, activation.token); assert.deepEqual(activation.after, activation.before);
    if (mode === 'short') {
        // 실제 Kernel과 렌더러의 프레임을 건너뛰지 않고 짧게 진행한다.
        await page.evaluate(() => window.netstorm.stepFixedFrames(300));
    } else {
        // 최종 Canvas 표시만 미루며 실제 게임의 모든 프레임은 그대로 실행한다.
        await page.evaluate(() => { const app = window.netstorm; window.allyOriginalPresent = app._presenter.present; app._presenter.present = () => {}; });
        // 승리 창을 보았는지 나타낸다.
        let victory = false;
        // 승리 창을 관찰할 때까지 100프레임씩 실제 게임을 진행한다.
        for (let frame = 100; frame <= 60000; frame += 100) {
            await page.evaluate(() => window.netstorm.stepFixedFrames(100));
            // 게임 시간과 현재 대화창 단추 라벨을 읽는다.
            const state = await page.evaluate(() => ({ time: window.netstorm._gameClock.gameSeconds(), buttons: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [] }));
            if (frame % 2000 === 0 || state.buttons.includes('Next Mission')) { report.last = { frame, ...state }; fs.writeFileSync(path.join(output, 'progress.json'), JSON.stringify(report.last, null, 2), 'utf8'); console.log(JSON.stringify(report.last)); }
            if (report.errors.length) throw new Error('게임 프레임 오류: ' + report.errors[0]);
            if (state.buttons.includes('Next Mission')) { victory = true; break; }
        }
        await page.evaluate(() => { const app = window.netstorm; app._presenter.present = window.allyOriginalPresent; app._presenter.present(app._ctx, app._surface, app._layout, true); });
        await page.screenshot({ path: path.join(output, 'terminal.png') });
        assert.equal(victory, true, '60000프레임 안에 자연 승리 창이 표시되지 않았습니다.');
        // 승리 직후 native 설정 파일의 진행값을 직접 읽고 사본을 보존한다.
        report.saved = store.getItem('netstorm.progress');
        // 저장된 진행 JSON에서 1-1 완료 키의 값을 대소문자 무시로 찾는다.
        const completed = text => Object.entries(JSON.parse(text ?? '{}').values ?? {}).find(([key]) => key.toLowerCase() === 'donethewarbegins')?.[1];
        assert.notEqual(String(completed(report.beforeProgress)), '1'); assert.equal(String(completed(report.saved)), '1');
        fs.copyFileSync(path.join(user, 'Saves', 'options.cfg'), path.join(output, 'victory-options.cfg'), fs.constants.COPYFILE_EXCL);
        fs.writeFileSync(path.join(output, 'victory.json'), JSON.stringify({ activation, terminal: report.last, saved: report.saved }, null, 2), 'utf8');
        // 실제 프로세스를 닫고 같은 사용자 파일로 다시 시작한다.
        await application.close(); application = null;
        application = await launch();
        // 다시 켠 앱의 첫 창을 받아 저장 유지 여부를 확인할 준비를 한다.
        const reopened = await application.firstWindow(); reopened.setDefaultTimeout(120000);
        reopened.on('pageerror', error => report.errors.push(error.stack ?? error.message)); reopened.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
        reopened.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
        await enterMainMenu(reopened); report.reloaded = new OptionsFileStore(user).getItem('netstorm.progress'); assert.equal(String(completed(report.reloaded)), '1');
        await clickLabel(reopened, 'Campaign'); await clickLabel(reopened, 'Struggle For Freedom');
        report.unlocked = await reopened.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items?.filter(item => item.command?.name === 'MissionBegin').map(item => ({ label: item.label, mission: item.command.argument })) ?? []);
        assert.ok(report.unlocked.some(item => item.mission.toLowerCase() === 'masterofwhirligigs'), '재실행 뒤 1-2 해제');
        await reopened.screenshot({ path: path.join(output, 'unlocked.png') });
    }
    if (mode === 'short') {
        report.result = await page.evaluate(() => ({ activation: window.netstormAllyObservation, gameSeconds: window.netstorm._gameClock.gameSeconds(), mission: window.netstorm._clientGuide.current()?.script.name, buttons: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [] }));
        await page.screenshot({ path: path.join(output, 'campaign.png') }); assert.equal(report.result.mission.toLowerCase(), 'thewarbegins');
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, ok: !report.failure, failure: report.failure, seconds: report.result?.gameSeconds }, null, 2)); }
