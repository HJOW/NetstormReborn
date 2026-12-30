// 실제 브라우저 스커미시의 적 AI 생산 자금·완공을 현재 운영 번들로 확인한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

// 원시 보고/화면은 Git 밖의 새 결과 폴더에 보존한다.
const output = path.resolve(process.env.NETSTORM_AI_FUNDS_OUTPUT || '../extracted/webpj-ai-funds-2847-runtime');
test.beforeAll(() => { if (fs.existsSync(output)) throw new Error('AI 실제 게임 검사는 새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true }); });
// 각 경계는 독립 브라우저 컨텍스트/설정으로 실행한다.
for (const [type, cost] of [[71, 200], [78, 300]]) {
    // 가격보다 1 적음, 같음, 1 많음의 자금으로 검사를 하나씩 만든다.
    for (const amount of [cost - 1, cost, cost + 1]) {
        test(`적 AI TYPE${type} ${amount}SP`, async ({ page }) => {
            test.setTimeout(600000); const { runAiProductionUi } = await import('../../tools/testing/ai-production-ui.mjs');
            const errors = [], directory = path.join(output, `type-${type}-sp-${amount}`); fs.mkdirSync(directory);
            page.on('pageerror', error => errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
            await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
            await page.setViewportSize({ width: 1024, height: 768 });
            try {
                const report = await runAiProductionUi(page, { url: '/?fixed=25&aspect=4:3&lang=english', type, amount, screenshot: name => page.screenshot({ path: path.join(directory, name + '.png') }) });
                fs.writeFileSync(path.join(directory, 'report.json'), JSON.stringify({ ...report, errors }, null, 2) + '\n', 'utf8'); expect(report.cost).toBe(cost); expect(errors).toEqual([]);
            } catch (error) { fs.writeFileSync(path.join(directory, 'failure.json'), JSON.stringify({ failure: error.stack ?? error.message, errors }, null, 2), 'utf8'); await page.screenshot({ path: path.join(directory, 'failure.png') }); throw error; }
        });
    }
}
