// '클릭하여 시작' 전에 보이는 시작 title 그림 세 장(원본 4ab3e0)을 실제 Chromium 에서 확인한다. (2026-11-22 WB04-E1184)
// 자동화 브라우저(navigator.webdriver)에서는 기본으로 건너뛰므로 주소 `?title=1` 로 켠다. 세 장은 3초씩 보이고 입력(클릭·키)이 있으면 남은 그림을 건너뛰어 '클릭하여 시작'으로 간다. (2026-12-20 WB04-E2812: 클릭 뒤에서 앞으로 옮김)
const { test, expect } = require('@playwright/test');

// 논리 화면 가운데 640×480 영역의 서로 다른 색 수와, 그 바깥 왼쪽 띠가 모두 검정인지이다(그림이 검은 화면 가운데에 놓였는지).
const frame = (page) => page.evaluate(() => {
  const app = window.netstorm, canvas = app.canvas, context = canvas.getContext('2d'), scale = canvas.width / app._layout.logicalWidth;
  const left = Math.round((app._layout.logicalWidth - 640) / 2 * scale), top = Math.round((app._layout.logicalHeight - 480) / 2 * scale);
  const inside = context.getImageData(left, top, Math.round(640 * scale), Math.round(480 * scale)).data, margin = context.getImageData(0, 0, Math.max(1, left - 2), canvas.height).data;
  // 그림 영역의 픽셀을 일정 간격으로 뽑아 색 종류를 모은다.
  const colors = new Set(); for (let index = 0; index < inside.length; index += 4 * 7) colors.add(inside[index] << 16 | inside[index + 1] << 8 | inside[index + 2]);
  // 왼쪽 여백 픽셀을 훑어 모두 검은색에 가까운지 확인한다.
  let dark = true; for (let index = 0; index < margin.length; index += 4) if (margin[index] + margin[index + 1] + margin[index + 2] > 12) { dark = false; break; }
  return { state: app.state, colors: colors.size, marginDark: dark };
});

test('시작 title: 클릭하여 시작 전에 title 그림이 가운데에 보이고 세 장이 끝나면 시작 화면이 열린다', async ({ page }) => {
  test.setTimeout(120000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (['error'].includes(message.type())) errors.push(message.text()); });
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3&lang=en&title=1');
  // 아무 입력 없이 적재가 끝나면 첫 그림이 보인다.
  await page.waitForFunction(() => window.netstorm?.state === 'title', null, { timeout: 60000 }); await page.waitForTimeout(700);
  const first = await frame(page); expect(first.state).toBe('title'); expect(first.colors).toBeGreaterThan(8); expect(first.marginDark).toBe(true);
  // 3초 뒤 둘째 그림, 6초 뒤 셋째 그림이며 둘 다 여전히 title 상태이다.
  await page.waitForTimeout(3000); const second = await frame(page); expect(second.state).toBe('title'); expect(second.colors).toBeGreaterThan(8);
  await page.waitForTimeout(3000); const third = await frame(page); expect(third.state).toBe('title'); expect(third.colors).toBeGreaterThan(8);
  // 9초가 지나면 '클릭하여 시작'이고, 누르면 그림 없이 바로 메인 메뉴이다.
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 8000 });
  await page.locator('canvas').click(); await page.waitForTimeout(500);
  expect((await frame(page)).state).toBe('mainMenu');
  expect(errors).toEqual([]);
});

test('시작 title: 클릭이나 키 입력은 남은 그림만 건너뛰고 시작 화면에서 한 번 더 눌러야 메인 메뉴다', async ({ page }) => {
  test.setTimeout(120000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (['error'].includes(message.type())) errors.push(message.text()); });
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3&lang=en&title=1');
  await page.waitForFunction(() => window.netstorm?.state === 'title', null, { timeout: 60000 });
  await page.locator('canvas').click(); await page.waitForTimeout(800);
  expect((await frame(page)).state).toBe('clickToStart');
  await page.locator('canvas').click(); await page.waitForTimeout(500);
  expect((await frame(page)).state).toBe('mainMenu');
  // 새로 시작해 키로 건너뛴다.
  await page.goto('/?aspect=4:3&lang=en&title=1');
  await page.waitForFunction(() => window.netstorm?.state === 'title', null, { timeout: 60000 });
  await page.keyboard.press('Enter'); await page.waitForTimeout(800);
  expect((await frame(page)).state).toBe('clickToStart');
  await page.keyboard.press('Space'); await page.waitForTimeout(500);
  expect((await frame(page)).state).toBe('mainMenu');
  // 자동화 기본값은 건너뛰기이다(주소에 title 이 없으면 바로 '클릭하여 시작').
  await page.goto('/?aspect=4:3&lang=en');
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
  await page.locator('canvas').click(); await page.waitForTimeout(500);
  expect((await frame(page)).state).toBe('mainMenu');
  expect(errors).toEqual([]);
});
