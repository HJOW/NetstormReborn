// 메타 대기실의 음악을 실제 창 하나로 확인한다: 링에 앉으면 anticipation.mus, 곡 기한이 지나도 앉아 있는 동안 그대로, 자리를 떠나면 메뉴 곡이다. (2026-12-30 E3079, CM-AUD-1)
// 사용: node elecpj/tools/smoke-meta-music.mjs <새 결과 폴더>. 배포본은 NETSTORM_META_EXECUTABLE에 압축을 푼 실행 파일을 지정한다. 사용자 자료와 서버 존재 자료는 결과 폴더 아래로 격리하고 소리는 Chromium에서 음소거한다.
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다. 창 준비 함수는 smoke-meta-two.mjs와 같다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 두 앱은 서로 다른 사용자 폴더와 Chromium 프로필, 같은 서버 존재 자료를 쓴다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-two-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 앱과 단계 기록을 담는 보고서다.
const report = { apps: [], stages: [] };

// 메인 메뉴/창 단추의 실제 화면 위치를 마우스로 누른다.
async function click(app, label) {
    // 현재 언어의 번역 라벨을 먼저 찾는다(한국어 등 실행, E2961). 없으면 원문 라벨이다.
    const shown = await app.page.evaluate(text => { const t = window.netstorm._resources?.translate?.(text); return typeof t === 'string' && t ? t : text; }, label);
    await app.page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), shown); label = shown;
    const point = await app.page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, label);
    await app.page.mouse.click(point.x, point.y, { delay: 70 });
}
// 현재 참가자/전투 요약을 읽고 화면을 저장한다.
async function observe(app, name) {
    const row = await app.page.evaluate(() => {
        const game = window.netstorm, state = game._clientLocal.state(), client = game.platform.extensions.invoke('network.client', () => null, game)?.client(), cs = client?.challengeGlobals(), participants = [];
        // 참가자 칸 40개를 돌며 사용 중인 참가자의 이름·전투·좌석·플래그를 읽는다.
        if (cs?.current) for (let index = 0; index < 40; index += 1) { const record = cs.participant(index), view = new DataView(record.buffer, record.byteOffset, record.byteLength); if (!(record[0x64] & 1)) continue; const end = record.indexOf(0, 0x26); participants.push({ index, name: String.fromCharCode(...record.subarray(0x26, end)), battle: view.getUint32(0xa4, true), seat: view.getUint32(0xa8, true), flags: view.getUint32(0x64, true), address: Array.from(record.subarray(0x1a0, 0x1a0 + 44)) }); }
        return { phase: state.phase[0], current: state.current[0], next: state.next[0], challenge: Boolean(game._surfaceStorage?.ownerMode.challenge), owner: game._clientGameplay.player.battleOwner, participants, dialog: game._mainMenu.dialog ? game._mainMenu.dialog.buttons?.map(button => button.label) ?? ['input'] : null };
    });
    report.stages.push({ app: app.name, name, ...row }); await app.page.screenshot({ path: path.join(output, `${app.name}-${name}.png`) }); return row;
}
// 메타 장면의 표시 언어다. NETSTORM_META_TEST_LANGUAGE(1 영어 기본, 2 한국어 등 options 언어 번호)로 고른다. (2026-12-23 E2961 EL-9-83)
const metaLanguage = Number.parseInt(process.env.NETSTORM_META_TEST_LANGUAGE ?? '1', 10) || 1;
// 새 앱을 띄워 멀티 Fort까지 진행한 뒤 next19로 메타에 들어가 환영 창을 닫는다.
async function enter(name, gamePort) {
    const user = path.join(output, name, 'UserData'), app = { name, errors: [], external: [] }; report.apps.push(app);
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 1, music: 1, language: metaLanguage } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'RootPresence') }; delete env.NODE_OPTIONS;
    app.electron = await electron.launch({ executablePath: process.env.NETSTORM_META_EXECUTABLE ?? require('electron'), args: [...(process.env.NETSTORM_META_EXECUTABLE ? [] : [root]), '--mute-audio', '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    const page = app.page = await app.electron.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => app.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') app.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) app.external.push(request.url()); });
    await enterMainMenu(page);
    // 같은 PC의 두 Client는 서로 다른 게임 포트를 듣는다.
    await page.evaluate(({ fort, port }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', fort); game._gameData.set('passedDiags', '1'); game._gameData.setInt('gameServerPort', port); game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { fort: 'Meta' + name, port: gamePort });
    await click(app, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(name, { delay: 45 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x44 / 4] = 0xffffffff; });
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33 && window.netstorm._mainMenu.dialog?.buttons?.length > 0);
    await click(app, 'OK'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); await page.waitForTimeout(2000);
    return app;
}
// 카메라는 앱마다 자기 섬 기준이므로 링(전투 객체)의 화면 중심은 실제 Pick으로 구한다. battle이 있으면 그 전투의 링을 고른다.
async function ringCenter(app, battle) {
    return app.page.evaluate(battle => {
        const game = window.netstorm, cs = game.platform.extensions.invoke('network.client', () => null, game).client().challengeGlobals(), world = game._campaignWorld, pool = world.session().core().pool, view = world.mapView(), found = new Map();
        // 지도 화면을 4픽셀 격자로 훑어 전투 링 객체를 전투 번호별로 모은다.
        for (let y = view.top; y < view.bottom; y += 4) for (let x = view.left; x < view.right; x += 4) {
            const sid = world.pick(x, y); if (!sid) continue; const raw = pool.slot(sid); if (raw[10] !== cs.battleType) continue;
            const id = raw[0xc] | raw[0xd] << 8; if (!found.has(id)) found.set(id, sid);
        }
        // 링 객체의 원점은 메타 좌석 판정과 같은 카메라 투영을 쓴다. 화면 밖으로 잘린 링도 원점은 정확하다.
        const id = battle ?? Math.min(...found.keys()), sid = found.get(id); if (!sid) return null;
        const raw = pool.slot(sid), bytes = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), point = game._clientGameplay.camera().snapshot().project(bytes.getFloat32(0xe, true), bytes.getFloat32(0x12, true)), rect = game.canvas.getBoundingClientRect(), scale = rect.width / game._layout.logicalWidth;
        return { battle: id, x: rect.left + point.x * scale, y: rect.top + point.y * scale };
    }, battle);
}


// 지금 곡의 기한을 지난 것으로 만들어 감독이 다시 고르게 하고, 잠시 뒤 고른 곡 이름을 돌려준다.
async function expire(app) {
    await app.page.evaluate(() => window.netstorm._sceneMusic?.writeSongEndBits(0n)); await app.page.waitForTimeout(700);
    return app.page.evaluate(() => window.netstorm._sceneMusic?.selected ?? null);
}
// 실제 앱 하나의 핸들이다.
let host;
try {
    host = await enter('Host', 6799); report.before = await expire(host);
    // 들어온 직후에는 카메라가 움직이므로 자리를 잡을 때까지 링 위치를 다시 구해 누른다.
    for (let attempt = 0; attempt < 5; attempt += 1) {
        await host.page.waitForTimeout(3000); const ring = await ringCenter(host); assert.ok(ring, '전투 링'); await host.page.mouse.click(ring.x - 80, ring.y + 5, { delay: 80 });
        const seated = await host.page.waitForFunction(() => window.netstorm._clientSceneMusicState.currentWaitingRoom(), undefined, { timeout: 7000 }).then(() => true, () => false); if (seated) break;
    }
    await host.page.waitForTimeout(1000); await observe(host, 'seated');
    report.selected = await host.page.evaluate(() => window.netstorm._sceneMusic?.selected ?? null); report.seated = [];
    // 앉아 있는 동안 곡 기한을 여러 번 지나게 한다.
    for (let index = 0; index < 5; index += 1) report.seated.push(await expire(host));
    // 빈 바다를 눌러 나온 전투 이탈 질문에 첫 단추로 답하면 자리를 떠난다.
    await host.page.mouse.click(650, 500, { delay: 80 }); await host.page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.length > 0); const question = await observe(host, 'question');
    await click(host, question.dialog[0]); await host.page.waitForFunction(() => !window.netstorm._clientSceneMusicState.currentWaitingRoom()); await host.page.waitForTimeout(1500); await observe(host, 'left'); report.after = await expire(host);
    assert.ok(report.before === null || report.before === 'ser22.mus', '들어온 직후 곡 ' + report.before); assert.equal(report.selected, 'anticipation.mus'); assert.ok(report.seated.every(name => name === 'anticipation.mus')); assert.equal(report.after, 'ser22.mus');
    assert.deepEqual(host.errors, []); assert.deepEqual(host.external, []); report.ok = true;
} finally {
    if (host?.electron) await host.electron.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, (key, value) => key === 'electron' || key === 'page' ? undefined : value, 1));
    console.log(JSON.stringify({ ok: report.ok ?? false, before: report.before, selected: report.selected, seated: report.seated, after: report.after }));
}
