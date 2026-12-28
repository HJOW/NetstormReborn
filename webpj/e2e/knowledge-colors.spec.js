// F6 지식 창에서 아직 없는 유닛의 그림이 원본 10.78처럼 어둡게 나오는지 실제 Chromium 으로 확인한다. 1-1 미션은 썬 캐논·훨리베이스·레인 제네레이터만 가진 채 시작한다.
// 색표를 잘못 넘겨 붉게 나오던 결함(2026-12-29 E3059)이 다시 생기는 것을 막는다.
const { test, expect } = require('@playwright/test');

// 1024×768 화면의 네모 안 픽셀 가운데 붉은 성분이 초록·파랑보다 60 넘게 큰 픽셀의 비율을 구한다.
async function redRatio(page, box) {
  const image = (await page.screenshot({ clip: { x: box[0], y: box[1], width: box[2], height: box[3] } })).toString('base64');
  return page.evaluate(async (data) => {
    const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + data)).blob()), canvas = new OffscreenCanvas(bitmap.width, bitmap.height), context = canvas.getContext('2d');
    context.drawImage(bitmap, 0, 0); const pixels = context.getImageData(0, 0, bitmap.width, bitmap.height).data; let red = 0;
    // RGBA 네 바이트씩 읽는다.
    for (let at = 0; at < pixels.length; at += 4) if (pixels[at] - Math.max(pixels[at + 1], pixels[at + 2]) > 60) red += 1;
    return red / (pixels.length / 4);
  }, image);
}

test('F6 지식 창: 아직 없는 유닛의 그림은 붉지 않고 어둡다', async ({ page }) => {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.setViewportSize({ width: 1024, height: 768 });
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })));
  await page.goto('/?aspect=4:3&lang=english'); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').first().click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
  await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'MissionBegin', argument: 'TheWarBegins' }));
  await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog !== null, null, { timeout: 60000 });
  await page.evaluate(() => window.netstorm._onDialogCommand({ name: 'DoNothing', argument: '0' })); await page.keyboard.press('F6');
  await page.waitForFunction(() => window.netstorm._campaignProduction.ui.knowledge().isOpen()); await page.waitForTimeout(500);
  // 스톤 타워·아이스 타워·아크 스파이어의 그림 칸이다. 붉은 표로 그리면 칸의 10%가 넘게 붉다.
  for (const [name, box] of [['스톤 타워', [452, 165, 52, 62]], ['아이스 타워', [525, 375, 52, 62]], ['아크 스파이어', [672, 482, 52, 62]]]) expect(await redRatio(page, box), name).toBeLessThan(0.02);
  expect(errors).toEqual([]);
});
