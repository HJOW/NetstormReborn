// 실제 제품 Client/Session과 장기 건설 Runtime 대여를 검증한다. 창이나 게임 루프는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { ClientConstructionBodyOwner, ClientConstructionDevices } from '../../webpj/www/core/client-construction-backing.js';
import { RawCampaignConstructionState } from '../../webpj/www/core/raw-campaign-construction-bindings.js';

// 선택하지 않은 외부 장치를 성공으로 대신하지 않는다.
function forbidden() { throw new Error('검사에서 선택하지 않은 Client 장치'); }

test('실제 Native Client Session은 같은 건설 owner에 현재 효과와 Runtime pin을 대여하고 반납한다', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), app = scene.app;
    try {
        app._gameData.set('lastMultiplayerFort', 'ConstructionLease');
        app._runScriptCommand({ name: 'Connect', argument: '0' });
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); scene.poll(); acceptPlayerName(app, 'LeaseOwner');
        const world = app._campaignWorld, session = world.session(), storage = app._surfaceStorage, gameplay = app._clientGameplay;
        assert.equal(storage.usesNativeTransmissionDevices(), true);
        const devices = new ClientConstructionDevices(storage);
        devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
        const owner = new ClientConstructionBodyOwner(storage, gameplay, new RawCampaignConstructionState(), devices);
        assert.equal(owner.matchesClient(storage, gameplay, new Uint8Array(87)), false);
        const typed = session.construction();
        const body = owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
        assert.throws(() => body.reject(storage.gameAux.nuggetType, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
        assert.throws(() => session.bindNativeConstructionRuntime({}), /같은 실제 장기 Client/);
        session.bindNativeConstructionRuntime(owner);
        assert.equal(session.construction(), typed); // 명시 대여만 설치하며 기존 Session 본체는 바꾸지 않는다.
        assert.throws(() => session.bindNativeConstructionRuntime(owner), /같은 실제 장기 Client/);
        let pins = 0;
        session.bindRuntimePin(() => {
            pins += 1; const pin = gameplay.pinCurrentRuntime(session);
            assert.throws(() => session.dispose(), /배송 종료 전/); return pin;
        });
        body.reject(storage.gameAux.nuggetType, 1, 20, 21, 2, 3);
        assert.equal(pins, 1); assert.equal(gameplay.runtimeCallActive(session), false);
        world.dispose(); app._campaignWorld = null;
        assert.throws(() => body.reject(storage.gameAux.nuggetType, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
    } finally { await scene.finish(); }
});

// 실제 State 증빙을 먼저 소비한 경우에도 이전 Session의 Runtime 대여를 닫고 재설치를 거부한다.
test('실제 Session State 반납은 건설 Runtime을 닫고 낡은 Session 재대여를 거부한다', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), app = scene.app;
    try {
        app._gameData.set('lastMultiplayerFort', 'ConstructionStateLease');
        app._runScriptCommand({ name: 'Connect', argument: '0' });
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); scene.poll(); acceptPlayerName(app, 'StateLease');
        const world = app._campaignWorld, session = world.session(), storage = app._surfaceStorage, gameplay = app._clientGameplay;
        const devices = new ClientConstructionDevices(storage);
        devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
        const owner = new ClientConstructionBodyOwner(storage, gameplay, new RawCampaignConstructionState(), devices);
        const body = owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
        session.bindNativeConstructionRuntime(owner);
        const proof = session.clearProcessesForState(); session.returnProcessBindingsForState(proof);
        assert.throws(() => body.reject(storage.gameAux.nuggetType, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
        assert.throws(() => session.bindNativeConstructionRuntime(owner), /같은 실제 장기 Client/);
        world.dispose(); app._campaignWorld = null;
    } finally { await scene.finish(); }
});
