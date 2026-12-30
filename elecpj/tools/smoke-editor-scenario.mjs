// 실제 Electron 메뉴/마우스/문자 입력으로 Scenario 편집·저장·재열기와 Test Battle 시작 값을 검사하고 CPP 저장 바이트와 대조한다.
// 사용: node elecpj/tools/smoke-editor-scenario.mjs [결과 폴더] [CPP 컨트롤러 도구]. 원본은 읽기만 하고 별도 UserData에 저장한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { ScenarioDocument } from '../src/editor/scenario-document.js';
import { EditorScenarioModel } from '../src/editor/editor-scenario-model.js';
import { scenarioDigest } from '../tests/scenario-model-oracle-support.mjs';
import { displayTextCodec } from '../../webpj/www/assets/display-text.js';

// 설치된 개발 도구와 실제 제품 진입점을 사용하며 입력/산출물은 격리 루트에 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json')), { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] ?? path.join(root, 'out/e1625-live-scenario-test')), dataRoot = path.join(output, 'UserData'), oracle = path.resolve(process.argv[3] ?? path.join(root, 'out/e1622-native-controller/Release/scenario-controller-oracle.exe'));
const report = { errors: [], consoleErrors: [], requests: [], output, stages: [] }, commands = { Open: 0x0300e100, Page: 0x0300e101, Edit: 0x0300e102, Save: 0x0300e103 };
const values = [[4, '9876'], [5, 'sunWalker;windBattery'], [64, '한글 AI'], [69, '1;3'], [4096, '<h2>한글 Scenario 안내</h2>\n$Button=Go!,DoNothing,0\n'], [65, '3210'], [66, 'sunWalker;windBattery'], [75, '99']]; // 실제 UI로 입력할 동일 CPP 조작이다. AI 동작 간격도 편집해 시작 직후 관측을 보존한다.
let application, page; // 실패 화면과 종료에 동일 실제 창을 사용한다.
fs.mkdirSync(output, { recursive: true });
// 게임 안 메뉴의 실제 배치 좌표를 브라우저 좌표로 바꿔 누른다.
async function clickLabel(label) {
    await page.waitForFunction((label) => Boolean(window.netstorm?._mainMenu.controlPoint(label)), label);
    const point = await page.evaluate((label) => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label); await page.mouse.click(point.x, point.y, { delay: 60 });
}
// 실제 가로/세로 Gump 메뉴의 현재 행을 읽고 마우스로만 선택한다.
async function clickMenuRow(token, row) {
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000);
        const x = bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20), y = bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2);
        return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 }); return point.child;
}
// 실제 모달에서 선택한 명령/인자의 행만 찾는다. 명령이나 상태를 직접 실행하지 않는다.
async function scenarioRow(command, parameter = 0) {
    await page.waitForFunction(({ command, parameter }) => { const app = window.netstorm, token = app._clientGump.lifetimeState().currentDialog, node = app._clientGump.node(token); return node?.items?.slice(0, node.itemCount).some((item) => item.command === command && item.parameter === parameter); }, { command, parameter });
    const selected = await page.evaluate(({ command, parameter }) => { const app = window.netstorm, token = app._clientGump.lifetimeState().currentDialog, node = app._clientGump.node(token); return { token, row: node.items.slice(0, node.itemCount).findIndex((item) => item.command === command && item.parameter === parameter) }; }, { command, parameter }); await clickMenuRow(selected.token, selected.row);
}
// 실제 Edit 메뉴의 Scenario 행으로만 모달을 연다.
async function openScenario() {
    if (!await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen())) await page.keyboard.press('Escape');
    await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), editRow = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf('Edit'), bar); assert.ok(editRow >= 0);
    const edit = await clickMenuRow(bar, editRow); await page.waitForFunction((token) => { const node = window.netstorm._clientGump.node(token); return node && !node.expanding; }, edit);
    const scenario = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf('Scenario...'), edit); assert.ok(scenario >= 0); await clickMenuRow(edit, scenario); await scenarioReady();
}
// 실제 메뉴/문자 모달은 자연 프레임이 설치한 토큰만 관측한다.
async function scenarioReady() { await page.waitForFunction(() => { const app = window.netstorm, token = app._clientGump.lifetimeState().currentDialog; return Boolean(app._clientGump.node(token)?.items); }); }
// 실제 TextEntry에 전체 지우기/문자 입력을 보내며 다중 줄은 실제 OK 버튼으로 확정한다.
async function fill(field, value) {
    await scenarioRow(commands.Edit, field); await page.waitForFunction(() => { const app = window.netstorm, node = app._clientGump.node(app._clientGump.lifetimeState().currentDialog); return Boolean(node?.entry); });
    await page.waitForFunction(() => window.netstorm._clientImeElement === window.document.activeElement);
    await page.keyboard.press('Control+Backspace');
    const lines = value.split('\n');
    for (const [index, line] of lines.entries()) { // 개행은 원문 확정 문자 본문 대신 실제 Enter 키로 전달한다.
        if (index) { await page.waitForFunction(() => window.netstorm._clientInputQueue.empty); await page.keyboard.press('Enter'); }
        for (let at = 0; at < line.length; at += 12) { // 실제40칸 문자 큐를 넘지 않게 자연 입력 소비 뒤 다음 짧은 본문을 보낸다.
            await page.waitForFunction(() => window.netstorm._clientInputQueue.empty); await page.keyboard.insertText(line.slice(at, at + 12));
        }
    }
    await page.waitForFunction(() => window.netstorm._clientInputQueue.empty);
    if (field === 4096) {
        const selected = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), b = root.collection().bounds(node.ok), r = app.canvas.getBoundingClientRect(); return { x: r.left + (b.left + b.right) * 0.5 * r.width / app._layout.logicalWidth, y: r.top + (b.top + b.bottom) * 0.5 * r.height / app._layout.logicalHeight }; }); await page.mouse.click(selected.x, selected.y, { delay: 60 });
    } else await page.keyboard.press('Enter');
    await scenarioReady();
}
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 120000 }); page = await application.firstWindow(); page.setDefaultTimeout(300000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', (request) => report.requests.push(request.url()));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.goto('netstorm-app://game/index.html?lang=english&aspect=16:9'); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    await clickLabel('Edit'); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'readfort'));
    // 편집 목록에서 TEST01을 골랐는지 나타낸다.
    let selected = false;
    for (let index = 0; index < 30 && !selected; index++) { // 실제50행 목록의 다음 단추로 TEST01을 찾는다.
        // 현재 목록 페이지에서 TEST01 행과 다음 단추의 표시 글자를 읽는다.
        const current = await page.evaluate(() => { const menu = window.netstorm._mainMenu.dialog.menu, text = (item) => item?.fragments.map((part) => String.fromCharCode(...part.bytes)).join(''); return { target: text(menu.items.find((item) => item.command?.name?.toLowerCase() === 'readfort' && item.command.argument.toLowerCase() === 'test01')), next: text(menu.items.find((item) => item.command?.name?.toLowerCase() === 'scrollmaplist' && Number(item.command.argument) > 0)) }; });
        if (current.target) { await clickLabel(current.target); selected = true; } else { assert.ok(current.next); await clickLabel(current.next); }
    }
    assert.equal(selected, true); await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientLocal.state().phase[0] === 4; });
    // 현재 맵의 english 파일 경로가 시험 폴더 안인지 확인하고 편집 전 내용을 저장해 둔다.
    const source = await page.evaluate(() => { const app = window.netstorm; return window.netstormHost.editorFiles.resolve(app._gameData.pathSpec('missionSpec', app._clientFort.current())); }); assert.ok(source.startsWith(dataRoot + path.sep)); const before = fs.readFileSync(source); fs.writeFileSync(path.join(output, 'before.english'), before);
    await openScenario(); await page.screenshot({ path: path.join(output, 'Scenario.png') }); await scenarioRow(commands.Page, 1); await fill(...values[0]); await fill(...values[1]);
    await scenarioRow(commands.Page, 0); await scenarioRow(commands.Page, 12); await fill(...values[2]); await fill(...values[3]); await fill(...values[5]); await fill(...values[6]); await fill(...values[7]); await scenarioRow(commands.Page, 0); await scenarioRow(commands.Page, 3); await fill(...values[4]);
    await scenarioRow(commands.Page, 0); await page.screenshot({ path: path.join(output, 'Changed.png') }); await scenarioRow(commands.Save); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
    // 저장된 시나리오를 다시 해석해 자금·기술·AI 이름·동맹·본문이 입력값과 같은지 확인한다.
    const saved = fs.readFileSync(source), model = new EditorScenarioModel(ScenarioDocument.fromBytes(saved)); assert.equal(model.player().startingMoney, 9876); assert.equal(model.player().technology.effective, values[1][1]); assert.equal(model.ai(2).fields.get('Name').effective, values[2][1]); assert.equal(model.ai(2).allyMask & 10, 10); assert.equal(model.document().section('A.').replace(/\r\n/gu, '\n'), values[4][1]);
    // cpppj 검사 도구에 넘길 편집 동작 목록을 파일로 만든다.
    const actions = path.join(output, 'actions.tsv'), native = path.join(output, 'native.tsv'); fs.writeFileSync(actions, [...values.map(([field, value]) => ['apply', field, Buffer.from(value).toString('hex')].join('\t')), 'save\t1\t'].join('\n') + '\n');
    // cpppj 도구로 같은 편집을 저장해 Electron 저장 바이트와 일치하는지 확인한다.
    execFileSync(oracle, [path.join(output, 'before.english'), native, actions, 'english', '1'], { windowsHide: true, timeout: 30000 }); const expected = fs.readFileSync(native, 'utf8').split(/\r?\n/u).filter((line) => line.startsWith('state\t')).at(-1).split('\t').at(-1); assert.deepEqual(saved, Buffer.from(expected, 'hex'));
    await openScenario(); await scenarioRow(commands.Page, 1); await scenarioRow(commands.Edit, 4); await page.waitForFunction(() => { const app = window.netstorm; return Boolean(app._clientGump.node(app._clientGump.lifetimeState().currentDialog)?.entry); }); await page.screenshot({ path: path.join(output, 'Reopened-money.png') }); await page.keyboard.press('Escape');
    // 창을 닫은 뒤 파일이 그대로이고 네이티브 입력과 IME 요소가 해제됐는지 확인한다.
    assert.deepEqual(fs.readFileSync(source), saved); const restored = await page.evaluate(() => ({ native: window.netstorm._clientNativeInputEnabled, ime: Boolean(window.netstorm._clientImeElement) })); assert.deepEqual(restored, { native: false, ime: false });
    report.stages.push({ name: 'TEST01', source, beforeSha256: scenarioDigest(before), savedSha256: scenarioDigest(saved), nativeEqual: true, values: values.map(([field]) => field), inputRestored: restored, node: await page.evaluate(() => ({ process: typeof window.process, require: typeof window.require })) });
    // 실제 Game 메뉴로만 전투를 시작하고 새 Guide/Session의 SP·기술·AI 본체/동맹을 읽는다. 상태/완료값은 주입하지 않는다.
    const previous = await page.evaluateHandle(() => window.netstorm._campaignWorld);
    await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    // 게임 메뉴를 열어 첫 행(Game) 하위 메뉴를 펼친다.
    const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), game = await clickMenuRow(bar, 0);
    await page.waitForFunction((token) => { const node = window.netstorm._clientGump.node(token); return node && !node.expanding; }, game);
    // Game 하위 메뉴에서 Test Battle 행을 찾아 누른다.
    const testRow = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf('Test Battle'), game); assert.ok(testRow >= 0); await clickMenuRow(game, testRow);
    await page.waitForFunction(() => { const app = window.netstorm; return app._clientGuide.current()?.runtime.mode64 === 1 && !app._clientGameplay.world.editor && app._campaignWorld?.session().loaded && app._clientLocal.state().phase[0] === 14; });
    assert.equal(await page.evaluate((old) => window.netstorm._campaignWorld !== old, previous), true); await previous.dispose(); await page.screenshot({ path: path.join(output, 'Test-Battle-Briefing.png') });
    await clickLabel('Go!'); await page.waitForFunction(() => window.netstorm._clientGuide.current()?.runtime.state.sequence === 4 && !window.netstorm._mainMenu.dialog);
    // 섬을 배치한 뒤의 World 객체를 종류별로 세어 관측한다.
    const observed = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), script = app._clientGuide.current().script, token = session.participation().brain(2), raw = session.aiMemory().bytes(token), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), players = session.playerRecords(), records = new DataView(players.buffer, players.byteOffset, players.byteLength);
        // 실제600BYTE 설정을 복사한 AI 본체의 문자열·수치와 Player 방향 동맹표를 관측한다.
        const text = (offset, maximum) => { let value = ''; for (let at = offset; at < offset + maximum && raw[at]; at++) value += String.fromCharCode(raw[at]); return value; };
        return { money: session.sp(1), initialMoney: Number(script.get('myStartMoney')), playerTechnology: ['sunWalker', 'windBattery', 'sunCannon'].map((name) => [name, Boolean(session.findTechnology(1, app._gameAssets.typeTable.find(name)))]),
            ai: { token, nameBytes: Array.from(raw.subarray(0, raw.indexOf(0))), nameScript: script.get('ai2Name'), technology: text(30, 500), startingMoney: view.getUint32(0x22c, true), timeBetweenMoves: view.getFloat32(0x228, true), allyMask: records.getUint32(2 * 180 + 0x54, true) }, frame: app._gameClock.time().number };
    });
    assert.equal(observed.initialMoney, 9876); assert.equal(observed.money, 9876); assert.deepEqual(observed.playerTechnology, [['sunWalker', true], ['windBattery', true], ['sunCannon', false]]);
    assert.ok(observed.ai.token); assert.deepEqual(observed.ai.nameBytes, Array.from(displayTextCodec.encode(values[2][1]))); assert.equal(observed.ai.technology, values[6][1]); assert.equal(observed.ai.startingMoney, 3210); assert.equal(observed.ai.timeBetweenMoves, 99); assert.equal(observed.ai.allyMask & 14, 14);
    // 전투가 90프레임 진행해도 시나리오 파일이 바뀌지 않는지 보고 결과와 화면을 남긴다.
    const first = observed.frame; await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 90, first); assert.deepEqual(fs.readFileSync(source), saved); report.stages.push({ name: 'TestBattleEditedValues', ...observed, naturalFrames: 90 }); await page.screenshot({ path: path.join(output, 'Test-Battle-Started.png') });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.requests.filter((url) => /^https?:/iu.test(url)), []); console.log(JSON.stringify(report.stages));
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); console.error(report.failure); }
finally { if (application) await application.close().catch(() => {}); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); }
