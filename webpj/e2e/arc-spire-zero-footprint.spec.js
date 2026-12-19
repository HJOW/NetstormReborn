// 실제 캠페인3-3의 건설 완료 객체와0×0 대상의 빔·화면·정기 연속 프레임을 검사한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const { loadOracle, oracleFolder, INJECT_SHIFT } = require('./l3-common');
const { passTitleScreens } = require('./start-screens');

test('캠페인3-3 아크 스파이어 두 기와 적 건물 사이의 실제 브라우저 동작', async ({ page }) => {
  test.setTimeout(600000);
  const { plan } = loadOracle(oracleFolder('campaign3-3-wait-l3')), errors = [], details = []; // 원래 미션 시작 입력과 최초 오류를 보관한다.
  page.on('pageerror', (error) => errors.push(error.stack));
  page.on('console', (message) => {
    if (message.type() !== 'error') return;
    errors.push(message.text());
    // 원래 예외 객체의 스택을 문자열 콘솔 출력과 함께 보존한다.
    details.push(Promise.all(message.args().map((arg) => arg.evaluate((value) => value instanceof Error ? { message: value.message, stack: value.stack } : value).catch(() => null))));
  });
  await page.setViewportSize({ width: 1024, height: 768 });
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0 } })));
  await page.goto('/debug.html?fixed=25&originalTutorialPresentation=1&aspect=4:3&title=1'); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
  await page.evaluate(() => window.netstorm._prepareCampaignAudio());
  // 실제 메뉴 도착까지 고정 시각의 정상 프레임을 진행한다.
  while (await page.evaluate(() => window.netstorm.state !== 'mainMenu')) await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  await page.evaluate((mission) => window.netstorm._beginCampaignFromDialog(mission), plan.mission);
  const inputs = plan.steps.filter(([, op]) => op in INJECT_SHIFT).map(([frame, op, arg]) => ({ at: frame + INJECT_SHIFT[op], op, arg })); // 기존 오라클과 같은 실제 시작 단추 입력이다.
  // 시작 단계만 기존 프레임 배치를 유지한다.
  for (let frame = 1; frame <= 400; frame += 1) {
    // 해당 시점의 실제 DOM/캔버스 좌표로 입력한다.
    for (const input of inputs.filter((entry) => entry.at === frame)) {
      if (input.op === 'click-if') {
        const point = await page.evaluate((label) => window.netstorm._mainMenu?.controlPoint(label), input.arg);
        if (point) await page.mouse.click(point.x, point.y);
      } else throw new Error('조사 미션 시작에 없는 입력 ' + input.op);
    }
    await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  }
  // 원래 More 안내가 남으면 게임 시계가 정지하므로 실제 단추로 모두 읽고 진행한다.
  for (let index = 0; index < 12; index += 1) {
    const point = await page.evaluate(() => { const app = window.netstorm; if (!app._gameClock.paused()) return null; const labels = app._mainMenu.dialog?.buttons?.map((button) => button.label) ?? []; const label = ['Play Mission', 'More', 'Continue', 'Done', 'Close', 'OK'].find((candidate) => labels.includes(candidate)); const p = label && app._mainMenu.controlPoint(label); if (!p) throw new Error('안내 진행 단추 누락: ' + labels.join('/')); const r = app.canvas.getBoundingClientRect(); return { x: r.left + p.x * r.width / app._layout.logicalWidth, y: r.top + p.y * r.height / app._layout.logicalHeight, label }; }); // 현재 창의 실제 진행 단추/배율을 읽는다.
    if (!point) break;
    console.log('실제 안내 닫기', point.label); await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(10));
  }
  expect(await page.evaluate(() => window.netstorm._gameClock.paused())).toBe(false);
  const setup = await page.evaluate(() => {
    const app = window.netstorm, session = app._campaignWorld.session(), world = session.world(), ids = [], enemy = world.objects().find(({ object }) => object.owner > 1 && object.owner < 9 && !session.alliances()[9 + object.owner])?.object.owner; // 같은 실제 미션에서 존재하는 적 소유자를 사용한다.
    if (!enemy) throw new Error('Vicious의 실제 적 소유자 누락');
    // 건설 완료 형태를 실제 생성/소유자/Pop으로 준비한다. 실제 지도 범위 안의 빈 남쪽 구간을 사용한다.
    for (const [type, owner, x] of [[149, 1, 160], [149, 1, 204], [86, enemy, 174], [86, enemy, 188], [75, enemy, 196]]) {
      const sid = world.create(type, 2); session.core().owner.set(sid, owner); world.pop(sid, x, 210, 0); ids.push(sid);
    }
    const dude = world.create(70, 2); session.core().owner.set(dude, enemy); world.pop(dude, 168.4014892578125, 209.5985107421875, 0); ids.push(dude); // 사용자 오류의0×0 이동 유닛을 같은 빔 사이에 둔다.
    const particles = session.particles(), original = particles.addBeam, beams = []; // 원래 효과와 반환/예외를 보존하는 관측이다.
    particles.addBeam = function (...args) { beams.push(args.slice(0, 2)); return original.apply(this, args); };
    app._arcSpireRegression = { particles, original, beams }; app._campaignWorld.centerCamera(182, 210);
    return { ids, dude, footprint: [session.core().types[70].footX, session.core().types[70].footY], started: app._clientGuide.current().runtime.gate.started, objects: world.objects().filter(({ sid }) => ids.includes(sid)) };
  });
  expect(setup.objects.length).toBe(6); expect(setup.footprint).toEqual([0, 0]);
  let failure = null; // 첫 오류에서 멈춰 동일 실패를 반복해서 쌓지 않는다.
  try {
    // 실제10초 동안 정기 예약/0×0 대상의 빔/피해/삭제/표시를 유지한다.
    for (let frame = 0; frame < 400; frame += 20) { await page.evaluate(() => window.netstorm.stepFixedFrames(20)); if (errors.length) break; }
  } catch (error) { failure = error.stack; }
  const final = await page.evaluate((ids) => { const app = window.netstorm, session = app._campaignWorld.session(), observed = app._arcSpireRegression; observed.particles.addBeam = observed.original; delete app._arcSpireRegression; return { frame: app._fixedFrameCount, beams: observed.beams, objects: session.world().objects().filter(({ sid }) => ids.includes(sid)), counts: ids.slice(0, 2).map((sid) => session.core().processes.findEvent(sid, 0)?.count) }; }, setup.ids);
  fs.writeFileSync('extracted/arc-spire-browser-probe.json', JSON.stringify({ setup, final, errors, details: await Promise.all(details), failure }, null, 2), 'utf8');
  await page.screenshot({ path: 'extracted/arc-spire-browser-probe.png' });
  expect(failure).toBeNull(); expect(errors).toEqual([]); expect(final.counts.every((count) => count > 5)).toBe(true);
  expect(final.beams.some(([, target]) => target === setup.dude)).toBe(true); expect(final.beams.some(([, target]) => target === setup.ids[1])).toBe(true);
});
