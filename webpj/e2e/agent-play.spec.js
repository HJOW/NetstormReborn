// AI용 MCP 도구(netstorm_dialog·dialog_click·view·placement_candidates·input)만으로 메인 메뉴에서 1-1을 시작해 창 닫기·워크샾 건설·골렘 생산·채집·다리·회수를 한다.
// 화면 그림과 미리 적은 좌표를 쓰지 않는다. 순서와 기대는 tools/mcp_first_mission_play.py(cpppj·dotnetpj)와 같다. 승리·포획·희생은 하지 않는다. (2026-12-29 WB04-E3063)
const { test, expect } = require('@playwright/test');

// 언어마다 같은 절차를 돌린다. key 로 누르므로 언어별 글자는 확인용으로만 쓴다.
for (const [language, start] of [['ko', '미션 시작'], ['en', 'Play Mission']]) {
  test(`AI 도구만으로 1-1 조작 (${language})`, async ({ page }) => {
    test.setTimeout(420000);
    const errors = []; page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); });
    await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } })));
    await page.setViewportSize({ width: 1024, height: 768 }); await page.goto(`/debug.html?lang=${language}&aspect=4:3`);
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 }); await page.locator('canvas').click();
    await page.waitForFunction(() => window.netstorm?.state === 'mainMenu', null, { timeout: 60000 });
    await page.evaluate(async () => { const { GameAgentHost } = await import('./platform/game-agent-host.js'); window.agent = new GameAgentHost(window.netstorm); });
    // 도구 하나를 부른다. 이름은 GameAgentHost 의 메서드이며 WebMCP 등록표가 같은 메서드를 쓴다.
    const ask = (name, input = {}) => page.evaluate(([method, value]) => window.agent[method](value), [name, input]);
    const view = (input = {}) => ask('view', input), few = () => view({ type: 'none' }), mine = async (type) => (await view({ relation: 'self', type })).objects;
    const click = async (point, button = 'left') => { await ask('input', { type: 'pointer', action: 'click', button, x: point.x, y: point.y }); await page.waitForTimeout(350); };
    // test() 가 참이 될 때까지 기다린다.
    const until = async (check, seconds) => { for (let step = 0; step < seconds * 2; step += 1) { if (await check()) return true; await page.waitForTimeout(500); } return false; };
    // 유닛의 메뉴가 열릴 때까지 자리를 다시 읽고 누른 뒤 줄 번호를 차례로 고른다.
    const menu = async (target, rows) => {
      // 메뉴가 열릴 때까지 최대 8번 대상 객체를 다시 찾아 오른쪽 클릭한다.
      for (let attempt = 0; attempt < 8; attempt += 1) { const now = (await mine(target.type)).find((item) => item.sid === target.sid && item.x !== undefined); if (now) await click(now, 'right'); if ((await few()).menus.some((entry) => entry.object === target.sid)) break; }
      // 고를 행마다 마지막 메뉴의 활성 항목 중 해당 번호를 누른다.
      for (const row of rows) { const items = (await few()).menus.at(-1).items.filter((item) => item.enabled); await click(items[row]); }
    };
    // 들고 있는 것을 (x, y) 에서 가장 가까운 놓을 수 있는 칸에 놓는다.
    const put = async (x, y) => { await ask('input', { type: 'pointer', action: 'move', x, y }); await page.waitForTimeout(350); const found = await ask('placementCandidates', { radius: 16, limit: 20 }); expect(found.candidates.length).toBeGreaterThan(0); await click(found.candidates[0]); return found.typeName; };

    // 메인 메뉴는 메시지 창이 아니며 단추는 menus 에 영어 이름으로 있다.
    expect((await ask('dialog')).open).toBe(false); const main = await view(); expect(main.phase).toBe('menu');
    await click(main.menus.at(-1).items.find((item) => item.key === 'Campaign'));
    const list = await ask('dialog'); expect(list.dialogs[0].kind).toBe('message'); expect(list.section).toBe('UCampaign');
    await ask('dialogClick', { key: '0x02000095:offical3.overview', wait_frames: 10 });
    await ask('dialogClick', { key: '0x0200008b:TheWarBegins', wait_frames: 10 });
    expect(await until(async () => { const state = await ask('dialog'); return state.section === 'A.' && state.pausesGame; }, 60)).toBe(true);

    const first = await ask('dialog'); expect(first.dialogs[0].buttons.map((button) => button.label)).toContain(start); expect((await view()).phase).toBe('briefing');
    // 지식 화면을 열었다 닫는다.
    await ask('dialogClick', { key: '0x020000a0', wait_frames: 30 }); const knowledge = await ask('dialog'); expect(knowledge.dialogs[0].kind).toBe('knowledge'); expect((await few()).menus.length).toBeGreaterThan(1);
    await ask('dialogClick', { key: 'close', wait_frames: 30 });
    if ((await ask('dialog')).open) await ask('dialogClick', { key: '0x02000089', wait_frames: 30 });
    expect(await ask('dialog')).toMatchObject({ open: false, gamePaused: false, dialogs: [] });
    // 잘못된 요청은 누르지 않고 오류를 준다.
    expect(await ask('dialogClick', { key: 'ok' })).toMatchObject({ isError: true, dialog: { open: false } });

    const before = await view(), temple = (await mine('rainVortex'))[0], priest = (await mine('priest'))[0], sp = before.stormPower; expect(sp).toBe(3000); expect(before.mission.toLowerCase()).toBe('thewarbegins');
    // 사제의 정보 창(유닛 설명)을 열고 닫는다. 게임을 멈추지 않는다.
    await menu(priest, [2]); const help = await ask('dialog'); expect(help.dialogs[0].kind).toBe('help'); expect(help.dialogs[0].text.length).toBeGreaterThan(20); await ask('dialogClick', { key: 'ok', wait_frames: 10 }); expect((await ask('dialog')).open).toBe(false);
    await menu(priest, [0, 0, 0]); expect((await few()).holding.type).toBe('sunFactory'); await put(priest.x + 100, priest.y - 90);
    expect(await until(async () => (await mine('sunFactory')).length > 0, 60)).toBe(true); await page.waitForTimeout(15000); expect((await few()).stormPower).toBe(sp - 800);

    const deck = Object.fromEntries((await few()).deck.map((item) => [item.type, item])), golem = deck.sunWalker; expect(golem.cost).toBe(400);
    await click(golem); await ask('input', { type: 'pointer', action: 'move', x: temple.x + 130, y: temple.y - 70 }); await page.waitForTimeout(300);
    // 조회를 여러 번 해도 같은 순간의 게임 상태 덤프가 바뀌지 않는다.
    const same = await page.evaluate(() => { const app = window.netstorm, left = app.sessionDump({ includeAi: true }); window.agent.dialog(); window.agent.view({ terrain: true, limit: 1000 }); window.agent.placementCandidates({ radius: 24, limit: 200 }); window.agent.view(); return left === app.sessionDump({ includeAi: true }); }); expect(same).toBe(true);
    await put(temple.x + 130, temple.y - 70); expect(await until(async () => (await mine('sunWalker')).length > 0, 60)).toBe(true); expect((await few()).stormPower).toBe(sp - 1200); await page.waitForTimeout(8000);

    const unit = (await mine('sunWalker'))[0], geysers = (await view({ type: 'geyser', on_screen: true })).objects.filter((item) => item.x !== undefined), distance = (item) => (item.cellX - unit.cellX) ** 2 + (item.cellY - unit.cellY) ** 2;
    const near = geysers.sort((left, right) => distance(left) - distance(right))[0]; await click(unit); expect((await few()).selected).toBe(unit.sid); await click(near);
    expect(await until(async () => (await few()).stormPower > sp - 1200, 90)).toBe(true); expect((await view({ type: 'geyser' })).objects.find((item) => item.sid === near.sid).resource).toBeLessThan(near.resource);
    const bridges = async () => (await view({ relation: 'self', type: 'bridge', terrain: true, limit: 1000 })).objects.length, count = await bridges(); await click(deck.bridge); await put(temple.x + 150, temple.y + 10); expect(await until(async () => await bridges() > count, 20)).toBe(true);
    const walker = (await mine('sunWalker'))[0], held = (await few()).stormPower; await menu(walker, [0]); expect(await until(async () => (await mine('sunWalker')).length === 0, 20)).toBe(true); expect((await few()).stormPower).toBeGreaterThan(held);
    await page.screenshot({ path: test.info().outputPath('agent-play.png') }); expect(errors).toEqual([]);
  });
}
