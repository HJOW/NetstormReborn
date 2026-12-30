// 사제의 우클릭 메뉴로 신전·워크샾·제단을 짓는 과정(메뉴 선택 → 건설 위치 미리보기 → 위치 클릭 → 건설)을 실제 Chromium 의 마우스 조작으로 확인한다. (2026-11-21 WB04-E1135)
// 특히 건설 위치를 지정할 때 미리보기(건물 그림·사각 테두리·비용 표시)가 마우스 위치를 따라 그려지는지 캔버스 픽셀로 확인한다.
// 연결 전에는 미리보기가 카메라 픽셀 원점만큼 어긋나 섬 밖(마우스에서 수백 픽셀 떨어진 곳)에 그려졌다. 유효 판정과 실제 배치는 마우스 위치 기준이라 눈에 띄지 않았다.
// 신전은 이미 신전을 가진 미션(The War Begins!)에서는 원본처럼 비활성이라 신전이 없는 Tutorial2 에서, 워크샾·제단은 The War Begins! 에서 확인한다.
const { test, expect } = require('@playwright/test');

// 화면비를 환경 변수 NETSTORM_E2E_ASPECT('4:3' 기본, '16:9', '16:10')로 고른다. 화면비별 브라우저 크기이다. 예: `$env:NETSTORM_E2E_ASPECT='16:9'; npx playwright test e2e/mission-build-placement.spec.js`. (2026-11-21 WB04-E1143)
const ASPECT = process.env.NETSTORM_E2E_ASPECT ?? '4:3';
const VIEWPORTS = { '4:3': { width: 1024, height: 768 }, '16:9': { width: 1280, height: 720 }, '16:10': { width: 1280, height: 800 } };
if (!VIEWPORTS[ASPECT]) throw new Error(`지원하지 않는 화면비 ${ASPECT}`);

// 실제 돌 버튼의 논리 좌표를 브라우저 마우스 좌표로 바꿔 누른다.
async function clickLabel(page, label) {
  await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label, { timeout: 30000 });
  const point = await page.evaluate((text) => {
    const app = window.netstorm, logical = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical.x * rect.width / app._mainMenu.width, y: rect.top + logical.y * rect.height / app._mainMenu.height };
  }, label);
  await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 메인 메뉴에서 묶음의 미션을 시작하고 열린 안내 창을 모두 닫아 시계가 흐르게 한다.
async function startMission(page, group, mission) {
  await page.addInitScript(() => {
    localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0 } }));
    // Tutorial 여섯 개를 완료 상태로 저장해 캠페인 잠금을 푼다.
    const done = {}; for (const name of ['Tutorial1', 'Tutorial2', 'Tutorial3', 'Tutorial4', 'Tutorial5', 'Tutorial6']) done[`Done${name}`] = '1'; localStorage.setItem('netstorm.progress', JSON.stringify({ version: 1, values: done }));
  });
  await page.setViewportSize(VIEWPORTS[ASPECT]); await page.goto(`/?aspect=${ASPECT}`);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click();
  await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
  await clickLabel(page, 'Campaign'); await clickLabel(page, group);
  const label = await page.evaluate((name) => window.netstorm._mainMenu.dialog.menu.items.find((item) => item.command?.name === 'MissionBegin' && item.command.argument === name)?.label, mission);
  await clickLabel(page, label);
  await page.waitForFunction(() => window.netstorm?._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1, null, { timeout: 120000 });
  await closeDialogs(page);
}

// 열려 있는 안내 창을 마지막(주) 단추로 닫고, 창이 없고 게임 시계가 흐를 때까지 반복한다. 안내 창 사이의 짧은 빈 순간(다음 창이 곧 열림)에 끝나지 않도록
// 창이 없어도 시계가 멈춰 있으면 기다린다. 화면비에 따라 프레임 타이밍이 달라 한 번 훑는 방식은 16:9 에서 멈춘 채 끝났다. (2026-11-21 WB04-E1143)
async function closeDialogs(page) {
  // 안내 창이 없고 시계가 흐를 때까지 최대 40번 반복해 닫는다.
  for (let index = 0; index < 40; index += 1) {
    const state = await page.evaluate(() => ({ button: window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null, paused: window.netstorm._gameClock.paused() }));
    if (state.button !== null) { await clickLabel(page, state.button); await page.waitForTimeout(500); continue; }
    if (!state.paused) { await page.waitForTimeout(400); if (!(await page.evaluate(() => window.netstorm._gameClock.paused() || Boolean(window.netstorm._mainMenu.dialog)))) return; continue; }
    await page.waitForTimeout(500);
  }
  await page.waitForFunction(() => !window.netstorm._gameClock.paused(), null, { timeout: 20000 });
}

// 사제를 우클릭해 건설 메뉴를 열고 [행 번호…] 경로로 건물을 골라 커서에 쥔다. 쥔 건물 TYPE 과 사제의 화면 좌표(브라우저 기준)를 돌려준다.
async function pickBuilding(page, path) {
  const priest = await page.evaluate(() => {
    const app = window.netstorm, world = app._campaignWorld, session = world.session(), sid = session.findPriestParticipation(session.localOwner()), hits = [];
    // 화면을 훑어 사제가 적중하는 좌표를 모두 모은다.
    for (let y = 10; y < 760; y += 3) for (let x = 90; x < 1020; x += 3) if (world.pick(x, y, 0) === sid) hits.push([x, y]);
    const rect = app.canvas.getBoundingClientRect(), hit = hits[Math.floor(hits.length / 2)];
    return { sid, x: rect.left + hit[0] * rect.width / app._layout.logicalWidth, y: rect.top + hit[1] * rect.height / app._layout.logicalHeight };
  });
  await page.mouse.move(priest.x, priest.y); await page.mouse.click(priest.x, priest.y, { button: 'right', delay: 60 });
  // 사제의 객체 메뉴가 열릴 때까지 기다린다.
  await page.waitForFunction((sid) => { const root = window.netstorm._clientGump; for (let token = root.root().child; token; token = root.node(token).next) if (root.node(token).command === 26 && root.node(token).object === sid) return true; return false; }, priest.sid, { timeout: 10000 });
  // 열린 사제 객체 메뉴의 토큰을 읽어 온다.
  let menu = await page.evaluate((sid) => { const root = window.netstorm._clientGump; for (let token = root.root().child; token; token = root.node(token).next) if (root.node(token).command === 26 && root.node(token).object === sid) return token; return 0; }, priest.sid);
  // 메뉴의 한 행을 실제 마우스로 누르고 하위 메뉴가 있으면 펼쳐질 때까지 기다린다.
  const clickRow = async (token, index) => {
    const point = await page.evaluate(({ token, index }) => {
      const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
      return { child: node.items[index].childId ? root.createState().entries[node.items[index].childId] : 0,
        x: rect.left + (bounds.left + 8) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[index] + node.heights[index] / 2) * rect.height / app._layout.logicalHeight };
    }, { token, index });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction((child) => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child, { timeout: 10000 });
    return point.child;
  };
  // 첫 행은 항상 Construct, 이어서 종류별 경로를 따라간다.
  menu = await clickRow(menu, 0); expect(menu, '건설 메뉴').toBeTruthy();
  // 지정한 경로의 행을 차례로 눌러 건설할 건물을 고른다.
  for (let depth = 0; depth < path.length; depth += 1) { const child = await clickRow(menu, path[depth]); if (depth < path.length - 1) { expect(child, '하위 메뉴').toBeTruthy(); menu = child; } }
  await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview !== 0, null, { timeout: 10000 });
  const type = await page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().type); expect(type, '쥔 건물 종류').toBeGreaterThan(0);
  return { priest, type };
}

// 건물과 화살표가 선의 일부를 가릴 수 있어 같은 색 네 모서리와 그 사이에 남은 선을 함께 센다.
// 지형의 다른 흰색 선을 피하도록 선택한 건물의 실제 발자국과 같은 직사각형만 비교한다.
const previewBox = (page) => page.evaluate(() => {
  const app = window.netstorm, session = app._campaignWorld.session(), surface = app._surface;
  const { width, height, pixels } = surface, basic = app._clientPaletteScreen.colors().basic;
  const record = session.core().types[session.cursorDropSettings().type];
  const dx = record.footX * 16 - 1, dy = record.footY * 11 - 1;
  let best = { count: 0 };
  // 지도 영역의 가려지지 않은 두 모서리에서 실제 영상의 위치를 찾는다.
  for (let y = 0; y + dy < height; y += 1) {
    // 윗변 양 끝이 표시된 사각형만 아래쪽과 대조한다.
    for (let x = 85; x + dx < width; x += 1) {
      const offset = y * width + x, color = pixels[offset], bottom = offset + dy * width;
      if (color !== (basic[7] & 255) && color !== (basic[1] & 255)) continue;
      if (pixels[offset + dx] !== color || pixels[bottom] !== color || pixels[bottom + dx] !== color) continue;
      let horizontal = 0, vertical = 0;
      // 위아래 가운데 더 많이 남은 선을 세되 양쪽 세로선도 실제로 있어야 한다.
      for (let i = 0; i <= dx; i += 1) {
        if (pixels[offset + i] === color || pixels[bottom + i] === color) horizontal += 1;
      }
      // 세로선은 같은 높이의 양쪽 중 한쪽이라도 보여야 그 행을 센다.
      for (let i = 0; i <= dy; i += 1) {
        const left = offset + i * width;
        if (pixels[left] === color || pixels[left + dx] === color) vertical += 1;
      }
      if (horizontal > best.count && vertical > dy / 2) best = { count: horizontal, minX: x, minY: y, maxX: x + dx, maxY: y + dy };
    }
  }
  return best;
});

// 브라우저(CSS) 좌표를 논리 화면 좌표로 바꾼다.
const toLogical = (page, point) => page.evaluate(({ x, y }) => { const app = window.netstorm, rect = app.canvas.getBoundingClientRect(); return { x: (x - rect.left) * app._layout.logicalWidth / rect.width, y: (y - rect.top) * app._layout.logicalHeight / rect.height }; }, point);

// 사제 주변을 훑어 유효한 자리를 찾고, 그 자리에서 미리보기 테두리 중심이 마우스에 가까운지 확인한 뒤 클릭해 건물이 하나 늘고 완성되는지 본다.
async function placeAndBuild(page, name, { priest, type }, outputPath) {
  const legal = () => page.evaluate(() => Boolean(window.netstorm._campaignWorld.session().cursorDropSettings().legal));
  let spot = null, box = null;
  // 사제 둘레를 안쪽 고리부터 30도 간격으로 훑는다(제단처럼 신전 가까이에서만 유효한 건물도 찾도록 반지름 280까지).
  const rings = [[0, 0]]; for (let radius = 40; radius <= 280; radius += 30) for (let angle = 0; angle < 360; angle += 30) rings.push([Math.round(radius * Math.cos(angle * Math.PI / 180)), Math.round(radius * 0.75 * Math.sin(angle * Math.PI / 180))]);
  // 사제 주변 후보를 차례로 시험해 배치 가능한 자리를 찾는다.
  for (const [dx, dy] of rings) {
    const x = priest.x + dx, y = priest.y + dy; if (x < 100 || x > 1000 || y < 30 || y > 740) continue;
    await page.mouse.move(x, y); await page.waitForTimeout(120);
    if (await legal()) { spot = { x, y }; box = await previewBox(page); break; }
  }
  expect(spot, `${name} 유효한 건설 자리`).toBeTruthy(); expect(box.count, `${name} 미리보기 테두리 가로선 픽셀 ${JSON.stringify(box)}`).toBeGreaterThan(60);
  const centerX = (box.minX + box.maxX) / 2, centerY = (box.minY + box.maxY) / 2, mouse = await toLogical(page, spot);
  expect(Math.abs(centerX - mouse.x), `${name} 미리보기 가로 위치(마우스 ${mouse.x}, 중심 ${centerX})`).toBeLessThan(140);
  expect(Math.abs(centerY - mouse.y), `${name} 미리보기 세로 위치(마우스 ${mouse.y}, 중심 ${centerY})`).toBeLessThan(140);
  // 근본 확인: 미리보기·비용 표시가 쓰는 화면 원점이 살아 있는 카메라 픽셀 원점과 같아야 한다(값 사본이면 항상 0).
  const origin = await page.evaluate(() => { const app = window.netstorm, placement = app._clientGameplay.cursorGlobals().placement(), pixels = app._clientGameplay.camera().snapshot().pixels; return { placement: [placement.screenOriginX(), placement.screenOriginY()], camera: [pixels.x, pixels.y] }; });
  expect(origin.placement, `${name} 화면 원점`).toEqual(origin.camera);
  await page.screenshot({ path: outputPath });
  const countOf = () => page.evaluate((target) => window.netstorm._campaignWorld.session().world().objects().filter(({ object }) => object.owner === 1 && object.type === target).length, type);
  const before = await countOf(); await page.mouse.click(spot.x, spot.y, { delay: 60 });
  await expect.poll(countOf, { timeout: 15000, message: `${name} 배치` }).toBe(before + 1);
  // 사제가 도착해 건물을 완성할 때까지 기다린다(완성하면 건설 중 표시 비트가 꺼진다).
  await page.waitForFunction((target) => { const session = window.netstorm._campaignWorld.session(); return session.world().objects().some(({ sid, object }) => object.owner === 1 && object.type === target && !(session.core().pool.slot(sid)[40] & 1)); }, type, { timeout: 200000 });
}

// 새 페이지의 오류를 모은다.
function collectErrors(page) { const errors = []; page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); }); return errors; }

test('Tutorial2: 사제가 신전과 워크샾을 짓는 위치 지정이 마우스를 따른다', async ({ page }) => {
  test.setTimeout(600000); const errors = collectErrors(page);
  await startMission(page, 'Early Missions', 'Tutorial2');
  // 신전(Construct → Temple → 첫 신전)을 쥐고 놓는다. 완성하면 튜토리얼이 안내 창을 열어 시계를 멈춘다.
  await placeAndBuild(page, '신전', await pickBuilding(page, [0, 0]), test.info().outputPath('build-preview-temple.png'));
  await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog), null, { timeout: 30000 }); await closeDialogs(page);
  // 같은 사제로 워크샾(Construct → Workshop → 첫 워크샾)을 쥐고 놓는다.
  await placeAndBuild(page, '워크샾', await pickBuilding(page, [1, 0]), test.info().outputPath('build-preview-workshop.png'));
  expect(errors).toEqual([]);
});

test('The War Begins!: 사제가 제단을 짓는 위치 지정이 마우스를 따른다', async ({ page }) => {
  test.setTimeout(420000); const errors = collectErrors(page);
  await startMission(page, 'Struggle For Freedom', 'TheWarBegins');
  // 시작 3000 으로도 제단(500)은 지을 수 있다. 워크샾은 이 미션의 작은 섬에서 배치 규칙상 자리가 없어 Tutorial2 에서 확인한다.
  await placeAndBuild(page, '제단', await pickBuilding(page, [2]), test.info().outputPath('build-preview-altar.png'));
  // 완성된 제단을 실제로 우클릭한다. 화면에서 맨 앞에 잡히는 것은 제단 받침(dais)이며 원본처럼 같은 좌표의 제단(altar) 메뉴로 위임해 열려야 한다. (2026-11-21 WB04-E1137)
  // 위임 훅이 미연결이던 때는 받침을 우클릭하면 예외가 나 메뉴가 열리지 않았다.
  const target = await page.evaluate(() => {
    const app = window.netstorm, world = app._campaignWorld, session = world.session(), types = app._gameAssets.types();
    const mine = (name) => session.world().objects().find(({ object }) => object.owner === 1 && types[object.type - 70]?.assetName === name);
    const dais = mine('dais'), altar = mine('altar'); if (!dais || !altar) return null;
    // 화면을 훑어 받침(dais)이 적중하는 좌표를 모은다.
    const hits = []; for (let y = 10; y < 760; y += 2) for (let x = 90; x < 1020; x += 2) if (world.pick(x, y, 0) === dais.sid) hits.push([x, y]);
    const rect = app.canvas.getBoundingClientRect(), hit = hits[Math.floor(hits.length / 2)];
    return { altar: altar.sid, x: rect.left + hit[0] * rect.width / app._layout.logicalWidth, y: rect.top + hit[1] * rect.height / app._layout.logicalHeight };
  });
  expect(target, '완성된 제단과 받침').toBeTruthy();
  await page.mouse.move(target.x, target.y); await page.mouse.click(target.x, target.y, { button: 'right', delay: 60 });
  // 제단의 객체 메뉴가 열릴 때까지 기다린다.
  await page.waitForFunction((sid) => { const root = window.netstorm._clientGump; for (let token = root.root().child; token; token = root.node(token).next) if (root.node(token).command === 26 && root.node(token).object === sid) return true; return false; }, target.altar, { timeout: 10000 });
  // 메뉴의 회수(Salvage, 명령 0x0200005d) 행을 실제로 누르면 제단과 받침이 모두 사라진다. (2026-11-21 WB04-E1139)
  const row = await page.evaluate((sid) => { const root = window.netstorm._clientGump, rect = window.netstorm.canvas.getBoundingClientRect();
    // 루트 자식 중 제단의 객체 메뉴를 찾는다.
    for (let token = root.root().child; token; token = root.node(token).next) { const node = root.node(token); if (node.command !== 26 || node.object !== sid) continue; const bounds = root.collection().bounds(token);
      // 메뉴에서 회수 명령 행을 찾아 누를 화면 좌표를 계산한다.
      for (let index = 0; index < node.itemCount; index += 1) if (node.items[index].command === 0x0200005d) return { x: rect.left + (bounds.left + 12) * rect.width / window.netstorm._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[index] + node.heights[index] / 2) * rect.height / window.netstorm._layout.logicalHeight }; }
    return null; }, target.altar);
  expect(row, '회수 행').toBeTruthy(); await page.mouse.move(row.x, row.y); await page.mouse.click(row.x, row.y, { delay: 60 });
  const remaining = () => page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().filter(({ object }) => object.owner === 1 && /^(altar|dais)$/.test(types[object.type - 70]?.assetName)).length; });
  await expect.poll(remaining, { timeout: 15000, message: '제단 회수' }).toBe(0);
  expect(errors).toEqual([]);
});

// 신전이 이미 있으면 Construct 하위 메뉴의 Temple 행은 원본처럼 비활성(어두운 갈색)이며, 원본은 그 행에도 어두운 하위 메뉴 표식 '›' 를 그린다. (2026-11-21 WB04-E1136)
// 비활성 색을 회색(basic[8])으로 쓰던 때는 표식이 석판 배경에 묻혀 글자 폭(약 40픽셀)까지만 어두운 픽셀이 있었다.
test('The War Begins!: 비활성 Temple 행에도 하위 메뉴 표식이 어두운 색으로 그려진다', async ({ page }) => {
  test.setTimeout(240000); const errors = collectErrors(page);
  await startMission(page, 'Struggle For Freedom', 'TheWarBegins');
  const priest = await page.evaluate(() => {
    const app = window.netstorm, world = app._campaignWorld, session = world.session(), sid = session.findPriestParticipation(session.localOwner()), hits = [];
    // 화면을 훑어 사제가 적중하는 좌표를 모두 모은다.
    for (let y = 10; y < 760; y += 3) for (let x = 90; x < 1020; x += 3) if (world.pick(x, y, 0) === sid) hits.push([x, y]);
    const rect = app.canvas.getBoundingClientRect(), hit = hits[Math.floor(hits.length / 2)];
    return { sid, x: rect.left + hit[0] * rect.width / app._layout.logicalWidth, y: rect.top + hit[1] * rect.height / app._layout.logicalHeight };
  });
  await page.mouse.click(priest.x, priest.y, { button: 'right', delay: 60 });
  // 사제의 객체 메뉴가 열릴 때까지 기다린다.
  await page.waitForFunction((sid) => { const root = window.netstorm._clientGump; for (let token = root.root().child; token; token = root.node(token).next) if (root.node(token).command === 26 && root.node(token).object === sid) return true; return false; }, priest.sid, { timeout: 10000 });
  // 사제의 객체 메뉴 토큰을 읽어 온다.
  const root = await page.evaluate((sid) => { const r = window.netstorm._clientGump; for (let token = r.root().child; token; token = r.node(token).next) if (r.node(token).command === 26 && r.node(token).object === sid) return token; return 0; }, priest.sid);
  const row = await page.evaluate((token) => { const app = window.netstorm, r = app._clientGump, node = r.node(token), bounds = r.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + (bounds.left + 8) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[0] + node.heights[0] / 2) * rect.height / app._layout.logicalHeight, child: node.items[0].childId ? r.createState().entries[node.items[0].childId] : 0 }; }, root);
  await page.mouse.move(row.x, row.y); await page.mouse.click(row.x, row.y, { delay: 60 });
  await page.waitForFunction((child) => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, row.child, { timeout: 10000 }); await page.waitForTimeout(400);
  // 첫 행(Temple)에서 어두운 갈색 픽셀이 가로로 퍼진 범위를 잰다. 글자만이면 약 40, 표식까지 있으면 약 49픽셀이다.
  // 논리 화면 버퍼에서 어두운 갈색 이름 색 (47,24,17) 의 팔레트 번호만 센다(표시 캔버스는 화면비에 따라 줄어 색이 번진다). (2026-11-21 WB04-E1143)
  const span = await page.evaluate((child) => {
    const app = window.netstorm, r = app._clientGump, node = r.node(child), bounds = r.collection().bounds(child), surface = app._surface;
    const dim = app._clientPaletteScreen.colors().named.find((color) => color.red === 47 && color.green === 24 && color.blue === 17).index & 255;
    const top = Math.round(bounds.top + node.offsets[0]), bottom = Math.round(top + node.heights[0]); let minX = 1e9, maxX = -1;
    // Temple 행의 픽셀을 훑어 어두운 색의 가로 범위를 잰다.
    for (let y = top; y < bottom; y += 1) for (let x = Math.round(bounds.left); x < Math.round(bounds.right); x += 1) { if (surface.pixels[y * surface.width + x] === dim) { if (x < minX) minX = x; if (x > maxX) maxX = x; } }
    return maxX - minX;
  }, row.child);
  expect(span, 'Temple 행 어두운 픽셀 가로 범위(글자 + 표식)').toBeGreaterThanOrEqual(46);
  expect(errors).toEqual([]);
});

// 왼쪽 HUD 의 다리 조각을 실제 마우스로 집어 지도에 놓는다. 조각을 쥐면 미리보기가 마우스를 따르고(화면 원점이 카메라 원점과 같음), 유효한 자리에서 누르면 내 다리 조각이 놓인다. (2026-11-21 WB04-E1139)
test('The War Begins!: HUD 다리 조각을 집어 놓는 위치 지정이 마우스를 따르고 조각이 놓인다', async ({ page }) => {
  test.setTimeout(300000); const errors = collectErrors(page);
  await startMission(page, 'Struggle For Freedom', 'TheWarBegins');
  const item = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, first = root.node(app._campaignProduction.ui.node().bridge).child, bounds = root.collection().bounds(first), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight }; });
  await page.mouse.move(item.x, item.y); await page.mouse.click(item.x, item.y, { delay: 60 });
  await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview !== 0, null, { timeout: 10000 });
  const type = await page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().type); expect(type, '쥔 조각 종류').toBeGreaterThan(0);
  // 신전 둘레를 안쪽 고리부터 훑어 유효한 자리를 찾는다.
  const temple = await page.evaluate(() => { const app = window.netstorm, world = app._campaignWorld, session = world.session(), types = app._gameAssets.types(), found = session.world().objects().find(({ object }) => object.owner === 1 && types[object.type - 70]?.assetName === 'rainVortex'); const hits = [];
    // 화면을 훑어 신전이 적중하는 좌표를 모으고 가운데 점을 고른다.
    for (let y = 10; y < 760; y += 3) for (let x = 90; x < 1020; x += 3) if (world.pick(x, y, 0) === found.sid) hits.push([x, y]); const rect = app.canvas.getBoundingClientRect(), hit = hits[Math.floor(hits.length / 2)]; return { x: rect.left + hit[0], y: rect.top + hit[1] }; });
  const legal = () => page.evaluate(() => Boolean(window.netstorm._campaignWorld.session().cursorDropSettings().legal));
  let spot = null;
  // 신전 주변을 안쪽 반지름부터 훑어 다리를 놓을 수 있는 자리를 찾는다.
  for (let radius = 40; radius <= 320 && !spot; radius += 20) for (let angle = 0; angle < 360 && !spot; angle += 20) {
    const x = temple.x + Math.round(radius * Math.cos(angle * Math.PI / 180)), y = temple.y + Math.round(radius * 0.75 * Math.sin(angle * Math.PI / 180)); if (x < 100 || x > 1000 || y < 30 || y > 740) continue;
    await page.mouse.move(x, y); await page.waitForTimeout(90); if (await legal()) spot = { x, y };
  }
  expect(spot, '유효한 다리 조각 자리').toBeTruthy();
  // 미리보기가 쓰는 화면 원점이 살아 있는 카메라 픽셀 원점과 같아야 한다(E1135 원인).
  const origin = await page.evaluate(() => { const app = window.netstorm, placement = app._clientGameplay.cursorGlobals().placement(), pixels = app._clientGameplay.camera().snapshot().pixels; return { placement: [placement.screenOriginX(), placement.screenOriginY()], camera: [pixels.x, pixels.y] }; });
  expect(origin.placement, '다리 조각 화면 원점').toEqual(origin.camera);
  const count = () => page.evaluate((target) => window.netstorm._campaignWorld.session().world().objects().filter(({ object }) => object.owner === 1 && object.type === target).length, type);
  const before = await count(); await page.mouse.click(spot.x, spot.y, { delay: 60 });
  await expect.poll(count, { timeout: 15000, message: '다리 조각 배치' }).toBeGreaterThan(before);
  expect(errors).toEqual([]);
});
