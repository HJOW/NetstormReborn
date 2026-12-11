// hasTouch 환경에서 신뢰된 CDP 터치와 브라우저 기본 동작을 관측한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
// 기존 원본 관찰과 같은 실제 예산 표시 지점이다.
const ORIGINAL = JSON.parse(fs.readFileSync(path.join(__dirname, '..', 'tests', 'fixtures', 'original-budget-help', 'observation.json'), 'utf8'));
test.use({ hasTouch: true, isMobile: true, viewport: { width: 1024, height: 768 }, deviceScaleFactor: 1 });

// 기존 실제 Tutorial1 진입 경로와 고정 프레임을 사용한다. 공격/포획/승리는 수행하지 않는다.
async function ready(page) {
  await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
  await page.goto('/debug.html?fixed=25&aspect=4:3&title=1');
  await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
  await page.evaluate(() => {
    window.__startEvents = []; // 시작 화면의 실제 포인터와 클릭 특성을 관측한다.
    for (const type of ['pointerdown', 'pointerup', 'click']) window.netstorm.canvas.addEventListener(type, event => window.__startEvents.push({ type, primary: event.isPrimary, button: event.button, pointerType: event.pointerType, pointerId: event.pointerId }));
  });
  await page.locator('canvas').tap(); await page.evaluate(() => window.netstorm._prepareCampaignAudio());
  const start = await page.evaluate(() => ({ state: window.netstorm.state, events: window.__startEvents })); // 실패 시 실제 사건을 함께 출력한다.
  expect(start.state, JSON.stringify(start.events)).toBe('title');
  expect(start.events.map(event => event.type)).toEqual(['pointerdown', 'pointerup', 'click']);
  expect(start.events[2].pointerId).toBe(start.events[0].pointerId);
  for (let frame = 0; frame < 400 && await page.evaluate(() => window.netstorm.state !== 'mainMenu'); frame++) { // 실제 제목 루프를 제한된 프레임만 전진한다.
    await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  }
  expect(await page.evaluate(() => window.netstorm.state)).toBe('mainMenu');
  await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial1'));
  await page.evaluate(() => window.netstorm.stepFixedFrames(120));
  for (let index = 0; index < 4; index++) { // 실제 브리핑 단추를 허용된 진입 단계에서만 누른다.
    const point = await page.evaluate(() => {
      const app = window.netstorm, logical = app._mainMenu.controlPoint('MORE') ?? app._mainMenu.controlPoint('OK');
      if (!logical) return null; const rect = app.canvas.getBoundingClientRect();
      return { x: rect.left + logical.x * rect.width / app._layout.logicalWidth, y: rect.top + logical.y * rect.height / app._layout.logicalHeight };
    });
    if (!point) break;
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(5));
  }
  expect(await page.evaluate(() => !!window.netstorm._mainMenu.dialog)).toBe(false);
}

// 실제 열린 빠른 도움말의 주제·표시 조각을 읽는다. 입력/명령을 실행하지 않는다.
async function help(page) {
  return page.evaluate(() => {
    const app = window.netstorm, root = app._clientGump;
    for (const token of root.createState().entries) { // 실제 등록 메뉴만 읽는다.
      const menu = token && root.node(token); if (!menu || !(menu.flags & 0x4000) || (menu.flags & 0x10000)) continue;
      const item = menu.items?.find(value => value.command === 0x02000017); if (!item) continue;
      let label = ''; const fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
      for (let head = item.styled; head;) { const fragment = fragments.get(head); label += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } // 같은 현재 표시 조각이다.
      return { topic: app._clientChatWindows.strings.get(item.parameter), label };
    }
    return null;
  });
}

// 생산 항목 정보 팝업의 실제 명령과 표시 문구를 읽는다.
async function productionMenu(page) {
  return page.evaluate(() => {
    const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
    for (let token = root.root().child; token; token = root.node(token).next) { // 현재 최상위 메뉴를 찾는다.
      const node = root.node(token);
      if (node.command === 26 && !(node.flags & 0x10000)) return { title: Boolean(node.title), form: Boolean(node.form), items: node.items.slice(0, node.itemCount).map(item => {
        let styled = ''; // 표시 문자열 조각은 실제 순서를 보존한다.
        for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; }
        return { command: item.command, flags: item.flags, label: String.fromCharCode(...item.label).split('\0')[0], styled };
      }) };
    }
    return null;
  });
}

// 실제 물리 우클릭과 신뢰된 터치를 비교한다. 합성 dispatchEvent는 이 기능의 검사에 쓰지 않는다.
test('hasTouch: 실제 길게 누르기는 예산 도움말과 같고 브라우저 기본 동작을 남기지 않는다', async ({ page, context }) => {
  test.setTimeout(180000); const errors = [];
  page.on('pageerror', error => errors.push(error.message)); await ready(page);
  const point = await page.evaluate(logical => {
    const app = window.netstorm, rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + logical[0] * rect.width / app._layout.logicalWidth, y: rect.top + logical[1] * rect.height / app._layout.logicalHeight };
  }, ORIGINAL.budget.point);
  await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
  await page.evaluate(() => window.netstorm.stepFixedFrames(2)); const reference = await help(page);
  expect(reference).toEqual({ topic: ORIGINAL.budget.topic + 'Help', label: ORIGINAL.budget.item });
  await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  // 같은 예산 대상의 실제 마우스 누름을 벽시계 기한까지 유지한다.
  await page.mouse.move(point.x, point.y); await page.mouse.down(); await page.waitForTimeout(1700);
  await page.evaluate(() => window.netstorm.stepFixedFrames(1)); expect(await help(page)).toEqual(reference);
  await page.mouse.up(); await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await help(page)).toEqual(reference);
  await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  await page.evaluate(() => {
    const app = window.netstorm, events = { pointer: [], context: [], cancels: 0, scroll: [scrollX, scrollY], scale: visualViewport.scale, frame: app._fixedFrameCount };
    window.__longPressTouch = events;
    app.canvas.addEventListener('pointerdown', event => events.pointer.push({ type: event.pointerType, trusted: event.isTrusted }));
    app.canvas.addEventListener('pointercancel', () => events.cancels++);
    app.canvas.addEventListener('contextmenu', event => events.context.push(event.defaultPrevented));
  });
  expect(await page.evaluate(() => navigator.maxTouchPoints)).toBeGreaterThan(0);
  const cdp = await context.newCDPSession(page);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: point.x, y: point.y, id: 1 }] });
  await page.waitForTimeout(1700); await page.evaluate(() => window.netstorm.stepFixedFrames(1));
  expect(await help(page)).toEqual(reference);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  expect(await help(page)).toEqual(reference);
  const result = await page.evaluate(() => ({ ...window.__longPressTouch, selection: getSelection().toString(), currentScroll: [scrollX, scrollY], currentScale: visualViewport.scale, touchAction: getComputedStyle(window.netstorm.canvas).touchAction, userSelect: getComputedStyle(window.netstorm.canvas).userSelect }));
  expect(result.pointer).toEqual([{ type: 'touch', trusted: true }]); expect(result.cancels).toBe(0);
  expect(result.context.every(Boolean)).toBe(true); expect(result.selection).toBe(''); expect(result.currentScroll).toEqual(result.scroll); expect(result.currentScale).toBe(result.scale); expect(result.touchAction).toBe('none'); expect(result.userSelect).toBe('none');
  expect(errors).toEqual([]); await page.screenshot({ path: test.info().outputPath('touch-budget.png') }); await cdp.detach();
});

// 생산 HUD의 실제 재고 항목은 우클릭과 마우스·터치 길게 누르기로 같은 정보를 열어야 한다.
test('생산 항목: 우클릭과 마우스·터치 길게 누르기의 정보 메뉴가 같다', async ({ page, context }) => {
  test.setTimeout(180000); const errors = []; page.on('pageerror', error => errors.push(error.message)); await ready(page);
  const point = await page.evaluate(() => {
    const app = window.netstorm, root = app._clientGump, token = root.node(app._campaignProduction.ui.node().bridge).child;
    if (!token) return null;
    const bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
    return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight };
  });
  expect(point).toBeTruthy();
  await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  const reference = await productionMenu(page); expect(reference?.title).toBe(true); expect(reference?.form).toBe(true); expect(reference.items.length).toBeGreaterThan(0);
  const cdp = await context.newCDPSession(page);
  for (const kind of ['mouse', 'touch']) { // 같은 실제 항목의 물리 입력 두 종류를 비교한다.
    await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    if (kind === 'mouse') { await page.mouse.move(point.x, point.y); await page.mouse.down(); }
    else await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: point.x, y: point.y, id: 1 }] });
    await page.waitForTimeout(1700); await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await productionMenu(page), kind).toEqual(reference);
    if (kind === 'mouse') await page.mouse.up(); else await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await productionMenu(page), `${kind} 뗌`).toEqual(reference);
  }
  expect(errors).toEqual([]); await cdp.detach();
});

// 채팅 입력줄의 실제 도우미 단추도 세 입력에서 같은 도움말을 열어야 한다.
test('채팅 도우미: 우클릭과 마우스·터치 길게 누르기의 도움말이 같다', async ({ page, context }) => {
  test.setTimeout(180000); const errors = []; page.on('pageerror', error => errors.push(error.message)); await ready(page);
  await page.locator('canvas').focus(); await page.keyboard.press('F3'); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  await page.keyboard.press('Enter'); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  const point = await page.evaluate(() => {
    const app = window.netstorm, helper = app._campaignProduction.ui.chat().report().helper, bounds = helper.bounds, rect = app.canvas.getBoundingClientRect();
    const node = app._clientGump.node(helper.token);
    return { title: app._helpString(node.textPointer), word: app._helpString(node.alternateTextPointer), height: bounds.bottom - bounds.top,
      x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight };
  });
  expect({ title: point.title, word: point.word }).toEqual({ title: 'Chat Helper', word: 'chathelper' }); expect(point.height).toBeGreaterThan(4);
  await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
  const reference = await help(page); expect(reference?.topic).toBe('chathelperHelp');
  const cdp = await context.newCDPSession(page);
  for (const kind of ['mouse', 'touch']) { // 실제 단추의 두 물리 입력을 같은 우클릭 결과와 비교한다.
    await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
    if (kind === 'mouse') { await page.mouse.move(point.x, point.y); await page.mouse.down(); }
    else await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: point.x, y: point.y, id: 1 }] });
    await page.waitForTimeout(1700); await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await help(page), kind).toEqual(reference);
    if (kind === 'mouse') await page.mouse.up(); else await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await page.evaluate(() => window.netstorm.stepFixedFrames(2)); expect(await help(page), `${kind} 뗌`).toEqual(reference);
  }
  expect(errors).toEqual([]); await cdp.detach();
});
