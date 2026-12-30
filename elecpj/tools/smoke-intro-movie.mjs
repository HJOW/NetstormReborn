// 실제 창에서 첫 실행 인트로, 건너뛰기, 봤음 저장, 메인 메뉴 Intro 단추를 검사하고 화면을 남긴다. (2026-12-26 E3035)
// 사용: node elecpj/tools/smoke-intro-movie.mjs <새 결과 폴더> [english|korean|japanese|german|french|spanish] [full] [너비x높이]. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
//   full을 주면 건너뛰지 않고 끝까지(약 2분 6초) 재생해 자연 종료를 확인한다. NETSTORM_TEST_EXE에 배포본 실행 파일을 주면 그 배포본을 검사한다.
/* global window */
import { SmackerDecoder } from '../src/platform/smacker-decoder.js';
import cues from '../../assets/intro-subtitles.json' with { type: 'json' };
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'intro-' + Date.now())), user = path.join(output, 'UserData'), language = process.argv[3] || 'english', full = process.argv.includes('full'), packaged = process.env.NETSTORM_TEST_EXE || '';
const size = process.argv.find(value => /^\d+x\d+$/u.test(value)), number = { english: 1, korean: 2, japanese: 3, german: 4, french: 5, spanish: 6 }[language]; if (!number) throw new Error('지원하지 않는 검사 언어입니다.');
if (fs.existsSync(output)) throw new Error('새 인트로 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 격리된 사용자 폴더에 언어와 첫 인트로 재생 설정을 저장한다.
const options = new OptionsFileStore(user); options.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: number, welcomeGiven: 1, tellTips: 0, autoDemo: 1 } }));
// 화면 크기 인자가 있으면 해상도를 설정하고 1280을 넘으면 업스케일링도 켠다.
if (size) { const [width, height] = size.split('x').map(Number); options.setDisplay(width, height, true); if (width > 1280) options.setUpscale(true); }

// 검사 조건과 오류, 재생 표본을 담는 보고서와 앱 핸들이다.
const report = { output, language, full, packaged, size: size || '', errors: [], consoleErrors: [], external: [], result: { samples: [], exits: [] } }; let application;
// 앱을 띄우고 '클릭하여 시작'까지 기다린다. 자동화 실행도 첫 인트로를 틀게 한다.
async function launch() {
    application = await electron.launch({ executablePath: packaged || require('electron'), args: packaged ? [] : [root], env: { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_PLAY_INTRO: '1' }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/u.test(request.url())) report.external.push(request.url()); });
    // 시작 그림은 클릭으로 건너뛰지 않고 자연히 지나가게 둔다.
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); return page;
}
// 인트로 확장 기능의 현재 재생 상태를 읽는 함수다.
const status = page => page.evaluate(() => window.netstorm.platform.extensions.invoke('intro.status', () => null, window.netstorm));
// 재생 프레임이 지정 값 이상이 될 때까지 기다리는 함수다.
const reach = (page, frame) => page.waitForFunction(value => (window.netstorm.platform.extensions.invoke('intro.status', () => null, window.netstorm)?.frame ?? -1) >= value, frame);
// 인트로가 끝나고 메인 메뉴가 될 때까지 기다리는 함수다.
const ended = page => page.waitForFunction(() => !window.netstorm.platform.extensions.invoke('intro.active', () => false, window.netstorm) && window.netstorm.state === 'mainMenu');
// 장식용을 제외한 게임 캔버스를 가리키는 함수다.
const canvas = page => page.locator('canvas:not([aria-hidden="true"])').first();
// 표시 프레임과 소리 재생 시각을 대조할 때 실제 영어 파일의 프레임 간격을 쓴다.
const frameSeconds = new SmackerDecoder(fs.readFileSync(path.resolve(root, '../cpppj/assets/MOVIE/englishintro2x.smk'))).info.frameSeconds;
// 실제 출력 캔버스의 하단 여백을 읽어 잉크가 있는 가로줄의 범위와 표시 시계를 확인한다.
async function checkCaption(page) {
    const sample = await page.evaluate(() => {
        const app = window.netstorm, layout = app._layout;
        const { canvasWidth: width, canvasHeight: height, logicalWidth, logicalHeight } = layout;
        const top = Math.ceil((Math.trunc((logicalHeight - 320) / 2) + 320) * height / logicalHeight);
        const data = app.canvas.getContext('2d').getImageData(0, top, width, height - top).data;
        const state = app.platform.extensions.invoke('intro.status', () => null, app);
        let left = width, right = -1, first = height, last = -1, rows = 0, previous = -5;
        // 밝은 글자가 찍힌 행과 줄 사이의 빈 공간을 세어 줄 수를 구한다.
        for (let y = top; y < height; y += 1) {
            // 영상과 접한 첫 줄부터 여백 끝까지 흰색 글자만 찾는다.
            for (let x = 0; x < width; x += 1) {
                if (data[((y - top) * width + x) * 4] < 180) continue;
                if (y > previous + 3) rows += 1;
                previous = y;
                left = Math.min(x, left); right = Math.max(x, right);
                first = Math.min(first, y); last = y;
            }
        }
        return { state, width, height, logicalWidth, logicalHeight, top, left, right, first, last, rows };
    });
    const { state, width, height, first, last, top, left, right, rows } = sample;
    const cue = cues.find(item => item.startFrame <= state.frame && state.frame < item.endFrame);
    const expected = cue?.[language]?.split('\n').length ?? 0;
    report.result.samples.push(sample);
    assert.equal(rows, expected, JSON.stringify(sample));
    if (expected) {
        assert.ok(first > top && last < height - 1 && left > 0 && right < width - 1);
        assert.ok(Math.abs(left + right - width) < width * 0.04);
    }
    assert.ok(Math.abs(state.position - state.frame * frameSeconds) < 0.15);
}

// 검사한 창을 닫고 실제 프로세스의 반납 시간과 종료 코드를 기록한다.
async function closeApp() {
    const processHandle = application.process(), start = Date.now();
    await application.close();
    report.result.exits.push({ ms: Date.now() - start, code: processHandle.exitCode });
    application = null;
    assert.equal(processHandle.exitCode, 0);
}

// 메인 메뉴 단추를 실제 마우스로 누른다.
async function clickButton(page, slot) {
    const point = await page.evaluate(index => { const app = window.netstorm, button = app._mainMenu.slots[index], box = button.bounds(), rect = app.canvas.getBoundingClientRect(), x = box.left !== undefined ? (box.left + box.right) / 2 : box.x + box.width / 2, y = box.top !== undefined ? (box.top + box.bottom) / 2 : box.y + box.height / 2; return { x: rect.left + x * rect.width / app._mainMenu.width, y: rect.top + y * rect.height / app._mainMenu.height }; }, slot);
    await page.mouse.click(point.x, point.y);
}
// 메인 메뉴 슬롯의 단추 이름들을 읽는 함수다.
const labels = page => page.evaluate(() => window.netstorm._mainMenu.slots.map(slot => slot?.label ?? null));

try {
    // 앱을 띄워 '클릭하여 시작'을 누르고 누른 시각을 기록한다.
    let page = await launch(); const clicked = Date.now(); await canvas(page).click();
    {
        // 현지 영상이 없는 네 언어는 영어 대체 영상에 자막을 그린다.
        await reach(page, 0); assert.equal((await status(page)).name, (language === 'german' ? 'german' : 'english') + 'intro2x.smk'); report.result.openMs = Date.now() - clicked; assert.equal(options.getIntroSeen(), true); await reach(page, 22); await checkCaption(page);
        await reach(page, 106); await checkCaption(page);
        // 106프레임 이후의 재생 상태와 시각을 첫 표본으로 잡고 4초 기다린다.
        const first = await status(page), at = Date.now(); await page.screenshot({ path: path.join(output, 'intro.png') }); await page.waitForTimeout(4000);
        // 4초 뒤 표본에서 재생 위치가 실제 경과 시간만큼 진행했는지 소리 시계로 확인한다.
        const second = await status(page), elapsed = (Date.now() - at) / 1000; report.result.play = { first, second, elapsed, moved: second.position - first.position }; assert.equal(second.clock, 'audio'); assert.ok(Math.abs(second.position - first.position - elapsed) < 0.35, '소리 시계와 실제 시간');
        assert.equal(await page.evaluate(() => window.netstorm.state), 'clickToStart'); assert.equal(await page.evaluate(() => window.netstorm._audio.musicMuteDepth), 1);
        await reach(page, 280); await checkCaption(page);
        if (full) {
            // 나머지 대사도 실제 소리 시계가 각 구간 안에 들어왔을 때 검사한다.
            for (const cue of cues.filter(item => item.startFrame > 280)) {
                await reach(page, cue.startFrame + 2); await checkCaption(page);
                await reach(page, cue.endFrame + 1); await checkCaption(page);
            }
            await page.waitForFunction(() => !window.netstorm.platform.extensions.invoke('intro.active', () => false, window.netstorm), null, { timeout: 150000 });
            report.result.naturalMs = Date.now() - clicked;
        }
        else await page.keyboard.press('Escape');
        await ended(page); assert.deepEqual(await labels(page), ['Campaign', 'Multiplayer', 'Demo', 'Help', 'Edit', 'Intro', 'Credits', 'Options', 'Quit']);
        await page.mouse.move(3, 3); await page.waitForTimeout(2500); assert.equal(await page.evaluate(() => Boolean(window.netstorm._campaignWorld)), false, '영상 뒤 데모가 바로 시작되지 않음'); await page.screenshot({ path: path.join(output, 'menu.png') });
        assert.deepEqual(await page.evaluate(() => [window.netstorm._audio.musicMuteDepth, window.netstorm._audio.currentMusic !== null, window.netstorm._gameClock.paused()]), [0, true, false]);
        // 메뉴의 Intro 단추로 다시 재생해 22프레임에서 오른쪽 클릭 건너뛰기를 확인한다.
        await clickButton(page, 5); await reach(page, 22); await checkCaption(page); const again = await status(page); assert.equal(again.phase, 'playing'); await page.mouse.click(400, 300, { button: 'right' }); await ended(page);
        await page.waitForTimeout(300); await clickButton(page, 7); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.popup)); await page.screenshot({ path: path.join(output, 'menu-options.png') }); // 끝낸 뒤 메뉴가 입력을 받는다.
    }
    await closeApp();
    page = await launch(); await canvas(page).click(); await page.waitForFunction(() => window.netstorm.state === 'mainMenu'); assert.equal(await status(page), null, '두 번째 실행은 자동 재생하지 않음'); assert.equal(options.getIntroSeen(), true);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await closeApp(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
