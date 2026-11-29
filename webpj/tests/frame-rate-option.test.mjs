// 출력 모드와 실제 메뉴/저장/직접 명령 경계에서 웹의 향상 잠금과 원본 표시 주기를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { FRAME_QUALITY_CHOICES, ORIGINAL_FRAME_RATE, frameDue, frameQualityChoices, normalizeFrameQuality, parseFrameQualityTarget } from '../www/core/frame-rate-option.js';
import { buildOptionsItems } from '../www/ui/option-menus.js';
import { Settings, SETTINGS_STORAGE_KEY } from '../www/platform/settings.js';
import { parseSettingsTransfer, serializeSettingsTransfer } from '../www/platform/settings-transfer.js';
import { Progress } from '../www/platform/progress.js';
import { Netstorm } from '../www/netstorm.js';

// 실제 저장 형식의 이행과 원문 삭제를 관찰할 메모리 저장소다.
function storageWith(values) {
    const map = new Map([[SETTINGS_STORAGE_KEY, JSON.stringify({ version: 1, values })], ['other', 'keep']]); // 이행 전 저장 원문과 무관한 키다.
    return { map, getItem: (key) => map.get(key) ?? null, setItem: (key, text) => map.set(key, text) };
}

test('웹 출력 모드: 기본만 유효하고 향상/옛 FPS/무효 입력은 모두 기본이다', () => {
    assert.deepEqual([...FRAME_QUALITY_CHOICES], [0, 1]); assert.equal(ORIGINAL_FRAME_RATE, 75);
    for (const value of [0, 1, 60, 75, 120, -1, NaN, '1', undefined, null]) assert.equal(normalizeFrameQuality(value), 0); // 웹에서 임의 저장값으로 향상을 켤 수 없다.
    assert.equal(parseFrameQualityTarget('Patch1101.SetFrameQuality(0)'), 0);
    assert.equal(parseFrameQualityTarget('PATCH1101.SETFRAMEQUALITY(1)'), 1);
    for (const value of ['Patch1101.SetFrameRate(120)', 'Patch1101.SetFrameQuality(01)', 'Patch1101.SetFrameQuality(+1)', 'Patch1101.SetFrameQuality(1 )', 'Patch1101.SetFrameQuality(2)', '']) assert.equal(parseFrameQualityTarget(value), null); // 모드가 아닌 숫자와 느슨한 명령 문법을 거부한다.
});

test('기본 출력 일정: 임의 FPS 인자를 받아도 원본 내부75 기준을 유지한다', () => {
    assert.equal(frameDue(0, null), true); assert.equal(frameDue(11.8, 0), false); assert.equal(frameDue(11.9, 0), true); assert.equal(frameDue(16.7, 0), true);
    for (const oldRate of [1, 60, 75, 120, 1000]) { // 옛 호출자의 세 번째 인자가 표시 속도를 바꾸지 않는다.
        let last = 0, handled = 0; //144Hz 모니터의 실제 표시 기회와 처리한 원본 루프 수다.
        for (let step = 1; step <= 144; step += 1) { const now = step * 1000 / 144; if (frameDue(now, last, oldRate)) { handled += 1; last = now; } } // 동일한 표시 기회 열을 재생한다.
        assert.equal(handled, 72);
    }
});

test('저장 이행: 숫자 FPS와 잠긴 향상을 버리고 나머지 사용자 설정을 보존한다', () => {
    for (const maxFPS of [60, 75, 120, 1000]) { // 예전 제품의 수동 상한과 향상 저장본을 함께 복구한다.
        const storage = storageWith({ maxFPS, frameQuality: 1, soundVolume: 2, language: 2 }), settings = new Settings({ storage }); // 실제 제품 설정 소유자다.
        assert.equal(settings.get('frameQuality'), 0); assert.equal(settings.get('maxFPS'), undefined); assert.equal(settings.set('maxFPS', 120), false); assert.equal(settings.set('frameQuality', 1), false);
        const saved = JSON.parse(storage.getItem(SETTINGS_STORAGE_KEY)).values; // 이행 결과가 메모리에만 머물지 않는지 확인한다.
        assert.equal(saved.frameQuality, 0); assert.equal(Object.hasOwn(saved, 'maxFPS'), false); assert.equal(saved.soundVolume, 2); assert.equal(saved.language, 2); assert.equal(storage.map.get('other'), 'keep');
        assert.equal(new Settings({ storage }).get('frameQuality'), 0);
    }
});

test('설정 백업: 예전 maxFPS와 다른 플랫폼의 향상을 기본으로 이행하며 진행을 보존한다', () => {
    const raw = JSON.parse(serializeSettingsTransfer(new Settings(), new Progress())); // 현재 유효 백업에 과거/다른 플랫폼 값만 더한다.
    raw.settings.maxFPS = 120; raw.settings.frameQuality = 1; raw.progress.DoneTheWarBegins = '1';
    const loaded = parseSettingsTransfer(JSON.stringify(raw)); // 저장 전에 실제 제품 검증기를 거친 결과다.
    assert.equal(loaded.settings.frameQuality, 0); assert.equal(Object.hasOwn(loaded.settings, 'maxFPS'), false); assert.equal(loaded.progress.DoneTheWarBegins, '1');
});

test('직접 Tell: 옛 FPS와 향상 명령으로 출력/저장 잠금을 우회하지 못한다', () => {
    const app = Object.create(Netstorm.prototype), settings = new Settings(); // 파일/대화창 생성에 도달하면 실패하도록 필요한 실제 설정 경계만 둔다.
    Object.assign(app, { _settings: settings, _mainMenu: {}, _gameData: {}, _resources: {} });
    for (const target of ['Patch1101.SetFrameRate(120)', 'PATCH1101.SETFRAMERATE(60)', 'Patch1101.SetFrameQuality(1)', 'Patch1101.SetFrameQuality(0)']) assert.equal(app._openTell(target), true); // 실제 앱의 명령 분배를 실행한다.
    assert.equal(settings.get('frameQuality'), 0); assert.equal(settings.get('maxFPS'), undefined);
});

test('메인 Options: 기본 체크·향상 비활성 두 행만 있고 원본 비교 메뉴에는 추가하지 않는다', () => {
    const settings = new Settings(), items = buildOptionsItems(settings), output = items.find((item) => item.label === 'Frame Output'); // 실제 메뉴 정의다.
    assert.deepEqual(output.items.map((item) => [item.label, item.checked, item.enabled, item.command.argument]), [['Basic', true, true, 'Patch1101.SetFrameQuality(0)'], ['Enhanced (Locked)', false, false, 'Patch1101.SetFrameQuality(1)']]);
    assert.deepEqual(frameQualityChoices().map((choice) => choice.number), [0, 1]);
    assert.equal(items.some((item) => item.label === 'Frame Rate'), false);
    assert.equal(buildOptionsItems(settings, { includeAll: true }).some((item) => item.label === 'Frame Output'), false);
});