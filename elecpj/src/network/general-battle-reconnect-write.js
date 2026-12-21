// CPP Session::Impl::WriteReconnect의 실제 SP 진단·현재 전역과 저장 writer를 연결한다.
import {writeSavedState,observeSavedStateWrite} from './raw-saved-state-write.js';
// 같은 SP 저장소의 DWORD를 원문 float로 해석한다.
function amount(bits){const bytes=new DataView(new ArrayBuffer(4));bytes.setUint32(0,bits,true);return bytes.getFloat32(0,true);}
// 파일 장치를 값형으로 빌리고 진단/localSp는 같은 현재 Session의 실제 저장소로 덮어쓴다.
export function writeGeneralBattleReconnect(owner,devices={}){
    // Native 부분 적재/메타의 저장은 FILE·SP 진단·현재 복구 전역을 건드리기 전에 유예한다. 독립 typed writer는 원문 계약을 유지한다.
    if(owner.world.storage.usesNativeTransmissionDevices()&&(!owner.core.ownerMode.battle||!owner.reconnectCheckpointReady)){
        owner.services.player.log?.(0x1d,'Reconnect checkpoint deferred until battle start completes\n');return;
    }
    const local=owner.localStateGlobals,hooks={...devices,diagnose:()=>{
        const patch=owner.priestState.regen.patch,sp=owner.sp;let sample=patch.readSample();
        if((sp.offset>>>0)!==(sp.trackingOffset>>>0))owner.gameplayGlobals.patchDiagnostic().value=sample;
        if(patch.remaining){const value=owner.playerState.playerKnown?amount(sp.get(owner.playerState.battleOwner)):0;sample=patch.readSample();if(value>7000)owner.gameplayGlobals.patchDiagnostic().value=sample;patch.remaining=(patch.remaining-1)>>>0;}
        if(!sp.firstPoolReady)owner.gameplayGlobals.patchDiagnostic().value=sample;if(sp.permutation()[0]===-1)owner.gameplayGlobals.patchDiagnostic().value=sample;
    },localSp:()=>owner.playerState.playerKnown?amount(owner.sp.get(owner.playerState.battleOwner)):0}; // 진단의 선택 순서와 현재 known/owner 재조회를 유지한다.
    const globals={missionPost:()=>owner.globals.missionPost,playerKnown:()=>Boolean(owner.playerState.playerKnown),checking:()=>Boolean(owner.state.gunState.checking),localOwner:()=>owner.playerState.battleOwner,mySubscriber:()=>owner.globals.mySubscriber,handle:()=>owner.handle,players:()=>owner.players,restoreOwner:local.restoreOwner(),restoreSubscriber:local.restoreSubscriber(),previousHandle:local.previousHandle(),tail:[()=>owner.gameplayGlobals.gameAux().savedGeyserCount,()=>local.sourceType().value,()=>local.gameTicks().value],loginEnd:local.loginEnd()}; // 세 tail의 첫 DWORD는00595090의 같은 스펠 수 별칭이다.
    observeSavedStateWrite(hooks,()=>writeSavedState(globals,hooks));
}
