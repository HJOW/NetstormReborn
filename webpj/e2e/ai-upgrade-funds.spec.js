// 실제 웹 AI 시설 관리→58h 전송/수신→정상 완료의 자금 정합을 확인한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');

// 정상 요청과 요청 대기 중500SP 생산을 서로 독립한 실제 게임에서 확인한다.
for (const pendingTypes of [[], [71, 78]]) {
test(`적 AI 워크샾 실제 요청/완료 및 대기 생산${pendingTypes.length}건`, async ({ page }) => {
    test.setTimeout(600000);
    const output = path.resolve(process.env.NETSTORM_AI_UPGRADE_OUTPUT || '../extracted/webpj-ai-upgrade-2850-runtime');
    const directory = path.join(output, `pending-${pendingTypes.length}`);
    if (fs.existsSync(directory)) throw new Error('새 AI 업그레이드 결과 폴더를 지정하세요.');
    fs.mkdirSync(directory, { recursive: true });
    const errors = []; page.on('pageerror', error => errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.setViewportSize({ width: 1024, height: 768 });
    const { runAiUpgradeUi } = await import('../../tools/testing/ai-production-ui.mjs');
    try {
        const report = await runAiUpgradeUi(page, { url: '/?fixed=25&aspect=4:3&lang=english', pendingTypes, screenshot: name => page.screenshot({ path: path.join(directory, name + '.png') }) });
        fs.writeFileSync(path.join(directory, 'report.json'), JSON.stringify({ ...report, errors }, null, 2) + '\n', 'utf8'); expect(errors).toEqual([]);
    } catch (error) { fs.writeFileSync(path.join(directory, 'failure.json'), JSON.stringify({ failure: error.stack ?? error.message, errors }, null, 2), 'utf8'); await page.screenshot({ path: path.join(directory, 'failure.png') }); throw error; }
});
}
