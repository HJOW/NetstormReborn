// 일반 이탈의 패널티와 저장을 실제 Native Core/Template/File 부모에 연결한다.
import { RawPriestLookup } from '../../../webpj/www/core/raw-priest-lookup.js';
import { RawBattleCompletion } from '../../../webpj/www/core/raw-battle-completion.js';
import { canLeaveBattle } from './raw-battle-can-leave.js';
import { finalizeBattleLeave } from './raw-battle-leave-finalize.js';

// 이탈 판정은 같은 Session의 사제 목록·현재 TYPE/SP와 실제 복합 전송의 exists를 읽는다.
// LAN 전용 판정/패널티는 Electron 안에 두고 공유 Session은 현재 TYPE의 일반 조회만 제공한다.
function canLeaveCurrentBattle(app, world) {
    const session = world.session(), priests = session.priests(), lookup = new RawPriestLookup(priests.pool, priests.priests), game = app._clientGameplay, local = app._clientLocal;
    let gate = null; // 사제/신전/SP 관문을 지난 뒤에만 원문의 같은 종료 판정기를 만든다.
    const completion = () => gate ??= new RawBattleCompletion({ players: app._clientPlayers.records(), options: game.battleOptionsOwner(), alliances: app._clientPlayers.alliances(),
        get battle() { return app._surfaceStorage.ownerMode.battle; }, get missionPost() { return game.world.missionPost; }, get boss() { return game.boss().value; }, get scriptBreak() { return local.scriptBreak().value; }, get loginEnd() { return local.loginEnd().value; } },
        { currentPlayers: () => app._clientPlayers.records(), serverConnection: () => { const wire = session.sharedConnectionTransport(); if (!wire) throw new Error('종료 관문의 실제 서버 연결 조회 미연결'); return wire.exists(9); }, priestDead: owner => session.missionPriestDead(owner) }); // 모든 getter는 같은 현재 물리를 빌린다.
    return canLeaveBattle({ localOwner: () => game.player.battleOwner, findPriest: owner => lookup.find(owner),
        temple: owner => { const rows = app._clientPlayers.records(); return new DataView(rows.buffer, rows.byteOffset, rows.byteLength).getUint32(owner * 180 + 0x7c, true); },
        playerKnown: () => game.player.playerKnown, funds: owner => session.sp(owner),
        templeCost: () => { const type = session.stateType(0x541244), types = session.core().types; if (type >= types.length) throw new RangeError('Leave의 현재 신전 TYPE 물리 범위'); return Math.fround(types[type].cost); },
        groundImmobile: priest => priests.priestState.groundImmobile(priest), teamFinished: () => completion().teamFinished(), flagFinished: mode => completion().flagFinished(mode) });
}

// 알려진 일반 Player의 원격 이탈만 호출한다. Native snapshot은 기존 현재맵 manager/두 모드 관문을 그대로 사용한다.
export function finalizeNetstormBattleLeave(app, network, reason) {
    const world = app._campaignWorld, local = app._clientLocal, game = app._clientGameplay, storage = app._surfaceStorage, core = app._clientCoreData; // 한 동기 호출의 실제 소유자다.
    if (!world) throw new Error('일반 이탈의 실제 World 누락');
    const live = () => { if (app._campaignWorld !== world || app._clientLocal !== local || app._clientGameplay !== game || app._surfaceStorage !== storage || app._clientCoreData !== core) throw new Error('교체한 일반 이탈 소유자'); network.client(); }; // 진단/파일 효과 뒤 새 세대로 쓰지 않는다.
    finalizeBattleLeave(reason, {
        canLeave: () => { live(); return canLeaveCurrentBattle(app, world); }, captureEnd: () => { live(); return local.captureEnd().value; },
        core: () => { live(); return core.read(game.player, Number(storage.ownerMode.challenge), { assertion: line => storage.assertDisplay('_myCoreData == &lastKnownCoreData', '\\Ns\\O\\Player.cpp', line) }); },
        templateOwner: () => { live(); return game.player.templateOwner; }, localOwner: () => { live(); return game.player.battleOwner; },
        writeCore: slot => { live(); network.saveFortCoreData(slot); }, changed: slot => { live(); network.notifyFortTemplate(slot); },
        status: (...args) => { live(); app._campaignLoginServices().status(...args); }, snapshot: () => { live(); network.saveCurrentFort(false); },
    });
}
