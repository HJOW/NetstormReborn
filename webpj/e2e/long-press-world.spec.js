// 실제 월드 객체의 오른쪽 클릭과 물리 마우스·터치 길게 누르기 결과를 비교한다.
const { test, expect } = require('@playwright/test');
const { passTitleScreens } = require('./start-screens');

test.use({ hasTouch: true, viewport: { width: 1024, height: 768 }, deviceScaleFactor: 1 });

// 고정 시각 미션에 진입하고 브리핑만 닫는다. 승리·공격·포획은 수행하지 않는다.
async function startMission(page, mission = 'Tutorial1') {
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
  await page.goto('/debug.html?fixed=25&aspect=4:3&title=1'); await passTitleScreens(page);
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
  await page.locator('canvas').click(); await page.evaluate(() => window.netstorm._prepareCampaignAudio());
  for (let frame = 0; frame < 400 && await page.evaluate(() => window.netstorm.state !== 'mainMenu'); frame++) { // 원래 타이틀만 제한된 프레임으로 진행한다.
    await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  }
  expect(await page.evaluate(() => window.netstorm.state)).toBe('mainMenu');
  await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  await page.evaluate(name => window.netstorm._beginCampaignFromDialog(name), mission);
  await page.evaluate(() => window.netstorm.stepFixedFrames(120));
  for (let index = 0; index < 10; index++) { // 브리핑 단추를 순서대로 누른다.
    const point = await page.evaluate(() => {
      const app = window.netstorm, label = app._mainMenu.dialog?.buttons?.at(-1)?.label, logical = label ? app._mainMenu.controlPoint(label) : null;
      if (!logical) return null; const rect = app.canvas.getBoundingClientRect();
      return { x: rect.left + logical.x * rect.width / app._layout.logicalWidth, y: rect.top + logical.y * rect.height / app._layout.logicalHeight };
    });
    if (!point) break;
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(5));
  }
  expect(await page.evaluate(() => !!window.netstorm._mainMenu.dialog)).toBe(false);
}

// 실제 Pick이 같은 SID를 돌려주는 지도 좌표를 찾아 CSS 좌표로 바꾼다.
async function findTarget(page, name, owner = 1) {
  return page.evaluate(({ assetName, owner }) => {
    const app = window.netstorm, world = app._campaignWorld, types = app._gameAssets.types(), bounds = world.mapView();
    const objects = new Set(world.session().world().objects().filter(({ object: item }) => (owner === null || item.owner === owner) && types[item.type - 70]?.assetName === assetName).map(item => item.sid));
    if (!objects.size) return null;
    const rect = app.canvas.getBoundingClientRect(); let best = null, bestMargin = -1; // 가장자리 스크롤의 영향을 피할 실제 적중점이다.
    for (let y = bounds.top; y < bounds.bottom; y += 4) { // 지도 안의 실제 적중점만 사용한다.
      for (let x = bounds.left; x < bounds.right; x += 4) { // 같은 행의 실제 객체 적중을 검사한다.
        const sid = world.pick(x, y, 0);
        const margin = Math.min(x - bounds.left, bounds.right - x, y - bounds.top, bounds.bottom - y);
        if (objects.has(sid) && margin > bestMargin) { bestMargin = margin; best = { sid, logicalX: x, logicalY: y, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; }
      }
    }
    return best;
  }, { assetName: name, owner });
}

// 현재 보이지 않는 객체는 실제 카메라 중심 이동 장치와 방향키로 적중점을 찾는다.
async function findVisibleTarget(page, name) {
  let point = await findTarget(page, name, null);
  if (!point) {
    const candidates = await page.evaluate((assetName) => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().filter(({ object }) => types[object.type - 70]?.assetName === assetName).map(({ sid }) => sid).slice(0, 8); }, name); // 실제 현재 객체만 탐색한다.
    for (const sid of candidates) { // 좌표를 바꾸지 않고 같은 카메라 장치로 화면 중심만 옮긴다.
      await page.evaluate(target => {
        const app = window.netstorm, world = app._campaignWorld, session = world.session(), raw = session.core().pool.slot(target), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), camera = app._clientGameplay.camera();
        camera.requestCenter(view.getFloat32(14, true), view.getFloat32(18, true), app._layout.logicalWidth, app._layout.logicalHeight, app._clientGameplay.mapRevision());
        session.commitRequestedCamera(app._layout.logicalWidth, app._layout.logicalHeight); world.cameraApplied();
      }, sid);
      await page.evaluate(() => window.netstorm.stepFixedFrames(2)); point = await findTarget(page, name, null);
      if (point) return point;
    }
  }
  for (const direction of ['ArrowRight', 'ArrowDown', 'ArrowLeft', 'ArrowUp']) { // 지도에서 네 방향을 순서대로 확인한다.
    if (point) break;
    for (let group = 0; group < 5 && !point; group++) { // 네 프레임씩 이동한 뒤 현재 적중점만 읽는다.
      await page.keyboard.down(direction); await page.evaluate(() => window.netstorm.stepFixedFrames(4)); await page.keyboard.up(direction);
      await page.evaluate(() => window.netstorm.stepFixedFrames(1)); point = await findTarget(page, name, null);
    }
  }
  return point;
}

// 실제 객체 팝업의 대상 SID와 명령·표시 문구를 읽는다. 할당마다 달라지는 토큰은 비교하지 않는다.
async function objectMenu(page) {
  return page.evaluate(() => {
    const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
    for (let token = root.root().child; token; token = root.node(token).next) { // 실제 최상위 팝업을 찾는다.
      const node = root.node(token);
      if (node.command === 26 && !(node.flags & 0x10000)) return { object: node.object, items: node.items.slice(0, node.itemCount).map(item => {
        let styled = ''; // 현재 표시 문자열 조각을 순서대로 읽는다.
        // 스타일 조각 연결을 따라가며 표시 문자열을 순서대로 이어 붙인다.
        for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; }
        return { command: item.command, flags: item.flags, label: String.fromCharCode(...item.label).split('\0')[0], styled };
      }) };
    }
    return null;
  });
}

// 같은 화면 객체에 우클릭·두 길게 누르기를 적용하고 메뉴를 비교한다.
async function compareTarget(page, cdp, point, name) {
  const picked = () => page.evaluate(({ logicalX, logicalY }) => window.netstorm._campaignWorld.pick(logicalX, logicalY, 0), point); // 현재 같은 논리 위치의 SID다.
  await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
  await page.evaluate(() => window.netstorm.stepFixedFrames(2)); const reference = await objectMenu(page);
  expect(reference?.object, name).toBe(point.sid); expect(reference.items.length).toBeGreaterThan(0);
  for (const kind of ['mouse', 'touch']) { // 물리 Down을 유지한 실제 벽시계 기한을 사용한다.
    await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    expect(await picked(), `${name}/${kind} 입력 직전 실제 대상`).toBe(point.sid);
    if (kind === 'mouse') { await page.mouse.move(point.x, point.y); await page.mouse.down(); }
    else await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: point.x, y: point.y, id: 1 }] });
    await page.waitForTimeout(1700); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    expect(await objectMenu(page), `${name}/${kind}`).toEqual(reference);
    if (kind === 'mouse') await page.mouse.up();
    else await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await objectMenu(page), `${name}/${kind} 뗌`).toEqual(reference);
  }
  await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
}

// 같은 객체의 우클릭과 두 물리 입력 장치가 같은 메뉴를 여는지 확인한다.
test('월드 사제·거주 구역: 우클릭과 마우스·터치 길게 누르기의 대상과 명령이 같다', async ({ page, context }) => {
  test.setTimeout(300000); const errors = []; page.on('pageerror', error => errors.push(error.message));
  await startMission(page); const cdp = await context.newCDPSession(page);
  for (const name of ['priest', 'residence']) { // 현재 미션에서 직접 적중 가능한 아군 객체다.
    const point = await findTarget(page, name); expect(point, name).toBeTruthy();
    await compareTarget(page, cdp, point, name);
  }
  expect(errors).toEqual([]); await cdp.detach();
});

// 별도 사제 훈련 미션의 실제 유닛·제네레이터·다리·에지 팜도 같은 물리 입력 경로를 쓴다.
test('월드 유닛·제네레이터·다리·에지 팜: 세 실제 입력의 메뉴가 같다', async ({ page, context }) => {
  test.setTimeout(300000); const errors = []; page.on('pageerror', error => errors.push(error.message));
  await startMission(page, 'bc5walkers76'); const cdp = await context.newCDPSession(page);
  for (const name of ['windWalker', 'windBattery', 'bridge', 'edgeFarm']) { // 실제 Fort와 지형이 생성한 객체다.
    const point = await findVisibleTarget(page, name);
    expect(point, name).toBeTruthy(); await compareTarget(page, cdp, point, name);
  }
  expect(errors).toEqual([]); await cdp.detach();
});

// 다른 실제 훈련 Fort의 신전·워크샾·간헐천도 명령을 실행하지 않고 객체 메뉴를 비교한다.
test('월드 신전·워크샾·간헐천: 세 실제 입력의 대상과 메뉴가 같다', async ({ page, context }) => {
  test.setTimeout(300000); const errors = []; page.on('pageerror', error => errors.push(error.message));
  await startMission(page, 'bc6mows76'); const cdp = await context.newCDPSession(page);
  const actual = await page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().map(({ sid, object }) => ({ sid, owner: object.owner, name: types[object.type - 70]?.assetName })).filter(item => ['thunderVortex', 'windFactory', 'geyser'].includes(item.name)); }); // 현재 미션에 실제 생성된 대상이다.
  expect(actual.some(item => item.name === 'thunderVortex'), JSON.stringify(actual)).toBe(true);
  for (const name of ['thunderVortex', 'windFactory', 'geyser']) { // 실제 Fort가 제공하는 세 객체다.
    const point = await findVisibleTarget(page, name); expect(point, name).toBeTruthy(); await compareTarget(page, cdp, point, name);
  }
  expect(errors).toEqual([]); await cdp.detach();
});

// 실제 캠페인 Fort의 비석은 메뉴만 확인하며 전투 목표를 수행하지 않는다.
test('월드 비석: 세 실제 입력의 대상과 메뉴가 같다', async ({ page, context }) => {
  test.setTimeout(300000); const errors = []; page.on('pageerror', error => errors.push(error.message));
  await startMission(page, 'DissolvedAlliance'); const cdp = await context.newCDPSession(page);
  const point = await findVisibleTarget(page, 'buried'); expect(point, '실제 비석').toBeTruthy(); await compareTarget(page, cdp, point, 'buried');
  expect(errors).toEqual([]); await cdp.detach();
});

// 원본 관측과 같은 캠페인의 기존 제단은 의식·희생 없이 메뉴만 비교한다.
test('월드 제단: 세 실제 입력의 대상과 메뉴가 같다', async ({ page, context }) => {
  test.setTimeout(300000); const errors = []; page.on('pageerror', error => errors.push(error.message));
  await startMission(page, 'BreakingThrough'); const cdp = await context.newCDPSession(page);
  const point = await findVisibleTarget(page, 'altar'); expect(point, '실제 제단').toBeTruthy(); await compareTarget(page, cdp, point, 'altar');
  expect(errors).toEqual([]); await cdp.detach();
});

// 기존 픽업 검사와 같은 실제 월드 생성 경로로 크리스탈을 배치하고 세 입력을 비교한다.
test('월드 스톰 크리스탈: 실제 생성 객체의 세 입력 대상과 메뉴가 같다', async ({ page, context }) => {
  test.setTimeout(300000); const errors = []; page.on('pageerror', error => errors.push(error.message));
  await startMission(page, 'bc5walkers76'); const cdp = await context.newCDPSession(page);
  const sid = await page.evaluate(() => { const world = window.netstorm._campaignWorld.session().world(), token = world.create(154, 0); world.setAssetOwner(token, 0); world.pop(token, 136, 184, 0); return token; }); // 실제 공개 시험의 같은 지상 위치다.
  const point = await findVisibleTarget(page, 'nugget'); expect(point?.sid, '실제 월드에 놓인 크리스탈 SID').toBe(sid); await compareTarget(page, cdp, point, 'nugget');
  expect(errors).toEqual([]); await cdp.detach();
});

// 짧은 클릭·허용치 초과 이동·기능 꺼짐이 원래 사제 선택을 보존하는지 실제 마우스로 확인한다.
for (const scenario of ['짧은 클릭', '이동 취소', '기능 꺼짐']) {
  test(`월드 사제: ${scenario}에서 원래 선택을 실행한다`, async ({ page }) => {
    test.setTimeout(180000); const errors = []; page.on('pageerror', error => errors.push(error.message)); await startMission(page);
    const point = await findTarget(page, 'priest'); expect(point).toBeTruthy();
    if (scenario === '기능 꺼짐') await page.evaluate(() => window.netstorm._settings.set('longPressRightClick', 0));
    const selected = () => page.evaluate(() => window.netstorm._clientGameplay.selection.selected); // 실제 현재 선택 SID다.
    expect(await selected()).not.toBe(point.sid);
    await page.mouse.move(point.x, point.y); await page.mouse.down(); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    if (scenario === '기능 꺼짐') expect(await selected()).toBe(point.sid);
    else expect(await selected()).not.toBe(point.sid);
    if (scenario === '이동 취소') { // 허용치 8을 넘는 가로 12논리픽셀 이동으로 최초 Down을 복원한다.
      await page.mouse.move(point.x + 12, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
      expect(await selected()).toBe(point.sid);
    }
    if (scenario === '짧은 클릭') {
      await page.mouse.up(); await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await selected()).toBe(point.sid);
    } else {
      await page.waitForTimeout(1700); await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await selected()).toBe(point.sid);
      await page.mouse.up(); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    }
    expect(await objectMenu(page)).toBeNull(); expect(errors).toEqual([]);
  });
}
