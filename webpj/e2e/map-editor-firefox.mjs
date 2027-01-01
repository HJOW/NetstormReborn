// 설치된 실제 Firefox 에서 웹 커스텀 맵을 확인한다: Edit 의 세 선택지, 새 맵, 섬 놓기, 탭을 떠날 때의 확인, 저장 내려받기, 파일 선택 창으로 다시 불러오기.
// 사용(webpj 폴더): node e2e/map-editor-firefox.mjs <새 결과 폴더> [firefox.exe 경로]. 약 20초 걸린다. 브라우저가 단추 처리 밖의 파일 선택을 막지 않는지가 핵심이다.
// (2027-01-01 WB04-E3090, WB-CMAP-4)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { launch, newTab, sleep } from './firefox-bidi.mjs';
import { decodeNsmap } from '../www/editor/nsmap-document.js';

const { startServer } = createRequire(import.meta.url)('./pwa-server.js'), output = path.resolve(process.argv[2] || '');
if (!process.argv[2] || fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
const browser = await launch(output, process.argv[3]), server = await startServer(), chosen = [];
try {
  await browser.on('input.fileDialogOpened', (event) => { chosen.push(event); }); // 실제로 열린 파일 선택 창이다. 막혔으면 사건이 오지 않는다.
  const tab = await newTab(browser); await tab.open(`${server.url}?lang=korean`); await tab.click(512, 384); await tab.until('메인 메뉴', () => window.netstorm.state === 'mainMenu'); await sleep(1000);
  await tab.run(() => { const make = URL.createObjectURL; window.savedMaps = []; URL.createObjectURL = (blob) => { const entry = { bytes: null }; window.savedMaps.push(entry); void blob.arrayBuffer().then((bytes) => { entry.bytes = [...new Uint8Array(bytes)]; }); return make.call(URL, blob); }; return true; }); // 창 없는 Firefox 는 내려받은 파일을 사용자 폴더에 둔다. 그 폴더 대신 내려받기에 넘긴 내용을 본다.
  await browser.call('browser.setDownloadBehavior', { downloadBehavior: { type: 'allowed', destinationFolder: output } }).catch((error) => { console.log('내려받을 폴더 지정을 지원하지 않음:', error.message); });
  // 글자로 단추를 찾아 누른다.
  const press = async (label) => { const end = Date.now() + 15000; let point = null; while (!point && Date.now() < end) { point = await tab.run((text) => { const app = window.netstorm, at = app._mainMenu?.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return at ? { x: Math.round(rect.left + at.x * rect.width / app._mainMenu.width), y: Math.round(rect.top + at.y * rect.height / app._mainMenu.height) } : null; }, label); if (!point) await sleep(100); } assert.ok(point, '단추 없음: ' + label); await sleep(150); await tab.click(point.x, point.y); };
  const editing = () => tab.until('편집 화면', () => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; }, 30000);
  // 나가기 창에서 저장한다. 게임 메뉴 조작은 Chromium 시험이 보므로 여기서는 명령으로 창을 연다.
  const save = async () => { await sleep(300); await tab.run(() => { const app = window.netstorm, root = app._clientGump, token = root.lifetimeState().currentDialog, node = token && root.node(token); if (node?.layout?.done) root.handle(token, 0x0200002c, root.node(node.layout.done).serial, 0); return true; }); await tab.run(() => { window.netstorm._openTell('LeaveEditMode'); return true; }); await press('예'); await tab.until('메인 메뉴 복귀', () => { const app = window.netstorm; return app.state === 'mainMenu' && !app._campaignWorld && app._clientLocal.state().phase[0] === 4; }); await tab.until('저장 내용', () => Boolean(window.savedMaps.at(-1)?.bytes)); return new Uint8Array(await tab.run(() => window.savedMaps.at(-1).bytes)); };
  await press('편집'); await sleep(300); await tab.shot('choice'); await press('맵 생성'); await tab.until('이름 창', () => Boolean(window.netstorm.platform.extensions.invoke('input.dialog', () => 0, window.netstorm))); await sleep(300);
  await browser.call('input.performActions', { context: tab.context, actions: [{ type: 'key', id: 'keyboard', actions: [...'FOXMAP', '\uE007'].flatMap((value) => [{ type: 'keyDown', value }, { type: 'pause', duration: 30 }, { type: 'keyUp', value }, { type: 'pause', duration: 30 }]) }] }); await editing(); await sleep(500); await tab.shot('editor');
  // 새 맵의 섬 배치 창에서 첫 섬을 골라 지도 가운데에 놓는다. 그 뒤 새로 고치면 Firefox 가 떠날지 묻는다. (2027-01-01 WB04-E3091)
  const island = (part) => tab.run((part) => { const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), list = root.node(node.layout.list), box = root.collection().bounds(part === 'list' ? node.layout.list : node.layout.map), rect = app.canvas.getBoundingClientRect(), x = part === 'list' ? box.left + list.cellWidth / 2 : (box.left + box.right) / 2, y = part === 'list' ? box.top + list.cellHeight / 2 : (box.top + box.bottom) / 2; return { x: Math.round(rect.left + x * rect.width / app._layout.logicalWidth), y: Math.round(rect.top + y * rect.height / app._layout.logicalHeight) }; }, part);
  for (const part of ['list', 'map']) { const point = await island(part); await tab.click(point.x, point.y); await sleep(500); }
  const asked = []; await browser.on('browsingContext.userPromptOpened', (event) => { asked.push(event.type); void browser.call('browsingContext.handleUserPrompt', { context: event.context, accept: false }).catch(() => {}); });
  const reload = async () => { await Promise.race([browser.call('browsingContext.reload', { context: tab.context, wait: 'none' }).catch(() => {}), sleep(3000)]); await sleep(700); }; await reload(); assert.deepEqual(asked, ['beforeunload']); assert.equal(await tab.run(() => window.netstorm._clientGameplay?.world.editor), 1); // 머무르면 편집 화면이 그대로다.
  const first = await save(), map = path.join(output, 'loaded', 'FOXMAP.nsmap'); assert.equal(decodeNsmap(first).texts.get('english').get('title'), 'FOXMAP'); fs.mkdirSync(path.dirname(map)); fs.writeFileSync(map, first);
  await press('편집'); await sleep(300); await press('맵 불러오기'); for (const end = Date.now() + 10000; !chosen.length && Date.now() < end;) await sleep(100); assert.equal(chosen.length, 1, '파일 선택 창이 열리지 않음'); assert.ok(chosen[0].element, '파일 선택 요소 없음');
  await browser.call('input.setFiles', { context: tab.context, element: { sharedId: chosen[0].element.sharedId }, files: [map] }); await editing(); assert.equal(await tab.run(() => window.netstorm._clientFort.current()), 'FOXMAP');
  const second = decodeNsmap(await save()); assert.equal(second.scenario, decodeNsmap(first).scenario); assert.deepEqual(browser.errors, []); await sleep(500); const saved = await tab.run(() => window.savedMaps.length); await reload(); await tab.ready(); assert.deepEqual(asked, ['beforeunload']); console.log('통과 Firefox', browser.version, '저장', saved, '번, 내려받은 파일', fs.readdirSync(output).filter((name) => name.endsWith('.nsmap')).join(', ') || '(폴더 지정 불가)');
} finally { await server.close(); await browser.close(); }
