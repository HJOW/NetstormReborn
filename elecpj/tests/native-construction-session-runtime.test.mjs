// 실제 제품 Client/Session과 장기 건설 Runtime 대여를 검증한다. 창이나 게임 루프는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { CampaignGameWorld } from '../../webpj/www/core/campaign-game-world.js';
import { cleanupNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';

test('실제 Native Client Session은 같은 건설 owner에 현재 효과와 Runtime pin을 대여하고 반납한다', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), app = scene.app;
    try {
        app._gameData.set('lastMultiplayerFort', 'ConstructionLease');
        app._runScriptCommand({ name: 'Connect', argument: '0' });
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); scene.poll(); acceptPlayerName(app, 'LeaseOwner');
        const world = app._campaignWorld, session = world.session(), storage = app._surfaceStorage, gameplay = app._clientGameplay;
        assert.equal(storage.usesNativeTransmissionDevices(), true);
        const owner = app._clientConstruction;
        assert.equal(owner.matchesClient(storage, gameplay, new Uint8Array(87)), false);
        const body = session.construction(); assert.equal(body, owner.currentBody());
        app._clientTrace.buildReplay.playing = true; assert.equal(owner.constructionState().confirm.recorderEnabledNow(), true); app._clientTrace.buildReplay.playing = false;
        const placement = owner.placement(), mayPlace = placement.mayPlace; let placementCalls = 0;
        // 실제 Session이 장기 판정기에 전달하는 같은 owner를 확인한다.
        placement.mayPlace = function (query, players, state) {
            placementCalls += 1; assert.equal(players, app._clientPlayers); assert.equal(state, owner.constructionState());
            return mayPlace.call(this, query, players, state);
        };
        try { assert.equal(session.mayPlaceConstruction({ type: 75, argument: 0, x: -100, y: 21, flags: 0, owner: 1, mode: 0 }), false); }
        finally { placement.mayPlace = mayPlace; }
        assert.equal(placementCalls, 1);
        const calls = [], replenish = owner.replenishNuggets, place = owner.placeBattleNuggets, rectangle = { left: 10, top: 11, right: 20, bottom: 21 };
        // 제품 Session이 두 장기 보충 부모를 각각 선택하고 원래 입력을 보존하는지 확인한다.
        owner.replenishNuggets = () => calls.push(['replenish']);
        owner.placeBattleNuggets = (area, quantity) => calls.push(['place', area, quantity]);
        try { session.replenishCarrierNuggets(); session.placeBattleNuggets(rectangle, 3); }
        finally { owner.replenishNuggets = replenish; owner.placeBattleNuggets = place; }
        assert.deepEqual(calls, [['replenish'], ['place', rectangle, 3]]);
        assert.throws(() => session.bindNativeConstructionRuntime({}), /같은 실제 장기 Client/);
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
        const world = app._campaignWorld, session = world.session(), storage = app._surfaceStorage;
        const owner = app._clientConstruction, body = session.construction(); assert.equal(body, owner.currentBody());
        const proof = session.clearProcessesForState(); session.returnProcessBindingsForState(proof);
        assert.throws(() => body.reject(storage.gameAux.nuggetType, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
        assert.throws(() => session.bindNativeConstructionRuntime(owner), /같은 실제 장기 Client/);
        world.dispose(); app._campaignWorld = null;
    } finally { await scene.finish(); }
});

// 같은 제품 Client의 후속 Session이 장기 건설 본체를 다시 대여한다.
test('실제 Native Client 후속 Session은 같은 건설 본체를 다시 대여한다', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), app = scene.app;
    try {
        app._gameData.set('lastMultiplayerFort', 'ConstructionLeaseAgain');
        app._runScriptCommand({ name: 'Connect', argument: '0' });
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); scene.poll(); acceptPlayerName(app, 'LeaseAgain');
        const firstWorld = app._campaignWorld, firstSession = firstWorld.session(), owner = app._clientConstruction, body = firstSession.construction();
        cleanupNetstormStateWorld(app, 0); assert.equal(app._campaignWorld, null);
        assert.throws(() => body.reject(app._surfaceStorage.gameAux.nuggetType, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
        const services = { ...app._campaignGameplayServices(), ...app._campaignSharedServices(), localLogin: app._campaignLoginServices() };
        const secondWorld = new CampaignGameWorld(app._gameAssets, app._gameData.files, { sections: [] }, 'ConstructionLeaseAgain', services, { x: 1280, y: 720 });
        try {
            const secondSession = secondWorld.session(), gameplay = app._clientGameplay; gameplay.bindRuntimeOwner(secondSession, secondWorld);
            assert.notEqual(secondSession, firstSession); assert.equal(secondSession.construction(), body); assert.equal(owner.currentBody(), body);
            let pins = 0; secondSession.bindRuntimePin(() => { pins += 1; return gameplay.pinCurrentRuntime(secondSession); });
            assert.throws(() => body.reject(app._surfaceStorage.gameAux.nuggetType, 1, 20, 21, 2, 3), /실제 설치 전 mutable Chat/); assert.equal(pins, 1);
        } finally { secondWorld.dispose(); }
        assert.throws(() => body.reject(app._surfaceStorage.gameAux.nuggetType, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
    } finally { await scene.finish(); }
});
