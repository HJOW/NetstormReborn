// CPP UberEditor.inc의 State1/2·3 공통 준비 부모다. 실제 State 정리/Client 물리/전송을 사용하고 최종 State 확정은 호출자에 남긴다.
import { cleanupClientStateWorld } from '../../../webpj/www/core/client-state-world-cleanup.js';
import { prepareNativeEditorEntry } from '../../../webpj/www/core/native-main-menu-state.js';
import { installClientPacketDefaults } from '../../../webpj/www/core/client-campaign-transport.js';
import { resetMissionBattleOptions } from '../../../webpj/www/core/raw-mission-battle-options.js';
import { EditorLocalTransport } from './editor-local-transport.js';
import { clientPacketSources } from './client-packet-sources.js';
import { installNativeConstructionPacketReceivers, bindNativeConstructionPacketReceiver } from '../network/native-construction-packet-receivers.js';
import { installNativeCarrierPacketReceivers, bindNativeCarrierPacketReceiver } from '../network/native-carrier-packet-receivers.js';

// 선택된 외부 UI/packet-source 장치는 실제 도달 위치에서만 요구한다. 앞선 정리나 파일 효과를 되돌리지 않는다.
function need(device) { if (typeof device !== 'function') throw new Error('Native Fort 준비의 선택된 실제 장치 누락'); return device; }

// context는 공통 cleanup의 실제 Client owner들과 editor{transport,hooks()}·html·missionOptions를 빌린다.
// devices는 cleanup 장치와 현재 commandGump/bubbleGump·선택된 이전 Battle 통지다. Source 장부는 같은 실제 연결표에 직접 공개한다.
export function prepareNativeFortState(editing, context, devices = {}) {
    if (!context.editor) throw new Error('실제 State1/3 공통 장기 편집 장치 누락');
    const { gameplay, storage, local, players, coreData, connections, client } = context;
    if (editing) prepareNativeEditorEntry(local.state(), local.sourceType(), context.html.text.background, () => storage.ownerMode.battle, devices.leaveBattle);
    // 제품 앱은 모드/UI 부대 수명까지 정리하는 같은 실제 상위 부모를 제공하고 독립 경로는 공통 부모를 직접 사용한다.
    if (devices.cleanupWorld !== undefined) need(devices.cleanupWorld)(0);
    else cleanupClientStateWorld(0, context, devices.cleanup);
    const command = need(devices.commandGump)(); // 전체 cleanup 뒤의 현재 Chat 부모만 선택한다.
    if (command) need(devices.bubbleGump)(command, 0x02000088, 0, 0);
    const editor = context.editor; // cleanup의 루트 교체 뒤 현재 편집 장치를 다시 읽는다.
    if (editor.transport) editor.transport.closeListener();
    editor.transport = new EditorLocalTransport(players.records(), gameplay.server(), need(editor.hooks)(), connections);
    clientPacketSources(connections).publishEditor(editor.transport);
    installClientPacketDefaults(client, editor.transport.dispatch);
    if (storage.usesNativeTransmissionDevices()) {
        installNativeConstructionPacketReceivers(client, editor.transport.dispatch); const transport = editor.transport; // Login 없는 Native Fort도 Session 대여 전 실제 같은 Client8F를 설치한다.
        transport.bindConstructionPacketReceiver = type => bindNativeConstructionPacketReceiver(transport.dispatch, type); // 생성 시 선택한 같은 wire/표의 F만 대여한다.
        installNativeCarrierPacketReceivers(client, transport.dispatch);
        transport.bindCarrierPacketReceiver = type => bindNativeCarrierPacketReceiver(transport.dispatch, type); // 같은 Fort 전송의 Carrier15F를 대여한다.
    }
    editor.transport.open(gameplay.gameServerPort().value);
    storage.ownerMode.fort = true; gameplay.player.fortMode = true;
    if (editing) {
        gameplay.world.editor = 1; gameplay.world.missionPost = true;
        gameplay.fortKeepGenus().value = 0xffffffff; gameplay.fullDeck().value = 1;
    }
    gameplay.server().value = true; gameplay.boss().value = true;
    coreData.select(gameplay.player, 0, 1, 1);
    gameplay.camera().initializeNativeRenderer(client.screenWidth(), client.screenHeight(), gameplay.worldCells().value, context.kencloud.worldRedraw(), gameplay.mapRevision());
    storage.chunks.reset(); storage.chunks.mode = 1;
    resetMissionBattleOptions(context.missionOptions);
    // 정리 중 미리 만든 HUD는 기본 옵션을 쓴 뒤 현재 다리 칸을 다시 맞춘다.
    if (devices.syncProductionOptions !== undefined) need(devices.syncProductionOptions)();
    gameplay.stateAuxFC4().value = 0;
}
