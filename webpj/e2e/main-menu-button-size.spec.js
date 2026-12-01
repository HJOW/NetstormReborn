// 실제 제품 메뉴의 돌 버튼이 cpppj처럼 같은 크기인지 검사한다. 표시/입력 경계와 재배치 후 크기를 함께 확인한다.
const { test, expect } = require('@playwright/test');

// 논리 버튼과 실제 색 번호 표면의 외곽선을 함께 읽어, 계산값만 같고 그리기는 다른 경우도 찾는다.
async function inspectButtons(page) {
  await page.waitForFunction(() => !window.netstorm._mainMenu.dirty);
  const sizes = await page.evaluate(() => {
    const app = window.netstorm, surface = app._surface, edge = app._resources.buttonPalette.edge; // 현재 합성된 실제 표면과 외곽선 색이다.
    return app._mainMenu.buttons.map((button) => {
      const bounds = button.bounds(), pixel = (x, y) => surface.pixels[y * surface.width + x]; // 이 버튼의 표시 사각형과 표면 조회다.
      const top = Array.from({ length: bounds.right - bounds.left - 2 }, (_, i) => pixel(bounds.left + 1 + i, bounds.top)); // 위 외곽선 전체다.
      const left = Array.from({ length: bounds.bottom - bounds.top - 3 }, (_, i) => pixel(bounds.left, bounds.top + 1 + i)); // 왼쪽 외곽선 전체다.
      return { label: button.text, width: button.width, height: button.height, bounds, edgeComplete: top.every((value) => value === edge) && left.every((value) => value === edge) };
    });
  });
  expect(new Set(sizes.map((item) => item.width)).size, JSON.stringify(sizes)).toBe(1);
  expect(new Set(sizes.map((item) => item.height)).size, JSON.stringify(sizes)).toBe(1);
  expect(sizes.every((item) => item.edgeComplete), JSON.stringify(sizes)).toBe(true);
  return sizes;
}

// 영어·한국어 제품 메뉴에서 길이가 다른 라벨도 동일한 버튼 경계를 가져야 한다.
for (const language of ['english', 'korean']) {
  test(`메인 메뉴 버튼 동일 크기: ${language}`, async ({ page }) => {
    test.setTimeout(180000);
    await page.addInitScript((choice) => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, language: choice } })), language === 'korean' ? 2 : 1);
    await page.setViewportSize({ width: 1024, height: 768 });
    await page.goto('/?lang=' + language + '&aspect=4:3&mute');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    // 실제 그리는 버튼 객체와 입력 판정이 쓰는 정수 bounds를 읽는다.
    const sizes = await inspectButtons(page);
    expect(sizes.map((button) => button.width)).toEqual(Array(5).fill(language === 'korean' ? 84 : 75));
    console.log(JSON.stringify({ language, sizes }));
    await page.screenshot({ path: test.info().outputPath('main-menu.png') });
    // 넓어진 오른쪽 여백도 실제 입력을 받는지 누르고, 바깥에서 떼어 명령 실행 없이 취소한다.
    for (let index = 0; index < sizes.length; index += 1) {
      const point = await page.evaluate((number) => {
        const app = window.netstorm, button = app._mainMenu.buttons[number], rect = app.canvas.getBoundingClientRect(); // 현재 실제 표시 배율과 버튼이다.
        return { x: rect.left + (button.x + button.width - 2) * rect.width / app._layout.logicalWidth, y: rect.top + (button.y + button.height / 2) * rect.height / app._layout.logicalHeight };
      }, index);
      await page.mouse.move(point.x, point.y); await page.mouse.down();
      await expect.poll(() => page.evaluate((number) => window.netstorm._mainMenu.buttons[number].pressed, index)).toBe(1);
      await page.mouse.move(1, 1); await page.mouse.up();
      await expect.poll(() => page.evaluate((number) => window.netstorm._mainMenu.buttons[number].pressed, index)).toBe(0);
    }
    expect(await page.evaluate(() => Boolean(window.netstorm._mainMenu.popup || window.netstorm._mainMenu.dialog))).toBe(false);
    // CSS 확대·축소 및 논리 화면 크기 변경 뒤에도 테두리/입력 영역이 같아야 한다.
    for (const viewport of [{ width: 1920, height: 1080 }, { width: 777, height: 599 }, { width: 1024, height: 768 }]) {
      await page.setViewportSize(viewport);
      await page.waitForFunction(({ width, height }) => window.innerWidth === width && window.innerHeight === height, viewport);
      await page.evaluate(() => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve))));
      await inspectButtons(page);
    }
    // 미션에 진입해 잠시 대기하고 나오는 일반 경로에서 메뉴를 다시 그린다. 목표 수행이나 승리는 없다.
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial1'));
    await page.waitForFunction(() => window.netstorm._campaignDisplayActive());
    await page.evaluate(() => window.netstorm._leaveCampaignMission());
    await page.waitForFunction(() => window.netstorm.state === 'mainMenu' && !window.netstorm._campaignDisplayActive());
    await inspectButtons(page);
  });
}
