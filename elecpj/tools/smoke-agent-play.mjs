// 실제 Electron 창에서 netstorm_dialog·dialog_click·view 등 MCP 게임 도구만으로 메뉴·Edit·멀티플레이 창을 조회하고 1-1을 조작한다(EL-MCP-2).
// 사용: node elecpj/tools/smoke-agent-play.mjs 새결과폴더 [ko|en]. 실제 창 실행 규칙을 따른다. 사용자 자료는 결과 폴더에 격리한다.
// 순서는 tools/mcp_first_mission_play.py(cpppj·dotnetpj)와 webpj/e2e/agent-play.spec.js 와 같다. 승리·포획·희생은 하지 않는다. (2026-12-29 E3063)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), output = path.resolve(process.argv[2]), language = process.argv[3] ?? 'ko';
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(path.join(output, 'UserData'), { recursive: true });
const { _electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), report = { language, steps: [], errors: [], external: [], ok: false }; let game;
try {
    game = await _electron.launch({ executablePath: createRequire(path.join(root, 'package.json'))('electron'), args: [root, '--netstorm-mcp'], env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') } });
    const page = await game.firstWindow(); page.on('pageerror', error => report.errors.push(error.message)); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto(`netstorm-app://game/index.html?title=1&mute&aspect=4:3&lang=${language === 'ko' ? 'korean' : 'english'}`); await enterMainMenu(page);
    await page.waitForFunction(() => Boolean(window.netstormAgent));
    // 도구 하나를 부른다.
    const ask = (name, input = {}) => page.evaluate(([tool, value]) => window.netstormAgent['netstorm_' + tool](value), [name, input]);
    const few = () => ask('view', { type: 'none' }), mine = async type => (await ask('view', { relation: 'self', type })).objects;
    const click = async (point, button = 'left') => { await ask('input', { type: 'pointer', action: 'click', button, x: point.x, y: point.y }); await page.waitForTimeout(350); };
    // 단계 결과와 화면을 남기고 기대와 다르면 멈춘다.
    const step = async (name, good, detail) => { report.steps.push({ name, good: Boolean(good), detail }); console.log(good ? '통과' : '실패', name, JSON.stringify(detail)?.slice(0, 300)); await page.screenshot({ path: path.join(output, `${report.steps.length}.png`) }); assert.ok(good, name); };
    const until = async (check, seconds) => { for (let index = 0; index < seconds * 2; index += 1) { if (await check()) return true; await page.waitForTimeout(500); } return false; };
    // 유닛의 메뉴가 열릴 때까지 자리를 다시 읽고 누른 뒤 줄 번호를 차례로 고른다.
    const menu = async (target, rows) => { for (let attempt = 0; attempt < 8; attempt += 1) { const now = (await mine(target.type)).find(item => item.sid === target.sid && item.x !== undefined); if (now) await click(now, 'right'); if ((await few()).menus.some(entry => entry.object === target.sid)) break; } for (const row of rows) await click((await few()).menus.at(-1).items.filter(item => item.enabled)[row]); };
    const put = async (x, y) => { await ask('input', { type: 'pointer', action: 'move', x, y }); await page.waitForTimeout(350); const found = await ask('placement_candidates', { radius: 16, limit: 20 }); assert.ok(found.candidates.length); await click(found.candidates[0]); return found.typeName; };
    const main = async key => click((await ask('view')).menus.at(-1).items.find(item => item.key === key));

    // 환영·팁처럼 저절로 뜨는 창을 차례로 읽고 닫는 단추로 닫는다. 읽은 내용을 돌려준다.
    const closeAll = async () => {
        const seen = []; await page.waitForTimeout(1500);
        for (let count = 0; count < 6; count += 1) { const shown = await ask('dialog'); if (!shown.open) break; seen.push([shown.section, shown.dialogs[0].title, shown.dialogs[0].buttons.map(button => [button.label, button.key])]); const close = shown.dialogs[0].buttons.find(button => ['0x02000089', '0x02000095:Blank', '0x0200006d:tellTips=0', 'ok'].includes(button.key)) ?? shown.dialogs[0].buttons.at(-1); await ask('dialog_click', { index: close.index, wait_frames: 30 }); }
        return seen;
    };
    const welcome = await closeAll();
    await step('환영 창 닫기', !(await ask('dialog')).open, welcome);
    const first = await ask('view'); await step('메인 메뉴 조회', first.phase === 'menu' && !(await ask('dialog')).open, first.menus.at(-1).items.map(item => item.key));
    await main('Edit'); await until(async () => { const shown = await ask('dialog'); return shown.open && shown.dialogs[0].kind !== 'loading'; }, 30); const edit = await ask('dialog'); await step('Edit 창 조회', edit.open && edit.dialogs[0].buttons.length > 1, edit.dialogs.map(item => [item.kind, item.title, item.buttons.map(button => button.label)]));
    const back = edit.dialogs[0].buttons.find(button => button.key === '0x02000095:Blank') ?? edit.dialogs[0].buttons[0]; await ask('dialog_click', { index: back.index, wait_frames: 20 }); await step('Edit 창 닫기', !(await ask('dialog')).open);
    await main('Multiplayer'); await page.waitForTimeout(2500); let online = await ask('dialog'); await step('멀티플레이 창 조회', online.open && online.dialogs.some(item => item.buttons.length > 1), online.dialogs.map(item => [item.kind, item.text, item.buttons.map(button => [button.label, button.key, button.enabled]), item.inputs.length]));
    // 이름 입력 창과 접속 창을 취소 단추로 차례로 닫는다.
    for (let count = 0; count < 4 && online.open; count += 1) { const cancel = online.dialogs[0].buttons.find(button => button.enabled && (button.key === 'cancel' || /취소|Cancel/u.test(button.label))); if (!cancel || !['window', 'saveName'].includes(online.dialogs[0].kind)) break; await ask('dialog_click', { index: cancel.index, wait_frames: 60 }); online = await ask('dialog'); }
    const tips = await closeAll(); await step('멀티플레이 창 닫기', !(await ask('dialog')).open && (await few()).phase === 'menu', tips);

    await main('Campaign'); await ask('dialog_click', { key: '0x02000095:offical3.overview', wait_frames: 10 }); await ask('dialog_click', { key: '0x0200008b:TheWarBegins', wait_frames: 10 });
    await step('시작 창이 게임을 멈춤', await until(async () => { const state = await ask('dialog'); return state.section === 'A.' && state.pausesGame; }, 60), (await ask('dialog')).dialogs[0]?.buttons.map(item => item.label));
    await ask('dialog_click', { key: '0x02000089', wait_frames: 30 }); const wrong = await ask('dialog_click', { key: 'ok' }); await step('시작 창 닫기와 틀린 단추 거부', wrong.isError && !wrong.dialog.open && !wrong.dialog.gamePaused, wrong.error);
    const sp = (await few()).stormPower, temple = (await mine('rainVortex'))[0], priest = (await mine('priest'))[0]; await menu(priest, [0, 0, 0]); await put(priest.x + 100, priest.y - 90);
    const built = await until(async () => (await mine('sunFactory')).length > 0, 60); await page.waitForTimeout(15000); await step('워크샾 건설', built && (await few()).stormPower === sp - 800, (await few()).stormPower);
    const deck = Object.fromEntries((await few()).deck.map(item => [item.type, item])); await click(deck.sunWalker); await put(temple.x + 130, temple.y - 70); await step('골렘 생산', await until(async () => (await mine('sunWalker')).length > 0, 60) && (await few()).stormPower === sp - 1200, deck.sunWalker); await page.waitForTimeout(8000);
    const unit = (await mine('sunWalker'))[0], distance = item => (item.cellX - unit.cellX) ** 2 + (item.cellY - unit.cellY) ** 2, near = (await ask('view', { type: 'geyser', on_screen: true })).objects.filter(item => item.x !== undefined).sort((left, right) => distance(left) - distance(right))[0];
    await click(unit); await click(near); await step('간헐천 채집', await until(async () => (await few()).stormPower > sp - 1200, 90), (await few()).stormPower);
    const bridges = async () => (await ask('view', { relation: 'self', type: 'bridge', terrain: true, limit: 1000 })).objects.length, count = await bridges(); await click(deck.bridge); await put(temple.x + 150, temple.y + 10); await step('다리 놓기', await until(async () => await bridges() > count, 20), [count, await bridges()]);
    const held = (await few()).stormPower; await menu((await mine('sunWalker'))[0], [0]); await step('골렘 회수', await until(async () => (await mine('sunWalker')).length === 0, 20) && (await few()).stormPower > held, [held, (await few()).stormPower]);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
} catch (error) { report.failure = error.stack ?? String(error); console.log(report.failure); process.exitCode = 1; }
finally { await game?.close().catch(() => {}); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 1)); console.log('결과', report.ok, report.errors, report.external); }
