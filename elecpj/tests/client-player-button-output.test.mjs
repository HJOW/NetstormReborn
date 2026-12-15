// 실제 Client Gump·표면·배경 자산에서 참가자 버튼 출력과 클립을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {HudPlayerButtonNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {GumpDrawState, GumpPixelTarget, setGumpDrawClip} from '../../webpj/www/render/gump-draw.js';
import {ClientPlayerButtonOutput} from '../src/editor/client-player-button-output.js';

// 실제 화면 클립 안에서만 버튼 배경과 내부 색을 출력한다.
test('참가자 버튼 출력은 실제 Gump 좌표와 표면 클립을 사용한다', t => {
    const {app} = netstormEditorClientScene(t); app._ensureClientChatInitialized();
    const production = {session: null, panel: new ProductionMaintenancePanel(), maintenance: null, ui: null, worldBound: false};
    app._campaignProduction = production;
    try {
        app._createCampaignProductionHud(production);
        const root = app._clientGump, node = new HudPlayerButtonNode();
        const token = root.allocateDerived(node, () => 0, (current, flags) => root.lifetime().deleteScalar(current, flags));
        root.factory().construct(token, 2, 16, 15, 1); root.attach(token, 10, 10, root.createState().entries[0], 0);
        node.untouchedC0 = 42; node.value = 0; node.pressed = 0;
        const fort = app._gameAssets.find('fortGump').block + 70;
        const read = address => ({0x5ca924: 1, 0x5ca920: fort, 0x5411c8: fort}[address]);
        const output = new ClientPlayerButtonOutput(root, production.ui.borrowNsInfoParts().background, app._gameAssets, app._surfaceStorage, app._clientPaletteScreen, read);
        const width = app._layout.logicalWidth, height = app._layout.logicalHeight, state = new GumpDrawState();
        setGumpDrawClip(state, {left: 10, top: 10, right: 18, bottom: 25});
        const pixels = new Uint8Array(width * height).fill(255), target = new GumpPixelTarget(pixels, width, height, state);
        output.draw(token, target, state);
        assert.equal(pixels[15 * width + 15], 42); assert.equal(pixels[15 * width + 19], 255);
        // 활성 표식도 현재 TYPE의 L 프레임과 같은 클립을 통해 실제 SHP로 출력한다.
        setGumpDrawClip(state, {left: 0, top: 0, right: width, bottom: height});
        output.draw(token, target, state); const inactive = pixels.slice();
        node.value = 1; output.draw(token, target, state);
        assert.ok(pixels.some((value, index) => value !== inactive[index]));
        root.remove(token);
    } finally { production.ui?.close(); production.hud?.close(); app._campaignProduction = null; }
});
