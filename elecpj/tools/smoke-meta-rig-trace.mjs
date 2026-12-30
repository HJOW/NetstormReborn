// 메타 Rig(CameraRig·IslandRig) 필드의 실제 실행 추적을 cpppj와 elecpj에서 같은 형식으로 남긴다(EL-9-19, 2026-12-24 E3003).
// 사용: node elecpj/tools/smoke-meta-rig-trace.mjs [결과폴더]
//   elecpj(고정 시각 ?fixed=TRACE_FIXED_MS)가 내장 서버로 메타에 들어간 뒤, cpppj Netstorm.exe(--fixed-frame-ms 같은 값)가 검색으로 들어오고,
//   마지막으로 dotnetpj Release(실제 시계, 2.412 시험 입력)가 제3 참가자로 들어와 두 추적 대상 모두에 "다른 참가자" 섬 Rig를 만든다.
//   cpppj는 시험 전용 `test-meta-rig-trace` 단계(cpppj/src/app/main.cpp)로, elecpj는 페이지 안 프레임 펌프가 같은 행 형식으로 기록한다:
//   rig 프레임 게임시각비트(16진) pid 종류(camera|island) form parent 필드hex 부모객체50BYTEhex
//   meta 프레임 게임시각비트 26h배치·투영 전역(값이 바뀐 프레임만, 2026-12-24 E3006 추가)
// 환경 변수: TRACE_FIXED_MS(기본 25), TRACE_BASE_PORT(기본 18860, 검색 UDP는 +1), TRACE_NO_DN=1(제3 참가자 생략).
// 실제 창 세 개를 띄우는 검사다(AGENTS 실행 확인 규칙: 예외 호스트에서만 자율 실행). 비교는 tools의 compare-meta-rig-trace.mjs가 한다.
/* global window */
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 저장소 경로·Playwright·결과 폴더와 포트 설정이다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), project = path.resolve(root, '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-rig-trace-' + Date.now()));
// cpp 고정 시각은 화면 표시에 묶이지 않아 매우 빨리 돌므로 DN 합류까지 살아 있게 프레임을 넉넉히 둔다(TRACE_CPP_FRAMES, 끝에 이 도구가 정리한다).
const cppFrames = Number(process.env.TRACE_CPP_FRAMES || 200000);
const fixedMs = Number(process.env.TRACE_FIXED_MS || 25), basePort = Number(process.env.TRACE_BASE_PORT || 18860), broadcastPort = basePort + 1, withDn = process.env.TRACE_NO_DN !== '1';
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// cpppj 게임과 R.exe 서버 실행 파일의 경로이다.
const cppExe = path.join(project, 'cpppj/build/bin/Release/Netstorm.exe'), cppRoot = path.join(project, 'cpppj/build/bin/Release/R.exe');
// dotnetpj Release 빌드의 폴더와 실행 파일 경로다.
const dnDir = path.join(project, 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0'), dnExe = path.join(dnDir, 'Netstorm.exe');
// 실행 설정과 단계, 오류, 외부 요청, 프로세스를 담는 보고서다.
const report = { fixedMs, basePort, broadcastPort, withDn, stages: [], errors: [], external: [], processes: [] };
// 지정한 밀리초만큼 기다리는 Promise를 돌려준다.
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

// 조건이 참이 될 때까지 step 간격으로 다시 읽고, ms를 넘기면 실패한다.
async function until(predicate, ms, step, what) {
    const deadline = Date.now() + ms;
    while (Date.now() < deadline) { if (await predicate()) return true; await sleep(step); } // 매 반복은 실제 프로세스·파일 상태를 다시 읽는다.
    throw new Error('시간 초과: ' + what);
}
// 자식 프로세스를 띄우고 출력을 결과 폴더 로그에 남긴다.
function launch(name, file, args, cwd, env) {
    const out = fs.openSync(path.join(output, name + '.stdout.log'), 'w'), err = fs.openSync(path.join(output, name + '.stderr.log'), 'w');
    const child = spawn(file, args, { cwd, env: { ...process.env, ...env }, stdio: ['ignore', out, err], windowsHide: true });
    const entry = { name, pid: child.pid, exit: null }; report.processes.push(entry);
    child.on('exit', (code, signal) => { entry.exit = code ?? signal; });
    return { child, entry };
}
// CPP가 읽을 원본 게임 사본을 만들고 로컬 서버 설정을 쓴다(smoke-meta-cpp-cross.mjs와 같다).
function prepareGame() {
    const game = path.join(output, 'game');
    fs.cpSync(path.join(project, 'originals'), game, { recursive: true, filter: source => !/[\\/](options\.cfg|fullScreenStateFile\.dat)$/iu.test(source) });
    fs.copyFileSync(cppRoot, path.join(game, 'R.exe'));
    fs.writeFileSync(path.join(game, 'd', 'user.cfg'), `rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort=${basePort}\nrootServerBroadcastPort=${broadcastPort}\n`, 'utf8');
    return game;
}
// CPP stderr의 State 전환 순서(연속 중복 제거)다.
function cppStates() {
    const file = path.join(output, 'cpp.stderr.log'), states = [];
    for (const line of (fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '').split(/\r?\n/u)) { const match = /^State (\d+)/u.exec(line); if (match && states.at(-1) !== Number(match[1])) states.push(Number(match[1])); } // 같은 State 반복은 한 번만 센다.
    return states;
}
// 메인 메뉴 단추를 실제 마우스로 누른다.
async function click(page, label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}

// elecpj 앱, cpppj, DN 프로세스와 화면 변수다.
let app, cpp, dn, page;
try {
    // 시험용 게임 폴더를 준비하고 elecpj 사용자 폴더 경로를 정한다.
    const game = prepareGame(), user = path.join(output, 'Elec', 'UserData');
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    // 사용자·상주 자료 경로를 격리하고 NODE_OPTIONS를 뺀 실행 환경이다.
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'Elec', 'RootPresence') }; delete env.NODE_OPTIONS;
    app = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, 'Elec', 'Profile')], env, timeout: 60000 });
    page = await app.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto(`netstorm-app://game/index.html?fixed=${fixedMs}&mute&lang=en&aspect=4:3`);
    // 고정 시각 프레임 펌프: 한 프레임 진행 → 살아 있는 Rig 기록 → 실제 시간 약 16ms 쉼. 기록은 읽기만 하며 게임 상태를 바꾸지 않는다.
    await page.evaluate(() => {
        const rows = window.__rigRows = [], bits = new DataView(new ArrayBuffer(8)), hex = bytes => Array.from(bytes, value => value.toString(16).padStart(2, '0')).join('');
        // 한 프레임 끝의 Kernel 슬롯을 앞에서부터 읽어 0x70(카메라)·0x90(섬) 필드를 가진 Rig만 고른다.
        const trace = game => {
            const kernel = game._clientKernel, storage = game._surfaceStorage, clock = game._gameClock; if (!kernel || !clock) return;
            const time = clock.time(); bits.setFloat64(0, time.game, true); const timeHex = bits.getBigUint64(0, true).toString(16);
            for (let pid = 1; pid <= 4096; pid += 1) { // Kernel 슬롯 상한까지 읽기만 한다.
                const process = kernel.get(pid); if (!process || typeof process.fields !== 'function') continue;
                const fields = process.fields(), kind = fields.length === 0x70 ? 'camera' : fields.length === 0x90 ? 'island' : null; if (!kind) continue;
                const parent = process.parent >>> 0, raw = kind === 'island' && storage && parent < storage.pool.capacity ? hex(storage.pool.slot(parent)) : '';
                rows.push(['rig', time.number ?? game._fixedFrameCount, timeHex, pid, kind, process.form >>> 0, parent, hex(fields), raw].join('\t'));
            }
            // 메타 26h 배치 전역과 투영 전역은 값이 바뀐 프레임에만 cpppj와 같은 meta 행으로 덧붙인다(float은 비트 16진). CS가 현재가 아니면 건너뛴다.
            const challenge = game._clientChallenge; let geometry, projection, mode;
            try { geometry = challenge.geometry(); projection = challenge.projection(); mode = challenge.geometryMode; } catch { return; }
            const word = new DataView(new ArrayBuffer(4)), f = value => { word.setFloat32(0, value, true); return word.getUint32(0, true).toString(16); }, points = list => list.map(point => f(point[0]) + ',' + f(point[1]) + ';').join('');
            const body = [mode >>> 0, geometry.initialized >>> 0, f(geometry.radii[0]), f(geometry.radii[1]), geometry.width | 0, geometry.height | 0, f(geometry.origin[0]), f(geometry.origin[1]), points(geometry.ring), points(geometry.grid),
                f(projection.camera.sine), f(projection.camera.cosine), f(projection.camera.height), projection.camera.animating >>> 0, projection.calibrated >>> 0, f(projection.referenceHeight), f(projection.referenceScale)].join('\t');
            if (body !== window.__metaLast) { window.__metaLast = body; rows.push(['meta', time.number ?? game._fixedFrameCount, timeHex, body].join('\t')); }
        };
        window.__rigPump = true;
        (async () => { // 앱이 준비되면 펌프를 멈출 때까지 한 프레임씩 진행한다.
            // 게임 객체가 준비될 때까지 50ms 간격으로 기다린다.
            while (!window.netstorm?.stepFixedFrames || !window.netstorm._root) await new Promise(resolve => setTimeout(resolve, 50));
            // 펌프가 켜진 동안 한 프레임씩 진행하며 Rig 상태를 추적한다.
            while (window.__rigPump) { const game = window.netstorm; await game.stepFixedFrames(1); try { trace(game); } catch (error) { window.__rigError = String(error?.stack ?? error); } await new Promise(resolve => setTimeout(resolve, 16)); }
        })();
    });
    await enterMainMenu(page);
    await page.evaluate(({ base, broadcast }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', 'ElecRig'); game._gameData.set('passedDiags', '1'); game._gameData.setInt('gameServerPort', 6799); game._gameData.setInt('rootServerBasePort', base); game._gameData.setInt('rootServerBroadcastPort', broadcast); game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { base: basePort, broadcast: broadcastPort });
    await click(page, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()) || window.netstorm._campaignWorld?.session().loaded === true);
    if (await page.evaluate(() => Boolean(window.netstorm._campaignInputDialogOpen()))) { await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('ElecRig'); await page.keyboard.press('Enter'); }
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    // elecpj의 로컬 검색(next19) → 서버 없음 → 내장 서버 → 메타(33)까지 기다린다.
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x40 / 4] = 0; next[0x44 / 4] = 0xffffffff; });
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: 180000 });
    report.stages.push({ name: 'elec-meta', time: Date.now() });
    // CPP: 메뉴 → 이름 → 고정 시각 Rig 추적 시작 → 로컬 검색. 프레임은 넉넉히 두고 끝에 이 도구가 정리한다.
    const steps = ['20\tclick\tMultiplayer', '40\ttext\tCppRig', '55\tclick\tscreen:480,420', `90\ttest-meta-rig-trace\t${path.join(output, 'cpp-rig.tsv')}`, '100\ttest-local-server-search\tlocal', '650\tclick-if\tOK'];
    fs.writeFileSync(path.join(output, 'cpp-steps.tsv'), steps.join('\n') + '\n', 'utf8');
    // cpppj 실행에 넘길 설정 문자열로, 해상도·포트·Fort·진단 통과 등을 지정한다.
    const settings = `welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;edgeScroll=0;SCREENW=1024;SCREENH=768;currentLanguage=english;registeredSubId=6357011;gameServerPort=6999;rootServerBasePort=${basePort};rootServerBroadcastPort=${broadcastPort};rootServerExe=R.exe;lastMultiplayerFort=CppRig;passedDiags=1`;
    cpp = launch('cpp', cppExe, ['--run', game, '--window', '--no-audio', '--set', settings, '--fixed-frame-ms', String(fixedMs), '--frames', String(cppFrames), '--ui-script', path.join(output, 'cpp-steps.tsv')], game, { NETSTORM_USER_DATA: path.join(output, 'cpp-user') });
    await until(() => { if (cpp.entry.exit !== null) throw new Error('CPP 조기 종료: ' + cpp.entry.exit); return cppStates().includes(33); }, 180000, 300, 'CPP 메타 진입');
    report.stages.push({ name: 'cpp-meta', time: Date.now() });
    await sleep(15000); // 두 쪽의 자기 진입 카메라·섬 하강이 끝날 때까지 기다린다.
    if (withDn) { // 제3 참가자: dotnetpj 실제 시계 Client가 같은 내장 서버를 발견해 메타에 들어온다(2.412 시험 입력).
        // DN이 내장 서버를 검색해 메타에 들어오게 하는 입력 대본이다.
        const script = [ '300\tclick\tMultiplayer', '560\ttext\tDnRig', '580\tkey\tenter', '700\tscript-command\ttest-local-server-search,local', '900\tclick-if\tOK' ].join('\n') + '\n';
        fs.writeFileSync(path.join(output, 'dn-script.txt'), script, 'utf8');
        dn = launch('dn', dnExe, ['--window', '--frames', '2400', '--mute-audio', '--set', `welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;rootServerBasePort=${basePort};rootServerBroadcastPort=${broadcastPort};gameServerPort=6899`, '--ui-script', path.join(output, 'dn-script.txt')], dnDir, { NETSTORM_USER_DATA: path.join(output, 'dn-user') });
        await until(() => dn.entry.exit !== null, 180000, 500, 'DN 실행 끝');
        report.stages.push({ name: 'dn-exit', time: Date.now(), code: dn.entry.exit });
    }
    await sleep(5000);
    report.rigError = await page.evaluate(() => window.__rigError ?? null);
    // 추적 펌프를 끄고 모은 Rig 추적 행을 가져온다.
    const rows = await page.evaluate(() => { window.__rigPump = false; return window.__rigRows.slice(); });
    fs.writeFileSync(path.join(output, 'elec-rig.tsv'), 'netstorm_meta_rig_trace\t1\n' + rows.join('\n') + '\n', 'utf8');
    report.elecRows = rows.length; report.cppRows = fs.existsSync(path.join(output, 'cpp-rig.tsv')) ? fs.readFileSync(path.join(output, 'cpp-rig.tsv'), 'utf8').split('\n').length - 2 : 0;
    report.cppStates = cppStates();
    assert.equal(report.rigError, null); assert.ok(report.elecRows > 0, 'elecpj Rig 행'); assert.ok(report.cppRows > 0, 'CPP Rig 행');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
    report.passed = true;
} catch (error) { report.failure = error.stack ?? String(error); report.passed = false; process.exitCode = 1; }
finally {
    if (app) { try { await page?.evaluate(() => { window.__rigPump = false; }); } catch { /* 이미 닫힌 창이다. */ } try { await app.close(); } catch (error) { report.closeError = String(error); } }
    for (const owned of [cpp, dn]) if (owned && owned.entry.exit === null) { owned.child.kill(); await sleep(500); owned.entry.forced = true; } // 이 도구가 띄운 자식만 정리한다.
    if (cpp) try { for (const line of execFileSync('tasklist', ['/FI', 'IMAGENAME eq R.exe', '/FO', 'CSV', '/NH'], { encoding: 'utf8' }).split(/\r?\n/u)) report.leftRoot = (report.leftRoot ?? '') + line; } catch { /* 조회 실패는 기록만 생략한다. */ }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ passed: report.passed, elecRows: report.elecRows, cppRows: report.cppRows, cppStates: report.cppStates, stages: report.stages.map(stage => stage.name), failure: report.failure?.split('\n')[0] ?? null }));
}
