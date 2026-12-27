// 난이도별 시작 자금·적 채취 목표·동맹 AI 전략을 실제 Electron 창에서 확인한다.
// 사용: node elecpj/tools/smoke-difficulty-start.mjs <새 결과 폴더>. 사용자 폴더 대신 결과 폴더의 user 하위만 쓴다.
// 2026-12-27 E3038 AGENTS.md 11차 변경(쉬움 계열의 플레이어·동맹 지원, 아주 어려움 채취 +2) 확인용으로 추가했다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2]) throw new Error('새 결과 폴더가 필요합니다.');
const output = path.resolve(process.argv[2]), report = { errors: [], external: [], rows: [] };
fs.mkdirSync(output, { recursive: true });

// 한 난이도로 앱을 띄워 캠페인 1-1과 동맹이 있는 스커미시의 시작 값을 읽는다. 스커미시의 2번은 동맹, 3번은 적이다.
async function run(level) {
    const user = path.join(output, `user-${level}`), store = new OptionsFileStore(user);
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, difficulty: level,
        difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1, skirmishAiCount: 2, skirmishAi2Diff: 2, skirmishAi2Ally: 1, skirmishAi3Diff: 2, skirmishAi3Ally: 0 } }));
    const application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    try {
        const page = await application.firstWindow(); page.setDefaultTimeout(120000);
        page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
        page.on('request', (request) => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
        await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3'); await enterMainMenu(page);
        const row = { level };
        // 같은 창에서 캠페인을 먼저, 다시 띄우지 않고 스커미시를 이어서 시작한다.
        for (const kind of ['campaign', 'skirmish']) {
            await page.evaluate((name) => name === 'campaign' ? window.netstorm._beginCampaignFromDialog('TheWarBegins') : window.netstorm._startSkirmish(window.netstorm._loadSkirmishSettings()), kind);
            // 월드와 로그인이 준비되고 미션 Start가 돌 때까지 원래 고정 프레임을 진행한다.
            for (let frame = 0; frame < 1500; frame += 5) {
                if (await page.evaluate(async () => { await window.netstorm.stepFixedFrames(5); return Boolean(window.netstorm._clientGuide?.current()?.runtime.gate.started) && Boolean(window.netstorm._mainMenu.dialog); })) break;
            }
            row[kind] = await page.evaluate(() => {
                const app = window.netstorm, session = app._campaignWorld.session(), ai = {};
                // 살아 있는 AI마다 지금 자금·대본 시작 자금·채취 목표·전략 이름을 읽는다.
                for (let owner = 1; owner < 9; owner += 1) {
                    const token = session.participation().brain(owner); if (!token) continue;
                    const raw = session.aiMemory().bytes(token), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
                    ai[owner] = { start: view.getInt32(0x22c, true), collectors: view.getInt32(0x234, true), policy: session.aiImprovedObservation(owner).split('\t')[0] };
                }
                return { mission: app._clientGuide.current().script.name, sp: session.sp(1), ai };
            });
            await page.screenshot({ path: path.join(output, `${kind}-${level}.png`) });
            if (kind === 'campaign') await page.evaluate(async () => { window.netstorm._leaveCampaignMission(); await window.netstorm.stepFixedFrames(20); });
        }
        report.rows.push(row); console.log(JSON.stringify(row));
    } finally { await application.close(); }
}

try {
    // 저장 번호 1 쉬움·2 보통·3 어려움·4 아주 쉬움·5 아주 어려움이다.
    for (const level of [2, 1, 4, 3, 5]) await run(level);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; console.error(report.failure); }
fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
