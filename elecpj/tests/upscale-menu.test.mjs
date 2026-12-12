// Electron 확대 메뉴의 현지화·지원 잠금·명령과 저장 오류를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createUpscaleMenuExtensions } from '../src/platform/upscale-menu.js';

test('지원 선택은 현재 저장 상태와 반대 Tell을 제공하고 여섯 언어를 표시한다', () => {
    const output = { state: 'supported', requested: false, probe: () => true }, app = { _presenter: { output }, _gameData: { language: 'english' } };
    const extensions = createUpscaleMenuExtensions(), labels = new Set();
    // 게임이 지원하는 모든 언어에서 실제 메뉴 한 행을 확인한다.
    for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) {
        app._gameData.language = language; const rows = extensions['presentation.options'](app); assert.equal(rows.length, 1); labels.add(rows[0].label);
        assert.equal(rows[0].checked, false); assert.equal(rows[0].enabled, true); assert.equal(rows[0].target, 'Patch1101.ElectronUpscale(1)');
    }
    assert.equal(labels.size, 6); output.requested = true; assert.equal(extensions['presentation.options'](app)[0].target, 'Patch1101.ElectronUpscale(0)');
    app._presenter = null; assert.deepEqual(extensions['presentation.options'](app), []);
});

test('미지원 켜기는 잠그고 저장된 선택은 해제할 수 있으며 오류를 안내한다', () => {
    const calls = [], alerts = [], reports = [], output = { state: 'unsupported', requested: false, probe: () => false, setSelected: value => { calls.push(value); if (!value) throw new Error('디스크'); return false; } };
    const app = { _presenter: { output }, _gameData: { language: 'korean' }, _view: () => ({ alert: message => alerts.push(message) }) }, extensions = createUpscaleMenuExtensions({ report: (...args) => reports.push(args) });
    let row = extensions['presentation.options'](app)[0]; assert.equal(row.enabled, false); assert.equal(row.checked, false);
    assert.equal(extensions['presentation.optionTell'](app, 'Patch1101.ElectronUpscale(1)'), true); assert.deepEqual(calls, [true]);
    output.requested = true; row = extensions['presentation.options'](app)[0]; assert.equal(row.enabled, true); assert.equal(row.checked, true); assert.equal(row.target, 'Patch1101.ElectronUpscale(0)');
    assert.equal(extensions['presentation.optionTell'](app, row.target), true); assert.deepEqual(calls, [true, false]); assert.equal(reports.length, 1); assert.match(alerts[0], /저장하지 못했습니다/u);
    assert.equal(extensions['presentation.optionTell'](app, 'Patch1101.ElectronUpscale(2)'), false); output.state = 'disposed'; assert.deepEqual(extensions['presentation.options'](app), []);
});

test('큰 해상도에서는 확대 선택을 표시하되 메뉴와 직접 Tell 모두 끄기를 막는다', () => {
    const calls = [], output = { state: 'supported', requested: true, probe: () => true, setSelected: value => calls.push(value) }, app = { _presenter: { output } };
    const extensions = createUpscaleMenuExtensions({ isForced: () => true }), row = extensions['presentation.options'](app)[0];
    assert.equal(row.checked, true); assert.equal(row.enabled, false); assert.equal(extensions['presentation.optionTell'](app, row.target), true); assert.deepEqual(calls, []);
});
