// UI/로컬 Native DWORD·장면 음악의 실제 Client 수명과 Runtime 재생성 뒤 별칭을 검사한다. 창은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../www/netstorm.js';
import { SceneMusicState, writeSceneMusicSongEndBits } from '../www/audio/scene-music.js';

test('최초 메뉴 UI Boolean은 같은 ClientLocal DWORD를 읽고 쓰며 새 Runtime 뒤 옛 상자와 분리된다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const old = app._clientLocal.firstMenuPending(), music = app._clientSceneMusicState;
    assert.equal(app._firstMenuPending, true); assert.equal(old.value, 1); assert.ok(music instanceof SceneMusicState);
    app._firstMenuPending = false; assert.equal(old.value, 0); old.value = 3; assert.equal(app._firstMenuPending, true);
    old.value = 0; assert.equal(app._firstMenuPending, false); music.resultState = 2;
    app._initializeClientRuntime(false); assert.notEqual(app._clientLocal.firstMenuPending(), old); assert.equal(app._firstMenuPending, false); assert.equal(app._clientLocal.firstMenuPending().value, 0);
    assert.notEqual(app._clientSceneMusicState, music); assert.equal(app._clientSceneMusicState.resultState, 0); old.value = 1; assert.equal(app._firstMenuPending, false);
    app._firstMenuPending = true; assert.equal(app._clientLocal.firstMenuPending().value, 1);
});

test('구동기 없는 Client의 곡 기한은 같은 상태에 비트로 남고 결과·전투 모드를 건드리지 않는다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); const state = app._clientSceneMusicState;
    assert.equal(app._sceneMusic, null); state.resultState = 1; state.battle = 7;
    writeSceneMusicSongEndBits(state, 0x7ff0000000000000n); assert.equal(state.songEnd, Infinity);
    writeSceneMusicSongEndBits(state, 0xffffffffffffffffn); assert.ok(Number.isNaN(state.songEnd)); assert.equal(state.resultState, 1); assert.equal(state.battle, 7);
    assert.throws(() => writeSceneMusicSongEndBits({}, 0n), /Client/);
});
