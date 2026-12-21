// CPP ClientMetaPacketReceivers의67h 전체로 현재 Client의87BYTE·CS·파생값을 같은 순서로 갱신한다.
import { receiveStateBattleOptions } from '../../../webpj/www/core/raw-mission-client-packets.js';
import { updateMissionOptionSupplyRange, missionOptionTypeCost, missionOptionRefundPercent } from '../../../webpj/www/core/raw-mission-battle-options.js';
import { receiveNativeMetaBattleOptions } from './native-meta-battle-options.js';

// 선택된 현재 UI만 요구한다. Session이나 지난 Front를 캡처하지 않는다.
function menuCall(client, method, message) { const menu = client.menu(); if (typeof menu?.[method] !== 'function') throw new Error(message); return menu[method](); }

// 현재 Client의 전체67h 수신이다. 콜백 뒤에도 사용 위치마다 현재 owner를 다시 조회한다.
export function receiveClientMetaBattleOptions(client, sender, packet) {
    const game = client.gameplayGlobals(), local = client.localStateGlobals(), storage = client.surfaceStorage(), challenge = client.challengeGlobals();
    receiveStateBattleOptions(sender, packet, {
        options: game.battleOptionsOwner(), get challenge() { return challenge.current; },
        get battle() { return storage.ownerMode.battle; }, get mission() { return game.world.missionPost; }, get saved() { return local.savedGame().value; },
        setValue: value => { game.gameAux().refundPercent = value; },
    }, {
        assertion: expression => client.surfaceStorage().assertDisplay(expression, '.\\State.cpp', 0xd51),
        challengeOptions: (_sender, bytes) => receiveNativeMetaBattleOptions(client.challengeGlobals(), bytes, {
            owner: () => client.gameplayGlobals().player.battleOwner, log: text => client.writeDiagnosticLog(9, text),
            guySound: () => client.worldAudio().sounds().playByName('guy.wav', 0, 0, 0, 0, 0),
            refreshInfo: () => menuCall(client, 'refreshNativePacketInfo', '메타 수신의 현재 NSInfo UI 없음'),
        }),
        range: () => { const current = client.gameplayGlobals(), ranges = current.manaRanges(), energy = current.energy; updateMissionOptionSupplyRange(current.battleOptionsOwner(), new Uint32Array(ranges.buffer, ranges.byteOffset, ranges.length), current.manaRadius(), { get bits() { return energy.radiusSquaredBits; }, set bits(value) { energy.radiusSquaredBits = value; } }); },
        cost: () => client.missionGeyserCapacity(missionOptionTypeCost(client.gameplayGlobals().battleOptionsOwner())),
        storeCost: cost => { const current = client.surfaceStorage(), type = client.gameplayGlobals().gameAux().geyserType; if (type >= current.types.length) throw new RangeError('메타67h 현재 비용 TYPE 물리 범위'); current.types[type].cost = cost; },
        currentValue: () => missionOptionRefundPercent(client.gameplayGlobals().battleOptionsOwner()),
        reconnect: () => menuCall(client, 'recreateNativePacketHud', '67h 현재 HUD 재생성 UI 없음'),
    });
}

// 기존 공통 송신 observer의 NULL/함수 정체성을 그대로 보존하고 현재 Client에 고정entry004b4900을 등록한다.
export function installClientMetaBattleOptionsReceiver(client, dispatch) {
    dispatch.version(0x67, 1, 0); dispatch.requireLength(0x67, 0xffff);
    dispatch.registerCanonicalDirect(0x67, 0x004b4900, (sender, _connection, packet) => receiveClientMetaBattleOptions(client, sender, packet));
}
