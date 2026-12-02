// 제품 번들의 클릭 시작/메뉴/Options 복귀를 웹과 Electron의 실제 Canvas에서 확인한다.
const fs = require('node:fs'), path = require('node:path'), assert = require('node:assert/strict'); // 기록과 독립 단언이다.
const root = path.resolve(__dirname, '../..'), out = path.join(root, 'extracted/menu-title-ui'); // 저장소와 격리 출력 경로다.
const { chromium, _electron } = require(path.join(root, 'webpj/node_modules/playwright')); // 설치된 브라우저 검사 장치다.
fs.mkdirSync(out, { recursive: true });

// 실제 완성 Canvas의 상단 색을 현재 자산의 픽셀 중심 표본과 비교한다.
async function sample(page) {
    return page.evaluate(() => {
        const app = window.netstorm, image = app._resources.titleColor, surface = app._surface; // 실제 적재 자산/표면이다.
        const width = surface.width, height = surface.height, shown = Math.round(image.width * height / image.height), left = Math.trunc((width - shown) / 2); // 기존 메뉴 배치 계약이다.
        const rendered = app._presenter.sourceContext.getImageData(0, 0, width, height), words = new Uint32Array(rendered.data.buffer); // 실제 Canvas 출력이다.
        let differences = 0, compared = 0; // UI와 겹치지 않는 상단 영역의 독립 집계다.
        // 상단150행에서 RGB 색을 직접 비교한다.
        for (let y = 0; y < Math.min(150, height); y += 1) {
            const sy = Math.floor((2 * y + 1) * image.height / (2 * height)); // 중심 표본 행이다.
            // 화면에 남은 타이틀 열만 비교한다.
            for (let x = Math.max(0, left); x < Math.min(width, left + shown); x += 1) {
                const sx = Math.floor((2 * (x - left) + 1) * image.width / (2 * shown)); // 중심 표본 열이다.
                compared += 1; if (words[y * width + x] !== image.colors[sy * image.width + sx]) differences += 1;
            }
        }
        return { width, height, shown, left, title: [image.width, image.height], compared, differences, colors: new Set(words).size, canvas: [app._canvas.width, app._canvas.height] };
    });
}

// 클릭 전에는 오디오를 시작하지 않고, 같은 타이틀 위의 실제 Options 입력을 왕복한다.
async function inspect(page, name) {
    const errors = []; page.on('pageerror', error => errors.push(error.message)); // 제품 예외만 실패로 센다.
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 180000 });
    await page.waitForFunction(() => window.netstorm?._presenter?.source && window.netstorm?._resources?.titleColor);
    assert.equal(await page.evaluate(() => Boolean(window.netstorm._audioContext)), false);
    const start = await sample(page); assert.equal(start.differences, 0);
    await page.locator('canvas').screenshot({ path: path.join(out, `${name}-start.png`) });
    const { enterMainMenu } = await import(require('node:url').pathToFileURL(path.join(root, 'tools/testing/enter-main-menu.mjs')).href); // 시작 화면 두 단계를 같은 검증기로 통과한다.
    const startup = await enterMainMenu(page, { timeout: 180000, onState: async state => { if (state === 'title') await page.locator('canvas').screenshot({ path: path.join(out, `${name}-title.png`) }); } });
    assert.deepEqual(startup, [{ state: 'clickToStart', action: 'click' }, { state: 'title', action: 'click' }, { state: 'mainMenu', action: 'ready' }]);
    await page.waitForFunction(() => window.netstorm.state === 'mainMenu' && !window.netstorm._mainMenu.dirty, null, { timeout: 180000 });
    const menu = await sample(page); assert.equal(menu.differences, 0); assert.ok(menu.colors > 100000);
    await page.locator('canvas').screenshot({ path: path.join(out, `${name}-menu.png`) });
    const point = await page.evaluate(() => {
        const app = window.netstorm, button = app._mainMenu.buttons.find(value => value?.command?.target === 'options'), rect = button.bounds(), canvas = app._canvas.getBoundingClientRect(); // 실제 버튼 배치로 입력 좌표를 얻는다.
        return { x: canvas.left + (rect.left + rect.right) * canvas.width / (2 * app._surface.width), y: canvas.top + (rect.top + rect.bottom) * canvas.height / (2 * app._surface.height) };
    });
    await page.mouse.click(point.x, point.y); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.popup));
    await page.locator('canvas').screenshot({ path: path.join(out, `${name}-popup.png`) });
    await page.keyboard.press('Escape'); await page.waitForFunction(() => !window.netstorm._mainMenu.popup && !window.netstorm._mainMenu.dirty);
    const restored = await sample(page); assert.equal(restored.differences, 0); assert.deepEqual(errors, []);
    const result = { name, startup, start, menu, restored, errors }; console.log(JSON.stringify(result)); return result;
}

// 이 검사만 만든 브라우저/서버 또는 Electron 수명을 반납한다.
(async () => {
    const results = []; // 실제 실행별 관측이다.
    if (process.argv.includes('--web')) {
        const server = require(path.join(root, 'webpj/server.js')).createStaticServer(); // 다른 서버와 포트가 겹치지 않게 OS가 고른다.
        await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
        const browser = await chromium.launch({ headless: true }); // 웹 화면비 검사는 별도 창 없이 실행한다.
        try {
            // 네 화면비에서 같은 제품 시작/입력/출력을 검증한다.
            for (const [width, height] of [[1280, 720], [1280, 800], [1280, 960], [1280, 1024]]) {
                const page = await browser.newPage({ viewport: { width, height } }); // 독립 저장소와 화면 크기다.
                await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, language: 1 } })));
                await page.goto(`http://127.0.0.1:${server.address().port}/?lang=english&mute&startwait=0&title=1`);
                try { results.push(await inspect(page, `web-${width}x${height}`)); } finally { await page.close(); }
            }
        } finally { await browser.close(); await new Promise(resolve => server.close(resolve)); }
    } else {
        const application = await _electron.launch({ executablePath: require(path.join(root, 'elecpj/node_modules/electron')), args: [path.join(root, 'elecpj')], env: { ...process.env, NETSTORM_USER_DATA: path.join(out, 'electron-user') }, timeout: 120000 }); // HJOW-Athlon 예외의 실제 앱이다.
        try {
            const page = await application.firstWindow(); page.setDefaultTimeout(180000);
            await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
            await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, language: 1 } })));
            await page.goto(page.url().split('?')[0] + '?lang=english&mute&startwait=0&title=1');
            results.push(await inspect(page, 'electron'));
        } finally { await application.close(); }
    }
    fs.writeFileSync(path.join(out, process.argv.includes('--web') ? 'web-report.json' : 'electron-report.json'), JSON.stringify(results, null, 2));
})().catch(error => { console.error(error); process.exitCode = 1; });
