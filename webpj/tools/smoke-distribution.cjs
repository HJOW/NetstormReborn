// 압축을 푼 웹 배포본을 그대로 정적 서버로 열어 공개 자산 목록·진입·언어·생산 비용 경계를 Chromium 으로 확인한다.
// 사용: node webpj/tools/smoke-distribution.cjs <압축 해제 폴더> <새 결과 폴더>. (2026-12-23 WB04-E2944, WB/EL-CP1546-3)
/* global window */
'use strict';

// 파일을 읽는 모듈이다.
const fs = require('node:fs');
// 번들 진입 경로를 만드는 경로 모듈이다.
const path = require('node:path');
// 엄격 비교 단언 모듈이다.
const assert = require('node:assert/strict');
// 자산 해시를 계산하는 모듈이다.
const crypto = require('node:crypto');
// 파일 경로를 file URL 로 바꾸는 함수이다.
const { pathToFileURL } = require('node:url');
// 배포본을 여는 Playwright 의 Chromium 이다.
const { chromium } = require('@playwright/test');
// 압축을 푼 배포본을 제공할 정적 서버 생성 함수이다.
const { createStaticServer } = require('../server.js');

// 검사 전용 로컬 포트다(개발 서버 9803 과 겹치지 않는다).
const PORT = 9813;

// 배포본의 manifest.json 에 적힌 모든 파일이 같은 크기·SHA-256 으로 들어 있는지 확인하고 개수를 돌려준다.
function checkManifest(root) {
    const manifest = JSON.parse(fs.readFileSync(path.join(root, 'data', 'manifest.json'), 'utf8'));
    // 항목마다 실제 파일의 크기와 해시를 비교한다.
    for (const file of manifest.files) {
        const bytes = fs.readFileSync(path.join(root, 'data', file.path));
        assert.equal(bytes.length, file.size, `${file.path} 크기`);
        assert.equal(crypto.createHash('sha256').update(bytes).digest('hex'), file.sha256, `${file.path} 해시`);
    }
    return manifest.files.length;
}

// 배포본을 서버로 열고 생산 경계 여섯 건과 한국어 진입을 차례로 확인해 결과 JSON 을 남긴다.
async function main() {
    const [directoryArgument, outputArgument] = process.argv.slice(2);
    if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
    const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument);
    fs.mkdirSync(output);
    const repository = path.resolve(__dirname, '..', '..');
    const { runUnitCostUi } = await import(pathToFileURL(path.join(repository, 'tools', 'testing', 'unit-cost-ui.mjs')));
    const { enterMainMenu } = await import(pathToFileURL(path.join(repository, 'tools', 'testing', 'enter-main-menu.mjs')));
    const report = { directory, manifestFiles: checkManifest(directory), production: [], korean: null, errors: [], externalHttp: [] };
    const server = createStaticServer('/', { rootDirectory: directory });
    await new Promise((resolve) => server.listen(PORT, '127.0.0.1', resolve));
    const base = `http://127.0.0.1:${PORT}/`;
    const browser = await chromium.launch();
    // 사례마다 저장 상태가 섞이지 않는 새 컨텍스트를 만들고 오류·외부 요청을 모은다.
    const open = async () => {
        const context = await browser.newContext({ viewport: { width: 1024, height: 768 }, locale: 'en-US' });
        const page = await context.newPage();
        page.setDefaultTimeout(120000);
        // 기존 생산 검사(webpj/e2e)처럼 첫 실행 안내·팁·소리·자동 시연만 미리 끈다.
        await page.addInitScript(() => window.localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } })));
        page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
        page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
        page.on('response', (response) => { if (response.status() >= 400) report.errors.push(`${response.status()} ${response.url()}`); });
        // 배포 서버가 아닌 곳으로 가는 요청은 외부 접속으로 기록한다(글꼴 CDN 은 AGENTS 가 정한 웹 글꼴 경로다).
        page.on('request', (request) => { const url = request.url(); if (/^https?:/iu.test(url) && !url.startsWith(base) && !/^https:\/\/fonts\.(googleapis|gstatic)\.com\//u.test(url)) report.externalHttp.push(url); });
        return { context, page };
    };
    try {
        // 두 타입의 부족(199·299)·정확(200·300)·초과(201·301) 잔액을 독립 페이지에서 확인한다.
        for (const [type, amounts] of [[71, [199, 200, 201]], [78, [299, 300, 301]]]) {
            // 잔액마다 새 페이지를 쓴다.
            for (const amount of amounts) {
                const { context, page } = await open();
                report.production.push(await runUnitCostUi(page, { url: `${base}?fixed=25&aspect=4:3&lang=english`, type, amount }));
                await context.close();
            }
        }
        // 해당 언어: 한국어 진입 뒤 캠페인 Tutorial5 에 들어가 화면 언어와 첫 안내를 기록한다.
        const { context, page } = await open();
        await page.goto(`${base}?title=1&mute&aspect=4:3&lang=korean`);
        await enterMainMenu(page);
        await page.screenshot({ path: path.join(output, 'korean-menu.png') });
        await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial5'));
        await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && Boolean(window.netstorm._mainMenu.dialog));
        report.korean = await page.evaluate(() => ({ language: window.netstorm._gameData.language, buttons: window.netstorm._mainMenu.dialog.buttons.map((button) => button.label) }));
        assert.equal(report.korean.language, 'korean');
        await page.screenshot({ path: path.join(output, 'korean-mission.png') });
        await context.close();
        assert.deepEqual(report.errors, []);
        assert.deepEqual(report.externalHttp, []);
    } catch (error) {
        report.failure = error.stack ?? error.message;
        throw error;
    } finally {
        await browser.close();
        server.close();
        fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
        console.log(JSON.stringify(report, null, 1));
    }
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
