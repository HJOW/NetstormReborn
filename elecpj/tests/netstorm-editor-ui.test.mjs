// 실제 앱 Gump/HUD·World 입력·커서·팔레트와 Native 공통 State 확정을 연결한다. DOM은 메뉴 버튼의 외부 동작만 관측한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { netstormEditorInstallScene } from './netstorm-editor-install-support.mjs';
import { makeNetstormEditorUi } from '../../webpj/www/editor/netstorm-editor-ui.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { campaignUiInstallationAllowed, withCampaignUiInstallation } from '../../webpj/www/core/raw-campaign-ui-installation.js';
import { CampaignUserInput } from '../../webpj/www/core/campaign-user-input.js';
import { cleanupNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';
import { takeSessionEditorObject } from '../../webpj/www/editor/session-cursor-object-pickup.js';

// 게임 계산/입력/Gump를 대체하지 않고 실제 GameMenuButton의 DOM 부착·속성·반납만 관측한다.
function menuDocument(app) {
    const children = [], root = app._root; root.clientWidth = 1280;
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 });
    root.ownerDocument.createElement = (tag) => {
        assert.equal(tag, 'button');
        const attributes = new Map(), listeners = new Map(), button = { style: {}, setAttribute: (key, value) => attributes.set(key, value), getAttribute: (key) => attributes.get(key),
            addEventListener: (key, handler) => listeners.set(key, handler), removeEventListener: (key) => listeners.delete(key), getBoundingClientRect: () => ({ width: 70 }), remove: () => { const at = children.indexOf(button); if (at >= 0) children.splice(at, 1); } };
        return button;
    };
    root.appendChild = (node) => children.push(node); return children;
}

// 같은 State 부모의 실제 공통 ret를 실행한다. loaded는 UI commit 이외의 곳에서 쓰지 않는다.
function prepare(s, ui, additional = () => {}) {
    new RawLocalMissionState(s.context.local.state(), { player: s.owner.playerState }, { logState: () => {}, assertion: () => assert.fail('예상 밖 State 진단'), invalidState: () => assert.fail('예상 밖 State'),
        parentState: () => { ui.prepare(additional); return LocalMissionParentResult.Commit; },
    }).run();
}

test('실제 기존/신규 앱 UI는 설치 범위에서 입력/커서/팔레트를 준비하고 State ret 뒤 HUD와 프레임을 공개한다', (t) => {
    // 두 실제 파일 경로를 끝까지 설치하고 같은 Native HUD/생산 유지와 DOM 버튼만 부착한다.
    for (const name of ['TEST01', 'UiFresh']) {
        const s = netstormEditorInstallScene(t, name), buttons = menuDocument(s.app);
        try {
            assert.throws(() => takeSessionEditorObject(s.owner, 50), /설치 전/u); // UI/State ret 전 객체 취득은 같은 아직 미설치 owner를 변경하지 않는다.
            s.app._openTell('Credits'); assert.ok(s.app._mainMenu.dialog);
            s.install.install(); const ui = makeNetstormEditorUi(s.app, s.owner, s.install.checkpoint);
            assert.throws(() => s.world.session().cursor(), /설치 전/); assert.equal(s.owner.loaded, false);
            prepare(s, ui, () => { assert.equal(campaignUiInstallationAllowed(s.owner), true); assert.equal(s.world.session().cursor(), s.owner.cursor); assert.equal(s.owner.loaded, false); assert.ok(s.app._campaignUserInput instanceof CampaignUserInput); assert.throws(() => withCampaignUiInstallation(s.owner, () => {}), /동기 범위/); });
            assert.equal(campaignUiInstallationAllowed(s.owner), false); assert.throws(() => s.world.session().cursor(), /설치 전/); assert.equal(s.owner.loaded, false); assert.equal(s.context.local.state().next[0], 4);
            ui.complete(); assert.equal(s.owner.loaded, true); assert.equal(s.world.connecting, false); assert.equal(s.app._campaignProduction.session, s.world.session()); assert.equal(s.app._campaignProduction.worldBound, true); assert.ok(s.app._campaignProduction.maintenance); assert.equal(buttons.length, 2); /* 게임 메뉴 버튼과 터치용 회전 버튼(2026-12-22 E2933) */ assert.equal(s.app._gameMenuButton.element.type, 'button'); assert.equal(s.app._rotateButton.element.type, 'button'); assert.equal(s.context.local.state().phase[0], 1);
            assert.equal(s.app._mainMenu.dialog, null); // 새 질문이 없을 때 설치 전 창을 반납하는 기존 동작도 유지한다.
            if (name === 'TEST01') {
                const core = s.world.session().core(); let selected = 0; // State 제품이 명시 주입하지 않은 실제 서비스의 기존 경계도 검사한다.
                // 실제 자기 다리 하나를 골라 Select 뒤 후처리 미연결 진단을 확인한다.
                for (let sid = 2; sid < core.pool.capacity; sid++) if (!(core.pool.physical(sid)[11] & 1) && core.pool.physical(sid)[10] === core.bridgeState.bridgeType && core.pool.physical(sid)[34] === s.app._clientGameplay.player.battleOwner) { selected = sid; break; }
                assert.ok(selected); assert.throws(() => s.world.selectFromPointer(selected, 0, false, { code: 0x00010000, x: 100, y: 100 }), /웹 제외 편집 좌클릭 미연결/); assert.equal(s.app._clientGameplay.selection.selected, selected);
                const before = s.files.work.read('d/TEST01.fort'), blocks = Object.fromEntries(Object.entries(s.context.local.state()).map(([key, value]) => [key, value.slice()])); // 실제 사용자 파일과 Native State의 현재 블록을 보관한다.
                takeSessionEditorObject(s.owner, selected);
                assert.ok(s.owner.cursorDrop.preview); assert.equal(s.owner.cursorDrop.type, core.bridgeState.bridgeType); assert.equal(s.owner.cursorDrop.lockDepth, 0); assert.ok(s.owner.cursorDrop.costFlags & 0x100);
                assert.equal(s.world.session().cursor(), s.owner.cursor); assert.equal(s.app._campaignWorld, s.world); assert.deepEqual(s.files.work.read('d/TEST01.fort'), before); assert.deepEqual(s.context.local.state(), blocks);
            }
            assert.equal(s.world.session().cursor(), s.owner.cursor); assert.throws(() => withCampaignUiInstallation(s.owner, () => {}), /동기 범위/);
        } finally { cleanupNetstormStateWorld(s.app, 0); }
        assert.equal(buttons.length, 0); assert.equal(s.app._campaignWorld, null); assert.equal(s.app._surfaceStorage.borrowed, false);
    }
});

// 열린 대화창 없이 일반 Fort와 같은 fullDeck0 표시 조건에서 tail이 mode1을 전달한다.
test('Fort HUD tail은 World 최초 도킹 뒤 지도 영역을 적용한다', (t) => {
    const s=netstormEditorInstallScene(t,'HudOrder');menuDocument(s.app);
    try {
        s.install.install();s.app._clientGameplay.fullDeck().value=0;const ui=makeNetstormEditorUi(s.app,s.owner,s.install.checkpoint);prepare(s,ui); // 일반 Fort와 같은 표시 관문을 명시한다.
        assert.equal(s.app._clientGump.mapView().left,0);ui.complete();assert.equal(s.app._clientGump.mapView().left,0);
    } finally { cleanupNetstormStateWorld(s.app,0); }
});

test('실제 UI callback 중단도 설치 권한을 반납하고 같은 앱의 원문 전체 정리로 반납한다', (t) => {
    const s = netstormEditorInstallScene(t, 'UiPartial'); menuDocument(s.app);
    try {
        s.install.install(); const ui = makeNetstormEditorUi(s.app, s.owner, s.install.checkpoint);
        assert.throws(() => prepare(s, ui, () => { throw new Error('실제 UI 중단'); }), /실제 UI 중단/); assert.equal(campaignUiInstallationAllowed(s.owner), false); assert.equal(s.owner.loaded, false); assert.equal(s.context.local.state().current[0], 1); assert.throws(() => s.world.session().cursor(), /설치 전/); assert.ok(s.app._campaignUserInput);
    } finally { cleanupNetstormStateWorld(s.app, 0); }
    assert.equal(s.app._campaignUserInput, null); assert.equal(s.app._campaignWorld, null);
});

test('설치 UI 범위의 비정상/비동기/다음 job은 공개 전 커서 API를 열지 않는다', async (t) => {
    const s = netstormEditorInstallScene(t, 'UiScope'); menuDocument(s.app);
    try {
        assert.throws(() => withCampaignUiInstallation(s.owner, () => {}), /동기 범위/); s.install.install(); const ui = makeNetstormEditorUi(s.app, s.owner, s.install.checkpoint); prepare(s, ui);
        assert.throws(() => withCampaignUiInstallation(s.owner, () => Promise.resolve()), /동기 호출/); assert.equal(campaignUiInstallationAllowed(s.owner), false);
        await Promise.resolve(); assert.throws(() => s.world.session().cursor(), /설치 전/); assert.equal(s.owner.loaded, false); assert.equal(s.world.preparingInstallation, true);
    } finally { cleanupNetstormStateWorld(s.app, 0); }
});
