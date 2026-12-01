// 종료의 저장 장벽·중복·실패 복구와 원문 확인 명령을 검사한다. 실제 OS 종료는 주입한 제공자가 대신한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../www/netstorm.js';
import { ModStore } from '../www/modding/mod-store.js';

// 단일 비동기 작업의 완료 시점을 검사 코드가 정한다.
function deferred() { let resolve; const promise = new Promise((done) => { resolve = done; }); return { promise, resolve }; }

// 실제 Netstorm의 종료 코드를 쓰되 DOM/디스크/호스트를 관측 가능한 장치로 바꾼다.
function fixture(commit = async () => {}) {
    const calls = [], notices = [], app = new Netstorm({ platform: { capabilities: { canQuit: true }, extensions: { 'application.quit': commit } } });
    app._root = { ownerDocument: { defaultView: { alert: (text) => notices.push(text) } } };
    app._settings = { save: () => { calls.push('settings'); return true; } };
    app._progress = { save: () => { calls.push('progress'); return true; } };
    app._modTimeSource = { enter: () => calls.push('hold'), leave: () => calls.push('release') };
    return { app, calls, notices };
}

test('종료는 실제 대기 모드 설치를 게시한 뒤 파일 저장/종료 사건/호스트 응답을 기다리고 중복을 합친다', async () => {
    const validation = deferred(), committed = deferred(), writes = [], values = new Map(); // 설치 검증과 OS 종료를 서로 독립해 지연한다.
    const store = new ModStore({ storage: { getItem: (key) => values.get(key) ?? null, setItem: (key, value) => { writes.push(value); values.set(key, value); } }, validatePackage: async () => { await validation.promise; return { manifest: { id: 'test.quit' } }; } });
    await store.load();
    const install = store.install('package'), { app, calls } = fixture(async () => { calls.push('host'); await committed.promise; }); // 사용자 설치를 기다리지 않고 종료를 요청한다.
    app._mods = { store, whenIdle: async () => {}, end: (reason) => calls.push(reason) };
    const first = app.quit(), second = app.quit(); // 동시 요청은 동일한 정리 작업이어야 한다.
    assert.equal(first, second); await Promise.resolve(); await Promise.resolve();
    assert.deepEqual(calls, ['hold']); assert.equal(writes.length, 0);
    app._canvas = {}; app._startFrameLoop = () => calls.push('frame-scheduled');
    app._onFrame(100); assert.equal(calls.at(-1), 'frame-scheduled'); // 대기 프레임이 게임/시계 장치에 접근하지 않는다.
    validation.resolve(); await install;
    // 연속 Promise 작업을 마친 뒤 확인하되 OS 응답은 아직 보내지 않는다.
    await new Promise((resolve) => setImmediate(resolve)); assert.ok(calls.includes('host'));
    assert.equal(writes.length, 1); assert.ok(calls.indexOf('settings') < calls.indexOf('destroy')); assert.ok(calls.indexOf('progress') < calls.indexOf('host'));
    assert.equal(app._hostQuitPending, true); assert.equal(calls.includes('release'), false);
    committed.resolve(); assert.equal(await first, true);
    assert.equal(calls.at(-1), 'release'); assert.equal(await app.quit(), true); assert.equal(calls.filter((value) => value === 'host').length, 1);
});

test('저장 실패는 모드/호스트 종료를 시작하지 않고 시계를 복구하며 재시도할 수 있다', async (t) => {
    const { app, calls, notices } = fixture(async () => calls.push('host'));
    t.mock.method(console, 'error', () => {});
    app._settings.save = () => false; app._mods = { whenIdle: async () => {}, store: { whenIdle: async () => {} }, end: () => calls.push('end') };
    assert.equal(await app.quit(), false); assert.equal(app._hostQuitPending, false); assert.equal(app._quitPromise, null);
    assert.deepEqual(calls, ['hold', 'release']); assert.equal(notices.length, 1);
    app._settings.save = () => true;
    assert.equal(await app.quit(), true); assert.ok(calls.includes('end')); assert.ok(calls.includes('host'));
});

test('폐기된 앱의 대기 종료는 새 화면/호스트를 닫지 않는다', async () => {
    const waiting = deferred(), { app, calls } = fixture(async () => calls.push('host'));
    app._mods = { whenIdle: () => waiting.promise, store: { whenIdle: async () => {} }, end: () => calls.push('end') };
    const result = app.quit(); await Promise.resolve(); app._root = null; app._loadGeneration += 1;
    waiting.resolve(); assert.equal(await result, false); assert.deepEqual(calls, ['hold', 'release']);
});

test('웹은 종료를 실행하지 않으며 원문 미션 확인/취소·fort 종료·뗌 판정을 보존한다', () => {
    const plain = new Netstorm(); assert.equal(plain._canQuit(), false); assert.equal(plain._dispatchQuitCommand({ code: 0x02000094, x: 0, y: 0 }), false);
    const { app, calls } = fixture(); let fort = 0; // 같은 현재 모드가 확인 여부를 정한다.
    app._campaignWorld = {}; // 실제 전투가 있을 때만 포기 확인을 요청한다.
    app._campaignMenuGlobal = (address) => address === 0x594fb8 ? fort : 0;
    app._openTell = (target) => calls.push(target); app.quit = (sound) => { calls.push(sound); return Promise.resolve(true); };
    assert.equal(app._dispatchQuitCommand({ code: 0x02000094, x: 0, y: 0 }), false); assert.deepEqual(calls, ['QuitAbandon']);
    app._runDialogCommand({ name: 'DoNothing', argument: '0' }); assert.deepEqual(calls, ['QuitAbandon']);
    app._dispatchQuitCommand({ code: 0x82000001, x: 0, y: 99 }); assert.deepEqual(calls, ['QuitAbandon']);
    fort = 0; app._campaignWorld = null; app._state = 'mainMenu'; app._dispatchQuitCommand({ code: 0x02000094, x: 0, y: 0 }); assert.equal(calls.at(-1), 'selectTab.wav');
});
