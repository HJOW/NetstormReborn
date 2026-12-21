// 실제 웹 AI 시설 관리→58h 전송/수신→정상 완료의 자금 정합을 확인한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

test('적 AI 워크샾 실제 요청과 완료는 비용800을 한 번만 청구한다', async ({ page }) => {
    test.setTimeout(600000);
    const directory = path.resolve(process.env.NETSTORM_AI_UPGRADE_OUTPUT || '../extracted/webpj-ai-upgrade-2849-runtime');
    fs.mkdirSync(directory);
    const errors = []; page.on('pageerror', error => errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.setViewportSize({ width: 1024, height: 768 });
    const { runAiUpgradeUi } = await import('../../tools/testing/ai-production-ui.mjs');
    try {
        const report = await runAiUpgradeUi(page, { url: '/?fixed=25&aspect=4:3&lang=english', screenshot: name => page.screenshot({ path: path.join(directory, name + '.png') }) });
        fs.writeFileSync(path.join(directory, 'report.json'), JSON.stringify({ ...report, errors }, null, 2) + '\n', 'utf8'); expect(errors).toEqual([]);
    } catch (error) { fs.writeFileSync(path.join(directory, 'failure.json'), JSON.stringify({ failure: error.stack ?? error.message, errors }, null, 2), 'utf8'); await page.screenshot({ path: path.join(directory, 'failure.png') }); throw error; }
});
