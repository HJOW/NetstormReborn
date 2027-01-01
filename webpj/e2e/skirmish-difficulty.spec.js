// 스커미시 AI 난이도(아주 쉬움·보통·아주 어려움)가 실제 게임에서 AI 의 다리·섬 건설 속도에 반영되는지 같은 시간 동안 비교한다. (2026-11-21 WB04-E1149)
// 최신 5단계 계약에서 아주 쉬움은 AI 주기4배·채취절반, 아주 어려움은 주기절반·적 시작자금/채취 가산이다. 종전3단계 관측 수치를 새 실행의 기대값으로 쓰지 않는다.
// 시간이 오래 걸려(난이도마다 약 2~3분) NETSTORM_DIFF_SECONDS 를 정한 실행에서만 돈다. 사용: `$env:NETSTORM_DIFF_SECONDS=100; npx playwright test e2e/skirmish-difficulty.spec.js`.
const { test, expect } = require('@playwright/test');

// 난이도마다 진행할 게임 시간(초)이다. 설정하지 않으면 시험을 건너뛴다.
const SECONDS = Number(process.env.NETSTORM_DIFF_SECONDS ?? 0);

// 실제 돌 버튼·메뉴 항목의 논리 좌표를 브라우저 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// AI(소유자 2)가 지은 다리 조각·다리 연결부·섬·빈 섬 조각의 합이다. 지형 바닥(`isle`)은 지도마다 크게 달라 세지 않는다.
const built = (page) => page.evaluate(() => {
  const app = window.netstorm, types = app._gameAssets.types(); let total = 0;
  // 월드 객체 중 소유자 2의 다리와 섬 조각 수를 센다.
  for (const { object } of app._campaignWorld.session().world().objects()) {
    if (object.owner !== 2) continue;
    const name = types[object.type - 70]?.assetName; if (name === 'bridge' || name === 'bridgeConnector' || name === 'island' || name === 'noIsland') total += 1;
  }
  return total;
});

test('스커미시 AI 난이도: 아주 어려움 > 보통 > 아주 쉬움 순으로 같은 시간에 더 많이 짓는다', async ({ context }) => {
  test.skip(!(SECONDS > 0), 'NETSTORM_DIFF_SECONDS 를 설정한 실행에서만 돈다');
  test.setTimeout((SECONDS + 150) * 3 * 1000);
  const errors = [];
  const growth = {};
  // 난이도 값: 4 아주 쉬움·2 보통·5 아주 어려움이다. 사전 해금 프로필로 같은 AI별 설정을 선택한다.
  for (const [name, value] of [['veryEasy', 4], ['normal', 2], ['veryHard', 5]]) {
    const page = await context.newPage();
    page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript((level) => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, skirmishAi2Diff: level, difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1 } })), value);
    await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
    await clickLabel(page, 'Campaign'); await clickLabel(page, 'Skirmish'); await page.click('[data-netstorm-panel=skirmish] [data-action=start]');
    await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 90000 });
    await clickLabel(page, 'Start'); await page.waitForTimeout(3000);
    const start = await built(page); await page.waitForTimeout(SECONDS * 1000); const end = await built(page);
    growth[name] = end - start; await page.close();
  }
  console.log('난이도별 AI 건설 증가', JSON.stringify(growth));
  // AI 시작 지연이 실행마다 달라 잡음이 있으므로 큰 주기 차이의 순서와 비율만 확인한다.
  expect(growth.veryHard, '아주 어려움 > 보통').toBeGreaterThan(growth.normal);
  expect(growth.normal, '보통 > 아주 쉬움').toBeGreaterThan(growth.veryEasy);
  expect(growth.normal, '보통은 아주 쉬움의 2배 이상').toBeGreaterThanOrEqual(growth.veryEasy * 2);
  expect(errors).toEqual([]);
});
