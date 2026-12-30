// 접근성 층이 쓰는 게임 쪽 함수(버튼·펼침 메뉴·도움말을 키보드로 누르기, 본문 글자와 링크 자리)와 여섯 언어의 읽기 문구를 검사한다.
// 실제 HTML 요소·초점·접근성 트리는 e2e/menu-accessibility.spec.js 가 확인한다. (2026-12-30 WB04-E3074)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { DATA_ROOT, WEBPJ_ROOT, readDataMap } from './helpers.mjs';
import { buildMenuResources } from '../www/assets/menu-assets.js';
import { AccessibleMenu, accessibleTexts, languageCode, textLines } from '../www/ui/accessible-menu.js';
import { HelpWindow } from '../www/ui/help-window.js';
import { MainMenuScreen } from '../www/ui/main-menu.js';
import { PopupMenu } from '../www/ui/popup-menu.js';

// webpj 자산의 목록과 묶음 정보를 담은 manifest이다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
// manifest의 menu 묶음 파일로 만든 메뉴 자원이다.
const resources = buildMenuResources(readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path)));
// 본문 조각의 바이트나 16비트 코드 배열을 문자열로 바꾸는 함수다.
const decode = (bytes) => (bytes instanceof Uint16Array ? String.fromCharCode(...bytes) : Buffer.from(bytes).toString('latin1'));

// 메인 메뉴와, 실행한 명령·소리를 모으는 배열을 만든다.
function screen() {
    const log = [], menu = new MainMenuScreen({ resources, onCommand: (command, label, point) => log.push([command.type, label, point]), onButtonSound: () => log.push('sound') });
    menu.resize(1024, 768); return { log, menu };
}
// 하위 메뉴·비활성·구분선이 있는 펼침 메뉴를 연다.
function popup(menu, log) {
    const result = new PopupMenu({ resources, screen: { width: 1024, height: 768 }, onCommand: (command) => log.push(command.name), onSound: () => log.push('menu') }), row = (label, name, enabled = true) => ({ kind: 'text', label, command: { name, argument: '' }, enabled });
    result.open([row('One', 'one'), { kind: 'separator' }, row('Off', 'off', false), { kind: 'submenu', label: 'More', items: [row('Deep', 'deep')] }], { x: 100, y: 100 }); menu.setPopup(result); return result;
}

test('키보드로 누른 버튼은 마우스와 같은 소리·명령·기준점을 낸다', () => {
    const mouse = screen(), keyboard = screen();
    // 모든 메뉴 버튼을 한쪽은 마우스로, 다른 쪽은 키보드 경로로 누른다.
    for (const index of mouse.menu.buttons.keys()) {
        const rect = mouse.menu.buttons[index].bounds(), x = Math.trunc((rect.left + rect.right) / 2), y = Math.trunc((rect.top + rect.bottom) / 2);
        mouse.menu.pointerDown(x, y); mouse.menu.pointerUp(x, y); keyboard.menu.activate(keyboard.menu.buttons[index]);
    }
    assert.equal(mouse.log.length, mouse.menu.buttons.length * 2); assert.deepEqual(keyboard.log, mouse.log); assert.equal(keyboard.menu.dirty, true);
    // 펼침 메뉴가 열려 있으면 메뉴만 닫고, 대화상자가 열려 있으면 아무 일도 하지 않는다.
    keyboard.log.length = 0; popup(keyboard.menu, keyboard.log); keyboard.menu.activate(keyboard.menu.buttons[0]); assert.equal(keyboard.menu.popup, null);
    keyboard.menu.dialog = {}; keyboard.menu.activate(keyboard.menu.buttons[0]); keyboard.menu.dialog = null; keyboard.menu.activate(mouse.menu.buttons[0]); assert.deepEqual(keyboard.log, []);
});

test('키보드로 펼침 메뉴의 줄을 누르고 단계를 닫는다', () => {
    const { log, menu } = screen(), first = popup(menu, log);
    menu.activatePopup(0, 1); menu.activatePopup(0, 2); menu.activatePopup(0, 9); assert.deepEqual(log, [], '구분선·비활성·없는 줄'); assert.equal(menu.popup, first);
    menu.activatePopup(0, 3); assert.equal(first.levels.length, 2); assert.equal(first.levels[1].parentRow, 3); menu.closePopupLevel(1); assert.equal(first.levels.length, 1); assert.equal(menu.popup, first);
    menu.activatePopup(0, 3); menu.activatePopup(1, 0); assert.deepEqual(log, ['menu', 'menu', 'menu', 'deep']); assert.equal(menu.popup, null);
    popup(menu, log); menu.closePopupLevel(0); assert.equal(menu.popup, null); menu.closePopupLevel(0); menu.activatePopup(0, 0); assert.equal(log.length, 4);
});

test('도움말 본문의 글자와 링크 자리를 그림과 같게 준다', () => {
    const log = [];
    const help = new HelpWindow({ resources, helpText: fs.readFileSync(path.join(DATA_ROOT, manifest.files.find((entry) => /help/iu.test(entry.path)).path), 'latin1'), screen: { width: 1024, height: 768 }, onClose: () => log.push('close'), onSound: (kind) => log.push(kind) });
    help.open('F1Help'); const { body } = help, lines = textLines(body, decode), rects = body.tagBounds(); assert.ok(lines.length > 5); assert.ok(rects.size > 3);
    // 링크마다 스크롤해 보이고 그 위치가 마우스 적중과 같은지 확인한다.
    for (const [tag, rect] of rects) {
        body.showRange(rect.top, rect.bottom); assert.ok(rect.top >= body.scroll && rect.bottom <= body.scroll + body.baseHeight, `${tag} 보임`); assert.equal(body.showRange(rect.top, rect.bottom), false, '이미 보이면 움직이지 않는다');
        const area = body.bounds(), hit = body.hitTest(area.left + Math.trunc(rect.left + 3), area.top + Math.trunc((rect.top + rect.bottom) / 2 - body.scroll)); assert.equal(hit?.tag, tag, '그 자리를 마우스로 눌러도 같은 링크다');
    }
    const tags = new Set(lines.flat().map((run) => run.tag).filter(Boolean)); assert.deepEqual([...tags].sort((a, b) => a - b), [...rects.keys()].sort((a, b) => a - b));
    help.followLink([...rects.keys()][0]); assert.equal(help.history.length, 2); help.press('back'); assert.equal(help.topic, 'F1Help'); help.press('ok'); assert.equal(help.closed, true); help.press('ok'); help.followLink(1); assert.deepEqual(log, ['button', 'button', 'close']);
});

test('여섯 언어의 읽기 문구가 모두 있고 문서 언어 값이 맞다', () => {
    const keys = Object.keys(accessibleTexts('english')).sort(), codes = { english: 'en', korean: 'ko', japanese: 'ja', german: 'de', french: 'fr', spanish: 'es' };
    // 여섯 언어의 문구 키와 언어 코드를 확인한다.
    for (const [language, code] of Object.entries(codes)) {
        const texts = accessibleTexts(language); assert.equal(languageCode(language), code); assert.deepEqual(Object.keys(texts).sort(), keys); assert.ok(Object.values(texts).every((text) => text.trim()));
        if (language !== 'english') assert.ok(keys.every((key) => texts[key] !== accessibleTexts('english')[key]), language);
    }
    assert.equal(languageCode('unknown'), 'en'); assert.equal(accessibleTexts('unknown'), accessibleTexts('english'));
});

test('장치가 빠지면 만들지 않고, 접근성 층은 웹 진입 모듈만 켠다', () => {
    assert.throws(() => new AccessibleMenu({ root: {}, canvas: {} }), /view/u);
    assert.match(fs.readFileSync(path.join(WEBPJ_ROOT, 'www', 'bootstrap.js'), 'utf8'), /accessibility: true/u);
    const files = fs.readdirSync(path.join(WEBPJ_ROOT, '..', 'elecpj', 'src'), { recursive: true }).filter((name) => /\.js$/u.test(name)); assert.ok(files.length > 10);
    // elecpj 소스에 접근성 층을 켜는 설정이 없는지 확인한다.
    for (const name of files) assert.doesNotMatch(fs.readFileSync(path.join(WEBPJ_ROOT, '..', 'elecpj', 'src', name), 'utf8'), /accessibility: true/u, name);
});
