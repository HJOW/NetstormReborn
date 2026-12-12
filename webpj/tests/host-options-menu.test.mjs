// 호스트가 제공한 선택 행만 메인 Options에 추가하며 기본 웹 메뉴는 유지한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { buildOptionsItems } from '../www/ui/option-menus.js';
import { Netstorm } from '../www/netstorm.js';

// 다른 공통 설정은 고정 대역으로 제공한다.
const settings = { get: () => 0 };

test('호스트 선택은 체크·잠금·Tell 대상과 함께 제공할 때만 나타난다', () => {
    const regular = buildOptionsItems(settings), choices = [{ label: '호스트 선택', checked: true, enabled: false, target: 'Host.Option(0)' }];
    assert.equal(regular.some(item => item.label === '호스트 선택'), false);
    const rows = buildOptionsItems(settings, { hostOptions: choices }), item = rows.find(row => row.label === '호스트 선택');
    assert.deepEqual(item, { kind: 'check', label: '호스트 선택', checked: true, command: { name: 'Tell', argument: 'Host.Option(0)' }, enabled: false });
    assert.deepEqual(buildOptionsItems(settings), regular);
});

test('호스트 명령만 소비하고 다른 Tell과 기존 초기화 가드는 유지한다', () => {
    const calls = [], app = new Netstorm({ platform: { extensions: { 'presentation.optionTell': (owner, target) => { calls.push([owner, target]); return target === 'Host.Option(1)'; } } } });
    app._resetAllArmed = true; assert.equal(app._openTell('Host.Option(1)'), true); assert.equal(app._resetAllArmed, false); assert.deepEqual(calls, [[app, 'Host.Option(1)']]);
    assert.equal(app._openTell('unrecognized'), false); assert.equal(new Netstorm()._openTell('Host.Option(1)'), false);
});
