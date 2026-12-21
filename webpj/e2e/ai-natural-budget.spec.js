// 실제 캠페인1-1/1-3 아군 AI 활성화 후 자연 생산과 현재 지갑을 관찰한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

// 원래 시작 자금0인1-1과2000인1-3을 바꾸지 않고 각각 확인한다.
for (const entry of [{ mission: 'TheWarBegins', expectProduction: false, limit: 6000 }, { mission: 'SaveTheIsland', expectProduction: true, limit: 12000 }]) {
test(`자연 적 AI 자금: ${entry.mission}`, async ({ page }) => {
    test.setTimeout(600000);
    const output = path.resolve(process.env.NETSTORM_AI_NATURAL_OUTPUT || '../extracted/webpj-ai-natural-2854-runtime-r2'), directory = path.join(output, entry.mission);
    if (fs.existsSync(directory)) throw new Error('새 자연 AI 결과 폴더를 지정하세요.'); fs.mkdirSync(directory, { recursive: true });
    const errors = []; page.on('pageerror', error => errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.setViewportSize({ width: 1024, height: 768 });
    const { runAiNaturalBudgetUi } = await import('../../tools/testing/ai-natural-budget-ui.mjs');
    try {
        const report = await runAiNaturalBudgetUi(page, { ...entry, url: '/?fixed=25&aspect=4:3&lang=english', screenshot: name => page.screenshot({ path: path.join(directory, name + '.png') }), progress: sample => console.log(JSON.stringify({ mission: entry.mission, ...sample })) });
        fs.writeFileSync(path.join(directory, 'report.json'), JSON.stringify({ ...report, errors }, null, 2) + '\n', 'utf8'); expect(errors).toEqual([]);
    } catch (error) { const observation = await page.evaluate(() => { const result = { ...window.netstormNaturalBudget }; delete result.seen; return result; }).catch(() => null); fs.writeFileSync(path.join(directory, 'failure.json'), JSON.stringify({ failure: error.stack ?? error.message, errors, observation }, null, 2), 'utf8'); await page.screenshot({ path: path.join(directory, 'failure.png') }); throw error; }
});
}
