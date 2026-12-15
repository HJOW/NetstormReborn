// PlayerInfo 버튼의 호출 순서·현재 값 재조회·32비트 좌표를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {drawNativePlayerButton} from '../src/editor/native-player-button-draw.js';

// 호출별 인자와 원문처럼 배경 출력 중 바뀌는 노드를 관찰한다.
test('버튼은 활성값을 먼저 잡고 색·항목은 실제 출력 시점에 읽는다', () => {
    const calls = [], node = {value: 1, pressed: 0, untouchedC0: 3, entry: 0};
    const hooks = {
        bounds: token => (calls.push(['bounds', token]), {left: 11, top: 9, right: 2, bottom: 0}),
        node: token => (calls.push(['node', token]), node),
        read: address => (calls.push(['read', address]), {0x5ca924: 4, 0x5ca920: 5, 0x5411c8: 6}[address]),
        background: (...args) => { calls.push(['background', ...args]); node.value = 0; node.untouchedC0 = 8; node.entry = 1; },
        fill: (...args) => calls.push(['fill', ...args]),
        type: value => (calls.push(['type', value]), 12),
        firstL: value => (calls.push(['firstL', value]), -2),
        shape: (...args) => calls.push(['shape', ...args]),
    };
    drawNativePlayerButton(42, hooks);
    assert.deepEqual(calls, [
        ['bounds', 42], ['node', 42], ['read', 0x5ca924], ['read', 0x5ca920],
        ['background', {left: 11, top: 9, right: 2, bottom: 0}, 0x03e40000, 5, 4],
        ['fill', {left: 13, top: 11, right: 0, bottom: -2}, 8], ['read', 0x5411c8],
        ['type', 6], ['firstL', 12], ['shape', 12, 5, {x: 7, y: 5}],
    ]);
});

// 비활성 버튼도 TYPE 조회까지 수행하지만 표식 장치는 요구하지 않는다.
test('비활성 버튼은 표식 없이 배경과 내부만 출력한다', () => {
    const calls = [];
    drawNativePlayerButton(1, {bounds: () => ({left: 0, top: 0, right: 10, bottom: 10}), node: () => ({value: 0, pressed: 0, untouchedC0: 2, entry: 0}),
        read: () => 0, background: () => calls.push('background'), fill: () => calls.push('fill'), type: () => 7, firstL: () => (calls.push('firstL'), 0)});
    assert.deepEqual(calls, ['background', 'fill', 'firstL']);
});

// 눌린 상태와 음수 첫 프레임, signed 좌표의 DWORD 감김을 검사한다.
test('눌린 버튼은 좌표와 그림 번호의 32비트 감김을 보존한다', () => {
    let result;
    drawNativePlayerButton(1, {bounds: () => ({left: 0x7fffffff, top: 0, right: 0x7fffffff, bottom: 8}),
        node: () => ({value: 0, pressed: 1, untouchedC0: 0, entry: 0}), read: () => 0,
        background: () => {}, fill: () => {}, type: () => 3, firstL: () => -7, shape: (...args) => { result = args; }});
    assert.deepEqual(result, [3, 0xffffffff, {x: 0x7fffffff, y: 4}]);
});

// 독립 빌드한 cpppj 본문의 동일 입력·효과 순서를 전체 문자열로 대조한다.
test('C++ 버튼 출력 관측과 세 입력의 효과가 일치한다', () => {
    const lines = [];
    for (let scenario = 0; scenario < 3; scenario += 1) { // 비활성·콜백 갱신·정수 경계다.
        const node = {value: Number(scenario === 1), pressed: Number(scenario === 2), untouchedC0: 3, entry: 0};
        const bounds = scenario === 1 ? {left: 11, top: 9, right: 2, bottom: 0} : scenario === 2 ? {left: 0x7fffffff, top: 0, right: 0x7fffffff, bottom: 8} : {left: 0, top: 0, right: 10, bottom: 10};
        const record = (...values) => lines.push([scenario, ...values].join(' '));
        drawNativePlayerButton(42, {
            bounds: () => (record('bounds'), bounds), node: () => (record('node'), node),
            read: address => (record('read', address), address === 0x5ca924 ? 4 : address === 0x5ca920 ? 5 : 6),
            background: (rect, flags, type, frame) => {
                record('background', rect.left, rect.top, rect.right, rect.bottom, flags, type, frame);
                if (scenario === 1) { node.value = 0; node.untouchedC0 = 8; node.entry = 1; }
            },
            fill: (rect, color) => record('fill', rect.left, rect.top, rect.right, rect.bottom, color),
            type: value => (record('type', value), 12), firstL: value => (record('firstL', value), scenario === 2 ? -7 : -2),
            shape: (type, frame, point) => record('shape', type, frame, point.x, point.y),
        });
    }
    const expected = readFileSync(new URL('./fixtures/cpp-player-button-draw-e2440.txt', import.meta.url), 'utf8').replaceAll('\r\n', '\n');
    assert.equal(lines.join('\n') + '\n', expected);
});
