// 격리한 캠페인1-1에서 합법 위치의 제단 기록 재생 또는 실제 배치 기록을 검사한다.
// 사용: node elecpj/tools/smoke-build-replay-complete.mjs 새결과폴더. AGENTS 창 실행 규칙 대상이다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { completedReplayDais } from './build-replay-completion.mjs';

// 실제 Electron과 제품 저장소, 이 실행만의 신규 결과·사용자 경로다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
const { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'build-replay-complete-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
// 사용자 데이터 폴더와 건설 기록 파일 폴더 경로다.
const user = path.join(output, 'UserData'), directory = path.join(user, 'Captures', 'BuildRecords', 'd');
// 오류, 외부 접속, 단계 기록을 모으는 보고서와 앱·페이지 참조다.
const report = { errors: [], external: [], stages: [] }; let application, page;
// 별도 선택 시 실제 포인터 배치 기록을 검사하며 기본 재생 검사는 유지한다.
const capturePlacement = process.env.NETSTORM_TEST_RECORD_PLACEMENT === '1';

// 고정 프레임을 원래 제품 루프에서 진행한다. 시각·성공 상태를 직접 쓰지 않는다.
async function frames(count = 1) { await page.evaluate(value => window.netstorm.stepFixedFrames(value), count); }

// 현재 메인/브리핑 대화창의 실제 단추를 클릭한다.
async function clickLabel(label) {
    const point = await page.evaluate(text => {
        const app = window.netstorm, point = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
        if (!point) throw new Error('실제 단추 없음: ' + text);
        return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight };
    }, label);
    await page.mouse.click(point.x, point.y); await frames(4);
}

// 현재 사제 팝업의 표시 문자열과 실제 하위 메뉴 번호를 읽는다.
async function menuRows(token) {
    return page.evaluate(token => {
        const app = window.netstorm, root = app._clientGump, node = root.node(token), fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
        return node.items.slice(0, node.itemCount).map(item => {
            let text = '';
            // 현재 스타일 조각의 원래 연결 순서대로 글자만 읽는다.
            for (let head = item.styled; head;) { const fragment = fragments.get(head); text += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; }
            return { text, flags: item.flags, childId: item.childId };
        });
    }, token);
}

// 보고된 실제 메뉴 행을 클릭하며 건설 명령을 직접 호출하지 않는다.
async function clickMenuRow(token, index) {
    const point = await page.evaluate(({ token, index }) => {
        const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
        if (!node.items[index]) throw new Error('실제 메뉴 행 없음');
        return { child: node.items[index].childId ? root.createState().entries[node.items[index].childId] : 0, x: rect.left + (bounds.left + 20) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[index] + node.heights[index] / 2) * rect.height / app._layout.logicalHeight };
    }, { token, index });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y); await frames(12); return point.child;
}

// 같은 현재 Session에서 대상 종류의 실체·체력·건설 상태와 자원만 복사한다.
async function buildingState(type) {
    return page.evaluate(type => {
        const app = window.netstorm, session = app._campaignWorld.session(), core = session.core(), owner = app._clientGameplay.player.battleOwner;
        const records = session.playerRecords(), players = new DataView(records.buffer, records.byteOffset, records.byteLength);
        const priest = session.findPriestParticipation(owner);
        return { frame: app._gameClock.time().number, owner, sp: session.sp(owner), playing: app._clientTrace.buildReplay.playing, selected: app._clientGameplay.selection.selected, builderBusy: Boolean(priest && core.processes.findEvent(priest, 0x25d)), registered: [0x8c, 0x90, 0x94, 0x98].map(offset => players.getUint32(owner * 180 + offset, true)), objects: session.world().objects().filter(({ object }) => object.type === type && object.owner === owner).map(({ sid, object }) => {
            const raw = core.pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
            return { sid, type: object.type, x: object.x, y: object.y, state: raw[11], flags: raw[40], vtable: view.getUint32(0, true), hp: view.getUint32(26, true), maximum: session.hitPoints().maxHitPoints(sid), typeHp: session.hitPoints().typeHitPoints(object.type), hasHitPoints: session.hitPoints().hasHitPoints(sid) };
        }) };
    }, type);
}

try {
    // 격리한 사용자 폴더의 옵션 저장소를 만들어 시작 설정을 쓴다.
    const store = new OptionsFileStore(user);
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3'); await enterMainMenu(page);
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); window.netstorm._beginCampaignFromDialog('TheWarBegins'); });
    // 브리핑 창까지 도달했는지 나타낸다.
    let briefing = false;
    // 실제 브리핑까지만 진행하며 미션 성공이나 다음 단계는 강제하지 않는다.
    for (let index = 0; index < 1200; index++) {
        await frames(); briefing = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission') ?? false);
        if (briefing) break;
    }
    assert.equal(briefing, true); await clickLabel('Play Mission'); await frames(10);
    // 아군 사제를 찾아 화면에서 누를 좌표를 구한다.
    const priest = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), owner = app._clientGameplay.player.battleOwner, sid = session.findPriestParticipation(owner), world = app._campaignWorld, bounds = world.mapView(), rect = app.canvas.getBoundingClientRect();
        // 원래 Pick이 자기 사제를 반환하는 실제 그림 내부만 고른다.
        for (let y = bounds.top; y < bounds.bottom; y += 3) for (let x = bounds.left; x < bounds.right; x += 3) if (world.pick(x, y, 0) === sid) return { sid, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight };
        throw new Error('실제 사제 화면점 없음');
    });
    await page.mouse.click(priest.x, priest.y, { button: 'right' }); await frames(8);
    // 우클릭으로 열린 사제 메뉴의 토큰을 찾는다.
    let menu = await page.evaluate(sid => {
        const root = window.netstorm._clientGump;
        // 현재 사제의 보이는 원래 객체 메뉴만 선택한다.
        for (let token = root.root().child; token; token = root.node(token).next) { const node = root.node(token); if (node.command === 26 && node.object === sid && !(node.flags & 0x10000)) return token; }
        return 0;
    }, priest.sid);
    // 열린 사제 메뉴의 줄 목록을 읽어 보고서에 남긴다.
    assert.ok(menu); let rows = await menuRows(menu); report.stages.push({ name: 'priest-menu', rows });
    // Construct 줄을 눌러 건설 하위 메뉴를 연다.
    let index = rows.findIndex(row => row.text === 'Construct'); assert.ok(index >= 0); menu = await clickMenuRow(menu, index);
    rows = await menuRows(menu); report.stages.push({ name: 'construct-menu', rows });
    index = rows.findIndex(row => row.text.includes('Altar')); assert.ok(index >= 0 && !(rows[index].flags & 0x200));
    await clickMenuRow(menu, index);
    // 찾은 배치 계획과, 제단을 놓아 볼 후보 화면 좌표 목록이다.
    let plan = null; const candidates = [[400, 550], [380, 530], [420, 550], [400, 520], [420, 320], [460, 360], [600, 320], [650, 360], [540, 420], [500, 420], [560, 400], [480, 440]];
    // 좁은 섬에서 고정 후보가 막히면 같은 실제 화면의 안쪽 격자를 추가로 조사한다.
    for (let y = 280; y <= 640; y += 20) for (let x = 300; x <= 820; x += 24) candidates.push([x, y]);
    report.probes = [];
    // 실제 포인터가 합법이라고 판정한 자기 섬의 위치를 기록 입력으로 사용한다.
    for (const [x, y] of candidates) {
        await page.mouse.move(x, y); await frames(3);
        // 현재 커서 위치의 배치 가능 여부를 페이지에서 조회한다.
        const probe = await page.evaluate(() => {
            const app = window.netstorm, session = app._campaignWorld.session(), drop = session.cursorDropSettings();
            const placement = session.cursor().placement;
            return { x: drop.x, y: drop.y, type: drop.type, preview: drop.preview, legal: drop.legal, gump: drop.legalGump, description: placement.descriptionAllowed, space: placement.placementAllowed, source: placement.sourceAllowed, argument: drop.argument, direction: drop.direction, name: session.core().types[drop.type].name, cost: session.hitPoints().typeCostUnits(drop.type) };
        });
        report.probes.push({ mouse: [x, y], ...probe });
        if (probe.preview && probe.legal && !probe.gump) plan = probe;
        if (plan) break;
    }
    report.context = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), type = session.core().types[session.cursorDropSettings().type], placement = app._clientConstruction.placement(), state = placement.state();
        return { type: { name: type.name, footX: type.footX, footY: type.footY, flags1: type.flags1, flags2: type.flags2 }, owner: app._clientGameplay.player.battleOwner, mission: app._clientGameplay.world.missionPost, islands: Array.from(app._surfaceStorage.islands.subarray(0, 68)), regions: placement.regions().slice(0, 4), state: { placement: state.placement, permission: state.permission, anchor: state.anchor, relations: state.relations }, cursor: session.cursor().lifecycle };
    });
    assert.ok(plan); assert.equal(plan.type, 165); report.plan = plan;
    await page.screenshot({ path: path.join(output, 'legal-preview.png') });
    if (capturePlacement) {
        // 기록 관문인 특수 권한만 시험에서 켜고 실제 키·포인터 입력으로 배치한다.
        await page.evaluate(() => { window.netstorm._clientGameplay.player.special = 1; });
        await page.keyboard.press('Control+F6'); await frames(4);
        assert.equal(await page.evaluate(() => window.netstorm._clientGameplay.cursor.recording), 1);
        report.recordStart = await page.evaluate(() => window.netstorm._clientTrace.lastBuildRecordTime);
        report.before = await buildingState(plan.type);
        // 마지막으로 확인한 합법 위치를 눌러 제단을 배치한다.
        const [x, y] = report.probes.at(-1).mouse;
        await page.mouse.click(x, y); await frames(8);
        report.recordEnd = await page.evaluate(() => window.netstorm._clientTrace.lastBuildRecordTime);
        report.after = await buildingState(plan.type);
        await page.keyboard.press('Control+F6'); await frames(4);
        assert.equal(await page.evaluate(() => window.netstorm._clientGameplay.cursor.recording), 0);
        // 게임이 기록한 건설 기록 파일 경로다.
        const file = path.join(directory, '0.rec');
        report.record = fs.readFileSync(file, 'latin1');
        assert.match(report.record, /^[^\r\n]+ \(-?\d+\.\d{6}, -?\d+\.\d{6}\) canon=-?\d+ rotation=-?\d+ delta=-?\d+\.\d{6}\r\n$/u);
        // 관측한 실제 좌표·인자·시각만 별도 MSVC CRT 프로그램에 전달해 파일 전체를 대조한다.
        const oracle = process.env.NETSTORM_RECORD_FORMAT_ORACLE;
        if (!oracle) throw new Error('실제 CPP 기록 서식 관측기 경로 필요');
        // float 값을 32비트 비트 패턴의 16진 문자열로 바꾼다.
        const bits = value => { const data = new DataView(new ArrayBuffer(4)); data.setFloat32(0, value, true); return data.getUint32(0, true).toString(16); };
        // 기록 시작과 끝 시각의 차이를 단정도 값으로 만든다.
        const delta = Math.fround(report.recordEnd - report.recordStart);
        // 같은 입력을 C++ 서식 관측기에 넘겨 기대 기록 바이트를 얻는다.
        const expected = spawnSync(oracle, [plan.name, bits(plan.x), bits(plan.y), (plan.argument >>> 0).toString(16), (plan.direction >>> 0).toString(16), bits(delta)]);
        if (expected.error) throw expected.error;
        assert.equal(expected.status, 0, 'CPP 서식 관측기 종료');
        assert.deepEqual(fs.readFileSync(file), expected.stdout, '실제 CPP CRT 기록 바이트');
        report.oracle = { delta, text: expected.stdout.toString('latin1'), exit: expected.status };
        // 배치 전 객체 SID 집합이며 새로 생긴 제단을 가려낸다.
        const old = new Set(report.before.objects.map(object => object.sid));
        assert.ok(report.after.objects.some(object => !old.has(object.sid)), '실제 제단 배치');
        assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
    } else {
    await page.keyboard.press('Escape'); await frames(4);
    assert.equal(await page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview), 0);
    report.before = await buildingState(plan.type);
    fs.writeFileSync(path.join(output, 'before.session.tsv'), await page.evaluate(() => window.netstorm.sessionDump()), 'utf8');
    // 제단 배치와 뒤따르는 더미 줄로 된 재생용 기록 내용을 만든다.
    const record = `${plan.name} (${plan.x}, ${plan.y}) canon=${plan.argument | 0} rotation=${plan.direction | 0} delta=0\r\nRLbuilding (0, 0) canon=-1 rotation=-1 delta=1\r\n`;
    fs.mkdirSync(directory, { recursive: true }); fs.writeFileSync(path.join(directory, '0.rec'), record, { flag: 'wx' });
    report.record = { text: record, sha256: createHash('sha256').update(record).digest('hex') };
    await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), send = session.sendLocalPacket;
        app._clientGameplay.writeDebugWord(0x55a484, 1); window.replayPackets = [];
        session.sendLocalPacket = function (target, packet) { if (packet[1] === 0x3e) window.replayPackets.push({ target, bytes: [...packet] }); return send.call(this, target, packet); };
    });
    await page.keyboard.down('Control'); await page.keyboard.press('F7'); await page.keyboard.up('Control');
    // 재생 전 객체 SID 집합과 완공 객체, 상태 변화 비교값을 준비한다.
    const previous = new Set(report.before.objects.map(object => object.sid)); let finished = null, signature = '', initialSaved = false;
    report.timeline = [];
    // 제단의 비활성 HP는0이므로 실제 VT·Player 등록과 미완성 표식 해제로 완성을 확인한다.
    for (let frame = 0; frame < 2400; frame += 4) {
        // 네 프레임 진행해 건설 상태를 읽고 완공된 제단을 찾는다.
        await frames(4); const current = await buildingState(plan.type), built = completedReplayDais(previous, current);
        // 상태가 바뀌었는지 비교할 문자열을 만든다.
        const next = JSON.stringify({ busy: current.builderBusy, playing: current.playing, objects: current.objects });
        if (next !== signature) { report.timeline.push(current); signature = next; }
        if (!initialSaved && current.objects.some(object => !previous.has(object.sid))) {
            fs.writeFileSync(path.join(output, 'initial.session.tsv'), await page.evaluate(() => window.netstorm.sessionDump()), 'utf8'); initialSaved = true;
        }
        if (built && current.playing === 0) { finished = { ...current, built }; break; }
    }
    report.after = finished ?? await buildingState(plan.type);
    report.packets = await page.evaluate(() => window.replayPackets);
    fs.writeFileSync(path.join(output, 'after.session.tsv'), await page.evaluate(() => window.netstorm.sessionDump()), 'utf8');
    await page.screenshot({ path: path.join(output, 'completed.png') });
    assert.ok(finished, '기록 재생의 실제 건물 완공');
    // 타임라인에서 미완성으로 건설이 시작된 순간의 객체를 찾는다.
    const started = report.timeline.flatMap(value => value.objects).find(object => object.sid === finished.built.sid && (object.flags & 1) && object.maximum > 0);
    assert.ok(started, '실제 미완성 제단에서 시작한 건설'); assert.equal(started.hp, 0);
    assert.equal(finished.built.hp, started.maximum, '건설 중 최대HP에 도달한 뒤 비활성 제단으로 완성');
    report.construction = { initial: started, final: finished.built };
    assert.equal(report.packets.length, 1); assert.equal(report.packets[0].target, 9);
    assert.equal(finished.built.x, plan.x); assert.equal(finished.built.y, plan.y);
    assert.equal(finished.built.vtable, 0x00507950); assert.equal(finished.built.hasHitPoints, false); assert.equal(finished.built.maximum, 0);
    assert.equal(finished.selected, finished.built.sid, '기록 라벨의 실제 건물 선택');
    report.costDelta = report.before.sp - finished.sp; // 재생의 실제 차감과 UI 단가의 동일성은 C++ 같은 기록 대조에서 따로 판정한다.
    // 완성 직후 남는 건설 시각 효과의 실제 후속 반납도 관측하며 최초 완성 덤프는 보존한다.
    await frames(120); report.settled = await buildingState(plan.type);
    fs.writeFileSync(path.join(output, 'settled.session.tsv'), await page.evaluate(() => window.netstorm.sessionDump()), 'utf8');
    assert.ok(report.settled.objects.some(object => object.sid === finished.built.sid && !(object.flags & 9)));
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
    }
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1;
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
    if (page && !page.isClosed()) {
        // 실패 때 원인 분석용 세션 덤프를 받는다.
        const dump = await page.evaluate(() => window.netstorm?.sessionDump()).catch(() => null);
        if (dump) fs.writeFileSync(path.join(output, 'failure.session.tsv'), dump, 'utf8');
    }
} finally {
    if (application) {
        // 앱 프로세스를 닫고 종료 코드와 신호를 기록한다.
        const child = application.process(); await application.close(); report.exit = { code: child.exitCode, signal: child.signalCode };
        if (report.exit.code !== 0) { report.failure ??= '실제 Electron 종료 코드: ' + JSON.stringify(report.exit); process.exitCode = 1; }
    }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
    console.log(JSON.stringify({ output, plan: report.plan, before: report.before, after: report.after, exit: report.exit, failure: report.failure, errors: report.errors }));
}
