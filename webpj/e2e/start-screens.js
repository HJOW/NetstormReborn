// 시작 화면 공통 보조: 시작 title 그림은 '클릭하여 시작'보다 먼저 보인다(2026-12-20 WB04-E2812).
// 고정 시각 모드(?fixed=)에서는 프레임이 저절로 흐르지 않으므로 title 그림 구간을 직접 진행해야 시작 화면이 열린다.
// 사용: 페이지를 연 직후 `await passTitleScreens(page)` 뒤에 'clickToStart' 를 기다려 누른다. 반환값은 진행한 title 프레임 수(실시간 모드와 title 끔은 0)이다.

// title 상태를 벗어날 때까지 고정 프레임을 하나씩 진행한다. 실시간 모드는 그림이 저절로 끝나므로 아무것도 하지 않는다.
async function passTitleScreens(page, { timeout = 120000 } = {}) {
  await page.waitForFunction(() => ['title', 'clickToStart'].includes(window.netstorm?.state), null, { timeout });
  let frames = 0;
  // 세 장은 3초씩이라 25ms 프레임에서 360번이다. 상한은 멈춘 화면이 검사를 붙잡지 않게 한다.
  while (frames < 1000 && await page.evaluate(() => window.netstorm.state === 'title' && window.netstorm.options.fixedFrameMs > 0)) {
    await page.evaluate(() => window.netstorm.stepFixedFrames(1));
    frames += 1;
  }
  return frames;
}

module.exports = { passTitleScreens };
