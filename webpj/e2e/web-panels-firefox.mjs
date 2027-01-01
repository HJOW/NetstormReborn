// 설치된 실제 Firefox에서 스커미시 설정과 시나리오 편집 웹 창을 확인한다: 열기, 누름과 글자 입력, 잘림, 미리보기, ESC.
// 사용(webpj 폴더): node e2e/web-panels-firefox.mjs <새 결과 폴더> [firefox.exe 경로]. 약 20초 걸린다. (2027-01-01 WB04-E3095, WB-PANEL-2~4)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { launch, newTab, sleep } from './firefox-bidi.mjs';

const { startServer } = createRequire(import.meta.url)('./pwa-server.js'), output = path.resolve(process.argv[2] || '');
if (!process.argv[2] || fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
const browser = await launch(output, process.argv[3]), server = await startServer();
try {
  const tab = await newTab(browser); await tab.open(`${server.url}?lang=korean`); await tab.click(512, 384); await tab.until('메인 메뉴', () => window.netstorm.state === 'mainMenu'); await sleep(1000);
  // 창 안의 요소를 실제 마우스 좌표로 누른다.
  const press = async (selector) => { const point = await tab.run((text) => { const node = document.querySelector('[data-netstorm-panel] ' + text); node.scrollIntoView({ block: 'center' }); const box = node.getBoundingClientRect(); return { x: Math.round(box.left + box.width / 2), y: Math.round(box.top + box.height / 2) }; }, selector); await tab.click(point.x, point.y); await sleep(200); };
  const type = (...values) => browser.call('input.performActions', { context: tab.context, actions: [{ type: 'key', id: 'keyboard', actions: values.flatMap((value) => [{ type: 'keyDown', value }, { type: 'keyUp', value }]) }] }); // 실제 키 입력이다.
  const clipped = () => tab.run(() => { const root = document.querySelector('[data-netstorm-panel]'), box = root.getBoundingClientRect(), bad = []; for (const node of root.querySelectorAll('button,h2,h3,p')) { if (node.closest('.nsp-scroll,.nsp-list')) continue; const rect = node.getBoundingClientRect(); if (rect.left < box.left - 1 || rect.right > box.right + 1) bad.push(node.textContent.slice(0, 30)); } const body = root.querySelector('.nsp-body'); if (body.scrollWidth > body.clientWidth + 1) bad.push('가로 스크롤'); return bad; });
  await tab.run(() => { window.netstorm._openTell('Patch1101.Skirmish'); return true; }); await tab.until('스커미시 창', () => Boolean(document.querySelector('[data-netstorm-panel=skirmish] [role=dialog]'))); await press('[data-action=add-enemy]'); await press('[data-unit=outpost]'); await tab.shot('skirmish'); assert.deepEqual(await clipped(), []);
  assert.deepEqual(await tab.run(() => { const values = JSON.parse(localStorage.getItem('netstorm.settings')).values; return [values.skirmishAiCount, values.skirmishBans]; }), [2, 'outpost']); await type('\uE00C'); await tab.until('창이 닫힘', () => !document.querySelector('[data-netstorm-panel]')); // ESC다.
  await tab.run(() => { window.netstorm._runScriptCommand({ name: 'NewFort', argument: 0 }); return true; }); await tab.until('이름 창', () => Boolean(window.netstorm.platform.extensions.invoke('input.dialog', () => 0, window.netstorm))); await sleep(400); await type(...'FOXPANEL', '\uE007');
  await tab.until('편집 화면', () => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; }, 30000); await sleep(500);
  await tab.run(() => { const app = window.netstorm, root = app._clientGump, token = root.lifetimeState().currentDialog, node = token && root.node(token); if (node?.layout?.done) root.handle(token, 0x0200002c, root.node(node.layout.done).serial, 0); app._clientInputQueue.pushCommand(0x0300e100, 0, 0); return true; }); await tab.until('시나리오 창', () => Boolean(document.querySelector('[data-netstorm-panel=scenario] [role=dialog]')));
  for (const name of ['General', 'PlayerTab', 'Units', 'AiTab', 'Allies', 'Messages', 'Translate']) { await press(`[data-tab=${name}]`); await sleep(200); await tab.shot('scenario-' + name); assert.deepEqual(await clipped(), [], name); } // 일곱 탭을 모두 연다.
  await press('[data-tab=Messages]'); await tab.until('미리보기', () => Boolean(document.querySelector('[data-preview] canvas'))); await press('[data-tab=PlayerTab]'); await press('[data-key=myStartMoney]'); await type('\uE010', '9'); await tab.until('고친 자금', () => /^\d+9$/u.test(document.querySelector('[data-key=myStartMoney]').value)); await sleep(500); await press('[data-action=save]'); await tab.until('저장', () => !document.querySelector('[data-netstorm-panel]')); // End를 누르고 9를 덧붙인다.
  assert.deepEqual(browser.errors, []); console.log('통과 Firefox 웹 창');
} finally { await server.close(); await browser.close(); }
