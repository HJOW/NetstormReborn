// 8차 안티앨리어싱 선택의 cfg·IPC·제어기·메뉴 경계를 검증한다(E2759).
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { readAntiAliasOption, writeAntiAliasOption, readUpscaleOption, encodeOptionsText } from '../src/host/options-codec.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
import { ElectronUpscaleController } from '../src/platform/upscale-controller.js';
import { createUpscaleMenuExtensions } from '../src/platform/upscale-menu.js';

// 메인 핸들러는 창을 만들지 않는 독립 함수다.
const require = createRequire(import.meta.url), { makeDisplayHandler } = require('../main/display-ipc.js');

test('cpppj antiAliasing 키는 기본 꺼짐이며 다른 설정과 주석을 보존한다', () => {
    assert.equal(readAntiAliasOption(null), false);
    // cpppj options.cfg의 실제 서명과 암호화 형식으로 입력을 만든다.
    const source = encodeOptionsText('mQdsT\r\n// keep\r\nSCREENW="1280"\r\nfsr1="1"\r\nantiAliasing="1"\r\n');
    assert.equal(readAntiAliasOption(source), true);
    const off = writeAntiAliasOption(source, false), config = new Config(new ConfigRegistry());
    config.loadBytes(off, decodeOriginalText);
    try { assert.match(config.text, /\/\/ keep/u); assert.equal(config.getRaw('SCREENW'), '1280'); } finally { config.dispose(); }
    assert.equal(readAntiAliasOption(off), false); assert.equal(readUpscaleOption(off), true);
    assert.equal(readAntiAliasOption(writeAntiAliasOption(null, true)), true);
    assert.throws(() => writeAntiAliasOption(source, 1), TypeError);
});

test('IPC와 preload는 신뢰된 불리언 AA 요청만 전달하고 큰 해상도와 무관하게 끌 수 있다', () => {
    const calls = []; let enabled = false;
    const store = { getAntiAlias: () => enabled, setAntiAlias: value => { calls.push(value); enabled = value; } };
    const handler = makeDisplayHandler({ store, current: { width: 1920, height: 1080 }, getWindow: () => assert.fail('창 접근'), isTrustedSender: event => event.trusted });
    // 신뢰되지 않거나 형식이 틀린 요청이 거부되는지 차례로 확인한다.
    for (const [trusted, request] of [[false, { op: 'writeAntiAlias', enabled: true }], [true, { op: 'writeAntiAlias', enabled: 1 }], [true, { op: 'readAntiAlias', extra: 1 }]]) {
        const event = { trusted }; handler(event, request); assert.equal(event.returnValue.ok, false); assert.deepEqual(calls, []);
    }
    const event = { trusted: true };
    handler(event, { op: 'writeAntiAlias', enabled: true }); handler(event, { op: 'writeAntiAlias', enabled: false }); assert.deepEqual(event.returnValue, { ok: true, value: false });
    handler(event, { op: 'readAntiAlias' }); assert.deepEqual(event.returnValue, { ok: true, value: false }); assert.deepEqual(calls, [true, false]);
    const sent = []; let host;
    const ipcRenderer = { sendSync: (...args) => { sent.push(args); return { ok: true, value: true }; } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (_name, value) => { host = value; } } }), console });
    host.display.readAntiAlias(); host.display.writeAntiAlias(true);
    assert.deepEqual(JSON.parse(JSON.stringify(sent)), [['netstorm:display', { op: 'readAntiAlias' }], ['netstorm:display', { op: 'writeAntiAlias', enabled: true }]]);
});

test('제어기는 AA만 켜도 표시 패스를 고르고 저장 성공 뒤에만 바꾼다', () => {
    let fail = false, stored = false; const modes = [], events = [];
    const create = () => ({ render: (...args) => { modes.push(args[3] ?? 'fsr'); return {}; }, dispose: () => {} });
    const controller = new ElectronUpscaleController({}, { read: () => false, write: () => {}, readAntiAliasing: () => stored, writeAntiAliasing: value => { if (fail) throw new Error('디스크'); stored = value; }, changed: () => events.push('redraw'), create });
    const source = { width: 4, height: 4 }, context = { setTransform() {}, drawImage() {} };
    assert.equal(controller.antiAliasingRequested, false); assert.equal(controller.present(context, source, { canvasWidth: 8, canvasHeight: 8 }), false);
    fail = true; assert.throws(() => controller.setAntiAliasing(true), /디스크/u); assert.equal(controller.antiAliasingRequested, false);
    fail = false; assert.equal(controller.setAntiAliasing(true), true); assert.equal(stored, true); assert.deepEqual(events, ['redraw']);
    assert.equal(controller.present(context, source, { canvasWidth: 2, canvasHeight: 2 }), true); assert.deepEqual(modes.at(-1), { fsr: false, antiAliasing: true });
    assert.equal(controller.setSelected(true), true);
    assert.equal(controller.present(context, source, { canvasWidth: 8, canvasHeight: 8 }), true); assert.deepEqual(modes.at(-1), { fsr: true, antiAliasing: true });
    assert.equal(controller.present(context, source, { canvasWidth: 2, canvasHeight: 2 }), true); assert.deepEqual(modes.at(-1), { fsr: false, antiAliasing: true });
    assert.equal(controller.setAntiAliasing(false), true); assert.equal(controller.present(context, source, { canvasWidth: 2, canvasHeight: 2 }), false);
    assert.equal(controller.present(context, source, { canvasWidth: 8, canvasHeight: 8 }), true); assert.equal(modes.at(-1), 'fsr'); controller.release();
    assert.throws(() => controller.setAntiAliasing(true), /반납/u);
});

test('메뉴는 AA 저장 장치가 있는 표시기에만 여섯 언어 토글을 주고 직접 Tell도 같은 값을 쓴다', () => {
    const calls = [], output = { state: 'supported', requested: false, antiAliasingRequested: false, probe: () => true, setSelected: () => assert.fail('FSR 변경'), setAntiAliasing: value => calls.push(value) };
    const app = { _presenter: { output }, _gameData: { language: 'english' } }, extensions = createUpscaleMenuExtensions({ isForced: () => true }), labels = [];
    // 지원 언어마다 같은 저장 키를 바꾸는 두 번째 행을 낸다.
    for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) {
        app._gameData.language = language; const row = extensions['presentation.options'](app)[1]; labels.push(row.label);
        assert.equal(row.checked, false); assert.equal(row.enabled, true); assert.equal(row.target, 'Patch1101.ElectronAntiAlias(1)');
    }
    assert.deepEqual(labels, ['Anti-Aliasing', '안티앨리어싱', 'アンチエイリアシング', 'Anti-Aliasing', 'Anticrénelage', 'Antialiasing']);
    assert.equal(extensions['presentation.optionTell'](app, 'Patch1101.ElectronAntiAlias(1)'), true);
    output.antiAliasingRequested = true; const row = extensions['presentation.options'](app)[1];
    assert.equal(row.checked, true); assert.equal(extensions['presentation.optionTell'](app, row.target), true); assert.deepEqual(calls, [true, false]);
    // 저장 장치가 없는 옛 표시기에는 행도 직접 Tell 효과도 없다.
    const old = { _presenter: { output: { state: 'supported', requested: false, probe: () => true } } };
    assert.equal(extensions['presentation.options'](old).length, 1); assert.equal(extensions['presentation.optionTell'](old, 'Patch1101.ElectronAntiAlias(1)'), true);
});
