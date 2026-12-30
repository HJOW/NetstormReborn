// 실제 Electron의 같은 Tutorial1 고정 프레임을 캐시 miss/hit 두 프로세스에서 비교한다. AGENTS 창 실행 규칙을 먼저 적용한다.
// 사용: npm --prefix elecpj run build 후 node elecpj/tools/smoke-color-cache.mjs. 원본/오라클은 변경하지 않는다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 고유 사용자 루트와 실제 제품/자동화 도구다. 같은 Cache만 두 프로세스가 순서대로 공유한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(import.meta.url);
const { _electron: electron } = createRequire(path.join(root, '..', 'webpj', 'package.json'))('playwright');
const { installSilentAudioSink } = require('../../webpj/e2e/silent-audio-sink.js');
const { OptionsFileStore } = require('../main/options-file-store.js');
const executablePath = require('electron');
const output = fs.mkdtempSync(path.join(root, 'out', 'color-cache-'));
const dataRoot = path.join(output, 'UserData'), cacheFile = path.join(dataRoot, 'Cache', '!color.dat');
const report = { output, cases: [], ok: false };
const store = new OptionsFileStore(dataRoot);
store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, language: 1 } }));
// 검사 중 실행한 Electron 앱과 페이지의 참조다.
let application, page;

// 바이트 동일성은 그림 압축이나 스크린샷 메타데이터에 의존하지 않는다.
const hash = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');

// 논리 픽셀/팔레트/Session 덤프를 실제 앱에서 가져온다. 다른 스테이지나 목표 완료 상태를 조작하지 않는다.
async function capture(frame, label) {
    const state = await page.evaluate(() => {
        const app = window.netstorm, surface = app._surface, palette = app._clientPaletteScreen.palette();
        return { width: surface.width, height: surface.height, pixels: Array.from(surface.pixels), palette: Array.from(new Uint8Array(palette.buffer, palette.byteOffset, palette.byteLength)), dump: app.sessionDump() };
    });
    const pixels = Buffer.from(state.pixels), palette = Buffer.from(state.palette);
    fs.writeFileSync(path.join(output, `${label}-${frame}.pixels.bin`), pixels); fs.writeFileSync(path.join(output, `${label}-${frame}.palette.bin`), palette);
    fs.writeFileSync(path.join(output, `${label}-${frame}.tsv`), state.dump, 'utf8');
    await page.screenshot({ path: path.join(output, `${label}-${frame}.png`) });
    return { width: state.width, height: state.height, pixels: hash(pixels), palette: hash(palette), dump: state.dump };
}

try {
    // 최초 생성과 기존 파일의 정상 읽기를 동일한 25ms 입력/시계 순서로 비교한다.
    for (const label of ['miss', 'hit']) {
        // 이번 실행의 라벨과 오류를 담는 결과 항목이다.
        const result = { label, errors: [] }; report.cases.push(result);
        application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
        page = await application.firstWindow(); page.setDefaultTimeout(120000);
        page.on('pageerror', (error) => result.errors.push(String(error)));
        page.on('console', (message) => { if (message.type() === 'error') result.errors.push(message.text()); });
        await installSilentAudioSink(page);
        await page.goto('netstorm-app://game/index.html?fixed=25&originalTutorialPresentation=1&aspect=4:3&title=1&lang=english');
        await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
        await page.evaluate(() => window.netstorm._prepareCampaignAudio());
        // 메인 메뉴에 도달할 때까지 진행한 프레임 수다.
        let frames = 0;
        while (await page.evaluate(() => window.netstorm.state) !== 'mainMenu' && frames < 1000) { await page.evaluate(() => window.netstorm.stepFixedFrames(1)); frames += 1; } // 비동기 준비를 진행시키면서 정확히 시작 그림 프레임만 센다.
        assert.equal(frames, 360); result.titleFrames = frames;
        await page.evaluate(() => { window.netstorm.stepFixedFrames(1); window.netstorm._beginCampaignFromDialog('Tutorial1'); });
        await page.evaluate(() => window.netstorm.stepFixedFrames(89)); result.load = await capture(90, label);
        await page.evaluate(() => window.netstorm.stepFixedFrames(40)); result.start = await capture(130, label);
        result.cache = { bytes: fs.statSync(cacheFile).size, hash: hash(fs.readFileSync(cacheFile)), modified: fs.statSync(cacheFile).mtimeMs };
        assert.equal(result.cache.bytes, 2304); assert.deepEqual(result.errors, []);
        await application.close(); application = null;
    }
    assert.deepEqual(report.cases[1].load, report.cases[0].load); assert.deepEqual(report.cases[1].start, report.cases[0].start);
    assert.deepEqual(report.cases[1].cache, report.cases[0].cache);
    report.ok = true;
} catch (error) {
    report.failure = error.stack || String(error); process.exitCode = 1;
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ ok: report.ok, output, failure: report.failure, cases: report.cases.map(({ label, errors, cache, titleFrames }) => ({ label, errors, cache, titleFrames })) }));
}
