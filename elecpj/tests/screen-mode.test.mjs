// 전체화면의 장치/파일 실패·미리보기 복구·동시 요청과 C++ cfg 호환을 실제 창 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { EventEmitter } from 'node:events';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { modernScreenMode } from '../../webpj/www/render/screen.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';
// Node 전용 제어기만 불러온다. Electron 프로세스는 생성하지 않는다.
const { createScreenModeController } = createRequire(import.meta.url)('../main/screen-mode.js');

// OS 사건은 비동기로 발생하고 실패 지점을 개별 주입할 수 있는 창/저장 장치다.
function fixture(options = {}) {
    const window = new EventEmitter(), writes = [], notifications = [];
    let fullScreen = false, failWindow = false, failSave = false, emit = true;
    Object.assign(window, { isDestroyed: () => false, isFullScreen: () => fullScreen, setFullScreen: (value) => { if (failWindow) throw new Error('window'); if (emit) setImmediate(() => { fullScreen = value; window.emit(value ? 'enter-full-screen' : 'leave-full-screen'); }); } });
    const controller = createScreenModeController({ store: { getScreenMode: () => ({ startInFullScreen: false, workingFullScreenFlags: 235, windowScreenFlags: 138 }), setScreenMode: (flags) => { if (failSave) throw new Error('disk'); writes.push(flags); } }, getWindow: () => window, changed: (state) => notifications.push(state), ...options });
    return { window, writes, notifications, controller, failWindow: () => { failWindow = true; }, failSave: () => { failSave = true; }, noEvent: () => { emit = false; } };
}

test('전체화면 cfg는 C++ 비트와 Config 인코딩을 유지하고 언어·진행·미지 키를 보존한다', () => {
    const original = codec.encodeOptionsText('mQdsT\r\n// 유지\r\nDoneProbe="1"\r\nworkingFullScreenFlags="111"\r\nwindowScreenFlags="10"\r\ncurrentLanguage="korean"\r\nUnknown="keep"\r\n');
    assert.deepEqual(codec.readScreenModeOptions(original), { startInFullScreen: false, workingFullScreenFlags: modernScreenMode(111), windowScreenFlags: modernScreenMode(10) });
    const next = codec.writeScreenModeOptions(original, 171), config = new Config(new ConfigRegistry());
    config.loadBytes(next, decodeOriginalText); assert.equal(config.getRaw('startInFullScreen'), '1'); assert.equal(config.getRaw('workingFullScreenFlags'), '171');
    // 기존 설정의 다른 키 값이 전체화면 설정 기록 뒤에도 보존되는지 확인한다.
    for (const [key, value] of [['DoneProbe','1'], ['currentLanguage','korean'], ['Unknown','keep']]) assert.equal(config.getRaw(key), value);
    assert.match(config.text, /\/\/ 유지/u); config.dispose();
    const windowed = codec.readScreenModeOptions(codec.writeScreenModeOptions(next, 10)); assert.equal(windowed.startInFullScreen, false); assert.equal(windowed.workingFullScreenFlags, 171);
    // 범위를 벗어나거나 잘못된 형의 화면 플래그는 RangeError인지 확인한다.
    for (const flags of [-1, 256, 1.5, '235', 49]) assert.throws(() => codec.writeScreenModeOptions(original, flags), RangeError);
});

test('전환은 실제 OS 사건 뒤 저장하고 메뉴 미리보기는 확인 전까지 저장하지 않는다', async (t) => {
    const f = fixture(); t.after(() => f.controller.dispose());
    const toggling = f.controller.request({ op: 'toggle' }); assert.deepEqual(f.writes, []);
    await assert.rejects(f.controller.request({ op: 'toggle' }), /전환 중/);
    assert.equal((await toggling).fullScreen, true); assert.deepEqual(f.writes, [235]);
    await f.controller.request({ op: 'toggle' }); assert.equal(f.window.isFullScreen(), false); assert.deepEqual(f.writes, [235,138]);
    await f.controller.request({ op: 'preview', flags: 171 }); assert.deepEqual(f.writes,[235,138]); assert.equal(f.controller.read().preview,true);
    await f.controller.request({ op: 'accept' }); assert.deepEqual(f.writes,[235,138,171]); assert.equal(f.controller.read().preview,false);
    await f.controller.request({ op: 'accept' }); assert.deepEqual(f.writes,[235,138,171]);
    await f.controller.request({ op: 'preview', flags: 235 }); await f.controller.request({ op: 'cancel' }); assert.equal(f.controller.read().flags,171); assert.deepEqual(f.writes,[235,138,171]);
    assert.equal(f.window.listenerCount('enter-full-screen'),0); assert.equal(f.window.listenerCount('leave-full-screen'),0);
});

test('장치·원자 저장 실패는 이전 창으로 복구하고 잘못된 호출은 부작용 없이 거부한다', async (t) => {
    for (const kind of ['window','disk','timeout']) { // 실패 경계를 각각 독립적인 새 장치에서 확인한다.
        const f = fixture({ transitionMilliseconds: 20 }); t.after(() => f.controller.dispose());
        if (kind === 'window') f.failWindow(); else if (kind === 'disk') f.failSave(); else f.noEvent();
        await assert.rejects(f.controller.request({op:'toggle'})); assert.equal(f.controller.read().fullScreen,false); assert.equal(f.window.isFullScreen(),false); assert.deepEqual(f.writes,[]);
        assert.equal(f.window.listenerCount('enter-full-screen'),0);
    }
    const f=fixture(); t.after(()=>f.controller.dispose());
    // 형식이 잘못된 전체화면 요청은 모두 거부되는지 확인한다.
    for(const input of [null,[],{op:'read'},{op:'toggle',extra:1},{op:'apply',flags:'235'},{op:'preview',flags:256}]) await assert.rejects(f.controller.request(input));
    assert.deepEqual(f.writes,[]);assert.deepEqual(f.notifications,[]);
});

test('메인 프로세스의 미리보기 기한은 렌더러 창/시계와 무관하게 이전 모드로 복구한다', async (t) => {
    const f = fixture({ previewMilliseconds: 20 }); t.after(() => f.controller.dispose());
    await f.controller.request({op:'preview',flags:235});
    await new Promise((resolve) => { const poll = () => f.controller.read().preview ? setTimeout(poll, 10) : resolve(); poll(); });
    assert.equal(f.window.isFullScreen(),false);assert.equal(f.controller.read().flags,138);assert.deepEqual(f.writes,[]);
});

test('정상 종료는 진행 중 전환 뒤 전체화면 장치를 반납하고 다음 실행의 확인 설정은 보존한다', async (t) => {
    const f=fixture();t.after(()=>f.controller.dispose());
    const entering=f.controller.request({op:'toggle'}), closing=f.controller.prepareQuit();await entering;await closing;
    assert.equal(f.window.isFullScreen(),false);assert.deepEqual(f.writes,[235]);assert.equal(f.controller.read().workingFullScreenFlags,235);
});

test('F12는 전체화면의 비트64만 바꾸고 창 모드/마지막 확인 설정·미리보기 복구값을 보존한다', async (t) => {
    const f=fixture();t.after(()=>f.controller.dispose());await f.controller.request({op:'cursor'});assert.equal(f.controller.read().flags,138);assert.deepEqual(f.writes,[]);
    await f.controller.request({op:'toggle'});await f.controller.request({op:'cursor'});assert.equal(f.controller.read().flags,171);assert.equal(f.controller.read().workingFullScreenFlags,235);assert.deepEqual(f.writes,[235]);
    await f.controller.request({op:'cursor'});assert.equal(f.controller.read().flags,235);
    await f.controller.request({op:'preview',flags:171});await f.controller.request({op:'cursor'});assert.equal(f.controller.read().preview,true);await f.controller.request({op:'cancel'});assert.equal(f.controller.read().flags,235);assert.deepEqual(f.writes,[235]);
});
