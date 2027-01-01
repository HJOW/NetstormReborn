// 옵션 메뉴의 Difficulty(쉬움·보통·어려움) 하위 메뉴가 기본 보통에 체크하고 선택을 설정(difficulty)과 게임 데이터에 저장하는지, 한국어 화면에서 번역되는지 실제 Chromium 에서 확인한다. (2026-11-20 WB04-E1096)
const { test, expect } = require('@playwright/test');

// 실제 돌 버튼의 논리 좌표를 브라우저 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 현재 펼침 메뉴 맨 위 목록에서 체크된 항목 라벨들이다.
const checkedLabels = (page) => page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.filter((item) => item.checked).map((item) => item.label));

// 지정 주소를 열어 시작 화면을 누르고 메인 메뉴까지 진행한다.
async function openMain(page, url) {
  await page.setViewportSize({ width: 1024, height: 768 }); await page.goto(url);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
}

test('Difficulty 하위 메뉴는 기본 보통에 체크하고 선택을 저장하며 새 선택이 게임 데이터에 반영된다', async ({ page }) => {
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await page.addInitScript(() => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })); });
  await openMain(page, '/?aspect=4:3');
  await clickLabel(page, 'Options'); await clickLabel(page, 'Difficulty');
  expect(await checkedLabels(page)).toEqual(['Normal']);
  await clickLabel(page, 'Hard'); await page.waitForTimeout(300);
  expect(await page.evaluate(() => JSON.parse(localStorage.getItem('netstorm.settings')).values.difficulty)).toBe(3);
  // 적 AI 서비스가 읽는 게임 데이터 설정에도 같은 값이 있다.
  expect(await page.evaluate(() => window.netstorm._gameData.readInt('difficulty', 0).value)).toBe(3);
  await clickLabel(page, 'Options'); await clickLabel(page, 'Difficulty');
  expect(await checkedLabels(page)).toEqual(['Hard']);
  await clickLabel(page, 'Easy'); await page.waitForTimeout(300);
  expect(await page.evaluate(() => window.netstorm._gameData.readInt('difficulty', 0).value)).toBe(1);
  expect(errors).toEqual([]);
});

test('한국어 화면에서 난이도 메뉴 이름이 번역된다', async ({ page }) => {
  test.setTimeout(90000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message));
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, difficulty: 3 } })));
  await openMain(page, '/?lang=ko&aspect=4:3');
  await clickLabel(page, '옵션'); await clickLabel(page, '난이도');
  expect(await checkedLabels(page)).toEqual(['어려움']);
  expect(await page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.map((item) => item.label))).toEqual(['쉬움', '보통', '어려움']);
  expect(errors).toEqual([]);
});

// 사전 해금 프로필의 실제 선택·저장·스커미시 표시를 브라우저 입력으로 확인한다. 자연 결과 해금은 별도 검증이다.
test('해금된 양끝 난이도는 한국어 Options와 스커미시 AI별 선택에서 저장된다', async ({ page }, testInfo) => {
  test.setTimeout(120000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); // 브라우저의 실제 예외를 수집한다.
  await page.addInitScript(() => { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0, difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1 } })); });
  await openMain(page, '/?lang=ko&aspect=4:3');
  await clickLabel(page, '옵션'); await clickLabel(page, '난이도');
  expect(await page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.map((item) => item.label))).toEqual(['아주 쉬움', '쉬움', '보통', '어려움', '아주 어려움']);
  await page.screenshot({ path: testInfo.outputPath('difficulty-five-options.png') });
  await clickLabel(page, '아주 어려움');
  expect(await page.evaluate(() => window.netstorm._settings.get('difficulty'))).toBe(5);
  await page.evaluate(() => window.netstorm._openTell('Patch1101.SkirmishAi(2)'));
  await page.locator('[data-netstorm-panel=skirmish] [data-ai="1"]').getByRole('button', { name: '아주 쉬움' }).click();
  expect(await page.evaluate(() => window.netstorm._settings.get('skirmishAi2Diff'))).toBe(4);
  await page.screenshot({ path: testInfo.outputPath('difficulty-five-skirmish.png') });
  await page.reload();
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
  expect(await page.evaluate(() => [window.netstorm._settings.get('difficulty'), window.netstorm._loadSkirmishSettings().ai[0].difficulty])).toEqual([5, 4]);
  expect(errors).toEqual([]);
});
// 실제 1-1 미션의 간헐천(TYPE 122)이 설정 난이도의 기본 자원량으로 놓이는지 본다(아주 쉬움 4000·보통 3000·어려움 2000).
// 계산 함수와 별개로 로그인에서 월드 적재까지의 결선을 확인한다. dotnetpj가 이 결선을 놓쳐 모든 난이도가 3000이던 것(DN 2.473)과 같은 빈칸이 웹에 없는지 고정한다. (2026-12-25 E3026)
for (const [difficulty, capacity] of [[4, 4000], [2, 3000], [3, 2000]]) test(`난이도 ${difficulty}의 미션 간헐천 기본량은 ${capacity}이다`, async ({ page }) => {
  test.setTimeout(120000);
  const errors = []; page.on('pageerror', (error) => errors.push(error.message)); // 브라우저의 실제 예외를 수집한다.
  await page.addInitScript((level) => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0, difficultyVeryEasyUnlocked: 1, difficulty: level } })), difficulty);
  await openMain(page, '/?aspect=4:3');
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('thewarbegins'));
  await page.waitForFunction(() => window.netstorm?._campaignDisplayActive(), null, { timeout: 60000 });
  const amounts = await page.evaluate(() => {
    const pool = window.netstorm._campaignWorld.session().core().pool, found = new Set();
    // 살아 있는 모든 간헐천의 자원량(+0c)을 모은다.
    for (let sid = 1; sid < pool.capacity; sid += 1) { const raw = pool.slot(sid); if (!(raw[11] & 5) && raw[10] === 122) found.add(raw[12] | raw[13] << 8); }
    return [...found];
  });
  expect(amounts).toEqual([capacity]); expect(errors).toEqual([]);
});
