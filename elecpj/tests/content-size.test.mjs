// 창 장치 배율 반올림을 제한적으로 보정하고 실패 시 호출자에게 전달한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

// 실제 메인 프로세스의 순수 창 크기 경계를 대역으로 확인한다.
const { setExactContentSize } = createRequire(import.meta.url)('../main/content-size.js');

test('한 픽셀 반올림을 실측한 뒤 원하는 크기로 보정한다', () => {
    const calls = []; let size;
    const window = { setContentSize: (width, height) => { calls.push([width, height]); size = [width, height + 1]; }, getContentSize: () => size };
    setExactContentSize(window, 1920, 1080);
    assert.deepEqual(calls, [[1920, 1080], [1920, 1079]]); assert.deepEqual(size, [1920, 1080]);
});

test('큰 오차나 보정할 수 없는 크기는 제한된 횟수 뒤 실패한다', () => {
    let calls = 0; const window = { setContentSize: () => { calls++; }, getContentSize: () => [1900, 1080] };
    assert.throws(() => setExactContentSize(window, 1920, 1080), /콘텐츠 크기/u); assert.equal(calls, 1);
    calls = 0; window.getContentSize = () => [1920, 1081];
    assert.throws(() => setExactContentSize(window, 1920, 1080), /콘텐츠 크기/u); assert.equal(calls, 3);
});
