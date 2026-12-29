// 20차 개선 AI의 사제가 신전 곁에 머무는지 실제 1-5 화면에서 확인한다(E3064, cpppj CP1592와 같은 규칙).
// 두 진영 모두 개선 AI·어려움이며 정해진 프레임에서 멈춘다. 승패까지 가는 시험이 아니다. 게임 상태는 읽기만 한다.
const { test, expect } = require('@playwright/test');
const { installAllyAi } = require('./ally-ai-test-control');
const { passTitleScreens } = require('./start-screens');

// 실행할 프레임 수다. 25ms 고정 시각이며 환경 변수로 늘릴 수 있다.
const FRAMES = Number(process.env.NETSTORM_PRIEST_FRAMES ?? 6000);

test('개선 AI: 1-5에서 사제가 신전 곁을 떠나 다른 땅으로 달아나지 않는다', async ({ page }) => {
  test.setTimeout(3000000);
  // 실제 프레임 오류를 모은다.
  const errors = [];
  page.on('pageerror', (error) => errors.push(error.stack ?? error.message));
  page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
  await page.setViewportSize({ width: 1024, height: 768 });
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
  await page.goto('/debug.html?fixed=25&aspect=4:3&title=1&lang=en', { waitUntil: 'domcontentloaded', timeout: 120000 }); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 120000 });
  await page.locator('canvas').click(); await page.evaluate(() => window.netstorm._prepareCampaignAudio());
  while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await page.evaluate(() => window.netstorm.stepFixedFrames(1)); // 시작 그림을 넘긴다.
  await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  await installAllyAi(page, 'thunderingpower', { allyPolicy: 'improved', enemyPolicy: 'improved', levels: { ally: 3, enemy: 3 } });
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('thunderingpower')); await page.evaluate(() => window.netstorm.stepFixedFrames(120));
  // 이름이 name인 단추가 화면에 있으면 누른다.
  const press = async (name) => {
    const point = await page.evaluate((label) => { const app = window.netstorm, p = app._mainMenu?.controlPoint(label), r = app.canvas.getBoundingClientRect(); return p ? { x: r.left + p.x * r.width / 1024, y: r.top + p.y * r.height / 768 } : null; }, name);
    if (point) { await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(5)); }
  };
  for (const label of ['More', 'More', 'More', 'Play Mission']) await press(label); // 시작 창은 여러 장이라 임무 시작 단추가 나올 때까지 넘긴다.
  const rows = [];
  // 500프레임마다 두 사제와 신전의 위치, 사제 안전 횟수를 읽는다.
  for (let frame = 500; frame <= FRAMES; frame += 500) {
    // 한 번에 100프레임씩 돌린다. 적의 편지 창은 게임을 멈추므로 보이면 바로 닫는다.
    for (let step = 0; step < 5; step += 1) { await page.evaluate(() => window.netstorm.stepFixedFrames(100)); await press('Fight On'); }
    rows.push(await page.evaluate((number) => {
      const session = window.netstorm._campaignWorld?.session(); if (!session) return { number, ended: true };
      const core = session.core(), owners = [1, 2].map((owner) => {
        const token = session.participation().brain(owner); if (!token) return null;
        const bytes = session.aiMemory().bytes(token), body = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength), temple = body.getUint32(0x294, true), priest = body.getUint32(0x29c, true);
        if (!temple || !priest) return { owner, temple, priest };
        const raw = core.pool.slot(priest), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), center = core.neighbors.center(temple), x = view.getFloat32(14, true), y = view.getFloat32(18, true);
        return { owner, x, y, hp: view.getInt32(26, true), away: Math.hypot(x - center[0], y - center[1]), going: session.aiPriestDestination(priest), safety: session.aiPriestObservation(owner), plan: session.aiImprovedObservation(owner).split('\t')[0] };
      });
      return { number, owners };
    }, frame));
  }
  // 위험해서 돌아온 뒤에도 신전에서 멀리 자리 잡지 않는다. 채집과 건설을 하러 다니는 것은 막지 않으므로 마지막 관측들의 가장 가까운 거리만 본다.
  for (const row of rows) console.log(JSON.stringify(row));
  const own = rows.flatMap((row) => row.owners ?? []).filter((item) => item && item.owner === 1);
  expect(own.length).toBeGreaterThan(0); expect(own[0].plan).toBe('improved'); expect(own[0].safety).toContain('priest spots=');
  const placed = own.filter((item) => item.away !== undefined); expect(Math.min(...placed.slice(-4).map((item) => item.away))).toBeLessThanOrEqual(10);
  expect(errors).toEqual([]);
});
