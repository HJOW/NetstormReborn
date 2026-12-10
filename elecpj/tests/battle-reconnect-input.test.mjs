// 원문 두 일반 입력의 누름/뗌과 reload 전달을 검사한다. 소켓/게임 창은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { STATE_RECONNECT, FORCE_SERVER_DEATH, dispatchBattleReconnectInput } from '../src/network/battle-reconnect-input.js';
import { requestLanBattleReconnect } from '../src/network/netstorm-lan-reconnect.js';

test('미선택 입력·두 뗌은 부모를 요구하지 않는다', () => {
    assert.equal(dispatchBattleReconnectInput({ code: 0x020000c5 }), false);
    assert.equal(dispatchBattleReconnectInput({ code: STATE_RECONNECT | InputCode.release }), true);
    assert.equal(dispatchBattleReconnectInput({ code: FORCE_SERVER_DEATH | InputCode.release }), true);
    assert.throws(() => dispatchBattleReconnectInput({ code: STATE_RECONNECT }), /요청 부모 누락/);
});
test('저장 복귀는 true·강제 서버 장애는 false를 정확히 한 번 전달하고 실패도 보존한다', () => {
    const calls = [];
    assert.equal(dispatchBattleReconnectInput({ code: STATE_RECONNECT }, value => calls.push(value)), true);
    assert.equal(dispatchBattleReconnectInput({ code: FORCE_SERVER_DEATH }, value => calls.push(value)), true);
    assert.deepEqual(calls, [true, false]);
    const failure = new Error('선택된 부모 실패');
    assert.throws(() => dispatchBattleReconnectInput({ code: FORCE_SERVER_DEATH }, () => { throw failure; }), error => error === failure);
});

// 실제 Raw 상태/Player를 빌려 제품 요청 조립까지 실행한다. 복구 reader만 저장 장치 경계에서 통지한다.
function reconnectScene() {
    const current = new Uint32Array(36), next = new Uint32Array(36), records = new Uint8Array(1620), memory = new DataView(records.buffer), calls = [];
    memory.setUint32(180 + 0x50, 9, true); memory.setUint32(180 + 0x2c, 20, true); records.set(new TextEncoder().encode('127.0.0.1\0'), 180 + 0x30);
    const box = value => ({ value }), local = { state: () => ({ current, next }), abortPending: () => box(0), scriptBreak: () => box(0), sourceType: () => box(0), restoreOwner: () => box(2), restoreSubscriber: () => box(10), previousHandle: () => new Uint8Array(64), noRestartSerial: () => box(0) };
    const recovery = { readSaved: () => calls.push('read'), absent: () => false, rejected: () => false, prepared: null };
    const app = { _clientLocal: local, _clientSubscriber: { mySubscriber: () => box(10), handle: () => new Uint8Array(64) }, _clientPlayers: { records: () => records } };
    const network = { lanRecovery: () => recovery, hasRealLanRecovery: () => true, postReconnectBattleWorld: () => { calls.push('post'); return { request: 'actual-request', next }; } };
    const devices = { closeAll: () => calls.push('close'), setHandle: () => calls.push('handle'), gamePort: () => 6801, localSp: () => 12.75, serialAlive: () => false, tellNotRestart: () => { calls.push('tell'); return 1; } };
    return { app, network, devices, current, next, calls };
}
test('제품 요청은 reload=true일 때 저장된 서버 자신도 첫 후보로 읽는다', () => {
    const s = reconnectScene(); let result;
    dispatchBattleReconnectInput({ code: STATE_RECONNECT }, reloadFile => { result = requestLanBattleReconnect({ ...s, world: null, reloadFile }); });
    assert.equal(result.remote, true); assert.equal(result.request, 'actual-request'); assert.equal(s.next[0], 7); assert.equal(s.next[33], 1); assert.equal(s.next[34], 12);
    assert.deepEqual(s.calls, ['close', 'read', 'handle', 'post']);
});
test('제품 요청은 reload=false일 때 기존 서버를 제외하고 후보 소진 뒤 안내·삭제한다', () => {
    const s = reconnectScene(); s.network.deleteSavedStateCheckpoint = () => s.calls.push('delete');
    const result = requestLanBattleReconnect({ ...s, world: null, reloadFile: false, savedState: { fileNames: {}, device: {} } });
    assert.equal(result.remote, false); assert.deepEqual(s.calls, ['close', 'read', 'tell', 'delete']); assert.equal(s.next[0], 0);
});
test('잘못된 reload 값은 Client/파일/연결을 빌리기 전에 거절한다', () => {
    for (const reloadFile of [0, 1, null, 'true']) assert.throws(() => requestLanBattleReconnect({ reloadFile }), /boolean/); // 암묵 변환으로 서로 다른 후보 순서를 선택하지 않는다.
});

// CPP ownsBattle의 !mission 조건은 전투 모드/Ready가 참이어도 별도로 검사한다.
test('실제 Guide가 있으면 Ready 전투라도 LAN 서버 인수를 거절하고 current를 되돌린다', () => {
    const s = reconnectScene(), recovery = s.network.lanRecovery();
    new DataView(s.app._clientPlayers.records().buffer).setUint32(180 + 0x2c, 10, true);
    s.app._surfaceStorage = { ownerMode: { battle: true } }; s.app._clientGuide = { current: () => ({}) };
    recovery.reject = reason => s.calls.push(reason); s.network.postRecoveryReadFailure = () => 'coldRecoveryRequiresLivePeer';
    const world = { session: () => ({ connectionCallbackActive: () => false, battleFinished: () => false, localConnectionReady: () => true, takeServerForState: () => assert.fail('미션 서버 인수') }) };
    const result = requestLanBattleReconnect({ ...s, world });
    assert.equal(result.rejected, true); assert.equal(result.failure, 'coldRecoveryRequiresLivePeer'); assert.equal(s.current[0], 0); assert.equal(s.next[0], 0);
    assert.deepEqual(s.calls, ['close', 'read', 'coldRecoveryRequiresLivePeer']);
});
