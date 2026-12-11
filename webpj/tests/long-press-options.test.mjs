// 실제 메인 Options·Tell·공개 번역표와 ESC 제외 조건을 공통 길게 누르기 계약에 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { DATA_ROOT } from './helpers.mjs';
import { Settings, LONG_PRESS_MS_CHOICES, parseLongPressTarget } from '../www/platform/settings.js';
import { buildOptionsItems, buildPopupItems } from '../www/ui/option-menus.js';
import { RawGameMenus } from '../www/ui/raw-game-menus.js';
import { gameMenuCommandValue } from '../www/core/game-menu-commands.js';
import { XlatTable } from '../www/assets/xlat.js';
import { Netstorm } from '../www/netstorm.js';

// 메인 메뉴 정의를 만드는 조회만으로 저장하지 않으며 위치·명령·현재 체크를 확인한다.
test('길게 누르기 Options: 시작은 저장하지 않고 Tell Tips 뒤의 두 행과 현재 체크를 만든다', () => {
    let writes = 0; // 메뉴 조회의 저장 부작용을 검출한다.
    const settings = new Settings({ storage: { getItem: () => null, setItem: () => { writes++; } } }), items = buildOptionsItems(settings); // 실제 메인 메뉴 정의다.
    const start = items.findIndex(item => item.label === 'Tell Tips at Startup'); // 계약상 삽입 위치다.
    assert.deepEqual(items.slice(start + 1, start + 3).map(item => item.label), ['Long Press Right Click', 'Long Press Time']);
    assert.deepEqual(items[start + 1], { kind: 'check', label: 'Long Press Right Click', checked: true, command: { name: 'Tell', argument: 'Patch1101.SetLongPress(0)' } });
    assert.deepEqual(items[start + 2].items.map(item => [item.label, item.checked, item.command.argument]), [
        ['1.0 sec', false, 'Patch1101.SetLongPressMs(1000)'], ['1.5 sec', true, 'Patch1101.SetLongPressMs(1500)'], ['2.0 sec', false, 'Patch1101.SetLongPressMs(2000)'], ['2.5 sec', false, 'Patch1101.SetLongPressMs(2500)'], ['3.0 sec', false, 'Patch1101.SetLongPressMs(3000)'],
    ]);
    assert.equal(writes, 0);
});

// 제품 Tell 처리기로 선택값을 적용하고 엄격한 문법과 다음 토글 명령을 확인한다.
test('길게 누르기 Tell: 선택값만 저장하며 대소문자 이외의 느슨한 문법을 거부한다', () => {
    const settings = new Settings(), app = new Netstorm(); // 제품 Tell 분배와 설정을 함께 검사한다.
    Object.assign(app, { _settings: settings, _mainMenu: {}, _gameData: {}, _resources: {} });
    assert.equal(app._openTell('PATCH1101.SETLONGPRESS(0)'), true);
    assert.equal(settings.get('longPressRightClick'), 0);
    assert.equal(buildOptionsItems(settings).find(item => item.label === 'Long Press Right Click').command.argument, 'Patch1101.SetLongPress(1)');
    for (const milliseconds of LONG_PRESS_MS_CHOICES) { // 선택한 시간만 현재 체크와 저장값에 반영한다.
        assert.equal(app._openTell(`Patch1101.SetLongPressMs(${milliseconds})`), true);
        assert.equal(settings.get('longPressRightClickMs'), milliseconds);
        assert.equal(buildOptionsItems(settings).find(item => item.label === 'Long Press Time').items.filter(item => item.checked).length, 1);
    }
    for (const target of ['Patch1101.SetLongPress(2)', 'Patch1101.SetLongPress(00)', 'Patch1101.SetLongPress(+0)', 'Patch1101.SetLongPress(0 )', 'Patch1101.SetLongPress(0)\n', ' Patch1101.SetLongPress(0)', 'Patch1101.SetLongPressMs(0)', 'Patch1101.SetLongPressMs(01000)', 'Patch1101.SetLongPressMs(1250)', 'Patch1101.SetLongPressMs(1000x)', 'Patch1101.SetLongPressMs(1000)tail']) assert.equal(parseLongPressTarget(target), null, target); // 원문 전체가 정확히 일치해야 한다.
});

// 원본 비교용 정의와 실제 ESC 작성기의 결과에 새 설정이 섞이지 않는지 확인한다.
test('길게 누르기 Options: 원본 비교 메뉴와 게임 중 Options에는 노출하지 않는다', () => {
    assert.equal(JSON.stringify(buildOptionsItems(new Settings(), { includeAll: true })).includes('Long Press'), false);
    const labels = []; // 실제 ESC 작성기가 만든 라벨을 수집한다.
    new RawGameMenus({ global: address => gameMenuCommandValue(address) ?? 0, translate: key => key, config: () => 0,
        vertical: () => {}, separator: () => {}, take: () => 1, item: label => labels.push(label), checked: (_checked, label) => labels.push(label), submenu: label => labels.push(label) }).options();
    assert.equal(labels.some(label => label.includes('Long Press')), false);
});

// 실제 배포 번역표를 메뉴 생성기에 전달하여 여섯 언어의 일곱 라벨을 확인한다.
test('길게 누르기 Options: 여섯 언어의 두 제목과 다섯 시간 라벨은 공개 번역표로 표시한다', () => {
    const expected = { english: ['Long Press Right Click', 'Long Press Time', '1.0 sec', '3.0 sec'], korean: ['길게 눌러 오른쪽 클릭', '길게 누르기 시간', '1.0초', '3.0초'], japanese: ['長押しで右クリック', '長押し時間', '1.0秒', '3.0秒'], german: ['Langer Druck = Rechtsklick', 'Dauer des langen Drucks', '1.0 Sek.', '3.0 Sek.'], french: ['Appui long = clic droit', "Durée de l'appui long", '1.0 s', '3.0 s'], spanish: ['Pulsación larga = clic derecho', 'Duración de la pulsación larga', '1.0 s', '3.0 s'] }; // 공통 계약의 표시 문자열이다.
    for (const [language, texts] of Object.entries(expected)) { // 영어는 원문, 나머지는 실제 배포 파일을 읽는다.
        const table = language === 'english' ? null : new XlatTable(fs.readFileSync(path.join(DATA_ROOT, `d/xlat.${language}`), 'utf8')); // 해당 언어의 제품 파서다.
        for (const key of ['Long Press Right Click', 'Long Press Time', '1.0 sec', '1.5 sec', '2.0 sec', '2.5 sec', '3.0 sec']) { // 번역된 언어에는 일곱 키가 모두 실제로 있어야 한다.
            if (table) { assert.equal(table.has(key), true, `${language}:${key}`); assert.notEqual(table.translate(key), key, `${language}:${key}`); }
        }
        const items = buildPopupItems('options', new Settings(), { language, translate: key => table?.translate(key) ?? key }); // 표시 직전 번역된 정의다.
        const toggle = items.find(item => item.command?.argument === 'Patch1101.SetLongPress(0)'), times = items.find(item => item.items?.some(child => child.command?.argument === 'Patch1101.SetLongPressMs(1000)')); // 명령으로 번역된 행을 찾는다.
        assert.deepEqual([toggle.label, times.label, times.items[0].label, times.items[4].label], texts, language);
        assert.equal(times.items.length, 5);
    }
});
