// 스커미시 시작 브리핑의 제목·참가자 수·시작 단추가 선택 언어로 나오고(cpppj CP1554), 한국어 캠페인 안내가 두 줄 문구인지
// 실제 Chromium 에서 확인한다. 비영어 대본은 UTF-8 BOM 으로 만들어 기존 판독 경계로 읽힌다. (2026-12-24 E2992, WB/EL-CP1554-1)
const { test, expect } = require('@playwright/test');

// 실제 돌 버튼·메뉴 항목의 논리 좌표를 브라우저 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 언어별 메뉴 이름과 기대 문구다. 스커미시 문구는 설정 화면과 같은 공통 문구(skirmish-setup.js·european-ui.js)다.
const CASES = [
  { lang: 'ko', campaign: '캠페인', skirmish: '스커미시', start: '시작', title: '스커미시', count: '인공지능 수: 1', guide: ['플레이할 부분을', '선택하세요.'], oldGuide: '어느 부분을 플레이하시겠습니까?' },
  { lang: 'en', campaign: 'Campaign', skirmish: 'Skirmish', start: 'Start', title: 'Skirmish', count: 'AI players: 1', guide: null },
];

// 언어마다 캠페인 안내와 스커미시 시작 브리핑을 확인하고 시작 단추로 게임 시계가 흐르는지 본다.
for (const item of CASES) {
  test(`스커미시 시작 브리핑(${item.lang}): 제목·참가자 수·시작 단추가 선택 언어다`, async ({ page }) => {
    test.setTimeout(150000);
    const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })));
    await page.setViewportSize({ width: 1024, height: 768 }); await page.goto(`/?lang=${item.lang}&aspect=4:3`);
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
    await clickLabel(page, item.campaign);
    // 캠페인 안내 문구(CPP1554 한국어 두 줄)는 Tell 원문에서 확인한다.
    if (item.guide) {
      await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.content?.styleText), null, { timeout: 15000 });
      const guide = await page.evaluate(() => String(window.netstorm._mainMenu.dialog.content.styleText));
      // 언어별 안내 문구 조각이 모두 들어 있는지 확인한다.
      for (const part of item.guide) expect(guide).toContain(part);
      expect(guide).not.toContain(item.oldGuide);
    }
    await clickLabel(page, item.skirmish); await expect(page.locator('[data-netstorm-panel=skirmish] [data-action=start]')).toHaveText(item.start); await page.click('[data-netstorm-panel=skirmish] [data-action=start]');
    await page.waitForFunction(() => window.netstorm?._clientGuide?.current()?.script.name === 'Skirmish', null, { timeout: 30000 });
    await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 90000 });
    await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.content), null, { timeout: 15000 });
    const info = await page.evaluate(() => { const app = window.netstorm, script = app._clientGuide.current().script; return { title: script.get('title'), brief: String(app._mainMenu.dialog.content.styleText) }; });
    expect(info.title).toBe(item.title); expect(info.brief).toContain(item.count);
    await page.screenshot({ path: test.info().outputPath(`skirmish-briefing-${item.lang}.png`) });
    await clickLabel(page, item.start); await page.waitForTimeout(4000);
    expect(await page.evaluate(() => window.netstorm._gameClock.gameSeconds())).toBeGreaterThan(1);
    expect(errors).toEqual([]);
  });
}
