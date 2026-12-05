// 실제 일반 Login 완료의 Core/Template·참가자 전송/스펠·동맹 입력을 같은 현재 Session에 연결한다.
import {RawOrdinaryBattleStart} from './raw-ordinary-battle-start.js';

// 선택된 실제 콜백만 요구하며 앞선 Core/Player 쓰기를 되돌리지 않는다.
function need(device){if(typeof device!=='function')throw new Error('일반 Login 완료의 실제 장치 미연결');return device;}
// CPP Login::InitializeGeneral의 같은 owner/효과와 현재 metadata getter를 빌린다. World 설치·상태 성공·직접 동맹 적용은 하지 않는다.
export function initializeGeneralBattle(owner,effects,metadata){
    const aux=owner.gameplayGlobals.gameAux(),globals={players:owner.players,options:owner.battleOptions,get server(){return owner.core.processState.server;},get battle(){return owner.core.ownerMode.battle;},get templateOwner(){return owner.playerState.templateOwner;},get battleOwner(){return owner.playerState.battleOwner;},get spellCount(){return aux.savedGeyserCount;},set spellCount(value){aux.savedGeyserCount=value>>>0;},get spellDeadline(){return aux.spellDeadline;},set spellDeadline(value){aux.spellDeadline=value;}};
    return new RawOrdinaryBattleStart(globals,{
        core:()=>owner.coreDataGlobals.read(owner.playerState,Number(owner.core.ownerMode.challenge),{assertion:()=>need(owner.services.ai.assertion)('_myCoreData == &lastKnownCoreData')}),
        writeCore:owner.writeCurrentFortCore,touchFort:(slot)=>owner.templateState.changed(slot),status:effects.status,queueAlliance:effects.queueAlliance,
        gameSeconds:()=>owner.core.processState.now,log:owner.services.player.log,
        broadcastPlayer:(slot)=>{
            for(let target=1;target<9;target++)if(owner.players[target*180+0x50]&1)metadata().sendPlayer(slot,target); // 각 실제 송신 뒤 다음 현재 접속 BYTE와 현재 metadata를 다시 읽는다.
        },
    }).run();
}
