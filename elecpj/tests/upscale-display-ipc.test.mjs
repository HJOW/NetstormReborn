// 큰 해상도 IPC의 기본 잠금·권한 확인·창과 파일 거래를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import { createRequire } from 'node:module';

// Electron 프로세스 없이 실제 메인 핸들러를 대역 창에 연결한다.
const { makeDisplayHandler } = createRequire(import.meta.url)('../main/display-ipc.js');

test('배율 오차를 보정한 뒤에만 해상도를 저장하고 보정 실패는 창을 복구한다', () => {
    const calls = [], current = { width: 1280, height: 720 }; let actual = [], blocked = false;
    const store = { supportsDisplay: () => true, setDisplay: (...size) => calls.push(['save', ...size]) };
    const window = { isDestroyed: () => false, isMaximized: () => false, isFullScreen: () => false, getNormalBounds: () => ({ width: 1300, height: 760 }), setContentSize: (width, height) => { calls.push(['resize', width, height]); actual = blocked ? [width - 20, height] : [width, height + 1]; }, getContentSize: () => actual, setBounds: bounds => calls.push(['restore', bounds]) };
    const handler = makeDisplayHandler({ store, current, getWindow: () => window, isTrustedSender: () => true }), event = {};
    handler(event, { op: 'apply', width: 1920, height: 1080 }); assert.equal(event.returnValue.ok, true);
    assert.deepEqual(calls.slice(0, 3), [['resize', 1920, 1080], ['resize', 1920, 1079], ['save', 1920, 1080, false]]);
    calls.length = 0; blocked = true; handler(event, { op: 'apply', width: 1280, height: 720 });
    assert.equal(event.returnValue.ok, false); assert.deepEqual(current, { width: 1920, height: 1080 }); assert.equal(calls.some(call => call[0] === 'save'), false); assert.equal(calls.at(-1)[0], 'restore');
});

test('큰 해상도는 명시 권한이 있을 때만 크기와 설정을 함께 바꾸고 실패 시 창을 복구한다', () => {
    const calls = [], current = { width: 1280, height: 720 }, bounds = { x: 5, y: 6, width: 1300, height: 760 }; let fail = false, enabled = false;
    const store = { supportsDisplay: (width, height, upscale = false) => (width === 1280 && height === 720) || (upscale && [[1920, 1080], [3840, 2160]].some(([w, h]) => width === w && height === h)), setDisplay: (width, height, upscale) => { calls.push(['save', width, height, upscale]); if (fail) throw new Error('디스크'); }, setUpscale: value => { enabled = value; calls.push(['upscale', value]); } };
    const window = { isDestroyed: () => false, isMaximized: () => true, isFullScreen: () => false, getNormalBounds: () => bounds, unmaximize: () => calls.push('unmaximize'), maximize: () => calls.push('maximize'), setContentSize: (width, height) => calls.push(['resize', width, height]), getContentSize: () => calls.at(-1).slice(1), setBounds: value => calls.push(['restore', value]) };
    const options = { store, current, getWindow: () => window, isTrustedSender: event => event.trusted }, request = { op: 'applyUpscale', width: 1920, height: 1080 }, event = { trusted: true };
    makeDisplayHandler(options)(event, request); assert.equal(event.returnValue.ok, false); assert.deepEqual(calls, []);
    const handler = makeDisplayHandler({ ...options, canUpscale: () => true });
    // 미신뢰 발신자·목록 밖 크기·일반 크기를 큰 출력 연산으로 전달한 경우를 먼저 거부한다.
    for (const [trusted, value] of [[false, request], [true, { ...request, width: 2000 }], [true, { op: 'applyUpscale', width: 1280, height: 720 }], [true, { ...request, path: 'x' }]]) { const denied = { trusted }; handler(denied, value); assert.equal(denied.returnValue.ok, false); assert.deepEqual(calls, []); }
    handler(event, request); assert.deepEqual(current, { width: 1920, height: 1080 }); assert.deepEqual(calls.slice(0, 3), ['unmaximize', ['resize', 1920, 1080], ['save', 1920, 1080, true]]);
    handler(event, { op: 'writeUpscale', enabled: false }); assert.equal(event.returnValue.ok, false); assert.equal(enabled, false); // 큰 출력에서는 강제 켜짐을 끌 수 없다.
    fail = true; handler(event, { op: 'applyUpscale', width: 3840, height: 2160 }); assert.equal(event.returnValue.ok, false); assert.deepEqual(current, { width: 1920, height: 1080 }); assert.deepEqual(calls.slice(-2), [['restore', bounds], 'maximize']);
    fail = false; handler(event, { op: 'apply', width: 1280, height: 720 }); handler(event, { op: 'writeUpscale', enabled: false }); assert.deepEqual(event.returnValue, { ok: true, value: false });
});

test('preload는 큰 출력의 고정 연산과 두 숫자만 전송한다', () => {
    const calls = []; let host; const ipcRenderer = { sendSync: (...args) => { calls.push(args); return { ok: true, value: { width: 1920, height: 1080 } }; } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (_name, value) => { host = value; } } }), console });
    assert.deepEqual(JSON.parse(JSON.stringify(host.display.applyUpscale(1920, 1080))), { width: 1920, height: 1080 });
    host.display.setUpscaleModes([{ width: 1920, height: 1080 }]);
    assert.deepEqual(JSON.parse(JSON.stringify(calls)), [['netstorm:display', { op: 'applyUpscale', width: 1920, height: 1080 }], ['netstorm:display', { op: 'setUpscaleModes', modes: [{ width: 1920, height: 1080 }] }]]); assert.equal(host.display.sendSync, undefined);
});

test('문서별 승인 목록은 전체 검증 후 교체하고 문서 교체 시 폐기한다', () => {
    const calls = [], current = { width: 1280, height: 720 }, store = { supportsDisplay: (w, h, upscale = false) => upscale && [[1920, 1080], [2560, 1440]].some(([x, y]) => x === w && y === h), setDisplay: (...args) => calls.push(args) };
    let content = []; const window = { isDestroyed: () => false, isMaximized: () => false, isFullScreen: () => false, getNormalBounds: () => ({}), setContentSize(width, height) { content = [width, height]; }, getContentSize: () => content, setBounds() {} };
    const handler = makeDisplayHandler({ store, current, getWindow: () => window, isTrustedSender: event => event.trusted }), event = { trusted: true }, first = { width: 1920, height: 1080 }, second = { width: 2560, height: 1440 };
    handler(event, { op: 'setUpscaleModes', modes: [first] }); assert.deepEqual(event.returnValue, { ok: true, value: true });
    // 잘못된 목록이나 미신뢰 발신자는 기존 정상 승인 목록을 바꾸지 않는다.
    for (const [trusted, modes] of [[false, []], [true, [first, first]], [true, [{ ...second, path: 'x' }]], [true, [{ width: 1280, height: 720 }]], [true, Array(13).fill(first)]]) { const denied = { trusted }; handler(denied, { op: 'setUpscaleModes', modes }); assert.equal(denied.returnValue.ok, false); }
    handler(event, { op: 'applyUpscale', ...first }); assert.equal(event.returnValue.ok, true); assert.deepEqual(calls, [[1920, 1080, true]]);
    handler(event, { op: 'setUpscaleModes', modes: [second] }); handler(event, { op: 'applyUpscale', ...first }); assert.equal(event.returnValue.ok, false);
    handler.clearUpscaleModes(); handler(event, { op: 'applyUpscale', ...second }); assert.equal(event.returnValue.ok, false); assert.deepEqual(calls, [[1920, 1080, true]]);
});
