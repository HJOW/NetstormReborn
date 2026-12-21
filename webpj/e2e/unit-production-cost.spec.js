// 제품 번들에서 두 생산 비용의 부족·일치·초과와 실제 배치 차감을 확인한다.
const { test, expect } = require('@playwright/test');
// 단위별 실제 잔액과 정보창 텍스트를 검사 출력에 보존한다.
const fs = require('node:fs');

// 독립 페이지마다 재고와 Tutorial5 월드를 새로 생성한다.
for (const [type, cost] of [[71, 200], [78, 300]]) for (const amount of [cost - 1, cost, cost + 1]) {
  test(`생산 단가 TYPE${type}: ${amount} SP에서 실제 UI 경계와 차감`, async ({ page }) => {
    test.setTimeout(180000);
    const errors = []; page.on('pageerror', error => errors.push(error.message));
    await page.setViewportSize({ width: 1024, height: 768 });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } })));
    const { runUnitCostUi } = await import('../../tools/testing/unit-cost-ui.mjs');
    const result = await runUnitCostUi(page, { url: '/?fixed=25&aspect=4:3&lang=english', type, amount, screenshot: name => page.screenshot({ path: test.info().outputPath(`${name}.png`) }) });
    fs.writeFileSync(test.info().outputPath('result.json'), JSON.stringify(result, null, 2), 'utf8');
    expect(result.cost).toBe(cost); expect(errors).toEqual([]);
  });
}
