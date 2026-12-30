// 사용자 제작 미션을 실제 Electron에서 시작해 대본의 본문 명령(AddRandom·DestroyAt·StartSmoke 등)이 실행되는지 확인한다.
// 사용: node elecpj/tools/smoke-user-mission-commands.mjs <새 결과 폴더> [미션 이름=sw_m17] [고정 프레임 수=6000] [먼저 열 캠페인 안내(예: guidehades.overview)]. (2026-12-25 E3020)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 개발 실행을 새 사용자 폴더로 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json')), { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'mission-commands-' + Date.now())), mission = process.argv[3] || 'sw_m17', frames = Number(process.argv[4] || 6000), guide = process.argv[5] || '';
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
// 격리 사용자 자료 폴더를 만든다.
const user = path.join(output, 'UserData'); fs.mkdirSync(user, { recursive: true });
// 미션 실행 중의 오류, 미구현, 대화창, 표본 등을 모으는 보고서이다.
const report = { mission, frames, errors: [], unimplemented: [], failed: [], external: [], dialogs: [], samples: [], log: [], result: null }; let application, page;

// 현재 열린 대화상자를 실제 좌표로 진행한다. 본문에 닫기 링크(cmd:DoNothing)가 있으면 그것을, 없으면 첫 단추를 누른다. 누를 것이 없으면 false다.
async function pressDialog() {
    const point = await page.evaluate(() => {
        const app = window.netstorm, dialog = app._mainMenu.dialog, button = dialog?.buttons?.[0]; if (!dialog || button?.label === 'Cancel') return null; // 접속 진행 창의 Cancel은 누르지 않는다.
        const rect = app.canvas.getBoundingClientRect(), place = (x, y) => ({ x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight });
        const section = app._gameData.currentTell, tags = (dialog.links?.destinations ?? []).map((value, index) => [String(value).toLowerCase(), index + 1]).filter(([value]) => /^cmd:donothing/u.test(value)).map(([, tag]) => tag);
        if (tags.length) {
            const body = dialog.body; body.ensureLayout(); const bounds = body.bounds();
            // 표시 영역에서 그 링크에 해당하는 첫 점을 찾는다.
            for (let y = bounds.top + 1; y < bounds.bottom; y += 2) for (let x = bounds.left + 1; x < bounds.right; x += 2) if (tags.includes(body.hitTest(x, y)?.tag)) return { label: 'link:DoNothing', section, ...place(x, y) };
        }
        const p = button && app._mainMenu.controlPoint(button.label); return p ? { label: dialog.buttons.map((item) => item.label).join('/'), section, ...place(p.x, p.y) } : null;
    });
    if (!point) return false;
    report.dialogs.push(`${point.section}: ${point.label}`); await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2)); return true;
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { const text = message.text(); report.log.push(text.slice(0, 200)); if (report.log.length > 400) report.log.shift(); if (message.type() === 'error') report.errors.push(text); if (/구현되지 않았습니다/u.test(text)) report.unimplemented.push(text.slice(0, 160)); if (/실행하지 못했습니다/u.test(text)) report.failed.push(text.slice(0, 200)); });
    page.on('request', (request) => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3'); await enterMainMenu(page);
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); });
    // 캠페인 안내는 미션이 쓰는 변수(sw_var1 등)를 정하므로 실제 순서처럼 먼저 연다.
    if (guide) report.guide = await page.evaluate((section) => { const app = window.netstorm; for (const name of ['UCampaign', 'offical6.overview', section]) app._openTell(name); return [app._gameData.currentTell, app._gameData.get('sw_var1'), Boolean(app._mainMenu.dialog), app._gameData.registry.findByName(section.split('.')[0]) ? 'object' : 'none']; }, guide);
    if (guide) await page.screenshot({ path: path.join(output, 'guide.png') });
    await page.evaluate((name) => { window.netstorm._mainMenu.setDialog(null); window.netstorm._runDialogCommand({ name: 'MissionBegin', argument: name }); }, mission);
    // 브리핑이 열릴 때까지 실제 프레임을 진행한다.
    for (let i = 0; i < 1200; i += 1) if (await page.evaluate(async () => { await window.netstorm.stepFixedFrames(1); const label = window.netstorm._mainMenu.dialog?.buttons?.[0]?.label; return Boolean(label && label !== 'Cancel'); })) break;
    await page.screenshot({ path: path.join(output, 'briefing.png') });
    // 실제 AddRandom 부모의 반환(만든 SID, 실패 0)을 종류별로 센다. 효과 객체는 곧 사라져 표본의 객체 수에 남지 않기 때문이다.
    await page.evaluate(() => { window.addRandomResults = []; window.netstorm._campaignWorld?.session().runScriptBody((owner) => {
        const modules = owner.installModules, original = modules.addRandomObjects.bind(modules);
        modules.addRandomObjects = (kind, quantity, label) => { const sid = original(kind, quantity, label); window.addRandomResults.push([window.netstorm._gameData.currentTell, kind, sid, sid ? owner.core.pool.slot(sid)[10] : 0]); return sid; };
    }); });
    // 창이 열리면 첫 단추를 누르고, 그 사이에는 100프레임씩 진행하며 타입별 객체 수를 기록한다.
    for (let done = 0; done < frames; done += 100) {
        // 대화창이 남아 있으면 최대 세 번까지 눌러 닫는다.
        for (let tries = 0; tries < 3 && await pressDialog(); tries += 1);
        await page.evaluate(() => window.netstorm.stepFixedFrames(100));
        if (done % 500 === 0) {
            report.samples.push(await page.evaluate(() => {
                const app = window.netstorm, world = app._campaignWorld; if (!world) return null; const session = world.session(), core = session.core(), counts = {};
                // 객체 풀을 돌며 살아 있는 객체를 타입 이름별로 센다.
                for (let sid = 5; sid < core.pool.capacity; sid += 1) { const raw = core.pool.slot(sid); if (!(raw[11] & 7) && core.types[raw[10]]?.name) { const name = core.types[raw[10]].name.split('\0', 1)[0]; counts[name] = (counts[name] ?? 0) + 1; } }
                return { seconds: app._gameClock.gameSeconds(), tell: app._gameData.currentTell, sp: session.sp(session.localOwner()), counts };
            }));
            await page.screenshot({ path: path.join(output, `frame-${String(done).padStart(5, '0')}.png`) });
        }
    }
    report.addRandom = await page.evaluate(() => window.addRandomResults);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); assert.deepEqual(report.unimplemented, []); report.result = 'ok';
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ ...report, samples: report.samples.length, log: report.log.slice(0, 40) }, null, 2)); }
