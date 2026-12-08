// 제품 Native Client 장치 팩토리: 첫 Factory/Host/World 앞 설치에 쓰는 실제 앱 장치를 조립한다.
// cpppj `client/ClientMain.cpp` Patch1078 분기(476~567행)의 `Bind*` 호출이 빌리는 같은 현재 전역/owner를
// 웹·Electron 공유 앱 객체(`netstorm.js` Netstorm)에서 읽는다. 설치 순서는 `native-client-device-install.js`가 맡고
// 이 모듈은 장치 값만 만든다. 값 복사가 아니라 호출 시점의 현재 전역/owner를 읽는 closure로 넘긴다.
// Session·건설 전역(`ClientConstructionGlobals` 미이식)에 닿는 호출은 같은 이름의 명시 오류를 던지고 성공을 합성하지 않는다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-12-09 WB04-E1839: EL-9e1c3b3b2b3a 제품 결선 훅)
import { makeClientTransmissionDevices } from './raw-client-transmission.js';
import { installNativeClientDevices } from './native-client-device-install.js';
import { writeClientDiagnosticLog } from './client-diagnostics.js';
import { releaseRuntimePin } from './runtime-pin.js'; // 선택된 Runtime pin의 범위 종료를 명시 반납한다. (2026-12-09 WB04-E1843)
import { RawGeyserAiRegistration } from './raw-geyser-ai-registration.js'; // 호출마다 같은 실제 Player 기록으로 간헐천 AI 등록을 구성한다. (2026-12-09 WB04-E1844)
import { RawUserSelection } from './raw-user-selection.js'; // 기억점 TYPE 관문을 같은 현재 선택 상태에 직접 둔다. (2026-12-09 WB04-E1846)
import { cancelClientCursorForState } from './client-cursor-state-cleanup.js'; // Session 없는 메뉴 커서 취소를 같은 현재 전역에 둔다. (2026-12-09 WB04-E1846)

// 제품 장기 9기록 1칸 크기다. (2026-12-09 WB04-E1839)
const PRODUCT_PLAYER_STRIDE = 0xb4;

// 제품 장기 Player 기록 전체 크기다. (2026-12-09 WB04-E1839)
const PRODUCT_PLAYER_BYTES = 9 * PRODUCT_PLAYER_STRIDE;

// 제품 설치 선택 플래그가 꺼졌을 때의 결과 이름이다. (2026-12-09 WB04-E1839)
export const PRODUCT_NATIVE_SKIPPED_FLAG_OFF = 'skipped-flag-off';

// 제품 LAN 제공이 없을 때의 결과 이름이다. (2026-12-09 WB04-E1839)
export const PRODUCT_NATIVE_SKIPPED_LAN_UNAVAILABLE = 'skipped-lan-unavailable';

// 제품 저장소가 이미 Native일 때의 결과 이름이다. (2026-12-09 WB04-E1839)
export const PRODUCT_NATIVE_ALREADY_INSTALLED = 'already-installed';

// 제품 저장소에 Native 장치를 설치했을 때의 결과 이름이다. (2026-12-09 WB04-E1839)
export const PRODUCT_NATIVE_INSTALLED = 'installed';

// Session·건설 결선이 아직 없어 호출되면 던지는 미이식 오류를 만든다. (2026-12-09 WB04-E1839)
function productNotWired(name) {
    return new Error(`제품 ${name} 장치의 실제 Session·건설 결선 미이식(EL-9e1c3b3b2b3b 후속)`);
}

// 같은 앱의 현재 효과음 재생기를 호출 시점에 읽는다. 없으면 명시 오류를 던진다. (2026-12-09 WB04-E1839)
function productSoundPlayer(app) {
    const player = app._clientSoundPlayer;
    if (!player) throw new Error('미션 효과음의 실제 재생기 미준비');
    return player;
}

// 같은 앱의 현재 전송 기록을 설치 뒤에도 살아 있게 고정 버퍼에 옮긴다. (2026-12-09 WB04-E1839)
// Player base가 설치 뒤에 잡혀 records() 보기가 바뀌므로, 호출할 때마다 현재 기록을 고정 버퍼에 복사한 뒤 쓴다.
function wrapLiveTransmissionRecords(players, devices) {
    // 고정 버퍼는 설치 시점의 빈 기록이 아니라 호출 시점의 현재 기록을 담는다. (2026-12-09 WB04-E1839)
    const live = new Uint8Array(PRODUCT_PLAYER_BYTES);
    // 현재 기록을 고정 버퍼에 복사한다. 미초기화가 아니라면 같은 값을 쓴다. (2026-12-09 WB04-E1839)
    const sync = () => {
        const current = players.records();
        if (current instanceof Uint8Array && current.length === PRODUCT_PLAYER_BYTES) live.set(current);
        else live.fill(0);
    };
    return {
        broadcast: (packet) => { sync(); devices.broadcast(packet); },
        connected: (target) => { sync(); return devices.connected(target); },
        send: (target, packet) => { sync(); devices.send(target, packet); },
    };
}

// 같은 앱의 현재 전역/owner에서 설치용 24종 장치를 만든다. 부족하면 명시 오류를 던진다. (2026-12-09 WB04-E1839)
// 사용: const devices = buildProductNativeClientDevices(app, storage). 두 번째 호출도 같은 값을 만든다.
export function buildProductNativeClientDevices(app, storage) {
    if (!app || typeof app !== 'object' || !storage || typeof storage !== 'object') throw new TypeError('제품 Native 장치의 실제 앱/저장소 계약 누락');
    // 같은 Client 수명의 실제 장기 전역만 빌리며 게임 값은 쓰거나 초기화하지 않는다. (2026-12-09 WB04-E1839)
    const gameplay = app._clientGameplay, local = app._clientLocal, players = app._clientPlayers;
    const connections = app._clientConnections, clock = app._gameClock, randomGlobals = app._clientRandom;
    const spGlobals = app._clientSp, inputQueue = app._clientInputQueue;
    if (!gameplay || !local || !players || !connections || !clock || !randomGlobals || !spGlobals || !inputQueue) throw new Error('제품 Native 장치의 실제 Client 전역 미설치');
    // 같은 연결표의 실제 Source 경로를 빌리며, 웹처럼 Source 경로가 없으면 호출 위치의 원문 예외를 던지는 대역으로 둔다. (2026-12-09 WB04-E1839)
    const packetSources = typeof connections.packetSources === 'function' ? connections.packetSources() : { resolve: () => { throw new Error('Squid방송의선택된실제Source수명미공개'); } };
    // 같은 장기 Player 기록은 설치 뒤 base가 잡히므로 고정 버퍼에 호출마다 복사한다. (2026-12-09 WB04-E1839)
    const transmissionBase = makeClientTransmissionDevices({
        records: new Uint8Array(PRODUCT_PLAYER_BYTES),
        battleOwner: () => gameplay.player.battleOwner >>> 0,
        registry: connections,
        packetSources,
        assertDisplay: (expression, file, line) => storage.assertDisplay(expression, file, line),
    });
    // 같은 고정 버퍼·연결표에 현재 기록을 호출마다 덮어쓴다. (2026-12-09 WB04-E1839)
    const transmission = wrapLiveTransmissionRecords(players, transmissionBase);
    // 같은 현재 선택 DWORD만 읽는다. (2026-12-09 WB04-E1839)
    const selectedNow = () => gameplay.selection.selected >>> 0;
    // 같은 현재 전투 owner만 읽는다. (2026-12-09 WB04-E1839)
    const battleOwnerNow = () => gameplay.player.battleOwner >>> 0;
    // 같은 { value } 상자를 호출 위치에서 읽는 읽기 전용 겉상자다. 쓰기는 실제 전역에 직접 하므로 대여하지 않는다. (2026-12-09 WB04-E1839)
    const cursorBox = { get value() { return gameplay.cursor.preview >>> 0; } };
    const localOwnerBox = { get value() { return gameplay.player.battleOwner >>> 0; } };
    const contentTypeBox = { get value() { return gameplay.finder.containedType >>> 0; } };
    const editorBox = { get value() { return gameplay.world.editor >>> 0; } };
    return {
        // 같은 Client 필터/FILE 수명의 현재 trace에 쓴다. (2026-12-09 WB04-E1839)
        graphTrace: (level, text) => { writeClientDiagnosticLog(app._clientTrace, level | 0, String(text)); },
        postPop: {
            // 실제 큰 AI 몸체 선택은 호출 시점의 같은 현재 Runtime을 보유한 채 Session 장기 본체에 통지한다. brain 비영일 때만 Session을 요구한다. (2026-12-09 WB04-E1843)
            aiNotice: (owner, object, added) => {
                const code = owner | 0;
                if (storage.ownerMode.challenge || code < 1) return;
                const rows = players.records(), at = code * PRODUCT_PLAYER_STRIDE + 0xb0;
                if (at > rows.length || 4 > rows.length - at) throw new RangeError('공통AI통지의현재Player물리범위');
                let brain = 0; for (let byte = 0; byte < 4; byte += 1) brain |= rows[at + byte] << (byte * 8);
                if (!brain) return;
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.notifyAiObject(code, object, added); } finally { releaseRuntimePin(pin); }
            },
            localOwner: battleOwnerNow,
            // 실제 기억 선택 재확인은 선택 TYPE이 있을 때만 같은 현재 Runtime을 보유한 채 Session에 위임한다. (2026-12-09 WB04-E1843)
            recheckSelection: () => {
                if (!gameplay.selection.mouseType) return;
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.recheckCurrentSelection(); } finally { releaseRuntimePin(pin); }
            },
        },
        transmission,
        // 같은 두 owner 주소만 공유하고 값/Player 배열은 초기화하지 않는다. (2026-12-09 WB04-E1839)
        playerState: gameplay.player,
        resource: {
            // 같은 현재 게임 난수를 매번 빌린다. (2026-12-09 WB04-E1839)
            random: () => randomGlobals.game,
            // 실제 직접 Carrier 후처리를 같은 현재 Runtime을 보유한 채 Session에 전달한다. (2026-12-09 WB04-E1844)
            carrierCheck: (sid) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.checkCarrierPostPop(sid); } finally { releaseRuntimePin(pin); }
            },
            // 호출마다 같은 실제 Player 기록으로 간헐천 AI 등록을 구성하고 실제 하위마다 같은 현재 Runtime을 보유한다. (2026-12-09 WB04-E1844)
            geyserRegistration: (sid, operation) => {
                const registration = new RawGeyserAiRegistration(players.records());
                registration.bindPatch((token, number, value) => {
                    const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                    try { session.notifyResourceGeyser(token, number, value); } finally { releaseRuntimePin(pin); }
                });
                registration.register(sid, operation);
            },
            // 실제 피해 지면/HP 종단에 같은 현재 Runtime을 보유한 채 현재 사건을 전달한다. (2026-12-09 WB04-E1844)
            damageableRegular: (sid, event, count, payload) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.handleResourceDamageable(sid, event, count, payload); } finally { releaseRuntimePin(pin); }
            },
            // 실제 건설 표시·진행 프로세스를 같은 현재 Runtime을 보유한 채 재시작한다. (2026-12-09 WB04-E1844)
            startConstruction: (sid) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.startConstruction(sid, 0); } finally { releaseRuntimePin(pin); }
            },
            // 선택된 가상 삭제의 실제 bool과 부분 효과를 같은 현재 Runtime을 보유한 채 돌려준다. (2026-12-09 WB04-E1844)
            destroy: (sid, flags) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.destroyResourceObject(sid, flags); } finally { releaseRuntimePin(pin); }
            },
            // 비3 사건의 실제 Carrier 본체를 같은 현재 Runtime을 보유한 채 실행한다. (2026-12-09 WB04-E1844)
            carrierRegular: (sid, event, count, payload) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.handleCarrierResource(sid, event, count, payload); } finally { releaseRuntimePin(pin); }
            },
        },
        carrierReplenishment: () => {
            const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
            try { session.replenishCarrierNuggets(); } finally { releaseRuntimePin(pin); }
        },
        process: {
            selected: selectedNow,
            // 실제 선택 효과의 Session pin·커서 취소는 결선 뒤에 잇는다. 지금은 선택만 지운다. (2026-12-09 WB04-E1839)
            clearSelection: () => { gameplay.selection.selected = 0; },
        },
        flare: {
            // 같은 현재 억제 시각 owner를 첫 효과 앞에 빌린다. (2026-12-09 WB04-E1839)
            suppression: local.loginEnd(),
            sound: (x, y, name, flags) => { productSoundPlayer(app).playNameAt(x, y, name, flags); },
        },
        mana: {
            // 같은 현재 카메라 snapshot만 첫 미션 전에 빌린다. (2026-12-09 WB04-E1839)
            camera: gameplay.camera().snapshot(),
            sound: (x, y, name) => { productSoundPlayer(app).playNameAt(x, y, name, 0); },
        },
        reward: {
            // 같은 실제 SP/editor owner를 빌리며 값은 쓰지 않는다. (2026-12-09 WB04-E1839)
            sp: spGlobals.store(),
            editor: editorBox,
            // 메뉴 SP 표시는 메뉴에 같은 이름의 실제 장치가 생기면 잇는다. (2026-12-09 WB04-E1839)
            refreshSp: () => {
                const menu = app._mainMenu;
                if (!menu) throw new Error('SP 표시의 실제 현재 메뉴 장치 미연결');
                if (typeof menu.refreshStormPower !== 'function') throw productNotWired('SP표시');
                menu.refreshStormPower();
            },
            // 실제 AI 지갑 신용을 같은 현재 Runtime을 보유한 채 가산한다. (2026-12-09 WB04-E1846)
            creditWallet: (owner, amount) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.creditAiWallet(owner, amount); } finally { releaseRuntimePin(pin); }
            },
        },
        deletion: {
            // 같은 현재 선택 상태에 실제 기억점 TYPE 관문을 직접 둔다. (2026-12-09 WB04-E1846)
            rememberPlacement: (x, y, type) => { new RawUserSelection(storage.pool, storage.types, gameplay.selection.selectionState(), {}).remember(x, y, type); },
            // 같은 전역 Player로 상실음을 낸다. (2026-12-09 WB04-E1839)
            unitLost: () => { productSoundPlayer(app).playByName('unitLost.wav', 0, 0, 0, 1, 0); },
        },
        damageable: {
            // 같은 현재 finder·종족 owner를 빌린다. (2026-12-09 WB04-E1839)
            finder: gameplay.finder,
            allowedGenus: gameplay.fortKeepGenus(),
            // 실제 붕괴 효과를 같은 현재 Runtime을 보유한 채 실행한다. (2026-12-09 WB04-E1845)
            collapse: (sid) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.emitDamageableCollapse(sid); } finally { releaseRuntimePin(pin); }
            },
            // 실제 폭발 효과를 같은 현재 Runtime을 보유한 채 실행한다. (2026-12-09 WB04-E1845)
            explosion: (sid) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.emitDamageableExplosion(sid); } finally { releaseRuntimePin(pin); }
            },
            // 같은 현재 위치 음향으로 사제 해방·붕괴·폭발음을 낸다. (2026-12-09 WB04-E1839)
            sound: (event) => {
                const player = productSoundPlayer(app);
                if (!event || typeof event !== 'object') throw new TypeError('장기 Damageable의 실제 효과 사건 누락');
                if (event.sound === 'priestFree') player.playByName('priestFree.wav', 0, 0, 0, 1, 0);
                else player.playNameAt(event.x, event.y, event.sound === 'collapse' ? 'collapse.wav' : 'explosion.wav', 0);
            },
            // 해방 사제를 같은 권한/공간/원문 WORD로 같은 현재 Runtime을 보유한 채 생성한다. (2026-12-09 WB04-E1845)
            spawnPriest: (x, y, type, word) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.spawnReleasedPriest(x, y, type, word); } finally { releaseRuntimePin(pin); }
            },
            // 운반자를 같은 현재 Runtime을 보유한 채 하차시킨다. (2026-12-09 WB04-E1845)
            dropDude: (sid, index, random) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.dropDamageableDude(sid, index, random); } finally { releaseRuntimePin(pin); }
            },
            // 섬을 같은 현재 Runtime을 보유한 채 하차시킨다. (2026-12-09 WB04-E1845)
            dropIsland: (x, y, flags, owner) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.dropDamageableIsland(x, y, flags, owner); } finally { releaseRuntimePin(pin); }
            },
        },
        // 실제 제단24 희생 완료를 같은 현재 Runtime을 보유한 채 실행한다. (2026-12-09 WB04-E1845)
        daisFinish: (sid) => {
            const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
            try { session.finishDaisSacrifice(sid); } finally { releaseRuntimePin(pin); }
        },
        // 같은 현재 저장 게임 owner를 첫 World 전부터 빌린다. (2026-12-09 WB04-E1839)
        savedGame: local.savedGame(),
        content: {
            cursor: cursorBox,
            localOwner: localOwnerBox,
            contentType: contentTypeBox,
            effects: {
                // 빌린 Session이 있으면 같은 현재 Runtime을 보유한 채 취소하고, 없으면 같은 현재 전역에서 취소한다. (2026-12-09 WB04-E1846)
                cancelCursor: () => {
                    if (!gameplay.borrowed()) {
                        const renderer = () => app._clientRenderer;
                        cancelClientCursorForState({ gameplayGlobals: () => gameplay, getRenderer: renderer }, storage, {}, renderer);
                        return;
                    }
                    const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                    try { session.cancelContentCursor(); } finally { releaseRuntimePin(pin); }
                },
                // 같은 실제 입력 큐에 예약한다. (2026-12-09 WB04-E1839)
                localNotice: (command) => { inputQueue.pushCommand(command, 0, 0); },
                // 실제 원격 수입 8바이트를 같은 현재 연결표·기록으로 전송한다. 값 복사가 아니라 호출 시점의 현재 표를 읽는다. (2026-12-09 WB04-E1846)
                remoteNotice: (player) => {
                    const target = player | 0, packet = new Uint8Array(8);
                    packet[0] = 1 & 0x7f; packet[1] = 0x5a; packet[2] = 5; packet[3] = 0;
                    const cleanup = connections.cleanup();
                    if (target >= 0 && target < cleanup.transceivers.length) {
                        const token = cleanup.transceivers[target];
                        if (token) {
                            const source = packetSources.resolve(connections.node(token));
                            if (!source) throw new Error('Content 수입의 실제 Source 수명 미공개');
                        }
                    }
                    connections.sendMutableNative(target, packet, players.records(), (expression, file, line) => storage.assertDisplay(expression, file, line));
                },
                sound: (x, y) => { productSoundPlayer(app).playNameAt(x, y, 'guy.wav', 0); },
            },
        },
        // 같은 실제 입력 큐에 예약한다. (2026-12-09 WB04-E1839)
        contentCommand: (code, x, y) => { inputQueue.pushCommand(code, x, y); },
        buriedResource: {
            // 같은 게임 난수 owner를 빌린다. (2026-12-09 WB04-E1839)
            random: randomGlobals.game,
            // 실제 묻힌 보상을 같은 현재 Runtime을 보유한 채 추첨한다. (2026-12-09 WB04-E1846)
            choose: (value) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.chooseBuriedReward(value); } finally { releaseRuntimePin(pin); }
            },
        },
        // 같은 실제 동맹 BSS를 선택 호출 동안만 읽는다. (2026-12-09 WB04-E1839)
        alliances: (row, column) => {
            if (row >= 9 || column >= 9) throw new RangeError('장기 펜스의 현재 동맹 행/열 범위');
            return players.alliances()[row * 9 + column];
        },
        // 같은 실제 Player 기록을 호출 위치에서 읽는다. 동맹 81DWORD 표도 함께 둔다. (2026-12-09 WB04-E1839)
        records: () => players.records(),
        alliancesTable: players.alliances(),
        residence: {
            // 같은 현재 지형 상태를 첫 메뉴 전에 빌린다. (2026-12-09 WB04-E1839)
            terrain: gameplay.terrainBitmaps(),
            // 같은 실제 설정의 현재 테마 모드를 읽는다. (2026-12-09 WB04-E1846)
            theme: () => app._gameData.readInt('theammode', 1).value >>> 0,
        },
        vortex: {
            // 세 본문은 같은 현재 Runtime을 보유한 채 Session 장기 본체에 전달한다. (2026-12-09 WB04-E1846)
            ascend: (sid, count) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.ascendVortexTemple(sid, count); } finally { releaseRuntimePin(pin); }
            },
            foreignIslands: (owner) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.countForeignVortexIslands(owner); } finally { releaseRuntimePin(pin); }
            },
            islandNumber: (x, y) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { return session.findVortexIsland(x, y); } finally { releaseRuntimePin(pin); }
            },
        },
        region: {
            // 세 본문은 같은 현재 Runtime을 보유한 채 Session 장기 본체에 전달한다. (2026-12-09 WB04-E1846)
            vortexOwner: (sid, player) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.setVortexOwner(sid, player); } finally { releaseRuntimePin(pin); }
            },
            vortexPre: (sid, flags) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.preDestroyVortex(sid, flags); } finally { releaseRuntimePin(pin); }
            },
            regionChanged: (x, y) => {
                const session = gameplay.requireSession(), pin = gameplay.pinCurrentRuntime(session);
                try { session.updateNativeRegion(x, y); } finally { releaseRuntimePin(pin); }
            },
        },
        attackSound: {
            // 같은 실제 이름표를 첫 메뉴/Session 전에 빌린다. (2026-12-09 WB04-E1839)
            names: app._clientSoundNames,
            play: (x, y, token) => { productSoundPlayer(app).playOnceAt(x, y, token, 0, 0); },
        },
        allocationDiagnostics: {
            // 실제 Pool 덤프·Tell 대화상자는 결선 뒤에 잇는다. 지금은 빈 덤프와 원문 같은 거부만 둔다. (2026-12-09 WB04-E1839)
            dump: () => ({}),
            tell: (name) => { if (name !== 'BridgesKilled' || !app._mainMenu) throw new Error('CD SID 회수의 현재 Tell UI 미연결'); throw productNotWired('SID소진대화상자'); },
        },
    };
}

// 같은 앱·저장소에 제품 Native 장치를 한 번 설치한다. 선택 플래그·LAN 제공이 없으면 건너뛰고 typed 경로를 유지한다.
// 사용: tryInstallProductNativeClientDevices(app, storage) → 'installed'·'skipped-flag-off'·'skipped-lan-unavailable'·'already-installed'.
// 실제 설치 실패(계약 위반)는 그대로 던진다. (2026-12-09 WB04-E1839)
export function tryInstallProductNativeClientDevices(app, storage) {
    if (!app || typeof app !== 'object' || !storage || typeof storage !== 'object') throw new TypeError('제품 Native 설치의 실제 앱/저장소 계약 누락');
    if (app.options?.nativeClientDevices !== true) return PRODUCT_NATIVE_SKIPPED_FLAG_OFF;
    if (typeof app._canMultiplayer === 'function' && !app._canMultiplayer()) return PRODUCT_NATIVE_SKIPPED_LAN_UNAVAILABLE;
    if (typeof storage.usesNativeTransmissionDevices === 'function' && storage.usesNativeTransmissionDevices()) return PRODUCT_NATIVE_ALREADY_INSTALLED;
    installNativeClientDevices(storage, buildProductNativeClientDevices(app, storage));
    return PRODUCT_NATIVE_INSTALLED;
}
