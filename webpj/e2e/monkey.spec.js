// 임의 클릭·키·메뉴 조작(몽키)으로 미션 화면의 오류와 입력 큐 먹통을 찾는다. NETSTORM_MONKEY_SECONDS 를 정한 실행에서만 돈다(조합 3개 × 그 시간).
// 시드가 고정이라 같은 조작열이 재현되며, 오류나 큐 머리가 0.75초 넘게 남는 먹통이 나오면 바로 멈추고 마지막 조작 8개를 알린다. 안내 창은 가끔 마지막 단추로 닫는다. (2026-11-20 WB04-E1128)
// 사용: `$env:NETSTORM_MONKEY_SECONDS=150; npx playwright test e2e/monkey.spec.js --workers=1`
const { test, expect } = require('@playwright/test');
// 조작 시간(초)이다. 설정하지 않으면 건너뛴다.
const SECONDS = Number(process.env.NETSTORM_MONKEY_SECONDS ?? 0);
// 지정 글자의 메뉴 항목이 나타나면 그 위치를 마우스로 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}
// 재현 가능한 난수(시드 고정)이다.
function rng(seed) { let s = seed >>> 0; return () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; }; }
// 미션 화면에서 쓰는 단축키와 임의 키이다.
const KEYS = ['p', 'r', 'n', 'q', 'w', 'a', 's', 'z', 'y', 'x', 'e', 'Escape', 'F2', 'F3', 'F4', 'F5', 'F6', 'F8', 'F9', 'Shift+F9', 't', 'Shift+F3', 'c', 'Tab', 'Enter', 'Space', 'h', 'ArrowUp', 'ArrowLeft',
  // 새로 연결한 키(최근 손실 위치 U·마지막 생산 항목 D·화면 위치 저장/호출 숫자·Pause·운반체 순환 Ctrl-F5)이다. (E1165)
  'u', 'd', '1', '2', 'Shift+1', 'Shift+2', 'Pause', 'Control+F5'];
// 몽키를 돌릴 미션을 고른다. NETSTORM_MONKEY_MISSION='묶음:미션,묶음:미션' (예: 'Complete Victory:FinalConfrontation')을 정하면 기본 3조합 대신 그 미션들만 돈다.
// 정하지 않으면 기존대로 campaign-1-1·skirmish-3·campaign-1-1-b 를 돈다. (2026-11-21 WB04-E1134)
const PICKED = (process.env.NETSTORM_MONKEY_MISSION ?? '').split(',').map((text) => text.trim()).filter(Boolean).map((text, index) => { const [group, mission] = text.split(':'); return { name: `campaign-${mission}`, seed: 44 + index * 11, group, mission }; });
const SCENARIOS = PICKED.length > 0 ? PICKED : [{ name: 'campaign-1-1', seed: 11 }, { name: 'skirmish-3', seed: 22 }, { name: 'campaign-1-1-b', seed: 33 }];
// 시나리오마다 몽키 검사를 만든다.
for (const scenario of SCENARIOS) {
  test(`monkey ${scenario.name}`, async ({ page }) => {
    test.skip(!(SECONDS > 0), 'NETSTORM_MONKEY_SECONDS 를 설정한 실행에서만 돈다');
    test.setTimeout((SECONDS + 150) * 1000);
    const errors = []; page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error' && !message.text().includes('Islandlist.cpp:676')) errors.push(message.text()); });
    // autoDemo 를 꺼 미션이 시작되지 않았을 때 45초 뒤 Auto-Demo 가 대신 도는 거짓 진행을 막는다. (2026-11-21 WB04-E1165)
    const settings = { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, skirmishAiCount: 3, autoDemo: 0 };
    // 튜토리얼과 필요하면 캠페인 미션을 완료 상태로 저장한다.
    await page.addInitScript(({ v, all }) => { localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: v })); const done = {}; for (const k of ['Tutorial1','Tutorial2','Tutorial3','Tutorial4','Tutorial5','Tutorial6', ...(all ? ['TheWarBegins','MasterOfWhirligigs','SaveTheIsland','FragileFortune','ThunderingPower','DissolvedAlliance','TheNoose','RainVsRain','RunForIt','GuardMyBack','Surrounded','BreakingThrough','ToTheRescue','Vicious','EnemyTerritory','FinalConfrontation','bc1menu76','bc2bridging76','bc3acid_bar76','bc4bow_rush76','bc5walkers76','bc6mows76','bc7sun_bars76','bc8fury76','bc9ssun_bars76'] : [])]) done['Done' + k] = '1'; localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: done })); }, { v: settings, all: Boolean(scenario.mission) });
    await page.setViewportSize({ width: 1024, height: 768 }); await page.goto('/?aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    await clickLabel(page, 'Campaign');
    if (scenario.name.startsWith('skirmish')) { await clickLabel(page, 'Skirmish'); await page.click('[data-netstorm-panel=skirmish] [data-action=start]'); }
    else { await clickLabel(page, scenario.group ?? 'Struggle For Freedom'); const label = await page.evaluate((name) => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin' && item.command.argument === name)?.label, scenario.mission ?? 'TheWarBegins'); await clickLabel(page, label); }
    await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 120000 });
    // 시작 안내 창의 마지막 단추를 눌러 닫는다.
    for (let i = 0; i < 6; i += 1) { const l = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null); if (l === null) break; await clickLabel(page, l); await page.waitForTimeout(400); }
    const next = rng(scenario.seed), actions = []; let stuck = null;
    const started = Date.now();
    // 제한 시간 동안 오류나 먹통이 없으면 무작위 조작을 계속한다.
    while (Date.now() - started < SECONDS * 1000 && errors.length === 0 && !stuck) {
      const r = next(); let action;
      if (r < 0.35) { const x = 90 + Math.floor(next() * 930), y = 20 + Math.floor(next() * 740); action = ['left', x, y]; await page.mouse.click(x, y, { delay: 30 }); }
      else if (r < 0.6) { const x = 90 + Math.floor(next() * 930), y = 20 + Math.floor(next() * 740); action = ['right', x, y]; await page.mouse.click(x, y, { button: 'right', delay: 30 }); }
      else if (r < 0.85) { const key = KEYS[Math.floor(next() * KEYS.length)]; action = ['key', key]; await page.keyboard.press(key); }
      else if (r < 0.92) { const x = 2 + Math.floor(next() * 78), y = 20 + Math.floor(next() * 740); action = ['left-hud', x, y]; await page.mouse.click(x, y, { delay: 30 }); }
      else { const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null); action = ['dialog', label]; if (label !== null) await clickLabel(page, label); }
      actions.push(action); if (actions.length > 12) actions.shift();
      await page.waitForTimeout(150);
      const head = await page.evaluate(() => { const q = window.netstorm._clientInputQueue; const h = q?.peek(); return h ? h.code.toString(16) : null; });
      if (head) { await page.waitForTimeout(600); const again = await page.evaluate(() => { const q = window.netstorm._clientInputQueue; const h = q?.peek(); return h ? h.code.toString(16) : null; }); if (again === head) stuck = head; }
      if (!(await page.evaluate(() => Boolean(window.netstorm?._campaignWorld)))) { actions.push(['LEFT-MISSION']); break; }
    }
    expect(errors, `${scenario.name} 마지막 조작 ${JSON.stringify(actions.slice(-8))}`).toEqual([]); expect(stuck, `${scenario.name} 입력 큐 머리 ${stuck}, 마지막 조작 ${JSON.stringify(actions.slice(-8))}`).toBeNull();
  });
}
