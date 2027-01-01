// 실제 앱의 파일 전 HUD1과 생산 동기화만 빌리는 준비 범위를 검사한다. 창/루프를 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { netstormEditorInstallScene } from './netstorm-editor-install-support.mjs';
import { makeNetstormEditorUi } from '../../webpj/www/editor/netstorm-editor-ui.js';
import { withSessionEditorPrefixUi } from '../../webpj/www/editor/session-editor-prefix-ui.js';
import { campaignProductionInstallationAllowed } from '../../webpj/www/core/raw-campaign-ui-installation.js';
import { cleanupNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';

test('실제 기존/신규 준비 World는 파일 전 HUD1에서 같은 Deck만 동기화하고 checkpoint까지 이어진다', (t) => {
    // 두 실제 파일 경로에서 같은 현재 Session과 실제 Native Gump 분배를 사용한다.
    for (const name of ['TEST01', 'PrefixFresh']) {
        const s = netstormEditorInstallScene(t, name), session = s.world.session(), sync = session.synchronizeProductionContents.bind(session); let calls = 0;
        session.synchronizeProductionContents = () => {
            assert.equal(s.install.checkpoint.state.started, false); assert.equal(campaignProductionInstallationAllowed(s.owner), true); assert.equal(session.loaded, false);
            assert.throws(() => session.cursor(), /설치 전/); calls++; sync();
        };
        try {
            const ui = makeNetstormEditorUi(s.app, s.owner, s.install.checkpoint); assert.throws(() => sync(), /설치 전/);
            ui.preparePrefix(); assert.equal(calls, 1); assert.equal(campaignProductionInstallationAllowed(s.owner), false); assert.equal(session.loaded, false); assert.equal(s.owner.cursor, null);
            assert.throws(() => ui.preparePrefix(), /한 번 HUD/); session.synchronizeProductionContents = sync;
            assert.equal(s.install.install(), true); assert.equal(s.install.checkpoint.state.ready, true); assert.equal(session.loaded, false);
        } finally { cleanupNetstormStateWorld(s.app, 0); }
    }
});

test('파일 전 HUD의 예외·중첩은 실제 앞선 효과만 남기고 생산 권한을 반납한다', (t) => {
    const s = netstormEditorInstallScene(t, 'PrefixFailure'); let calls = 0;
    try {
        assert.throws(() => withSessionEditorPrefixUi(s.owner, s.install.checkpoint, () => {
            calls++; s.world.session().synchronizeProductionContents(); assert.throws(() => withSessionEditorPrefixUi(s.owner, s.install.checkpoint, () => {}), /한 번 HUD/); throw new Error('실제 HUD 중단');
        }), /실제 HUD 중단/);
        assert.equal(calls, 1); assert.equal(campaignProductionInstallationAllowed(s.owner), false); assert.equal(s.install.checkpoint.state.started, false); assert.equal(s.owner.loaded, false);
        assert.throws(() => s.world.session().synchronizeProductionContents(), /설치 전/); assert.throws(() => withSessionEditorPrefixUi(s.owner, s.install.checkpoint, () => {}), /한 번 HUD/);
    } finally { cleanupNetstormStateWorld(s.app, 0); }
});

test('다른 State·설치 후·비동기 반환은 파일 전 HUD 준비 범위를 재사용하지 못한다', async (t) => {
    const s = netstormEditorInstallScene(t, 'PrefixAsync');
    try {
        s.context.local.state().current[0] = 6; assert.throws(() => withSessionEditorPrefixUi(s.owner, s.install.checkpoint, () => {}), /State1\/2/); s.context.local.state().current[0] = 1;
        assert.throws(() => withSessionEditorPrefixUi(s.owner, s.install.checkpoint, () => Promise.resolve()), /동기 호출/); await Promise.resolve();
        assert.equal(campaignProductionInstallationAllowed(s.owner), false); assert.throws(() => s.world.session().synchronizeProductionContents(), /설치 전/);
        s.install.install(); assert.throws(() => withSessionEditorPrefixUi(s.owner, s.install.checkpoint, () => {}), /한 번 HUD/);
    } finally { cleanupNetstormStateWorld(s.app, 0); }
});
