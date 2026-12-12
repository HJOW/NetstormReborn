// 시작 창은 저장된 콘텐츠 크기를 복원하고 전체화면과 오류 처리를 보존한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

// CommonJS 메인 프로세스 함수를 렌더러 권한 없이 검증한다.
const require = createRequire(import.meta.url), { showWithContentSize } = require('../main/startup-display.js');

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
