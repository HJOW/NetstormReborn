// $Zsend 선택 훅과 자료에 없는 서버 본문 Tell 창을 검사한다(2026-12-18 WB04-E2800).
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { DATA_ROOT, readDataMap } from './helpers.mjs';
import { GameData } from '../www/assets/game-data.js';
import { buildMenuResources } from '../www/assets/menu-assets.js';
import { extractDirectives } from '../www/ui/html-text.js';
import { createTellWindow } from '../www/ui/tell-window.js';
import { Netstorm } from '../www/netstorm.js';

// 메뉴 묶음 자료를 읽어 실제 게임 데이터·자원을 만든다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));
const resources = buildMenuResources(files);

test('$Zsend: 훅이 있으면 세 인자를 넘기고 없으면 기존 미지원 안내를 유지한다', () => {
    const sent = [], unsupported = [];
    const hooked = extractDirectives('$Zsend=ADMIN,GETPLAYER,1X1 \n본문', { zsend: (...args) => sent.push(args), onUnsupported: (what) => unsupported.push(what) });
    assert.deepEqual(sent, [['ADMIN', 'GETPLAYER', '1X1']]);
    assert.deepEqual(unsupported, []);
    assert.equal(hooked.text, '본문');
    const plain = extractDirectives('$Zsend=ADMIN,GETPLAYER,1X1 \n본문', { onUnsupported: (what) => unsupported.push(what) });
    assert.deepEqual(unsupported, ['지시문 zsend']);
    assert.equal(plain.text, '본문');
});

test('서버 본문 창: 섹션을 찾지 않고 현재 Tell 이름을 바꾸지 않는다', () => {
    const data = GameData.build({ files, language: 'english', options: { soundVolume: 3, musicVolume: 2 }, product: true });
    const before = data.currentTell, commands = [];
    const result = createTellWindow({ gameData: data, resources, name: 'ServerPage', screen: { width: 1024, height: 768 },
        rawBody: '<h2>Guild</h2>\n<p>Welcome\n<$RequestMenu,GuildAdded>\n$Button=OK,Tell,Blank\n', hooks: { command: () => commands.push('unused') } });
    assert.equal(result.missing, false);
    assert.ok(result.window);
    assert.equal(data.currentTell, before);
});

test('출하 ZSEND 섹션: 이름 인자가 본문을 거쳐 송신 훅에 그대로 도착한다', () => {
    const data = GameData.build({ files, language: 'english', options: { soundVolume: 3, musicVolume: 2 }, product: true }), sent = [];
    const result = createTellWindow({ gameData: data, resources, name: 'ZSEND(ADMIN,GETPLAYER,1X1)', screen: { width: 1024, height: 768 },
        hooks: { zsend: (...args) => sent.push(args) } });
    assert.equal(result.missing, false);
    assert.deepEqual(sent, [['ADMIN', 'GETPLAYER', '1X1']]);
});

test('$Input 페이지: 입력 훅이 있으면 본문 창을 남기지 않고, 이어지는 확인 섹션은 넣은 값을 보여준다', () => {
    const data = GameData.build({ files, language: 'english', options: { soundVolume: 3, musicVolume: 2 }, product: true }), inputs = [], open = (name, hooks = {}) => createTellWindow({ gameData: data, resources, name, screen: { width: 1024, height: 768 }, hooks });
    const name = open('REGGUILD', { input: (...args) => inputs.push(args) }); assert.equal(name.window, null); assert.equal(name.missing, false);
    const password = open('REGGUILD1(Storm)', { input: (...args) => inputs.push(args) }); assert.equal(password.window, null);
    assert.deepEqual(inputs.map(([title, mode, next]) => [title, mode, next.trim()]), [['Enter Your Guild Name', '1', 'REGGUILD1'], ['Enter Your Guild Password', '1', 'REGGUILD2']]);
    const last = open('REGGUILD2(pw)'); assert.equal(last.window, null); assert.deepEqual(last.inlineCommands.map(command => [command.name, command.argument]), [['Config', 'GUILDPARAM2=pw'], ['Tell', 'REGGUILD3']]);
    assert.ok(open('REGGUILD').window); // 훅이 없는 웹은 전처럼 빈 안내 창만 연다.
});

test('본문의 <$Tell>은 다음 섹션을 열고 서로 부르는 섹션은 32단계에서 멈춘다', () => {
    const opened = [], app = Object.assign(Object.create(Netstorm.prototype), { platform: { extensions: { invoke: (_name, fallback) => fallback() } }, _openTell(section) { opened.push(section); if (section === 'loop') this._runScriptCommand({ name: 'Tell', argument: 'loop' }); } });
    app._runScriptCommand({ name: 'Tell', argument: 'REGGUILD3' }); assert.deepEqual(opened, ['REGGUILD3']);
    const warn = console.warn; console.warn = () => {}; try { app._runScriptCommand({ name: 'tell', argument: 'loop' }); } finally { console.warn = warn; }
    assert.equal(opened.length, 33); assert.equal(app._inlineTellDepth, 0);
});
