// 실제 Netstorm Client/Renderer/Gump/HUD를 Native Editor 준비와 연결한다. DOM/창/게임 루프는 시작하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { samePointer } from '../../webpj/www/core/raw-player-core-data.js';
import { makeNetstormEditorClient } from '../../webpj/www/editor/netstorm-editor-client.js';
import { prepareNativeFortState } from '../../webpj/www/editor/native-fort-state.js';
import { makePreparedEditorClientServices } from '../../webpj/www/editor/prepared-editor-client-services.js';
import { clientPacketSources } from '../../webpj/www/editor/client-packet-sources.js';
import { netstormEditorClientScene as scene } from './netstorm-editor-client-support.mjs';

test('미설치 앱은 실제 장기 자료를 임의로 만들지 않고 편집 어댑터 구성을 거부한다', () => {
    const app = new Netstorm(); assert.throws(() => makeNetstormEditorClient(app, null), /Editor owner/); assert.throws(() => makeNetstormEditorClient(app, {}), /공통 수명/); assert.equal(app._clientPlayers, null);
    app._initializeClientRuntime(false); const records = app._clientPlayers.records(); assert.throws(() => makeNetstormEditorClient(app, {}), /표면\/Kernel/); assert.equal(app._clientPlayers.records(), records);
});

test('실제 앱 편집 어댑터는 같은 Client와 실제 전체 정리/새 HUD/전송/카메라를 사용한다', (t) => {
    const s = scene(t), { app, context: c, devices, editor } = s, records = app._clientPlayers.records();
    c.local.state().current[0] = 1; c.local.state().phase[0] = 3;
    assert.equal(c.players, app._clientPlayers); assert.equal(c.storage, app._surfaceStorage); assert.equal(c.spGlobals, app._clientSp); assert.equal(c.client.chatWindowGlobals(), app._clientChatWindows); assert.equal(c.missionOptions, app._clientGameplay.battleOptionsOwner());
    prepareNativeFortState(true, c, devices);
    assert.notEqual(app._clientPlayers.records(), records); assert.ok(app._campaignProduction); assert.ok(app._campaignProduction.ui); assert.equal(app._campaignWorld, null); assert.equal(app._surfaceStorage.borrowed, false); assert.equal(editor.transport.clientAlive, true);
    assert.equal(clientPacketSources(app._clientConnections).resolve(editor.transport.client).device, editor.transport); assert.ok(samePointer(c.coreData.current, c.players.records().subarray(288, 298))); assert.equal(c.gameplay.world.editor, 1); assert.equal(c.gameplay.world.missionPost, true);
    const services = makePreparedEditorClientServices(c, app._campaignSharedServices()); assert.equal(services.chatGlobals, app._clientChatWindows); assert.equal(services.soundNames, app._clientSoundNames); assert.equal(services.localLogin, undefined); assert.equal(services.deferInstallation, true);
    assert.equal(c.client.screenWidth(), 1280); app._layout.logicalWidth = 1024; assert.equal(c.client.screenWidth(), 1024); app._layout.logicalWidth = 1280;
});

test('실제 앱의 State3 준비도 같은 부모를 쓰며 이전 Editor listener와 양끝을 반납한다', (t) => {
    const { app, context: c, devices, editor } = scene(t); c.local.state().current[0] = 2; prepareNativeFortState(true, c, devices); const old = editor.transport, oldRecords = c.players.records();
    c.local.state().current[0] = 3; prepareNativeFortState(false, c, devices);
    assert.notEqual(c.players.records(), oldRecords); assert.notEqual(editor.transport, old); assert.equal(old.clientAlive, false); assert.equal(old.listenerAlive, false); assert.equal(editor.transport.clientAlive, true); assert.equal(app._campaignWorld, null); assert.equal(c.gameplay.world.editor, 0); old.dispose();
});

test('Battle14의 실제 World가 없으면 앞단 출처/배경 효과만 남기고 앱 전체 정리 전에 실패한다', (t) => {
    const { context: c, devices } = scene(t), records = c.players.records(); c.local.state().current[0] = 1; c.local.state().phase[0] = 14; c.storage.ownerMode.battle = true; c.html.text.background.fill(0x55);
    assert.throws(() => prepareNativeFortState(true, c, devices), /이전 Battle 실제 World 누락/); assert.equal(c.players.records(), records); assert.equal(c.html.text.background[0], 0); assert.equal(c.html.text.background[1], 0x55); assert.equal(c.editor.transport, null);
});
