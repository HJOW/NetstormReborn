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

test('Client의 실제 OS 정리 장벽은 최종 호스트 종료보다 먼저 끝나고 중복 종료가 공유한다', async () => {
    const waiting=deferred(),{app,calls}=fixture(async()=>calls.push('host'));app.platform.extensions.register('client.prepareQuit',(selected)=>{assert.equal(selected,app);calls.push('network');return waiting.promise;});const pending=app.quit();assert.equal(app.quit(),pending);await new Promise(setImmediate);assert.ok(calls.includes('network'));assert.equal(calls.includes('host'),false);waiting.resolve();assert.equal(await pending,true);assert.ok(calls.indexOf('network')<calls.indexOf('host'));
});

test('이전 Client의 OS 정리를 기다리는 동안 재초기화되면 새 앱의 호스트 종료를 실행하지 않는다', async () => {
    const waiting=deferred(),{app,calls}=fixture(async()=>calls.push('host'));app.platform.extensions.register('client.prepareQuit',()=>waiting.promise);const pending=app.quit();await new Promise(setImmediate);app._loadGeneration++;waiting.resolve();assert.equal(await pending,false);assert.equal(calls.includes('host'),false);assert.equal(calls.at(-1),'release');
});

test('진행 중 Client callback의 동기 정리 거부는 destroy의 다른 물리 반납을 앞당기지 않는다',()=>{
    const {app}=fixture(),root=app._root,marker=new Error('실제 callback 복귀 전');app.platform.extensions.register('client.dispose',()=>{throw marker;});assert.throws(()=>app.destroy(),(error)=>error===marker);assert.equal(app._root,root);assert.equal(app._loadGeneration,0);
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

test('최종 Quit은 마지막 사건과 설정 저장 뒤 lease·전투·Client·OS 순서로 반납한다', async () => {
    const ending = deferred(), saved = deferred(), { app, calls } = fixture(async () => calls.push('host')); let ended = false;
    app._mods = { whenIdle: () => ended ? ending.promise : Promise.resolve(), store: { whenIdle: () => ended ? saved.promise : Promise.resolve() }, end: () => { ended = true; calls.push('end'); } };
    const world = { session: () => ({ retireRecovery: () => calls.push('retire') }) }; app._campaignWorld = world;
    app.platform.extensions.register('battle.retireContext', (value, selected) => { assert.equal(value, app); assert.equal(selected, world); calls.push('battle'); });
    app.platform.extensions.register('client.prepareQuit', () => calls.push('client'));
    const pending = app.quit(); await new Promise(setImmediate); assert.ok(calls.includes('end')); assert.equal(calls.includes('retire'), false);
    ending.resolve(); await new Promise(setImmediate); assert.equal(calls.includes('retire'), false);
    saved.resolve(); assert.equal(await pending, true);
    const order = ['end', 'retire', 'battle', 'client', 'host']; assert.deepEqual(calls.filter(value => order.includes(value)), order);
});

test('Quit의 마지막 사건 대기 중 같은 앱의 World·MOD·Client 교체는 새 반납/종료 없이 실패하고 재시도를 연다', async t => {
    t.mock.method(console, 'error', () => {});
    for (const replace of ['_campaignWorld', '_mods', '_clientLocal', '_clientConnections']) { // 독립 종료 요청마다 새 소유자 교체를 대조한다.
        await t.test(replace, async () => {
            const ending = deferred(), { app, calls } = fixture(async () => calls.push('host')); let ended = false;
            app._mods = { whenIdle: () => ended ? ending.promise : Promise.resolve(), store: { whenIdle: async () => {} }, end: () => { ended = true; } };
            app._campaignWorld = { session: () => ({ retireRecovery: () => assert.fail('바뀐 전투 반납') }) };
            const pending = app.quit(); await new Promise(setImmediate); app[replace] = {};
            ending.resolve(); assert.equal(await pending, false); assert.equal(app._hostQuitPending, false); assert.equal(app._quitPromise, null); assert.equal(calls.includes('host'), false);
        });
    }
});

test('Quit은 Native callback 복귀를 기다린 뒤 마지막 MOD 사건과 전투 반납을 시작한다', async () => {
    const callback = deferred(), { app, calls } = fixture(async () => calls.push('host'));
    app._mods = { whenIdle: async () => {}, store: { whenIdle: async () => {} }, end: () => calls.push('end') };
    app._campaignWorld = { session: () => ({ retireRecovery: () => calls.push('retire') }) };
    app.platform.extensions.register('client.awaitCallbacks', () => { calls.push('callback'); return callback.promise; });
    const pending = app.quit(); await new Promise(setImmediate); assert.equal(calls.includes('end'), false); assert.equal(calls.includes('retire'), false);
    callback.resolve(); assert.equal(await pending, true); assert.ok(calls.indexOf('callback') < calls.indexOf('end')); assert.ok(calls.indexOf('end') < calls.indexOf('retire'));
});
