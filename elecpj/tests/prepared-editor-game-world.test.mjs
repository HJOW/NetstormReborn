// 실제 GameWorld 표시/프레임 owner가 Native Editor의 최종 설치 전후를 구별하는지 검사한다. 창은 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { CampaignGameWorld } from '../../webpj/www/core/campaign-game-world.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { nativeEditorClientScene } from './editor-native-client-support.mjs';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { prepareNativeFortState } from '../src/editor/native-fort-state.js';
import { makePreparedEditorClientServices } from '../src/editor/prepared-editor-client-services.js';
import { makeSessionEditorInstallUi } from '../src/editor/session-editor-install-ui.js';

// 실제 Native Client를 같은 GameWorld 생성자/표시기/Session에 전달하고 전체 World를 배송 owner로 공개한다.
function scene(t, kind = 'existing') {
    let native, world;
    const s = editorCheckpointScene(t, kind, ({ game }) => {
        native = nativeEditorClientScene(t, game); native.context.local.state().current[0] = 1; native.context.local.state().phase[0] = 3; prepareNativeFortState(true, native.context, native.devices);
        // 화면 장치 경계는 현재 실제 카메라 목표를 같은 Renderer/snapshot에 적용한다. 화면 창은 만들지 않는다.
        return makePreparedEditorClientServices(native.context, { frameTime: () => ({ wall: 100, game: 0, delta: 0, number: 1 }), paused: () => false,
            cameraCommit: ({ camera }) => { const pixels = camera.target().pixels; camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); },
        });
    }, (...args) => { world = new CampaignGameWorld(...args, { x: 1280, y: 720 }); return world.session(); });
    native.context.gameplay.bindRuntimeOwner(s.session, world); t.after(() => world.dispose());
    return { ...s, native, world };
}

// 실제 공통 State ret 이후 GameWorld의 완료 관문이 Session UI commit을 호출하도록 연결한다.
function complete(s) {
    const local = s.native.context.local, ui = makeSessionEditorInstallUi(s.owner, s.checkpoint);
    new RawLocalMissionState(local.state(), { player: s.owner.playerState }, { logState: () => {}, assertion: () => assert.fail('예상 밖 State 진단'), invalidState: () => assert.fail('예상 밖 State'),
        parentState: () => { ui.prepare(local, s.inputQueue, { hud: () => {}, wallSeconds: () => 100, requestMusic: () => {}, fortPalette: () => {}, islandCount: () => s.owner.islands.count }, () => { s.world.resize(1280, 720); }); return LocalMissionParentResult.Commit; },
    }).run();
    s.world.completeDeferredInstallation(() => ui.commit(local));
}

test('실제 준비 GameWorld는 기존/신규 최종 UI/State commit 뒤에만 표시·프레임을 연다', (t) => {
    // 두 실제 파일 경로에서 같은 World/Session/표시기와 정상 입력 생성까지 확인한다.
    for (const kind of ['existing', 'new']) {
        const s = scene(t, kind);
        try {
            assert.equal(s.world.connecting, true); assert.equal(s.world.preparingInstallation, true); assert.equal(s.session.installationReady(), false); assert.equal(s.world.session(), s.session); assert.ok(s.world.factoryDisplay());
            assert.doesNotThrow(() => s.world.runFrame()); assert.doesNotThrow(() => s.world.runBattleResources()); assert.deepEqual(s.world.objects(), []);
            assert.throws(() => s.world.completeDeferredInstallation(() => {}), /실제 설치 완료/); assert.equal(s.world.connecting, true); assert.equal(s.owner.loaded, false);
            s.checkpoint.install(s.effects, { value: 0 }, s.files); complete(s);
            assert.equal(s.session.installationReady(), true); assert.equal(s.world.preparingInstallation, false); assert.equal(s.world.connecting, false); assert.equal(s.world.objects().length, s.session.world().objects().filter(({ object }) => object.type >= 70).length);
            s.world.bindUserInput(); const ids = s.world.objects().map((object) => object.id); assert.doesNotThrow(() => s.world.prepareKernelFrame()); s.world.finishKernelFrame(); assert.deepEqual(s.world.objects().map((object) => object.id), ids);
            assert.throws(() => s.world.completeDeferredInstallation(() => {}), /지연 설치/);
        } finally { s.world.dispose(); }
    }
});

test('잘못된 지연 World 계약은 같은 Native Client를 대여하거나 쓰기 전에 거부한다', (t) => {
    const native = nativeEditorClientScene(t), c = native.context; c.local.state().current[0] = 1; prepareNativeFortState(true, c, native.devices);
    const services = makePreparedEditorClientServices(c), records = c.players.records(), snapshot = records.slice(), generation = c.storage.generation;
    // 로그인과 준비 대여·선택 전송을 섞는 입력은 실제 Player/Core 정체성보다 먼저 거부한다.
    for (const invalid of [{ packetTransport: null }, { adoptPreparedWorld: false }, { localLogin: {} }]) {
        assert.throws(() => new CampaignGameWorld(native.game, {}, { sections: [] }, 'invalid', { ...services, ...invalid }, { x: 1280, y: 720 }), /지연 설치/);
        assert.equal(c.storage.generation, generation); assert.equal(c.players.records(), records); assert.deepEqual(records, snapshot); assert.equal(c.gameplay.borrowed(), false);
    }
});

test('GameWorld 완료 callback/비동기 실패는 실제 설치 대기와 Native Client 물리를 보존한다', (t) => {
    const s = scene(t, 'new'), records = s.native.context.players.records();
    try {
        assert.throws(() => s.world.completeDeferredInstallation(() => { throw new Error('UI commit 중단'); }), /UI commit 중단/);
        assert.throws(() => s.world.completeDeferredInstallation(() => Promise.resolve()), /동기/);
        assert.equal(s.native.context.players.records(), records); assert.equal(s.world.preparingInstallation, true); assert.equal(s.world.connecting, true); assert.equal(s.session.installationReady(), false); assert.equal(s.owner.loaded, false);
    } finally { s.world.dispose(); }
    assert.throws(() => s.session.installationReady(), /반납한 외곽/);
});
