// 신규 세 언어의 실제 선택/저장/새로고침·공식31미션 첫 안내와 세 화면비 배치를 검사한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
// 원본에서 웹이 지원하는31경로다. 안내의 시작/다음이나 목표/승리 조작은 수행하지 않는다.
const MISSIONS = ['Tutorial1','Tutorial2','Tutorial3','Tutorial4','Tutorial5','Tutorial6','TheWarBegins','MasterOfWhirligigs','SaveTheIsland','FragileFortune','ThunderingPower','DissolvedAlliance','TheNoose','RainVsRain','RunForIt','GuardMyBack','Surrounded','BreakingThrough','ToTheRescue','Vicious','EnemyTerritory','FinalConfrontation','bc1menu76','bc2bridging76','bc3acid_bar76','bc4bow_rush76','bc5walkers76','bc6mows76','bc7sun_bars76','bc8fury76','bc9ssun_bars76'];

// 원래 Canvas UI의 논리 제어점에서 실제 마우스 입력을 제출한다.
async function clickLabel(page, label) {
    await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
    const point = await page.evaluate((text) => {
        const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
    }, label);
    await page.mouse.click(point.x, point.y, { delay: 40 });
}
// 사용자 클릭·실제 원본 타이틀을 거쳐 메뉴까지 기다린다.
async function enterMenu(page) {
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 });
    await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 90000 });
}

for (const [language, locale, choice, own, number] of [['german','de-DE','German','Deutsch',4],['french','fr-FR','French','Français',5],['spanish','es-MX','Spanish','Español',6]]) {
    // 브라우저의 실제 선호 언어를 언어마다 독립적으로 주입한다.
    test.describe(language, () => {
        test.use({ locale });
        test('선택/자동감지/저장/재실행과31첫안내·세화면비', async ({ page }, info) => {
            test.setTimeout(600000);
            const errors = [], rows = [], network = [];
            page.on('pageerror', (error) => errors.push(error.message));
            page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
            page.on('request', (request) => { if (!request.url().startsWith('http://localhost:9803/')) network.push(request.url()); });
            await page.addInitScript(() => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })); });
            await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3'); await enterMenu(page);
            expect(await page.evaluate(() => window.netstorm.options.language)).toBe(language);
            // 명시 URL 영어가 자동 감지보다 우선하며 선택 뒤 실제 새로고침이 저장값을 사용한다.
            await page.goto('/?lang=en&aspect=4:3'); await enterMenu(page);
            await clickLabel(page, 'Options'); await clickLabel(page, 'Language');
            await Promise.all([page.waitForEvent('framenavigated', { predicate: (frame) => frame === page.mainFrame() }), clickLabel(page, choice)]);
            await enterMenu(page);
            expect(await page.evaluate(() => JSON.parse(localStorage.getItem('netstorm.settings')).values.language)).toBe(number);
            expect(new URL(page.url()).searchParams.has('lang')).toBe(false);
            const labels = await page.evaluate(() => ({ options: window.netstorm._resources.translate('Options'), language: window.netstorm._resources.translate('Language') }));
            await clickLabel(page, labels.options); await clickLabel(page, labels.language);
            expect(await page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.filter((item) => item.checked).map((item) => item.label))).toEqual([own]);
            await page.screenshot({ path: info.outputPath('language-menu.png') });
            await clickLabel(page, own);
            // 제품 추가 본문과 도움말도 같은 실제 창/글꼴로 연다.
            for (const target of ['Credits','Patch1101.Credits','About','Patch1101.ResetAll']) {
                await page.evaluate((name) => window.netstorm._openTell(name), target);
                await page.screenshot({ path: info.outputPath(target.replaceAll('.', '-') + '.png') });
            }
            // 초기화 확인 창은 실제 취소 입력으로 닫아 원래 모달의 시계 정지도 함께 반납한다.
            await page.keyboard.press('Escape');
            await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
            for (const mission of MISSIONS) {
                // 이전 미션을 정상 반납하고 실제 안내가 준비된 시점까지만 진행한다.
                await page.evaluate(() => window.netstorm._leaveCampaignMission());
                await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._clientGuide.current());
                await page.evaluate((name) => window.netstorm._beginCampaignFromDialog(name), mission);
                await page.waitForFunction((name) => {
                    const app = window.netstorm, current = app._clientGuide.current();
                    return current?.script.name.toLowerCase() === name.toLowerCase() && Boolean(app._campaignWorld?.session().localConnectionReady()) && Boolean(app._mainMenu.dialog);
                }, mission, { timeout: 60000 });
                const state = await page.evaluate(() => {
                    const app = window.netstorm, dialog = app._mainMenu.dialog;
                    // 원본 단어 배치는 줄 끝 공백까지 폭에 넣는다. 빈 픽셀을 제외한 표시 문자의 실제 폭을 별도로 검사한다.
                    const visibleWidths = dialog.body.softLines.map((line) => {
                        let width = line.width;
                        // 줄 끝에서부터 조각을 거꾸로 훑어 끝 공백 폭을 뺀다.
                        for (let index = line.fragments.length - 1; index >= 0; index -= 1) {
                            const fragment = line.fragments[index]; if (fragment.picture) break;
                            let end = fragment.bytes.length;
                            // 조각 끝의 공백 바이트를 제외한 길이를 구한다.
                            while (end > 0 && fragment.bytes[end - 1] === 0x20) end -= 1;
                            if (end === fragment.bytes.length) break;
                            width -= dialog.body.fonts.measure(fragment.bytes, fragment.context).width - (end ? dialog.body.fonts.measure(fragment.bytes.subarray(0, end), fragment.context).width : 0);
                            if (end) break;
                        }
                        return width;
                    });
                    return { mission: app._clientGuide.current().script.name, language: app._gameData.language, x: dialog.x, width: dialog.width, logicalWidth: app._layout.logicalWidth, maxLine: dialog.body.maximumWidth(), visibleMaxLine: Math.max(0, ...visibleWidths), bodyWidth: dialog.body.baseWidth };
                });
                rows.push(state); fs.writeFileSync(info.outputPath('initial-missions.json'), JSON.stringify(rows, null, 2));
                expect(state.language).toBe(language); expect(state.x).toBeGreaterThanOrEqual(0); expect(state.x + state.width).toBeLessThanOrEqual(state.logicalWidth); expect(state.visibleMaxLine).toBeLessThanOrEqual(state.bodyWidth);
                if (mission === 'Tutorial1') {
                    await page.evaluate(() => window.netstorm.setAspect('auto'));
                    // 세 가지 화면 크기로 바꿔 가며 첫 안내 화면을 캡처한다.
                    for (const [width, height] of [[1280,720],[1280,800],[1024,768]]) {
                        await page.setViewportSize({ width, height });
                        await page.waitForFunction(({ width, height }) => window.netstorm._layout.logicalWidth === width && window.netstorm._layout.logicalHeight === height, { width, height });
                        await page.screenshot({ path: info.outputPath(`first-${width}-${height}.png`) });
                    }
                }
            }
            await page.evaluate(() => window.netstorm._leaveCampaignMission()); await page.reload(); await enterMenu(page);
            expect(await page.evaluate(() => window.netstorm._gameData.language)).toBe(language);
            expect(errors).toEqual([]); expect(network).toEqual([]); expect(rows).toHaveLength(31);
            // 배포 경로/브라우저/배율 근거를 같은 실제 실행에서 보존한다.
            const environment = await page.evaluate(() => ({ userAgent: navigator.userAgent, platform: navigator.platform, devicePixelRatio: window.devicePixelRatio, width: window.innerWidth, height: window.innerHeight }));
            fs.writeFileSync(info.outputPath('results.json'), JSON.stringify({ language, rows, errors, network, environment }, null, 2));
        });
    });
}
