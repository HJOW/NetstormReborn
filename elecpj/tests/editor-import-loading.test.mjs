// 화면 출력/IPC 순서와 입력 수명은 가상 표시 기회로 검사하며 게임 프레임을 직접 진행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { runEditorImport, runWithMenuLoading } from '../src/platform/editor-import-loading.js';

// 실제 DOM 객체 대신 요청/반납/표시 순서를 관찰하는 최소 표시 장치다.
function scene() {
    const trace = [], listeners = new Map(), view = {
        addEventListener: (name, handler, options) => { assert.equal(options.capture, true); listeners.set(name, handler); },
        removeEventListener: (name, handler, capture) => { assert.equal(capture, true); assert.equal(listeners.get(name), handler); listeners.delete(name); },
        requestAnimationFrame: (callback) => queueMicrotask(() => { trace.push('paint'); callback(1); }),
    };
    const app = { _view: () => view, _resources: { translate: (text) => text }, _frameSeconds: 7,
        showMenuLoading: (message) => trace.push(message), _render: (now) => { assert.equal(now, 7000); trace.push('render'); }, closeMenuLoading: () => trace.push('close') };
    return { app, trace, listeners };
}

//0%를 먼저 출력하고 실제4개/잔여/마지막 분류 사이에 각각 두 표시 기회를 보장한다.
test('이관 표시:0%·4파일·잔여·분류·닫기 순서와 입력 차단', async () => {
    const { app, trace, listeners } = scene(); let steps = 0;
    const host = { editorCatalog: {
        startImport: async (request) => { assert.equal(request.userName, '사제'); listeners.get('keydown')({ preventDefault: () => trace.push('prevent'), stopImmediatePropagation: () => trace.push('stop') }); trace.push('start'); return { done: false, completed: 4, total: 5 }; },
        stepImport: async () => { trace.push('next'); return ++steps === 1 ? { done: false, completed: 5, total: 5 } : { done: true, total: 9 }; },
        cancelImport: () => { throw new Error('성공 때 취소하면 안 됨'); },
    } };
    assert.equal(await runEditorImport(app, host, { userName: '사제' }), 9);
    assert.deepEqual(trace, ['Loading\nPlease Wait (0%)', 'render', 'paint', 'paint', 'prevent', 'stop', 'start', 'Loading\nPlease Wait (80%)', 'render', 'paint', 'paint', 'next', 'Loading\nPlease Wait (100%)', 'render', 'paint', 'paint', 'next', 'close']);
    assert.equal(listeners.size, 0);
});

// 초기 표시/복사/진행 응답 오류도 원래 원인을 보존하고 자기 창/입력 구독을 반납한다.
test('이관 표시: 복사 오류·잘못된 진행 범위·표시 오류의 공통 정리', async () => {
    // 세 종류 실패는 각각 독립 입력/화면 수명으로 실행한다.
    for (const failure of ['copy', 'range', 'draw']) {
        const { app, trace, listeners } = scene(), original = new Error(failure);
        if (failure === 'draw') app._render = () => { throw original; };
        const host = { editorCatalog: { startImport: async () => { if (failure === 'copy') throw original; return { done: false, completed: 1, total: 0 }; }, cancelImport: async () => trace.push('cancel') } };
        await assert.rejects(runEditorImport(app, host, {}), failure === 'range' ? /진행 응답 범위/u : (error) => error === original);
        assert.deepEqual(trace.slice(-2), ['cancel', 'close']); assert.equal(listeners.size, 0);
    }
});

// 진행률 없는 목록 읽기는 안내를 화면에 낸 뒤 시작하고, 읽는 동안과 다음 표시까지 입력을 막는다. (2026-12-20 E2809)
test('목록 다시 읽기: 안내 출력 → 닫기 → 열기 → 표시 뒤 입력 해제, 실패도 정리', async () => {
    const { app, trace, listeners } = scene();
    assert.equal(await runWithMenuLoading(app, () => { assert.ok(listeners.has('pointerdown')); trace.push('open'); return true; }), true);
    assert.deepEqual(trace, ['Loading\nPlease Wait', 'render', 'paint', 'paint', 'close', 'open', 'paint', 'paint', 'close']);
    assert.equal(listeners.size, 0);
    const failed = scene(), original = new Error('list');
    await assert.rejects(runWithMenuLoading(failed.app, () => { throw original; }), (error) => error === original);
    assert.equal(failed.trace.at(-1), 'close'); assert.equal(failed.listeners.size, 0);
});
