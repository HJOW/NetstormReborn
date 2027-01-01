// Native 편집 준비 시험에서 실제 같은 Client 장기 owner와 원본 PATCH 자산을 구성한다. UI/시계/오디오 외부 장치는 관측만 한다.
import assert from 'node:assert/strict';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { installNativeFortPacketReceivers } from '../src/network/native-fort-packet-receivers.js'; // 제품의 전체 편집 상태처럼 Native 수신기를 준다. (2027-01-01 E3088 WB-CMAP-1)
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { readData } from '../../webpj/tests/helpers.mjs';
import { CampaignSessionAssets } from '../../webpj/www/core/raw-campaign-session-owners.js';
import { PriestPlacementAssets } from '../../webpj/www/core/priest-placement-assets.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { ClientConnectionGlobals } from '../../webpj/www/core/client-connection-globals.js';
import { ClientConnectionActivityGlobals } from '../../webpj/www/core/client-connection-activity-globals.js';
import { ClientCoreDataGlobals } from '../../webpj/www/core/client-core-data-globals.js';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { ClientChatWindowGlobals } from '../../webpj/www/core/client-chat-window-globals.js';
import { ClientSubscriberGlobals } from '../../webpj/www/core/client-subscriber-globals.js';
import { ClientHtmlWindowGlobals } from '../../webpj/www/core/client-html-window-globals.js';
import { ClientKencloudGlobals } from '../../webpj/www/core/client-kencloud-globals.js';
import { ClientNsInfoGlobals } from '../../webpj/www/core/client-ns-info-globals.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { Kernel } from '../../webpj/www/core/kernel.js';
import { RawChatChannels } from '../../webpj/www/core/raw-chat-channels.js';
import { QuickHelpPopupState } from '../../webpj/www/ui/quick-help-popup-state.js';
import { clientPacketSources } from '../../webpj/www/editor/client-packet-sources.js';

// 보호 자산은 한 번 읽으며 각 Client는 독립된 실제 물리를 소유한다.
const capture = realCaptureAssets(), game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 부모가 사용하는 상태 계산은 모두 실제 모듈이며 UI·소리 효과만 호출 순서를 관측한다.
export function nativeEditorClientScene(t, sourceGame = game, options = {}) {
    const subscribers = new ClientSubscriberGlobals(), gameplay = new ClientGameplayGlobals(subscribers), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals(), connections = new ClientConnectionGlobals(local);
    const players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals(), random = new ClientRandomGlobals(), spGlobals = new ClientSpGlobals(random, () => 1700000000), kernel = new Kernel();
    players.bindCoreData(coreData); players.initialize(() => {}); spGlobals.store().initialize();
    const assets = new CampaignSessionAssets(sourceGame, {}), metadata = new PriestPlacementAssets(sourceGame.typeTable, sourceGame.shapes, assets.loadedTypes), storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: sourceGame, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const clock = { game: 12 }, events = [], chatGlobals = new ClientChatWindowGlobals(), command = { current: null };
    // Native 검사는 ProcessHost 생성 전에 실제 전송 관문을 결합한다.
    if (options.nativeClientDevices) {
        const unused = () => { throw new Error('선택하지 않은 Native 전송'); };
        storage.bindTransmissionDevices({ broadcast: unused, connected: unused, send: unused });
    }
    storage.processes.bindDevices(kernel, clock);
    // 공용 getter의 메서드 계약에 실제 표면의 같은 전역/진단을 빌린다. 물리 사본은 만들지 않는다.
    const surfaceView = { ownerMode: storage.ownerMode, gameAux: () => storage.gameAux, assertDisplay: (...args) => storage.assertDisplay(...args), usesNativeTransmissionDevices: () => storage.usesNativeTransmissionDevices() };
    const client = {
        paused: () => false, popGamePause: () => { events.push('resume'); }, resetGameClock: () => { clock.game = 0; events.push('clock'); }, wallSeconds: () => 42, interpretStateOptions: () => { events.push('options'); },
        gameplayGlobals: () => gameplay, surfaceStorage: () => surfaceView, playerRecords: () => players, connectionGlobals: () => connections, localStateGlobals: () => local, connectionActivityGlobals: () => activity,
        chatWindowGlobals: () => chatGlobals, currentSubscriber: () => 0, menu: () => { throw new Error('선택되지 않은 실제 Chat UI'); }, screenWidth: () => 1280, screenHeight: () => 720,
    };
    const context = {
        subscribers, gameplay, local, activity, connections, players, coreData, random, spGlobals, kernel, storage, currentStorage: storage, client, sp: spGlobals.store(), templates: new CampaignTemplateStorage(),
        chat: new RawChatChannels(new Uint8Array(4800), () => 0), html: new ClientHtmlWindowGlobals(), popupState: new QuickHelpPopupState(), nsInfo: new ClientNsInfoGlobals(), kencloud: new ClientKencloudGlobals(), gameTime: () => clock.game,
        audio: { popMute: () => { events.push('mute'); }, writeSongEndBits: (bits) => { events.push(['song', bits]); }, startScene: (battle) => { events.push(['music', battle]); }, sounds: () => ({ stopLoops: () => { events.push('stop'); } }) },
        editor: { transport: null, hooks: () => ({ now: () => 42, record: () => { events.push('record'); }, terminate: () => { events.push('terminate'); }, close: () => { events.push('close'); }, release: () => { events.push('release'); } }) }, missionOptions: new Uint8Array(87).fill(0xa5),
    };
    const devices = {
        installNativePacketReceivers: installNativeFortPacketReceivers,
        cleanup: { cancelInitialCursor: () => { events.push('cursor'); }, refreshSp: () => { events.push('sp'); }, selectCursor: () => { events.push('selectCursor'); }, killGumps: () => { events.push('kill'); }, cleanupGumps: () => { events.push('cleanup'); }, replaceUber: () => { events.push('uber'); } },
        commandGump: () => command.current, bubbleGump: (...args) => { events.push(['bubble', ...args]); },
    };
    const sources = clientPacketSources(connections), publish = sources.publishEditor.bind(sources); // 실제 장부에 공개한 순서만 감싸서 관측한다.
    sources.publishEditor = (source) => { assert.equal(context.editor.transport, source); assert.equal(source.clientAlive, false); events.push('publish'); publish(source); };
    t.after(() => { context.editor.transport?.closeOwnedConnections(); context.editor.transport?.closeListener(); context.editor.transport?.dispose(); assert.equal(storage.borrowed, false); storage.dispose(); });
    return { context, devices, events, sources: sources, command, spGlobals, game: sourceGame };
}
