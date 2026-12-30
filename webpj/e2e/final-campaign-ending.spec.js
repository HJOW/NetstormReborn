// 11.01 최종 승리 흐름(성공 안내 확인 → 전체 화면 엔딩 → 새 입력 → 메인 메뉴, 완료 진행 보존)을 실제 Chromium 에서 확인한다. (2026-12-18 WB04-E2797)
// 승패 조건은 실제 판정기(`RawMissionOutcome.check`)가 읽는 Player 활성 플래그를 바꿔 만든다. 자연 최종 승리(사용자 확인, UV-6)와는 구별하며 판정 → 대본 구역 안내 창 → 단추 → 엔딩 → 저장은 실제 경로를 쓴다.
// 화면비는 4:3·16:10·16:9, 언어는 영어/한국어 조합으로 돈다. 승리 그림 픽셀은 Node 에서 해독한 원본 GIF 를 최근접으로 늘린 값과 전부 비교한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

// 화면비별 브라우저 크기와 언어별 쿼리/한국어 단추 이름이다.
const VIEWPORTS = { '4:3': { width: 1024, height: 768 }, '16:10': { width: 1280, height: 800 }, '16:9': { width: 1280, height: 720 } };
const CLOSERS = ['Escape', 'Enter', 'Space', 'left', 'right', 'Escape'];

// 최종 미션 앞의 모든 완료 값을 넣어 목록 잠금 없이 시작할 수 있게 한다(설정은 안내·음향을 끄고 시작 팁을 생략한다).
async function prepare(page, { aspect, lang, audio = false }) {
    await page.addInitScript((withAudio) => {
        if (localStorage.getItem('netstorm.progress')) return; // 새로고침 뒤에는 저장 진행을 그대로 쓴다.
        localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: withAudio ? 1 : 0, music: withAudio ? 1 : 0, autoDemo: 0 } }));
        // Tutorial 여섯 개를 완료로 표시할 진행 값을 만든다.
        const done = {}; for (const name of ['Tutorial1', 'Tutorial2', 'Tutorial3', 'Tutorial4', 'Tutorial5', 'Tutorial6']) done[`Done${name}`] = '1';
        localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: done }));
    }, audio);
    await page.setViewportSize(VIEWPORTS[aspect]); await page.goto(`/?aspect=${aspect}${lang === 'ko' ? '&lang=korean' : ''}`);
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 90000 }); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
}

// 논리 좌표의 돌 버튼을 실제 마우스로 누른다.
async function clickLabel(page, label) {
    await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
    const point = await page.evaluate((text) => {
        const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
    }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 열려 있는 안내 창을 마지막(주) 단추로 닫고 게임 시계가 흐를 때까지 반복한다.
async function closeDialogs(page) {
    // 안내 창이 없고 시계가 흐를 때까지 최대 40번 반복해 닫는다.
    for (let index = 0; index < 40; index += 1) {
        const state = await page.evaluate(() => ({ button: window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null, paused: window.netstorm._gameClock.paused() }));
        if (state.button !== null) { await clickLabel(page, state.button); await page.waitForTimeout(500); continue; }
        if (!state.paused) { await page.waitForTimeout(400); if (!(await page.evaluate(() => window.netstorm._gameClock.paused() || Boolean(window.netstorm._mainMenu.dialog)))) return; continue; }
        await page.waitForTimeout(500);
    }
    await page.waitForFunction(() => !window.netstorm._gameClock.paused(), null, { timeout: 20000 });
}

// 이름으로 지정한 캠페인 미션을 목록과 같은 명령으로 시작하고 브리핑을 닫는다.
async function startMission(page, name) {
    await page.evaluate((mission) => window.netstorm._runDialogCommand({ name: 'MissionBegin', argument: mission }), name);
    await waitStarted(page);
    await closeDialogs(page);
}

// 새 미션 World 가 설치돼 시작할 때까지 기다린다(재시작도 진행 창 뒤에 새 World 가 생긴다).
async function waitStarted(page) {
    await page.waitForFunction(() => window.netstorm?._campaignWorld && window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 180000 });
}

// 플레이어 활성 플래그를 지워 판정기가 그 플레이어를 전멸로 보게 한다.
const knockOut = (page, owners) => page.evaluate((targets) => { const records = window.netstorm._campaignWorld.session().playerRecords(); for (const owner of targets) records[owner * 180 + 0x50] = 0; }, owners);
// 진행 저장소의 완료 키 이름(소문자) 목록이다.
const savedDone = (page) => page.evaluate(() => Object.keys(JSON.parse(localStorage.getItem('netstorm.progress') ?? '{}').values ?? {}).filter((key) => /^done/iu.test(key)).map((key) => key.toLowerCase()));
// 엔딩 상태 요약이다.
const endingState = (page) => page.evaluate(() => { const app = window.netstorm; return { armed: app._finalEnding.armed, active: app._finalEnding.active, shown: app._finalEnding.shown, world: Boolean(app._campaignWorld), paused: app._gameClock?.paused() ?? false, dialog: Boolean(app._mainMenu.dialog), state: app.state, song: app._sceneMusic?.selected ?? null }; });

// 앱의 논리 화면 색 번호가 원본 GIF 를 화면 크기에 최근접으로 늘린 것과 같은 픽셀 수를 센다.
async function mismatches(page, image) {
    // 화면 색 번호를 가져와 원본 그림을 늘린 것과 다른 픽셀 수를 센다.
    const surface = await page.evaluate(() => { const s = window.netstorm._surface; let text = ''; for (let i = 0; i < s.pixels.length; i += 32768) text += String.fromCharCode(...s.pixels.subarray(i, i + 32768)); return { width: s.width, height: s.height, data: btoa(text) }; });
    const pixels = Buffer.from(surface.data, 'base64'); let count = 0;
    // 화면의 각 행을 원본 그림의 최근접 행과 대응시켜 비교한다.
    for (let y = 0; y < surface.height; y += 1) {
        const row = Math.floor((y * image.height) / surface.height) * image.width;
        // 행의 픽셀마다 원본 그림과 색 번호가 다르면 개수를 늘린다.
        for (let x = 0; x < surface.width; x += 1) if (pixels[y * surface.width + x] !== image.indices[row + Math.floor((x * image.width) / surface.width)]) count += 1;
    }
    return { count, width: surface.width, height: surface.height };
}

// 승리 그림은 Node 에서 원본 파일을 해독해 기대값으로 쓴다(앱의 그리기와 독립).
async function victoryImage() {
    const { decodeBackgroundGif } = await import('../www/assets/gif.js');
    return decodeBackgroundGif(new Uint8Array(fs.readFileSync(path.join(__dirname, '..', 'www', 'data', 'd', 'victory.gif'))));
}

// 새 페이지의 오류를 모은다.
function collectErrors(page) { const errors = []; page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); }); return errors; }

// 화면비 × 언어 6조합: 성공 안내 확인 → 엔딩 → 지정 입력으로 종료 → 메인 메뉴, 진행 저장과 새로고침 뒤 보존.
let closerIndex = 0;
// 화면비마다 최종 승리 엔딩 검사를 만든다.
for (const aspect of Object.keys(VIEWPORTS)) {
    // 영어와 한국어 각각의 검사를 만든다.
    for (const lang of ['en', 'ko']) {
        // 이번 검사에서 엔딩을 끝낼 입력 방식을 순서대로 하나 고른다.
        const closer = CLOSERS[closerIndex++];
        test(`Final Confrontation ${aspect} ${lang}: 확인 → 전체 화면 엔딩 → ${closer} → 메인 메뉴, 완료 저장 보존`, async ({ page }) => {
            test.setTimeout(600000); const errors = collectErrors(page), image = await victoryImage();
            const audio = aspect === '4:3' && lang === 'en'; // 한 조합은 소리를 켜서 팡파르 재생과 메뉴 곡 복귀를 확인한다.
            await prepare(page, { aspect, lang, audio });
            await startMission(page, 'finalconfrontation');
            expect((await endingState(page)).armed, '성공 전에는 무장하지 않는다').toBe(false);
            await knockOut(page, [2, 3, 4, 5]);
            await expect.poll(async () => (await endingState(page)).armed, { timeout: 20000, message: '성공 안내가 엔딩을 무장한다' }).toBe(true);
            expect(await savedDone(page), '성공 대본이 완료 값을 기록한다').toContain('donefinalconfrontation');
            const label = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label);
            await clickLabel(page, label);
            await expect.poll(async () => (await endingState(page)).active, { timeout: 20000 }).toBe(true);
            const active = await endingState(page);
            expect(active).toMatchObject({ armed: false, shown: true, world: true, paused: true, dialog: false, song: 'fanfare.mus' });
            if (audio) await expect.poll(() => page.evaluate(() => window.netstorm._audio?.currentMusic ?? null), { timeout: 60000, message: '팡파르 재생' }).toBe('fanfare.mus');
            await page.waitForTimeout(1200);
            expect((await endingState(page)).active, '시간이 지나도 자동으로 끝나지 않는다').toBe(true);
            const compared = await mismatches(page, image);
            expect(compared.count, `승리 그림 전체 화면 불일치 픽셀(${compared.width}x${compared.height})`).toBe(0);
            await page.screenshot({ path: `test-results/final-ending-${aspect.replace(':', 'x')}-${lang}.png` });
            // 다른 키·휠은 소비하며 끝내지 않는다. 엔딩 중 화면 크기가 바뀌면 새 크기에 다시 맞춘다.
            await page.keyboard.press('KeyA'); await page.keyboard.press('F1'); await page.mouse.wheel(0, 200);
            expect((await endingState(page)).active).toBe(true);
            await page.setViewportSize(VIEWPORTS[aspect === '4:3' ? '16:9' : '4:3']); await page.waitForTimeout(500);
            expect((await mismatches(page, image)).count, '크기 변경 뒤 다시 맞춘 그림').toBe(0);
            await page.setViewportSize(VIEWPORTS[aspect]); await page.waitForTimeout(500);
            if (closer === 'left' || closer === 'right') {
                const box = await page.locator('canvas').boundingBox();
                await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2, { button: closer, delay: 80 });
            } else await page.keyboard.press(closer);
            await page.waitForFunction(() => !window.netstorm._campaignDisplayActive() && !window.netstorm._campaignWorld && window.netstorm.state === 'mainMenu', null, { timeout: 30000 });
            const after = await endingState(page);
            if (audio) await expect.poll(() => page.evaluate(() => window.netstorm._audio?.currentMusic ?? null), { timeout: 60000, message: '메뉴 곡 복귀' }).toBe('ser22.mus');
            expect(after).toMatchObject({ armed: false, active: false, shown: false, world: false, paused: false });
            expect(await page.title()).not.toContain('Final Confrontation'); // 메뉴 제목 복원
            expect(await savedDone(page)).toContain('donefinalconfrontation');
            // 닫은 입력은 메뉴로 새지 않고, 메인 버튼 입력이 정상 동작한다(데모 단추로 목록을 열고 닫는다).
            const demo = lang === 'ko' ? '데모' : 'Demo';
            await clickLabel(page, demo); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog));
            await page.keyboard.press('Escape'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
            await page.reload(); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 90000 });
            expect(await savedDone(page), '새로고침 뒤에도 완료 값 보존').toContain('donefinalconfrontation');
            expect(errors).toEqual([]);
        });
    }
}

// 일반 미션 성공·최종 미션 실패·성공 전 메뉴 이탈·재시작은 엔딩을 부르지 않는다.
test('일반 성공·실패·이탈·재시작에는 엔딩이 없다', async ({ page }) => {
    test.setTimeout(600000); const errors = collectErrors(page);
    await prepare(page, { aspect: '4:3', lang: 'en' });
    // 일반 미션(The War Begins!) 성공은 무장하지 않으며 Leave Missions 가 곧바로 메뉴로 간다.
    await startMission(page, 'thewarbegins'); await knockOut(page, [2]);
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.some((button) => button.label === 'Leave Missions'), null, { timeout: 20000 });
    expect((await endingState(page)).armed).toBe(false);
    await clickLabel(page, 'Leave Missions');
    await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._mainMenu.dialog, null, { timeout: 20000 });
    expect((await endingState(page)).active).toBe(false);
    // 최종 미션: 성공 전 메뉴의 MissionAbort,1 은 일반 이탈이다.
    await startMission(page, 'finalconfrontation');
    await page.evaluate(() => window.netstorm._runDialogCommand({ name: 'MissionAbort', argument: '1' }));
    await page.waitForFunction(() => !window.netstorm._campaignWorld, null, { timeout: 20000 });
    expect((await endingState(page)).shown).toBe(false);
    // 최종 미션 실패 안내는 무장하지 않는다.
    await startMission(page, 'finalconfrontation'); await knockOut(page, [1]);
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label === 'Continue', null, { timeout: 20000 });
    expect((await endingState(page)).armed).toBe(false);
    await clickLabel(page, 'Continue');
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.some((button) => button.label === 'Replay Mission'), null, { timeout: 20000 });
    // 다시 시작해도 저장 완료 값이 아니라 새 수명의 안내만 무장한다.
    await clickLabel(page, 'Replay Mission'); await waitStarted(page); await closeDialogs(page);
    expect((await endingState(page)).armed).toBe(false);
    await knockOut(page, [2, 3, 4, 5]);
    await expect.poll(async () => (await endingState(page)).armed, { timeout: 20000 }).toBe(true);
    // 성공 안내 뒤 재시작하면 무장이 풀린다.
    await page.evaluate(() => { window.__previousWorld = window.netstorm._campaignWorld; window.netstorm._runDialogCommand({ name: 'MissionRestart' }); });
    // 재시작은 진행 창 뒤에 새 World 를 설치하므로 이전 World 와 다른 객체가 시작할 때까지 기다린다.
    await page.waitForFunction(() => window.netstorm._campaignWorld && window.netstorm._campaignWorld !== window.__previousWorld && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 120000 });
    expect(await endingState(page)).toMatchObject({ armed: false, active: false, shown: false });
    expect(errors).toEqual([]);
});
