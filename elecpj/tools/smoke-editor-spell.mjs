// 기존 편집 맵에서 회복 주문과 저장 재열기를 관찰한다. 유닛·다리는 선택하거나 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-spell.mjs <기존 맵.fort> <새 결과 폴더>.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 격리 맵과 사용자 설정을 새 폴더에 준비한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2] || !process.argv[3]) throw new Error('기존 맵과 새 결과 폴더가 필요합니다.');
// 기존 맵, 결과 폴더, 사용자 데이터 폴더 경로다.
const source = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]), user = path.join(output, 'UserData');
if (!fs.existsSync(source) || fs.existsSync(output)) throw new Error('기존 맵 또는 새 결과 폴더가 올바르지 않습니다.');
fs.mkdirSync(path.join(user, 'CustomMaps', 'd'), { recursive: true });
fs.copyFileSync(source, path.join(user, 'CustomMaps', 'd', 'EditorSpell.fort'), fs.constants.COPYFILE_EXCL);
// 원본 Fort 옆의 english 파일이 있으면 같은 이름으로 함께 복사한다.
const language = source.replace(/\.fort$/iu, '.english'); if (fs.existsSync(language)) fs.copyFileSync(language, path.join(user, 'CustomMaps', 'd', 'EditorSpell.english'), fs.constants.COPYFILE_EXCL);
// 오류와 외부 접속을 모으는 보고서와 앱·페이지 참조다.
const report = { errors: [], external: [] }; let application, page;

// 현재 메인 메뉴의 실제 단추를 누른다.
async function clickLabel(label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 실제 게임 메뉴 행과 하위 메뉴를 포인터로 누른다.
async function clickMenuRow(token, row) {
    assert.ok(row >= 0, '게임 메뉴 행');
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'EditorSpell' }));
    await page.waitForFunction(() => { const app = window.netstorm; return app._campaignDisplayActive() && app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; });
    // 생산 패널에서 회복 주문 TYPE 116만 식별하며 다른 항목은 누르지 않는다.
    const point = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node(), grid = root.node(panel.teleport), pool = app._campaignWorld.session().core().pool, rect = app.canvas.getBoundingClientRect();
        // 생산 격자의 자식 토큰을 따라가며 회복 주문(TYPE 116) 항목의 화면 중심을 찾는다.
        for (let token = grid.child; token; token = root.node(token).next) { const node = root.node(token), raw = pool.physical(node.content), type = raw[18] | (raw[19] << 8); if (type !== 116) continue; const bounds = root.collection().bounds(token); return { token, type, x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight }; }
        return null;
    });
    assert.equal(point?.type, 116, '회복 주문 전용 생산 항목'); report.point = point; await page.mouse.click(point.x, point.y, { delay: 60 });
    await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview !== 0, null, { timeout: 10000 });
    report.preview = await page.evaluate(() => { const app = window.netstorm, drop = app._campaignWorld.session().cursorDropSettings(); return { type: drop.type, asset: app._gameAssets.types()[drop.type - 70]?.assetName, preview: drop.preview, legal: drop.legal }; });
    assert.equal(report.preview.asset, 'bombHeal', '회복 주문 미리보기'); await page.screenshot({ path: path.join(output, 'spell-preview.png') });
    // 건물을 놓을 수 있는 화면 위치를 담을 변수다.
    let destination = null;
    // 회복 주문 TYPE만 유지하며 빈 섬에 대한 원래 포인터 판정을 사용한다.
    for (const [x, y] of [[350, 500], [400, 520], [320, 450], [450, 520], [500, 550]]) {
        // 커서를 옮기기 전의 게임 프레임 번호다.
        const frame = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.mouse.move(x, y);
        await page.waitForFunction(first => window.netstorm._gameClock.time().number >= first + 3, frame);
        // 현재 커서 위치의 간헐천 배치 판정을 읽는다.
        const drop = await page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { type: d.type, x: d.x, y: d.y, legal: d.legal, gump: d.legalGump }; });
        if (drop.type === 116 && drop.legal && !drop.gump) { destination = { x, y, drop }; break; }
    }
    assert.ok(destination, '회복 주문의 실제 합법 위치'); report.destination = destination;
    await page.mouse.click(destination.x, destination.y, { delay: 60 });
    await page.waitForFunction(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return drop.lockDepth > 0 && drop.preview === 0; }, null, { timeout: 20000 });
    // 주문과 묻힌 주문의 현재 원본 객체를 읽고 자연 프레임을 기다린다.
    const snapshot = () => page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), core = session.core(); return session.world().objects().filter(({ object }) => [112, 116].includes(object.type)).map(({ sid, object }) => ({ sid, object, flags: core.pool.physical(sid)[40] })); });
    report.immediate = await snapshot(); await page.waitForTimeout(5000); report.settled = await snapshot();
    report.beforeSave = await page.evaluate(() => ({ fullDeck: window.netstorm._clientGameplay.fullDeck().value, fort: window.netstorm._campaignWorld.session().core().ownerMode.fort }));
    assert.ok(report.settled.some(({ object }) => object.type === 116 && object.x === destination.drop.x && object.y === destination.drop.y), '회복 주문 배치 결과');
    await page.screenshot({ path: path.join(output, 'spell-settled.png') });
    // 실제 편집 UI로 새 파일에 저장하고 메인 메뉴에서 다시 연다.
    await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    // 열린 게임 메뉴의 토큰과 줄 라벨을 읽는다.
    let bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
    // Edit 하위 메뉴를 열고 줄 라벨을 읽는다.
    const edit = await clickMenuRow(bar.token, bar.rows.indexOf('Edit')), editRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
    await clickMenuRow(edit, editRows.indexOf('Save as...')); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('EditorSpellSaved', { delay: 30 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => window.netstorm._clientFort.current().toLowerCase() === 'editorspellsaved'); assert.ok(fs.existsSync(path.join(user, 'CustomMaps', 'd', 'EditorSpellSaved.nsmap')));
    await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
    // Game 하위 메뉴를 열어 줄 라벨을 읽는다.
    const game = await clickMenuRow(bar.token, bar.rows.indexOf('Game')), gameRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), game);
    await clickMenuRow(game, gameRows.indexOf('Main Menu')); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.controlPoint('No'))); await clickLabel('No');
    await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._clientGameplay.world.editor);
    // 같은 전역 상자의 읽기만 감싸 Fort 객체 로더의 주문 처리 시점을 관찰한다.
    await page.evaluate(({ x, y }) => { const app = window.netstorm, box = app._clientGameplay.fullDeck(), descriptor = Object.getOwnPropertyDescriptor(Object.getPrototypeOf(box), 'value');
        if (!descriptor?.get || !descriptor.set) throw new Error('전체 덱 전역 접근자 누락');
        window.spellLoadTrace = { reads: 0, matches: [], sample: null };
        Object.defineProperty(box, 'value', { configurable: true, get() { const value = descriptor.get.call(this), stack = new Error().stack ?? '';
            if (/objectStream/u.test(stack)) { const trace = window.spellLoadTrace; trace.reads++; trace.sample ??= stack;
                const session = app._campaignWorld?.session(), objects = session?.world().objects().filter(({ object }) => [116, 158].includes(object.type)).map(({ sid, object }) => ({ sid, type: object.type, x: object.x, y: object.y })) ?? [];
                if (objects.some(object => object.type === 116 && object.x === x && object.y === y)) trace.matches.push({ value, fort: session.core().ownerMode.fort, flags1: session.core().types[116].flags1, flags2: session.core().types[116].flags2, objects });
            }
            return value;
        }, set(value) { descriptor.set.call(this, value); } });
        window.restoreSpellTrace = () => { delete box.value; };
    }, destination.drop);
    await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'EditorSpellSaved' }));
    await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientFort.current().toLowerCase() === 'editorspellsaved' && app._clientLocal.state().phase[0] === 4; });
    report.reopened = await snapshot(); report.afterReopen = await page.evaluate(() => ({ fullDeck: window.netstorm._clientGameplay.fullDeck().value, fort: window.netstorm._campaignWorld.session().core().ownerMode.fort }));
    report.loadTrace = await page.evaluate(() => { const trace = window.spellLoadTrace; window.restoreSpellTrace(); return trace; });
    assert.ok(report.loadTrace.matches.some(row => row.value === 1 && row.fort && row.objects.length === 1 && row.objects[0].type === 116), '주문 로딩 중 실제 전체 덱 전역');
    assert.ok(report.reopened.some(({ object }) => object.type === 116 && object.x === destination.drop.x && object.y === destination.drop.y), '회복 주문 저장 후 재열기');
    await page.screenshot({ path: path.join(output, 'spell-reopened.png') });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, point: report.point, preview: report.preview, failure: report.failure }, null, 2)); }
