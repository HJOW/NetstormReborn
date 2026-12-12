// 기존 편집 맵의 사제와 건물 건설 메뉴를 관찰한다. 유닛·다리는 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-building.mjs <기존 격리 맵.fort> <새 결과 폴더>.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 주어진 맵을 새 사용자 폴더에 복사하고 원본과 다른 게임 파일은 바꾸지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2] || !process.argv[3]) throw new Error('기존 맵과 새 결과 폴더가 필요합니다.');
const source = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]), user = path.join(output, 'UserData');
if (!fs.existsSync(source) || fs.existsSync(output)) throw new Error('기존 맵 또는 새 결과 폴더가 올바르지 않습니다.');
fs.mkdirSync(path.join(user, 'CustomMaps', 'd'), { recursive: true });
fs.copyFileSync(source, path.join(user, 'CustomMaps', 'd', 'EditorBuilding.fort'), fs.constants.COPYFILE_EXCL);
const language = source.replace(/\.fort$/iu, '.english'); if (fs.existsSync(language)) fs.copyFileSync(language, path.join(user, 'CustomMaps', 'd', 'EditorBuilding.english'), fs.constants.COPYFILE_EXCL);
const report = { errors: [], external: [], stages: [] }; let application, page;
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'EditorBuilding' }));
    await page.waitForFunction(() => { const app = window.netstorm; return app._campaignDisplayActive() && app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; });
    const priest = await page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().find(({ object }) => object.owner === 1 && types[object.type - 70]?.assetName === 'priest') ?? null; });
    assert.ok(priest, '기존 맵의 아군 사제');
    // 현재 사제 위치를 카메라에 담으며 객체를 생성하거나 옮기지 않는다.
    await page.evaluate(sid => { const app = window.netstorm, session = app._campaignWorld.session(), raw = session.core().pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); app._clientGameplay.camera().requestCenter(view.getFloat32(14, true), view.getFloat32(18, true), app._layout.logicalWidth, app._layout.logicalHeight, app._clientGameplay.mapRevision()); session.commitRequestedCamera(app._layout.logicalWidth, app._layout.logicalHeight); app._campaignWorld.cameraApplied(); }, priest.sid);
    await page.waitForTimeout(1500);
    const point = await page.evaluate(sid => { const app = window.netstorm, world = app._campaignWorld, bounds = world.mapView(), rect = app.canvas.getBoundingClientRect(); let best = null, margin = -1;
        // 현재 지도에서 원래 Pick이 같은 사제를 반환하는 안전한 화면점만 찾는다.
        for (let y = bounds.top; y < bounds.bottom; y += 4) for (let x = bounds.left; x < bounds.right; x += 4) { const distance = Math.min(x - bounds.left, bounds.right - x, y - bounds.top, bounds.bottom - y); if (distance > margin && world.pick(x, y, 0) === sid) { margin = distance; best = { x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; } }
        return best;
    }, priest.sid);
    assert.ok(point, '사제 화면점'); report.priest = { sid: priest.sid, point, object: priest.object };
    await page.screenshot({ path: path.join(output, 'before-click.png') }); await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
    await page.waitForFunction(() => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some(token => token && root.node(token)?.command === 26 && !(root.node(token).flags & 0x10000)); }, null, { timeout: 10000 });
    report.stages.push(await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
        // 현재 사제 팝업의 표시 글자와 명령만 읽는다.
        for (let token = root.root().child; token; token = root.node(token).next) { const node = root.node(token); if (node.command !== 26 || (node.flags & 0x10000)) continue; return { object: node.object, items: node.items.slice(0, node.itemCount).map(item => { let styled = ''; for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } return { command: item.command, flags: item.flags, label: String.fromCharCode(...item.label).split('\0')[0], styled }; }) }; }
        return null;
    }));
    await page.screenshot({ path: path.join(output, 'priest-menu.png') }); assert.equal(report.stages[0]?.object, priest.sid);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, stages: report.stages, failure: report.failure }, null, 2)); }
