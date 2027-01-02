// 스커미시에서 인공지능마다 언제 무엇을 지었는지 기록해, 난이도별 행동 간격과 인공지능 사이의 활동량 차이를 재는 도구이다.
// 사용: 먼저 `node server.js` 를 띄우고 webpj 에서 `node tools/ai-cadence-telemetry.cjs <AI 수> <난이도,…> <씨앗,…> <게임 초> <프레임 ms> <결과 json> [시작 자금]`.
// 난이도 자리에 `4/1/2/5` 처럼 빗금으로 적으면 2번 인공지능부터 차례로 서로 다른 난이도를 준다. AI 수 자리에 미션 이름(예: EnemyTerritory)을 적으면 그 캠페인 미션을 메인 옵션 난이도로 진행한다. 시작 자금을 적으면 생성 대본의 5000을 그 값으로 바꾼다.
// 환경 변수 `NETSTORM_CADENCE_ALLY=1/1/0/0` 을 주면 2번 인공지능부터 차례로 플레이어 편(1)과 적(0)을 정한다(기본은 모두 적).
// 게임 규칙과 상태는 바꾸지 않고 배치 함수의 앞뒤 값만 읽는다. 플레이어는 아무 행동도 하지 않는다. (2027-01-02 난이도·행동 주기 점검)
const fs = require('node:fs'), { chromium } = require('@playwright/test');
const { passTitleScreens } = require('../e2e/start-screens');
// 명령줄 인자이다. 난이도와 씨앗은 쉼표로 여러 개를 준다.
const [countText = '4', levelText = '2,1', seedText = '1', secondText = '300', frameText = '25', output = 'extracted/ai-cadence.json', money = '5000'] = process.argv.slice(2);
const MISSION = /^\d+$/u.test(countText) ? null : countText, COUNT = MISSION ? 7 : Number(countText), LEVELS = levelText.split(','), SEEDS = seedText.split(',').map(Number), SECONDS = Number(secondText), FRAME = Number(frameText), ALLIES = (process.env.NETSTORM_CADENCE_ALLY ?? '0').split('/').map(Number);

// 실제 단추 좌표를 논리 화면에서 브라우저 마우스로 누른다.
async function click(page, label) {
  const point = await page.evaluate((text) => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
  await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
}

// 배치(다리·시설·채취 유닛·워크샾)·시설 생산 관리·배치 종류 선택을 감싸 인공지능 번호와 게임 시각을 남긴다. 반환값과 효과는 그대로 전달한다.
async function observe(page) {
  await page.evaluate(async () => {
    const [{ RawAiDeployment }, { RawAiDropSelection }] = await Promise.all([import('./core/raw-ai-deployment.js'), import('./core/raw-ai-drop-selection.js')]);
    window.cadence = { events: [], selects: {} };
    // 현재 본체의 소유자와 지갑을 읽는다.
    const view = (token) => { const raw = window.netstorm._campaignWorld.session().aiMemory().bytes(token); return new DataView(raw.buffer, raw.byteOffset, raw.byteLength); };
    const place = RawAiDeployment.prototype.place, select = RawAiDropSelection.prototype.select;
    RawAiDeployment.prototype.place = function (token, type, ...rest) {
      const before = view(token).getInt32(0x2d8, true), result = place.call(this, token, type, ...rest), now = view(token);
      window.cadence.events.push({ t: window.netstorm._gameClock.gameSeconds(), o: now.getUint32(0x260, true), type, sp: before });
      return result;
    };
    RawAiDropSelection.prototype.select = function (token, ...rest) { const o = view(token).getUint32(0x260, true); window.cadence.selects[o] = (window.cadence.selects[o] ?? 0) + 1; return select.call(this, token, ...rest); };
  });
}

// 난이도와 씨앗마다 새 브라우저 문맥에서 같은 시간만큼 진행하고 결과를 모은다.
async function run() {
  const browser = await chromium.launch({ headless: true }), results = [];
  try {
    // 씨앗마다 난이도만 바꾼 게임을 차례로 진행한다.
    for (const seed of SEEDS) for (const level of LEVELS) {
      const context = await browser.newContext({ viewport: { width: 1024, height: 768 }, locale: 'en-US' }), page = await context.newPage(), errors = [];
      page.on('pageerror', (error) => errors.push(error.stack ?? error.message));
      const values = { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, difficulty: MISSION ? Number(level) : 2, skirmishAiCount: COUNT, difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1 };
      // 인공지능마다 난이도와 편을 정한다.
      for (let owner = 2; owner <= 8; owner += 1) { const each = level.split('/').map(Number); values[`skirmishAi${owner}Diff`] = each[(owner - 2) % each.length]; values[`skirmishAi${owner}Ally`] = ALLIES[(owner - 2) % ALLIES.length]; }
      await page.addInitScript((settings) => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: settings })), values);
      await page.goto(`http://localhost:9803/debug.html?fixed=${FRAME}&aspect=4:3&title=1&lang=en`); await passTitleScreens(page);
      await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 }); await page.locator('canvas').click(); await page.evaluate(() => window.netstorm._prepareCampaignAudio());
      // 메인 메뉴가 될 때까지 고정 프레임을 하나씩 진행한다.
      while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await page.evaluate(() => window.netstorm.stepFixedFrames(1));
      await page.evaluate(() => window.netstorm.stepFixedFrames(1)); await observe(page);
      // 미션은 대화 창의 시작 함수를, 스커미시는 같은 씨앗의 생성 대본을 쓴다.
      if (MISSION) await page.evaluate((name) => window.netstorm._beginCampaignFromDialog(name), MISSION);
      else await page.evaluate(async ([value, sp]) => { const { buildSkirmishLaunch } = await import('./core/skirmish-setup.js'), app = window.netstorm; const launch = buildSkirmishLaunch(app._loadSkirmishSettings(), value); launch.script = launch.script.replaceAll('StartMoney=5000', `StartMoney=${sp}`); window.cadence.islands = launch.islands.map((island) => `${island.fort}:${island.territory}`); await app._beginSkirmish(launch); }, [seed, money]);
      // 시작 안내 창이 뜨고 로컬 접속이 준비될 때까지 진행한다.
      for (let frame = 0; frame < 3000; frame += 1) { if (await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog) && Boolean(window.netstorm._campaignWorld?.session().localConnectionReady()))) break; await page.evaluate(() => window.netstorm.stepFixedFrames(1)); }
      await click(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.find((button) => /play mission/iu.test(button.label))?.label ?? window.netstorm._mainMenu.dialog.buttons[0].label)); await page.evaluate(() => { window.netstorm._presenter.present = () => {}; });
      const start = await page.evaluate(() => window.netstorm._gameClock.gameSeconds()), samples = [];
      // 게임 시각으로 지정한 초가 지날 때까지 200프레임씩 진행하며 지갑과 설정 값을 남긴다.
      for (let step = 0; step < SECONDS * 1000 / FRAME / 200 && !errors.length; step += 1) {
        await page.evaluate(() => window.netstorm.stepFixedFrames(200));
        const sample = await page.evaluate((count) => { const app = window.netstorm, session = app._campaignWorld.session(), rows = []; for (let owner = 2; owner < 2 + count; owner += 1) { const token = session.participation().brain(owner); if (!token) continue; const raw = session.aiMemory().bytes(token), v = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); rows.push({ o: owner, sp: v.getInt32(0x2d8, true), goal: v.getUint32(0x2d4, true), draw: v.getFloat32(0x220, true), move: v.getFloat32(0x228, true), want: v.getInt32(0x234, true), have: v.getInt32(0x2e4, true), state: Object.fromEntries([0x248, 0x258, 0x264, 0x294, 0x298, 0x2a8, 0x2c8, 0x2cc, 0x2d0, 0x3c8, 0x3cc, 0x3e0, 0x3ec, 0x3f0, 0x400, 0x570, 0x574, 0x5a0, 0x5a4, 0x5f0, 0x604, 0x628].map((at) => [at.toString(16), v.getInt32(at, true)])), due: Object.fromEntries([0x5a8, 0x5b0, 0x5b8, 0x5c0, 0x5c8, 0x5d0, 0x5e8, 0x630].map((at) => [at.toString(16), Number(v.getFloat64(at, true).toFixed(1))])), walk: [0xad0, 0xad4].map((at) => v.getFloat32(at, true)), priest: ((sid) => { if (!sid) return null; const found = session.world().objects().find((item) => (item.sid?.value ?? item.sid ?? item.object.sid) === sid); return [sid, found?.object.x, found?.object.y]; })(v.getUint32(0x29c, true)) }); } return { t: app._gameClock.gameSeconds(), rows, dialog: app._mainMenu.dialog?.buttons?.at(-1)?.label ?? null }; }, COUNT);
        samples.push(sample); if (sample.dialog && !MISSION) break;
      }
      const cadence = await page.evaluate(() => ({ ...window.cadence, types: window.netstorm._campaignWorld.session().core?.types?.length ?? 0, names: window.netstorm._gameAssets.types().map((type) => type?.assetName ?? '') }));
      results.push({ mission: MISSION, level, seed, count: COUNT, frame: FRAME, start, samples, ...cadence, errors }); fs.writeFileSync(output, JSON.stringify(results));
      console.log(JSON.stringify({ seed, level, end: samples.at(-1)?.t, dialog: samples.at(-1)?.dialog, events: cadence.events.length, errors })); await context.close();
    }
  } finally { await browser.close(); }
}
run().catch((error) => { console.error(error.stack ?? error); process.exitCode = 1; });
