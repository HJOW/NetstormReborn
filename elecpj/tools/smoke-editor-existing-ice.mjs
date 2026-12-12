// 기존 편집 맵의 아이스 타워와 현재 받침을 실제 Electron에서 관찰한다. 새 객체는 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-existing-ice.mjs <새 결과 폴더> [맵 이름].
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
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'existing-ice-' + Date.now())), name = process.argv[3] || 'KQ2';
if (fs.existsSync(output) || !/^[A-Za-z0-9_]+$/u.test(name)) throw new Error('새 결과 폴더와 단순한 기존 맵 이름이 필요합니다.');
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
    report.sourceHashAfter = hash(); assert.equal(report.sourceHashAfter, report.sourceHashBefore); assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
