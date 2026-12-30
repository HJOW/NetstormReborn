// 실제 Chromium에서 아군 AI와 적 AI가 함께 진행하는 캠페인을 돌리며 매 프레임 모든 AI 본체의 지갑(+0x2d8)과 시설 단계를 읽는 검사 도구다.
// 사용법(webpj에서 `node server.js`를 켠 뒤): node tools/observe-ai-wallet.cjs [미션=thunderingpower] [프레임=16000] [allyPolicy]
//  - 결과는 JSON 한 줄이다: 최저 지갑, 음수가 처음 나온 프레임·소유자(없으면 null), 로컬 시설 최고 단계, 비용이 다른 차감 기록.
//  - 지갑이 음수이거나 페이지 오류가 나면 종료 코드 1이다. 게임 상태는 읽기만 한다.
// (E3013, 2026-12-25 신규: WB-AIPROD-2의 1-5 Thunder 워크샾 업그레이드 장면 재확인용)
const { chromium } = require('@playwright/test');
const { installAllyAi } = require('../e2e/ally-ai-test-control');
const { passTitleScreens } = require('../e2e/start-screens');
// 관측할 미션·프레임 상한·아군 전략 판본이다.
const mission = process.argv[2] ?? 'thunderingpower', limit = Number(process.argv[3] ?? 16000), allyPolicy = process.argv[4] || undefined;

// 메뉴를 지나 미션을 시작하고 매 프레임 지갑을 읽는다.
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
    await installAllyAi(page, mission, { allyPolicy });
    await page.evaluate(name => window.netstorm._beginCampaignFromDialog(name), mission);
    await page.evaluate(() => window.netstorm.stepFixedFrames(120));
    // 현재 안내에서 고른 단추를 실제 마우스로 누르고 입력이 소비될 두 프레임을 진행한다.
    const click = async label => {
      const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), r = app.canvas.getBoundingClientRect(); if (!p) throw new Error('현재 UI 단추 없음: ' + text); return { x: r.left + p.x * r.width / 1024, y: r.top + p.y * r.height / 768 }; }, label);
      await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    };
    // 1-5는 두 장 브리핑이라 A1. 단추로 둘째 장에 간 뒤 시작한다.
    const next = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.find(button => button.command?.name === 'Tell' && button.command.argument === 'A1.')?.label);
    if (next) await click(next);
    await click('Play Mission');
    await page.evaluate(() => { window.walletProbe = { frame: 0, lowest: Infinity, negative: null, level: 0, drops: [], last: {} }; });
    // 500프레임씩 묶어 진행하되 묶음 안에서는 매 프레임 지갑을 읽는다.
    for (let done = 0; done < limit; done += 500) {
      await page.evaluate(count => {
        const app = window.netstorm, probe = window.walletProbe;
        // 지정 프레임만큼 진행하며 매 프레임 AI 지갑과 시설 단계를 관찰한다.
        for (let step = 0; step < count; step += 1) {
          app.stepFixedFrames(1); probe.frame += 1;
          if (app.state !== 'playing' && !app._campaignWorld?.session?.()) continue;
          const session = app._campaignWorld.session(), records = session.playerRecords(), players = new DataView(records.buffer, records.byteOffset, records.byteLength);
          // owner 1..8의 실제 본체만 본다.
          for (let owner = 1; owner < 9; owner += 1) {
            const token = players.getUint32(owner * 180 + 0xb0, true); if (!token) continue;
            const raw = session.aiMemory().bytes(token), wallet = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getInt32(0x2d8, true);
            probe.lowest = Math.min(probe.lowest, wallet);
            if (wallet < 0 && !probe.negative) probe.negative = { frame: probe.frame, owner, wallet };
            const before = probe.last[owner]; if (before !== undefined && wallet - before <= -500) probe.drops.push([probe.frame, owner, before, wallet]);
            probe.last[owner] = wallet;
          }
          // 로컬 시설의 업그레이드 단계(+11 상위 3비트)는 50프레임마다 읽는다.
          if (probe.frame % 50 === 0) {
            const pool = session.core().pool, bytes = pool.bytes(), stride = pool.layout.stride;
            // 네 워크샾 TYPE(85~88) 가운데 살아 있는 로컬 소유 객체만 본다.
            for (let at = 5 * stride; at < pool.capacity * stride; at += stride) if (!(bytes[at + 11] & 3) && bytes[at + 34] === 1 && bytes[at + 10] >= 85 && bytes[at + 10] <= 88) probe.level = Math.max(probe.level, bytes[at + 11] >> 5);
          }
        }
      }, 500);
      if (errors.length) throw new Error('실제 프레임 오류 발생: ' + errors[0]);
      // 진행을 막는 중간 안내는 항복하지 않는 닫기(DoNothing) 단추만 누른다.
      const safe = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.findLast?.(button => button.command?.name === 'DoNothing')?.label);
      if (safe) await click(safe);
    }
    const result = await page.evaluate(() => ({ ...window.walletProbe, state: window.netstorm.state, time: window.netstorm._gameClock.gameSeconds(), sp: window.netstorm._campaignWorld.session().sp(1) }));
    console.log(JSON.stringify({ mission, limit, allyPolicy: allyPolicy ?? null, ...result, drops: result.drops.slice(0, 60) }));
    if (result.negative) process.exitCode = 1;
  } finally { await browser.close(); }
}
run().catch(error => { console.error(error); process.exitCode = 1; });
