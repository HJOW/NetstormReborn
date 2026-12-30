// 실제 영어/한국어 메뉴의 초기화 확인·취소·종료·재실행 최초 상태를 검사한다. AGENTS 창 실행 규칙을 먼저 적용한다.
// 사용: npm --prefix elecpj run build 후 node elecpj/tools/smoke-reset-all.mjs. 별도 UserData만 변경한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 실제 Electron/Playwright와 제품 파일 저장소다. 게임/원본/사용자 Saved Games를 공유하지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(import.meta.url);
const { _electron: electron } = createRequire(path.join(root, '..', 'webpj', 'package.json'))('playwright');
const executablePath = require('electron');
const { OptionsFileStore } = require('../main/options-file-store.js');
const output = fs.mkdtempSync(path.join(root, 'out', 'reset-'));
const report = { output, cases: [], ok: false };
// 검사 중 실행한 Electron 앱과 페이지의 참조다.
let application, page;

// 실제 조작부 좌표를 화면 좌표로 바꾸어 누른다. 확인 토큰/게임 상태를 강제로 설정하지 않는다.
async function click(label) {
    await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
    const point = await page.evaluate((text) => {
        const app = window.netstorm, control = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + control.x * rect.width / app._layout.logicalWidth, y: rect.top + control.y * rect.height / app._layout.logicalHeight };
    }, label);
    await page.mouse.click(point.x, point.y);
}

// 사례마다 같은 파일 루트로 새 프로세스를 띄운다. 오류/브라우저 대화상자는 모두 보고서에 남긴다.
async function launch(dataRoot, result) {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => result.errors.push(String(error)));
    page.on('console', (message) => { if (message.type() === 'error') result.errors.push(message.text()); });
    page.on('dialog', (dialog) => { result.dialogs.push(dialog.message()); dialog.dismiss(); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
}

try {
    // 영어·한국어 각각의 실제 확인/취소와 같은 저장소 재실행을 검사한다.
    for (const language of ['english', 'korean']) {
        // 이번 언어의 결과 기록과 격리 사용자 자료, 저장 폴더 경로이다.
        const result = { language, errors: [], dialogs: [] }, dataRoot = path.join(output, language, 'UserData'), saves = path.join(dataRoot, 'Saves');
        report.cases.push(result);
        // 초기화 전 설정과 진행 상황을 미리 써 넣을 저장소를 연다.
        const store = new OptionsFileStore(dataRoot);
        store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: language === 'korean' ? 2 : 1, soundVolume: 2, welcomeGiven: 1, tellTips: 0, autoDemo: 0, longPressRightClick: 0, longPressRightClickMs: 3000 } }));
        store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneResetProbe: '1' } }));
        // 초기화로 지워지는지 볼 시험용 MOD 패키지이다.
        const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.reset-native', name: 'Reset native', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': 'export default function(){}' } };
        store.setItem('netstorm.mods.v0', JSON.stringify({ version: 1, mods: [{ package: JSON.stringify(pkg), enabled: false, lastError: null }] }));
        // 초기화 범위의 상태 파일과 범위 밖의 자료를 함께 배치한다.
        // 초기화 전용 비정규 시험 파일은 정상 메뉴 진입 뒤 작성해 시작 복구 거절 시험과 섞지 않는다.
        for (const directory of ['CustomMaps', 'Captures', 'logs']) { fs.mkdirSync(path.join(dataRoot, directory), { recursive: true }); fs.writeFileSync(path.join(dataRoot, directory, 'keep.txt'), 'keep'); }
        // 현재 언어의 옵션, 모두 초기화, 취소, 확인 단추 문구를 정한다.
        const options = language === 'korean' ? '옵션' : 'Options', reset = language === 'korean' ? '모두 초기화' : 'Reset All', cancel = language === 'korean' ? '취소' : 'Cancel', confirm = language === 'korean' ? '초기화' : 'Reset All';
        await launch(dataRoot, result); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
        // 초기화 때 지워질 상태 파일과 남아야 할 keep.bin을 저장 폴더에 만든다.
        for (const name of ['!state.dat', 'fullscreenStateFile.dat', '!rootservers.dat', '!state.dat.lan', '!state.dat.lan.next', '!state.dat.lan.prev', 'keep.bin']) fs.writeFileSync(path.join(saves, name), name);
        await click(options); await click(reset);
        await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.length === 2);
        result.confirmText = await page.evaluate(() => window.netstorm._mainMenu.dialog.content.styleText);
        assert.ok(result.confirmText.includes(language === 'korean' ? '초기화 후 게임을 종료합니다.' : 'The game will close after resetting.'));
        await page.screenshot({ path: path.join(output, language + '-confirm.png') });
        await click(cancel); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
        result.cancelled = await page.evaluate(() => ({ volume: window.netstorm._settings.get('soundVolume'), progress: window.netstorm._progress.get('DoneResetProbe'), mods: window.netstorm._mods.store.list().length, longPress: window.netstorm._settings.get('longPressRightClick'), longPressMs: window.netstorm._settings.get('longPressRightClickMs') }));
        assert.deepEqual(result.cancelled, { volume: 2, progress: '1', mods: 1, longPress: 0, longPressMs: 3000 });
        assert.ok(fs.existsSync(path.join(saves, '!state.dat')));
        await click(options); await click(reset); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.length === 2);
        // 확인을 눌러 앱이 30초 안에 종료하는지 기다린다.
        const closed = application.waitForEvent('close', { timeout: 30000 }); await click(confirm); await closed; application = null;
        assert.equal(fs.readFileSync(path.join(saves, 'options.cfg')).length, 0);
        assert.deepEqual(fs.readdirSync(saves).sort(), ['keep.bin', 'options.cfg']);
        // 사용자 맵, 캡처, 로그 폴더의 파일이 초기화 뒤에도 남았는지 확인한다.
        for (const directory of ['CustomMaps', 'Captures', 'logs']) assert.equal(fs.readFileSync(path.join(dataRoot, directory, 'keep.txt'), 'utf8'), 'keep');
        result.exited = true;
        await launch(dataRoot, result);
        result.restarted = await page.evaluate(() => ({ volume: window.netstorm._settings.get('soundVolume'), welcome: window.netstorm._settings.get('welcomeGiven'), progress: window.netstorm._progress.snapshot(), mods: window.netstorm._mods.store.list().length, longPress: window.netstorm._settings.get('longPressRightClick'), longPressMs: window.netstorm._settings.get('longPressRightClickMs') }));
        assert.deepEqual(result.restarted, { volume: 5, welcome: 0, progress: {}, mods: 0, longPress: 1, longPressMs: 1500 });
        await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
        assert.equal(await page.evaluate(() => window.netstorm._gameData.currentTell), 'Welcome');
        await page.screenshot({ path: path.join(output, language + '-welcome.png') });
        await application.close(); application = null;
        assert.deepEqual(result.errors, []); assert.deepEqual(result.dialogs, []); result.ok = true;
    }
    report.ok = true;
} catch (error) {
    report.failure = error.stack || String(error); process.exitCode = 1;
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n'); console.log(JSON.stringify(report));
}
