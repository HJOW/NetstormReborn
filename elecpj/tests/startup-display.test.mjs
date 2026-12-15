// 시작 창은 저장된 콘텐츠 크기를 복원하고 전체화면과 오류 처리를 보존한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { EventEmitter } from 'node:events';

// CommonJS 메인 프로세스 함수를 렌더러 권한 없이 검증한다.
const require = createRequire(import.meta.url), { showWithContentSize, installStartupDisplay } = require('../main/startup-display.js');

test('창 표시 뒤 저장된 콘텐츠 크기를 적용한다', () => {
    const calls = [], window = { show: () => calls.push('show'), isFullScreen: () => false, setContentSize: (width, height) => calls.push([width, height]), getContentSize: () => calls.at(-1) };
    showWithContentSize(window, { width: 1920, height: 1080 }, () => assert.fail('예상하지 못한 오류'));
    assert.deepEqual(calls, ['show', [1920, 1080]]);
});

test('전체화면은 크기를 바꾸지 않고 창 크기 오류는 보고한다', () => {
    const errors = [], window = { show: () => {}, isFullScreen: () => true, setContentSize: () => assert.fail('전체화면 크기 변경') };
    showWithContentSize(window, { width: 640, height: 480 }, error => errors.push(error));
    window.isFullScreen = () => false; window.setContentSize = () => { throw new Error('크기 오류'); };
    showWithContentSize(window, { width: 640, height: 480 }, error => errors.push(error.message));
    assert.deepEqual(errors, ['크기 오류']);
});

// 실제 Electron의 창·문서 사건 순서를 독립적으로 보내는 검사 창이다.
function startupWindow() {
    const window = new EventEmitter(), calls = [];
    window.webContents = new EventEmitter(); window.isDestroyed = () => false;
    window.show = () => calls.push('show'); window.isFullScreen = () => false;
    window.setContentSize = (width, height) => calls.push([width, height]); window.getContentSize = () => calls.at(-1);
    return { window, calls };
}

test('Linux는 첫 그리기가 없어도 문서 적재 후 표시하고 늦은 사건·재적재는 다시 표시하지 않는다', () => {
    const { window, calls } = startupWindow();
    installStartupDisplay(window, { width: 1024, height: 768 }, assert.fail, 'linux');
    window.webContents.emit('did-finish-load'); window.emit('ready-to-show'); window.webContents.emit('did-finish-load');
    assert.deepEqual(calls, ['show', [1024, 768]]);
});

test('Linux의 첫 그리기가 먼저 오면 원래 표시를 유지하고 닫힌 창은 표시하지 않는다', () => {
    const { window, calls } = startupWindow();
    installStartupDisplay(window, { width: 640, height: 480 }, assert.fail, 'linux');
    window.emit('ready-to-show'); window.webContents.emit('did-finish-load');
    assert.deepEqual(calls, ['show', [640, 480]]);
    const closed = startupWindow(); closed.window.isDestroyed = () => true;
    installStartupDisplay(closed.window, { width: 640, height: 480 }, assert.fail, 'linux');
    closed.window.webContents.emit('did-finish-load'); closed.window.emit('ready-to-show');
    assert.deepEqual(closed.calls, []);
});

test('Windows의 문서 적재는 기존 첫 그리기 표시 순서를 바꾸지 않는다', () => {
    const { window, calls } = startupWindow();
    installStartupDisplay(window, { width: 640, height: 480 }, assert.fail, 'win32');
    window.webContents.emit('did-finish-load'); assert.deepEqual(calls, []);
    window.emit('ready-to-show'); assert.deepEqual(calls, ['show', [640, 480]]);
});
