// 기존 편집 맵의 아이스 타워·받침과 선택적인 실제 삭제를 관찰한다. 새 객체는 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-existing-ice.mjs <새 결과 폴더> [맵 이름] [--delete].
/* global window */
import assert from 'node:assert/strict';
import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 제품 창과 사용자 자료는 새 폴더에 격리하고 원본 fort는 해시만 확인한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'existing-ice-' + Date.now())), name = process.argv[3] || 'KQ2', deleting = process.argv[4] === '--delete';
if (fs.existsSync(output) || !/^[A-Za-z0-9_]+$/u.test(name) || (process.argv[4] && !deleting)) throw new Error('새 결과 폴더와 단순한 기존 맵 이름이 필요합니다.');
fs.mkdirSync(output, { recursive: true }); const user = path.join(output, 'UserData'), original = path.join(root, '..', 'originals', 'd', name + '.fort');
const hash = () => crypto.createHash('sha256').update(fs.readFileSync(original)).digest('hex');
const report = { name, sourceHashBefore: hash(), errors: [], external: [], towers: [] }; let application, page;
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(90000); page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(value => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: value }), name);
    await page.waitForFunction(value => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientFort.current().toLowerCase() === value.toLowerCase() && app._clientLocal.state().phase[0] === 4; }, name);
    report.towers = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), core = session.core(), rows = [];
        // 저장 지도에서 자연 로딩된 타워와 같은 위치의 현재 표면만 읽는다.
        for (const { sid, object } of session.world().objects()) {
            if (![147, 150].includes(object.type)) continue;
            const raw = core.pool.physical(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), x = view.getFloat32(14, true), y = view.getFloat32(18, true), surface = core.hash.cell(0, Math.trunc(x), Math.trunc(y));
            rows.push({ sid, type: object.type, owner: object.owner, x, y, surface, surfaceType: surface ? core.pool.physical(surface)[10] : null });
        }
        return rows;
    });
    assert.ok(report.towers.length, '실제 로딩된 아이스 타워가 없습니다.'); await page.screenshot({ path: path.join(output, 'loaded.png') });
    if (deleting) {
        const target = report.towers.find(row => row.type === 147 && row.surfaceType === 157); assert.ok(target, '기존 NoIsland 위 완성 타워가 없습니다.');
        // 실제 후처리 호출의 인자만 기록하고 원래 메서드를 그대로 실행한다.
        await page.evaluate(() => {
            const app = window.netstorm, ice = app._surfaceStorage.iceTower, previous = ice.postDestroy;
            window.__iceDeletionTrace = []; ice.postDestroy = function (object, flags) { window.__iceDeletionTrace.push({ sid: object, flags }); return previous.call(this, object, flags); };
            const world = app._campaignWorld.session().world(), destroy = world.destroy;
            world.destroy = function (object, flags) { window.__iceDeletionTrace.push({ stage: 'world.destroy', sid: object, flags }); return destroy.call(this, object, flags); };
        });
        // 시작 화면의 가장자리 클릭이 지도 스크롤을 계속 유발하지 않게 포인터를 지도 안쪽에 둔다.
        const center = await page.evaluate(() => { const app = window.netstorm, bounds = app._campaignWorld.mapView(), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight }; });
        await page.mouse.move(center.x, center.y);
        // 원래 방향키 입력으로 기존 타워가 지도 화면 안에 들어올 때까지 카메라를 이동한다.
        report.cameraSamples = [];
        for (let step = 0; step < 600; step++) {
            const camera = await page.evaluate(sid => { const app = window.netstorm, raw = app._campaignWorld.session().core().pool.physical(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), camera = app._clientGameplay.camera().rendererView().pixels, x = view.getFloat32(14, true), y = view.getFloat32(18, true); return { camera, target: [x, y], projected: [Math.trunc(x * 16 + 0.5) - camera.x, Math.trunc(y * 11 + 0.5) - camera.y], view: app._campaignWorld.mapView(), frame: app._gameClock.time().number }; }, target.sid);
            report.camera = camera; if (step % 50 === 0) report.cameraSamples.push({ step, ...camera }); const [x, y] = camera.projected, bounds = camera.view;
            const key = x < bounds.left + 100 ? 'ArrowLeft' : x > bounds.right - 100 ? 'ArrowRight' : y < bounds.top + 120 ? 'ArrowUp' : y > bounds.bottom - 100 ? 'ArrowDown' : null;
            if (!key) break; await page.keyboard.press(key); await page.waitForFunction(first => window.netstorm._gameClock.time().number > first, camera.frame);
        }
        const point = await page.evaluate(sid => {
            const app = window.netstorm, world = app._campaignWorld, bounds = world.mapView(), rect = app.canvas.getBoundingClientRect(), raw = world.session().core().pool.physical(sid), position = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), camera = app._clientGameplay.camera().snapshot().pixels, px = Math.trunc(position.getFloat32(14, true) * 16 + 0.5) - camera.x, py = Math.trunc(position.getFloat32(18, true) * 11 + 0.5) - camera.y; let best = null, margin = -1;
            // 일반 선택과 Ctrl 강제 선택에서 실제 Pick이 타워를 가리키는 화면점만 사용한다.
            for (const force of [0, 1]) {
                for (let y = Math.max(bounds.top, py - 180); y < Math.min(bounds.bottom, py + 100); y += 3) for (let x = Math.max(bounds.left, px - 120); x < Math.min(bounds.right, px + 120); x += 3) {
                    const distance = Math.min(x - bounds.left, bounds.right - x, y - bounds.top, bounds.bottom - y);
                    if (distance > margin && world.pick(x, y, force) === sid) { margin = distance; best = { force, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; }
                }
                if (best) break;
            }
            return best;
        }, target.sid);
        report.point = point; assert.ok(point, '기존 아이스 타워의 화면점'); await page.screenshot({ path: path.join(output, 'before-delete.png') });
        if (point.force) await page.keyboard.down('Control'); await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); if (point.force) await page.keyboard.up('Control');
        await page.waitForFunction(sid => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some(token => token && root.node(token)?.command === 26 && root.node(token)?.object === sid && !(root.node(token).flags & 0x10000)); }, target.sid);
        const popup = await page.evaluate(sid => {
            const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
            const token = Array.from(root.createState().entries).find(value => value && root.node(value)?.command === 26 && root.node(value)?.object === sid && !(root.node(value).flags & 0x10000));
            const node = root.node(token), items = node.items.slice(0, node.itemCount).map(item => { let label = ''; for (let head = item.styled; head;) { const fragment = fragments.get(head); label += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } return { label, command: item.command }; });
            return { token, items };
        }, target.sid);
        report.popup = popup; await page.screenshot({ path: path.join(output, 'tower-menu.png') });
        const row = popup.items.findIndex(item => item.label.trim() === 'Destroy'); assert.ok(row >= 0, '타워의 실제 Destroy 메뉴');
        const menuPoint = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + 20) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[row] + node.heights[row] / 2) * rect.height / app._layout.logicalHeight }; }, { token: popup.token, row });
        await page.mouse.click(menuPoint.x, menuPoint.y, { delay: 60 });
        await page.waitForFunction(sid => !window.netstorm._campaignWorld.session().world().objects().some(value => value.sid === sid), target.sid, { timeout: 20000 });
        report.after = await page.evaluate(({ x, y }) => { const session = window.netstorm._campaignWorld.session(), core = session.core(), surface = core.hash.cell(0, Math.trunc(x), Math.trunc(y)); return { surface, surfaceType: surface ? core.pool.physical(surface)[10] : null, trace: window.__iceDeletionTrace }; }, target);
        await page.screenshot({ path: path.join(output, 'after-delete.png') });
    }
    report.sourceHashAfter = hash(); assert.equal(report.sourceHashAfter, report.sourceHashBefore); assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
