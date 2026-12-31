// 실제 Electron 창에서 커스텀 맵 새 포맷 nsmap(22차)의 편집·저장·Test Battle·사용자 캠페인을 마우스와 키보드로 확인한다.
// 사용: node elecpj/tools/smoke-nsmap.mjs <새 결과 폴더> [경우: edit|files|campaign|merge]. 다른 판본이 저장한 맵은 <새 결과 폴더> cross <맵 폴더>로 확인한다. 경우를 빼면 두 창씩 나눠 모두 실행한다. 사용자 폴더는 결과 폴더 안에 따로 둔다.
// NETSTORM_TEST_PACKAGE=<elecpj 압축 해제 폴더>를 주면 배포 실행 파일로 확인한다. (2026-12-31 EL-NSMAP-5)
// 게임 창이 뜨므로 AGENTS.md의 실행 확인 규칙(예외 호스트 또는 사용자 확인)을 따른다. tools/mcp_cpp_nsmap_smoke.py와 같은 경우를 본다. (2026-12-31 EL-NSMAP-4)
/* global window */
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { convertNsmap, decodeNsmap, encodeNsmap, legacyScriptText, NSMAP_LANGUAGES } from '../src/editor/nsmap-document.js';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), originals = path.resolve(root, '../assets/game-data/d'), samples = path.resolve(root, '../shared/nsmap/valid'); // 제품, 원본 맵 사본, 공통 표본의 자리다.
const require = createRequire(path.join(root, 'package.json')), { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] ?? path.join(root, 'out', 'nsmap-' + Date.now())), selected = process.argv[3]; // 결과 폴더와 실행할 경우다.

// 따로 둔 사용자 폴더로 연 게임 창 하나다. 모든 조작은 실제 좌표 클릭과 키 입력이다.
class Game {
    // 창과 페이지, 화면 사진·사용자 맵 폴더, 창에서 나온 오류와 맵 안내 문장이다.
    constructor(name) { this.folder = path.join(output, name); this.user = path.join(this.folder, 'UserData'); this.maps = path.join(this.user, 'CustomMaps', 'd'); this.errors = []; this.notices = []; this.application = null; this.page = null; }
    // 게임을 켜고 메인 메뉴까지 간다.
    async start(language = 'korean') {
        fs.mkdirSync(this.user, { recursive: true }); new OptionsFileStore(this.user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
        const packaged = process.env.NETSTORM_TEST_PACKAGE; this.application = packaged ? await launchPackagedTest(packaged, this.user) : await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: this.user }, timeout: 60000 }); this.page = await this.application.firstWindow(); this.page.setDefaultTimeout(30000);
        this.page.on('pageerror', (error) => this.errors.push(error.stack ?? error.message)); this.page.on('console', (message) => { const text = message.text(); if (message.type() === 'error') this.errors.push(text); if (text.startsWith('nsmap notice: ')) this.notices.push(text.slice(14)); });
        await this.page.goto('netstorm-app://game/index.html?mute&aspect=4:3&lang=' + language); await enterMainMenu(this.page);
    }
    // 조건이 참이 될 때까지 기다린다.
    wait(ready, value) { return this.page.waitForFunction(ready, value); }
    // 게임 안 좌표를 화면 좌표로 바꿔 누른다. find(value)는 페이지에서 { x, y }나 null을 준다.
    async press(find, value) {
        const source = '(' + find.toString() + ')', handle = await this.page.waitForFunction(({ source, value }) => { const app = window.netstorm, point = (0, eval)(source)(app, value); if (!point) return null; const rect = app.canvas.getBoundingClientRect(); return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, { source, value }), point = await handle.jsonValue();
        await this.page.mouse.move(point.x, point.y); await this.page.waitForTimeout(60); await this.page.mouse.click(point.x, point.y, { delay: 60 }); await this.page.waitForTimeout(150);
    }
    // 안내 창이나 이름 창의 단추를 누른다.
    button(label) { return this.press((app, label) => app._mainMenu.controlPoint(label), label); }
    // 편집 목록에서 이름을 찾아 연다. 목록이 길면 다음 쪽으로 넘긴다.
    async edit(name) {
        if (!await this.page.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'readfort'))) { await this.button(this.text('Edit')); await this.wait(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'readfort')); }
        for (let index = 0; index < 40; index++) { // 전체 목록보다 넉넉한 쪽 수다.
            const found = await this.page.evaluate((name) => window.netstorm._mainMenu.dialog.menu.items.some((item) => item.command?.name?.toLowerCase() === 'readfort' && item.command.argument.toLowerCase() === name), name.toLowerCase());
            await this.press((app, name) => { // 색이 든 글자 대신 행의 명령으로 찾아 그 열의 실제 좌표를 준다.
                for (const list of app._mainMenu.dialog?.menu?.columns ?? []) { const row = list.items.findIndex(({ command }) => name ? command?.name?.toLowerCase() === 'readfort' && command.argument.toLowerCase() === name : command?.name?.toLowerCase() === 'scrollmaplist' && Number(command.argument) > 0), bounds = list.bounds(); if (row >= 0) return { x: (bounds.left + bounds.right) / 2, y: list.y + (list.offsets[row] + list.heights[row] / 2) * list.scale }; } return null;
            }, found ? name.toLowerCase() : ''); if (found) return;
        }
        throw new Error('목록에 없는 맵: ' + name);
    }
    // 메뉴 단추의 화면 글자다.
    text(name) { return this.labels[name] ?? name; }
    labels = {}; // 게임이 번역한 글자다. 창을 연 뒤 load가 채운다.
    // 게임 번역에서 쓸 글자를 읽어 둔다.
    async load(...names) { this.labels = await this.page.evaluate((names) => Object.fromEntries(names.map((name) => [name, window.netstorm._resources.translate(name)])), names); }
    // 편집 화면이 다 열릴 때까지 기다린다.
    async editor(name) { await this.wait((name) => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientFort.current().toLowerCase() === name && app._clientLocal.state().phase[0] === 4; }, name.toLowerCase()); await this.page.waitForTimeout(400); }
    // 섬이 없는 맵에서 먼저 뜨는 섬 추가 창이 있으면 닫는다.
    closeIslands() { return this.page.evaluate(() => { const app = window.netstorm, root = app._clientGump, token = root.lifetimeState().currentDialog, node = token && root.node(token); if (node?.layout?.done) root.handle(token, 0x0200002c, root.node(node.layout.done).serial, 0); }); }
    // 위쪽 메뉴에서 top 아래의 item을 고른다.
    async bar(top, item) {
        const labels = [this.text(top), this.text(item)]; if (!await this.page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen())) await this.page.locator('[data-netstorm="game-menu-button"]').click(); await this.wait(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        for (const label of labels) await this.press((app, label) => { // 가로 막대에서 위 항목을, 펼쳐진 목록에서 아래 항목을 누른다.
            const menu = app._campaignProduction.ui.gameMenu(), root = app._clientGump, bar = menu.token(), top = root.node(bar); if (!top) return null;
            const place = (token, row) => { const node = root.node(token), bounds = root.collection().bounds(token), flat = Boolean(node.menuFlags & 0x40000); return node.expanding ? null : { x: bounds.left + (flat ? node.itemWidth * (row + 0.5) : 20), y: bounds.top + (flat ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2) }; };
            for (const row of top.items.slice(0, top.itemCount)) { const token = row.childId ? root.createState().entries[row.childId] : 0, at = token && root.node(token)?.items && !(root.node(token).flags & 0x10000) ? menu.labels(token).indexOf(label) : -1; if (at >= 0) return place(token, at); }
            const at = menu.labels(bar).indexOf(label); return at < 0 ? null : place(bar, at);
        }, label);
    }
    // 시나리오 메뉴에서 글자로 시작하는 행을 고른다.
    pick(label) { return this.press((app, label) => app.platform.extensions.invoke('editor.scenarioView', () => null, app, label), label); }
    // 시나리오 메뉴에 보이는 행이다.
    rows() { return this.page.evaluate(() => { const app = window.netstorm; return app.platform.extensions.invoke('editor.scenarioView', () => [], app); }); }
    // 입력 창에 글자를 새로 쓰고 확인을 누른다. append면 뒤에 덧붙인다.
    async write(text, { append = false, accept = true, picture = null } = {}) {
        await this.wait(() => window.netstorm._campaignInputDialogOpen() !== 0); await this.page.waitForTimeout(150); if (!append) await this.page.keyboard.press('Control+Backspace');
        for (const [index, line] of text.split('\n').entries()) { // 줄바꿈은 실제 Enter로 넣는다.
            if (index) await this.page.keyboard.press('Enter'); for (let at = 0; at < line.length; at += 10) { await this.wait(() => window.netstorm._clientInputQueue.empty); await this.page.keyboard.insertText(line.slice(at, at + 10)); } // 40칸 입력 큐를 넘지 않게 나눠 보낸다.
        }
        await this.wait(() => window.netstorm._clientInputQueue.empty); if (picture) await this.picture(picture); if (accept) await this.pick('OK');
    }
    // 화면 사진을 남긴다.
    picture(name) { return this.page.screenshot({ path: path.join(this.folder, name + '.png') }); }
    // 미션 안내가 뜰 때까지 기다려 첫 안내의 글자를 준다.
    async briefing(name) { await this.wait((name) => { const app = window.netstorm, button = app._mainMenu.dialog?.buttons?.[0]?.label; return app._clientGuide.current()?.script.name.toLowerCase() === name && app._campaignWorld?.session().loaded && button && button !== 'Cancel' && app._mainMenu.dialog === app._tellDialog; }, name.toLowerCase()); await this.page.waitForTimeout(300); return this.page.evaluate(() => window.netstorm._clientGuide.current().script.section('A.')); }
    // 사용자 맵 폴더의 파일 가운데 처음 Edit에 들어갈 때 복사되는 `.fort`를 뺀 이름이다.
    files() { return fs.existsSync(this.maps) ? fs.readdirSync(this.maps).filter((name) => !name.endsWith('.fort')).sort() : []; }
    // 저장된 맵의 바이트다.
    bytes(name) { return fs.readFileSync(path.join(this.maps, name + '.nsmap')); }
    // 창을 닫는다.
    async close() { await this.application?.close(); this.application = null; }
}

// 원본 맵 파일 이름을 대소문자와 관계없이 찾아 변환한다.
function legacy(name) { const at = (extension) => fs.readdirSync(originals).find((file) => file.toLowerCase() === name.toLowerCase() + '.' + extension), read = (extension) => fs.readFileSync(path.join(originals, at(extension))); return convertNsmap(read('fort'), new Map(NSMAP_LANGUAGES.filter(at).map((language) => [language, legacyScriptText(read(language))]))).document; }
const MENU = ['Edit', 'Game', 'Scenario...', 'Test Battle', 'Return to Editing', 'Main Menu', 'Save Fort As...', 'Save As...', 'OK', 'Yes', 'No', 'Cancel']; // 화면에서 누를 번역 글자다.

// 실행할 수 있는 확인이다. 이름 → 함수(게임 창, 확인 함수)다.
const CASES = {
    // 기존 맵에 한국어 승리 메시지와 버튼, 영어 번역을 넣고 두 언어의 Test Battle에서 본다.
    async edit(game, check) {
        await game.start(); await game.load(...MENU); await game.edit('TEST01'); await game.editor('TEST01'); check('열기만 해서는 파일이 없다', !game.files().length); await game.bar('Edit', 'Scenario...'); await game.wait(() => window.netstorm._campaignInputDialogOpen() !== 0); await game.picture('scenario');
        for (const label of ['메시지', '미션 브리핑', '본문', '문구 편집']) await game.pick(label); await game.write('<h2>시험 섬</h2>\n한국어 안내입니다.', { picture: 'typing' }); // 첫 안내를 한국어로 고친다.
        for (const label of ['이전', '이전', '메시지 추가', '승리', '버튼 추가', '지식 보기']) await game.pick(label); await game.picture('victory'); // 승리 메시지에 버튼을 하나 더한다.
        const buttons = (await game.rows()).filter((row) => row.startsWith('버튼:')); check('승리 메시지의 버튼 두 개', buttons.join('|') === '버튼: 미션 나가기 [MissionAbort,1]|버튼: 지식 보기 [ShowTechnology,55]');
        for (const label of ['이전', '메시지 추가', '시작하고 몇 초 뒤']) await game.pick(label); await game.write('45'); check('입력으로 만든 메시지의 화면으로 이어진다', (await game.rows())[0].includes('45')); // 시간 메시지를 만든다.
        for (const label of ['이전', '이전', '언어와 번역']) await game.pick(label); await game.picture('languages'); for (const label of ['편집: English', '이전', '메시지', '미션 브리핑', '본문', '문구 편집']) await game.pick(label); // 영어 번역으로 바꾼다.
        await game.write('<h2>Test Isle</h2>\nEnglish briefing.'); for (const label of ['이전', '이전', '이전', '플레이어 시작 설정', 'myStartMoney']) await game.pick(label); await game.write('7777'); await game.pick('이전'); await game.pick('변경 저장'); await game.wait(() => window.netstorm._campaignInputDialogOpen() === 0); // 시작 자금도 바꿔 저장한다.
        check('nsmap 하나만 생긴다', game.files().join() === 'TEST01.nsmap'); await game.bar('Game', 'Test Battle'); check('한국어 안내', (await game.briefing('TEST01')).replace(/\r/gu, '').includes('<h2>시험 섬</h2>\n한국어 안내입니다.')); await game.picture('briefing-korean');
        await game.button('Go!'); await game.wait(() => !window.netstorm._mainMenu.dialog); check('고친 시작 자금', await game.page.evaluate(() => window.netstorm._campaignWorld.session().sp(1)) === 7777); const before = game.bytes('TEST01');
        await game.bar('Game', 'Return to Editing'); await game.editor('TEST01'); check('Test Battle은 파일을 바꾸지 않는다', before.equals(game.bytes('TEST01'))); check('원래 지도가 그대로다', fs.readFileSync(path.join(game.maps, 'TEST01.fort')).equals(fs.readFileSync(path.join(originals, 'TEST01.fort')))); await game.close();
        await game.start('english'); await game.load(...MENU); await game.edit('TEST01'); await game.editor('TEST01'); await game.bar('Edit', 'Scenario...'); await game.pick('Languages'); await game.picture('languages-english'); check('영어 화면의 언어 목록', (await game.rows()).some((row) => row.startsWith('Edit: 한국어'))); await game.pick('Back'); await game.pick('Discard'); await game.bar('Game', 'Test Battle'); check('영어 안내', (await game.briefing('TEST01')).replace(/\r/gu, '').includes('<h2>Test Isle</h2>\nEnglish briefing.')); await game.picture('briefing-english');
    },
    // 새 맵, 다른 이름으로 저장, 이름 중복, 손상, 새 버전을 확인한다.
    async files(game, check) {
        fs.mkdirSync(game.maps, { recursive: true }); fs.writeFileSync(path.join(game.maps, 'AB_BROKEN.nsmap'), '{broken'); fs.writeFileSync(path.join(game.maps, 'AA_NEWER.nsmap'), fs.readFileSync(path.join(samples, 'basic.nsmap'), 'utf8').replace('"formatVersion": 1', '"formatVersion": 9'));
        await game.start(); await game.load(...MENU); await game.edit('AB_BROKEN'); await game.page.waitForTimeout(300); await game.picture('damaged'); check('손상된 맵은 열지 않고 이유를 알린다', game.notices.at(-1)?.startsWith('AB_BROKEN.nsmap 맵이 손상되어') && await game.page.evaluate(() => !window.netstorm._campaignWorld)); await game.button(game.text('OK'));
        await game.edit('AA_NEWER'); check('새 버전의 맵은 열지 않는다', game.notices.at(-1)?.includes('더 새로운 버전')); await game.page.waitForTimeout(300); await game.button(game.text('OK'));
        await game.page.evaluate(() => window.netstorm._runScriptCommand({ name: 'NewFort', argument: 0 })); await game.name('MYMAP'); await game.editor('MYMAP'); await game.picture('new'); await game.closeIslands();
        check('새 맵은 파일 하나다', game.files().join() === 'AA_NEWER.nsmap,AB_BROKEN.nsmap,MYMAP.nsmap' && !fs.existsSync(path.join(game.maps, 'MYMAP.fort'))); const first = game.bytes('MYMAP');
        await game.page.evaluate(() => window.netstorm._runScriptCommand({ name: 'NewFort', argument: 1 })); await game.name('SECOND'); await game.editor('SECOND'); check('다른 이름으로 저장하면 원래 맵이 남는다', fs.existsSync(path.join(game.maps, 'SECOND.nsmap')) && first.equals(game.bytes('MYMAP')) && !fs.existsSync(path.join(game.maps, 'SECOND.fort')));
        await game.page.evaluate(() => window.netstorm._runScriptCommand({ name: 'NewFort', argument: 1 })); await game.name('MYMAP'); await game.page.waitForTimeout(400); await game.picture('taken'); check('있는 이름은 거부한다', first.equals(game.bytes('MYMAP')) && await game.page.evaluate(() => window.netstorm._campaignInputDialogOpen() !== 0 && window.netstorm._clientFort.current() === 'SECOND'));
    },
    // 사용자 제작 캠페인의 nsmap 미션, 다시 시작, 다음 미션, 공식 미션 보호를 확인한다.
    async campaign(game, check) {
        fs.mkdirSync(game.maps, { recursive: true });
        for (const [source, name, title, next] of [['TEST01', 'UserOne', '첫 사용자 미션', 'yes1'], ['yes1', 'yes1', '대신한 미션', 'yes2'], ['yes1', 'thewarbegins', '가짜 공식 미션', 'yes1']]) { // 새 이름, 기존 맵과 같은 이름, 공식 미션과 같은 이름이다.
            const document = legacy(source), body = /\{t:(a\.body\d+)\}/u.exec(document.scenario)[1]; document.texts.set('korean', new Map([[body, '<h2>' + title + '</h2>']])); document.scenario = document.scenario.replace(/^\$Button=\{t:a\.button1\}.*$/mu, '$Button=NEXT,MissionBegin,' + next); fs.writeFileSync(path.join(game.maps, name + '.nsmap'), encodeNsmap(document));
        }
        fs.writeFileSync(path.join(game.maps, 'Broken.nsmap'), '{}'); await game.start(); await game.load(...MENU); const begin = (name) => game.page.evaluate((argument) => window.netstorm._runDialogCommand({ name: 'MissionBegin', argument }), name); // 캠페인 목록의 미션 단추와 같은 명령이다.
        await begin('UserOne'); check('새 이름의 미션', (await game.briefing('UserOne')).includes('첫 사용자 미션')); await game.picture('first'); await game.button('NEXT'); check('기존 맵 대신 nsmap', (await game.briefing('yes1')).includes('대신한 미션'));
        await game.page.evaluate(() => { window.oldWorld = window.netstorm._campaignWorld; window.netstorm._runDialogCommand({ name: 'MissionRestart', argument: '0' }); }); await game.wait(() => window.netstorm._campaignWorld && window.netstorm._campaignWorld !== window.oldWorld); check('다시 시작', (await game.briefing('yes1')).includes('대신한 미션'));
        await game.button('NEXT'); check('nsmap이 없으면 기존 파일', (await game.briefing('yes2')).includes('Jumble')); await begin('thewarbegins'); check('공식 미션은 그대로', !(await game.briefing('thewarbegins')).includes('가짜')); await begin('Broken'); await game.page.waitForTimeout(800); await game.picture('broken');
        check('손상된 미션은 시작하지 않는다', game.notices.at(-1)?.startsWith('Broken.nsmap 맵이 손상되어')); check('사용자 폴더에 `.fort`를 만들지 않는다', !fs.readdirSync(game.maps).some((name) => name.endsWith('.fort')));
    },
    // docs/formats/nsmap.md의 사용자 제작 캠페인 예제가 목록에 나오고 그 단추로 nsmap 미션이 시작되는지 본다. (2026-12-31 EL-NSMAP-5)
    async guide(game, check) {
        const example = /```text\n([\s\S]*?)```/u.exec(fs.readFileSync(path.resolve(root, '../docs/formats/nsmap.md'), 'utf8').replace(/\r/gu, ''))[1], document = legacy('TEST01');
        fs.mkdirSync(game.maps, { recursive: true }); fs.writeFileSync(path.join(game.maps, 'Guide00Mine.english'), '\ufeff' + example); fs.writeFileSync(path.join(game.maps, 'MYMAP.nsmap'), encodeNsmap(document));
        await game.start(); await game.load(...MENU, 'Campaign'); await game.button(game.text('Campaign'));
        await game.press((app) => { const label = app._mainMenu.dialog?.menu?.items.find((item) => item.command?.argument?.toLowerCase() === 'offical6.overview')?.label; return label ? app._mainMenu.controlPoint(label) : null; }); await game.page.waitForTimeout(300); await game.picture('list');
        await game.press((app) => { // 본문에서 예제의 링크가 실제로 보이는 점을 찾는다.
            const dialog = app._mainMenu.dialog, tag = (dialog?.links?.destinations?.findIndex((value) => value.toLowerCase() === 'cmd:tell,guide00mine.overview') ?? -1) + 1; if (!tag) return null; dialog.body.ensureLayout(); const bounds = dialog.body.bounds();
            for (let y = bounds.top + 1; y < bounds.bottom; y += 2) for (let x = bounds.left + 1; x < bounds.right; x += 2) if (dialog.body.hitTest(x, y)?.tag === tag) return { x, y };
            return null;
        }); check('캠페인 목록에 나온다', true); await game.wait(() => window.netstorm._gameData.currentTell?.toLowerCase() === 'guide00mine.overview'); await game.page.waitForTimeout(300); await game.picture('guide'); await game.button('시작'); await game.briefing('MYMAP'); await game.picture('mission'); check('단추로 nsmap 미션이 시작된다', true);
    },
    // 저장하지 않고 나가기, 합치지 못한 번역 알림, 긴 본문 편집을 확인한다.
    async merge(game, check) {
        const home = () => game.wait(() => window.netstorm.state === 'mainMenu' && !window.netstorm._campaignWorld && window.netstorm._clientLocal.state().phase[0] === 4); await game.start(); await game.load(...MENU);
        await game.edit('guildmaster'); await game.editor('guildmaster'); await game.bar('Game', 'Main Menu'); await game.button('아니오'); await home(); check('저장하지 않으면 파일이 없다', !game.files().length);
        await game.edit('guildmaster'); await game.editor('guildmaster'); await game.bar('Game', 'Main Menu'); await game.button('예'); await home(); await game.page.waitForTimeout(500); await game.picture('merged'); check('합치지 못한 언어를 메뉴에서 알린다', game.notices.at(-1)?.includes('Deutsch') && game.files().join() === 'guildmaster.nsmap' && await game.page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog))); await game.button(game.text('OK'));
        await game.edit('sw_m51'); await game.editor('sw_m51'); await game.bar('Edit', 'Scenario...'); for (const label of ['메시지', '미션 브리핑', '본문', '문구 편집']) await game.pick(label); await game.write('ZZ', { append: true, picture: 'long' }); for (const label of ['이전', '이전', '이전', '변경 저장']) await game.pick(label); await game.wait(() => window.netstorm._campaignInputDialogOpen() === 0); // 긴 본문 끝에 두 글자를 더해 저장한다.
        const saved = decodeNsmap(game.bytes('sw_m51')); check('긴 본문을 고쳐도 잘리지 않는다', saved.texts.get('korean').get('a.body1') === saved.texts.get('english').get('a.body1') + 'ZZ');
    },
};
// 다른 판본이 저장한 맵(세 번째 인자의 폴더)을 열어 다시 저장해도 시나리오·번역·지도 내용이 같은지 본다.
CASES.cross = async (game, check) => {
    fs.cpSync(process.argv[4], game.maps, { recursive: true, filter: (file) => !/\.[^.\\/]+$/u.test(file) || file.endsWith('.nsmap') }); const names = game.files().map((name) => name.slice(0, -6)); if (!names.length) throw new Error('맵이 없는 폴더'); await game.start(); await game.load(...MENU);
    for (const [index, name] of names.entries()) { // 맵마다 열고, 저장하고 나가 파일을 비교한다.
        const before = decodeNsmap(game.bytes(name)); if (index) await game.wait(() => window.netstorm.state === 'mainMenu' && !window.netstorm._campaignWorld && window.netstorm._clientLocal.state().phase[0] === 4);
        await game.edit(name); await game.editor(name); await game.closeIslands(); await game.page.waitForTimeout(200); await game.bar('Game', 'Main Menu'); await game.button('예'); await game.wait(() => !window.netstorm._campaignWorld); const after = decodeNsmap(game.bytes(name)), text = (document) => new TextDecoder().decode(encodeNsmap({ ...document, fort: before.fort }));
        check(name + ' 시나리오와 번역', text(after) === text(before)); check(name + ' 지도 내용', content(after.fort) === content(before.fort)); await game.page.waitForTimeout(300);
    }
};
// 비교할 지도 내용이다. 원본 저장은 할 때마다 물체 목록의 순서를 바꾸므로 구역마다 바이트를 정렬하고, 난수가 든 자금·영역·덱 구역은 길이만 본다.
function content(fort) { const parts = []; for (let at = 2, index = 0; at < fort.length && index < 35; index++) { const length = fort[at] | fort[at + 1] << 8; parts.push([4, 5, 7, 9].includes(index) || index >= 15 ? Buffer.from(fort.slice(at + 2, at + length).sort()).toString('hex') : length); at += length; } return parts.join('|'); }
// 이름 창에 이름을 쓰고 Enter로 확인한다.
Game.prototype.name = async function name(text) { await this.wait(() => window.netstorm._campaignInputDialogOpen() !== 0); await this.page.waitForTimeout(150); await this.page.keyboard.press('Home'); await this.page.keyboard.press('Shift+End'); await this.page.keyboard.type(text, { delay: 30 }); await this.page.keyboard.press('Enter'); };

if (!selected) { // 두 창씩 동시에 실행해 메모리를 과하게 쓰지 않는다.
    if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
    const run = (name) => new Promise((resolve) => { const child = spawn(process.execPath, [fileURLToPath(import.meta.url), output, name], { stdio: 'inherit' }); child.on('exit', (code) => resolve(code)); }), group = async (names) => { let failed = 0; for (const name of names) failed += (await run(name)) ? 1 : 0; return failed; }; // 한 줄의 경우들을 차례로 실행한다.
    process.exitCode = (await Promise.all([group(['edit']), group(['files', 'campaign', 'merge'])])).some(Boolean) ? 1 : 0;
} else {
    const game = new Game(selected), failures = [], check = (name, passed) => { console.log(passed ? '통과' : '실패', selected, name); if (!passed) failures.push(name); }, timer = setTimeout(() => { game.errors.push('제한 시간 초과'); void game.close(); }, 150000); // 응답이 멈추면 이번에 연 창만 닫는다.
    try { await CASES[selected](game, check); check('오류 없음', !game.errors.length); } catch (error) { failures.push('중단'); console.log('중단', selected, error.stack ?? error); await game.picture('failure').catch(() => {}); }
    finally { clearTimeout(timer); if (game.errors.length) console.log(game.errors.slice(0, 5).join('\n')); await game.close(); process.exitCode = failures.length ? 1 : 0; }
}
