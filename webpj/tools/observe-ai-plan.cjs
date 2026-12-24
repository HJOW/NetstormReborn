// 실제 Chromium에서 아군 AI 자동 플레이를 돌리며 20차 개선 AI의 전략 관측(aiplan 한 줄)을 프레임 묶음마다 출력하는 검사 도구다.
// 사용법(webpj에서 `node server.js`를 켠 뒤): node tools/observe-ai-plan.cjs [미션=thewarbegins] [프레임=6000] [allyPolicy] [enemyPolicy]
//  - allyPolicy/enemyPolicy는 'legacy' 또는 'improved'이며 생략하면 규칙대로(아군 개선, 적은 난이도 규칙)다.
//  - 게임 상태·SP·완료값은 바꾸지 않고 읽기만 한다. 페이지 오류가 나면 종료 코드 1이다.
// (E3012, 2026-12-24 신규: WB-AI20-02의 실제 브라우저 확인용)
const { chromium } = require('@playwright/test');
const { installAllyAi } = require('../e2e/ally-ai-test-control');
const { passTitleScreens } = require('../e2e/start-screens');
// 관측할 미션과 실제 프레임 상한이다.
const mission = process.argv[2] ?? 'thewarbegins', limit = Number(process.argv[3] ?? 6000);
// 전략 판본 고정 값이다(빈 문자열이면 지정하지 않는다).
const allyPolicy = process.argv[4] || undefined, enemyPolicy = process.argv[5] || undefined;

// 메뉴를 지나 미션을 시작하고 1000프레임마다 owner별 관측을 한 줄씩 출력한다.
async function run() {
  const browser = await chromium.launch({ headless: true });
  try {
    const page = await browser.newPage({ viewport: { width: 1024, height: 768 }, locale: 'en-US' }), errors = [];
    page.on('pageerror', error => errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.goto('http://localhost:9803/debug.html?fixed=25&aspect=4:3&title=1'); await passTitleScreens(page);
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 });
    await page.locator('canvas').click(); await page.evaluate(() => window.netstorm._prepareCampaignAudio());
    // 시작 그림과 메뉴를 원래 프레임 순서로 통과한다.
    while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await page.evaluate(() => window.netstorm.stepFixedFrames(1));
    await page.evaluate(() => window.netstorm.stepFixedFrames(1));
    await installAllyAi(page, mission, { allyPolicy, enemyPolicy });
    await page.evaluate(name => window.netstorm._beginCampaignFromDialog(name), mission);
    await page.evaluate(() => window.netstorm.stepFixedFrames(120));
    const point = await page.evaluate(() => { const app = window.netstorm, p = app._mainMenu.controlPoint('Play Mission'), r = app.canvas.getBoundingClientRect(); return { x: r.left + p.x * r.width / 1024, y: r.top + p.y * r.height / 768 }; });
    await page.mouse.click(point.x, point.y);
    // 100프레임씩 묶어 진행하고 1000프레임마다 관측을 읽는다.
    for (let frame = 0; frame <= limit; frame += 100) {
      if (frame) await page.evaluate(() => window.netstorm.stepFixedFrames(100));
      if (frame % 1000 !== 0 && frame !== limit) continue;
      const current = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), plans = {};
        // owner 1..8의 전략 관측 한 줄을 모은다(계획이 없으면 빈 문자열이라 뺀다).
        for (let owner = 1; owner < 9; owner += 1) { const text = session.aiImprovedObservation(owner); if (text) plans[owner] = text.split('\t').slice(0, 12).join(' '); }
        return { time: app._gameClock.gameSeconds(), state: app.state, sp: session.sp(1), plans };
      });
      console.log(JSON.stringify({ mission, frame, ...current, errors }));
      if (errors.length) throw new Error('실제 프레임 오류 발생');
    }
  } finally { await browser.close(); }
}
run().catch(error => { console.error(error); process.exitCode = 1; });
