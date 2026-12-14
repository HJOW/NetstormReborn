// 실제 E2303 기록의 화면 동작이 원래 입력 사건과 폴링 위치로 전달되는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { InputCode, InputQueue } from '../../webpj/www/core/input-queue.js';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { replayCppLanScreenInput } from '../tools/cpp-lan-screen-input.mjs';
import { fileURLToPath } from 'node:url';

// 독립 입력 큐와 포인터만 보유한 재생 대상이다.
function scene() { return { _input: { pointer: { x: 0, y: 0, inside: false, buttons: 0 } }, _clientInputQueue: new InputQueue() }; }

test('실제 우클릭과 포인터는 각각 큐 두 사건과 사건 없는 폴링 위치를 유지한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2303/', import.meta.url)));
    const actions = input.clients[1].actions, app = scene();
    const right = actions.find(action => action.operation === 'right'), pointer = actions.find(action => action.operation === 'pointer');
    assert.equal(replayCppLanScreenInput(app, right), true);
    assert.deepEqual(app._clientInputQueue.pop(false), { code: InputCode.rightButton, x: 520, y: 383 });
    assert.deepEqual(app._clientInputQueue.pop(false), { code: (InputCode.rightButton | InputCode.release) >>> 0, x: 520, y: 383 });
    assert.equal(replayCppLanScreenInput(app, pointer), true);
    assert.deepEqual(app._input.pointer, { x: 600, y: 420, inside: true, buttons: 0 });
    assert.equal(app._clientInputQueue.empty, true);
});

test('화면 클릭과 Escape를 원래 사건으로 넣고 미지원 입력과 손상된 좌표는 구별한다', () => {
    const app = scene();
    assert.equal(replayCppLanScreenInput(app, { operation: 'click', argument: 'screen:4,5' }), true);
    assert.deepEqual(app._clientInputQueue.pop(false), { code: InputCode.leftButton, x: 4, y: 5 });
    assert.deepEqual(app._clientInputQueue.pop(false), { code: (InputCode.leftButton | InputCode.release) >>> 0, x: 4, y: 5 });
    assert.equal(replayCppLanScreenInput(app, { operation: 'esc', argument: '' }), true);
    assert.deepEqual(app._clientInputQueue.pop(false), { code: 27, x: 0, y: 0 });
    assert.equal(replayCppLanScreenInput(app, { operation: 'click', argument: 'production:82' }), false);
    assert.throws(() => replayCppLanScreenInput(app, { operation: 'pointer', argument: '1,6,7' }), /미지원/u);
    assert.throws(() => replayCppLanScreenInput(app, { operation: 'right', argument: 'screen:1024,1' }), /범위/u);
    assert.deepEqual(app._input.pointer, { x: 4, y: 5, inside: true, buttons: 0 });
    assert.equal(app._clientInputQueue.empty, true);
});
