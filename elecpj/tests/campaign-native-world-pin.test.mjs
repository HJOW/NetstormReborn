// Native 단독 World 생성 직후 같은 Session 전체 owner가 공개되는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { CampaignGameWorld } from '../../webpj/www/core/campaign-game-world.js';

// 실제 장기 Native 저장소와 World를 만들되 맵 편집·게임 창은 실행하지 않는다.
test('Native 비지연 World는 초기 Session을 같은 전체 World owner로 보유한다', t => {
    const native = netstormEditorClientScene(t, { platform: { capabilities: { hasLan: true }, extensions: { 'multiplayer.connect': () => {} } } });
    const { app, context } = native; assert.equal(context.storage.usesNativeTransmissionDevices(), true);
    const services = { ...app._campaignGameplayServices(), ...app._campaignSharedServices(), install: app._campaignInstallServices(), localLogin: app._campaignLoginServices() };
    const world = new CampaignGameWorld(app._gameAssets, app._gameData.files, { sections: [] }, 'TEST01', services, { x: 1280, y: 720 });
    app._campaignWorld = world; const session = world.session(), pin = context.gameplay.pinCurrentRuntime(session);
    assert.equal(context.gameplay.runtimeCallActive(session), true); pin.release(); assert.equal(context.gameplay.runtimeCallActive(session), false);
});
