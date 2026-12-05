// RawCampaignSessionLogin.inc::BeginGeneral의 후반만 옮긴다. 외부 State7 부모가 공통 확정과 다음8을 계속 소유한다.
import {LocalMissionProgress} from '../../../webpj/www/core/raw-local-mission-state.js';
import {resetAmbientSoundDeadline} from '../../../webpj/www/core/raw-ambient-sound.js';

// 선택 위치에서만 실제 장치를 요구하며 앞선 Zone/상태 쓰기를 되돌리지 않는다.
function need(device){if(typeof device!=='function')throw new Error('일반 State7 후반의 실제 로그인 장치 미연결');return device;}
// 현재 군도 전역을 복제하지 않고 원문 밀도 호출에 읽기/쓰기 참조로 빌린다.
function reference(owner,key){return{get value(){return owner[key];},set value(value){owner[key]=value;}};}

// 같은 실제 Login의 등록표/옵션/Zone/State와 준비된 World를 빌린다. 생성·공통 Begin 앞단·수신/전송·완료는 별도 부모의 책임이다.
export function beginGeneralBattleLogin(front,owner,effects,request,parentRunning){
    const local=owner.localStateGlobals,blocks=local.state(); // 다섯 블록은 장기 Client와 같은720BYTE이며 복사하지 않는다.
    if(!parentRunning||!request||request.consumed||!request.starting||blocks.current[0]!==7||!effects.transport||owner.globals.missionPost||owner.objectState.mission)throw new Error('일반 LAN의 외부 State7/같은 요청/실제 전송 계약');
    if(!request.storedZone&&(!(request.zone instanceof Uint8Array)||(request.starting.zonePending!==0)===(request.zone.length===0)))throw new Error('일반 LAN의 정리 전 Zone 표식/가변 이미지 불일치');
    if(local.simulconnect().value)need(front.transport.listen)(need(effects.configInt)('gameServerPort',6799)>>>0);
    if(request.starting.zonePending){
        if(request.storedZone){
            const zone=local.zonePackets().acquire(blocks.current[32]);front.installZone(zone); // 설치에는 당시 token의 실제 소유 BYTE를 빌린다.
            const released=blocks.current[32];local.zonePackets().release(released);if(request.zoneToken===released)request.zoneToken=0; // 복귀 뒤 현재 token을 재조회해 원문 free 위치에서 반납한다.
        }else{front.installZone(request.zone);request.zone=new Uint8Array(0);} // 독립/복구 입력의 실제 소유 벡터도 설치가 돌아온 뒤에만 비운다.
        blocks.current[32]=0;blocks.next[32]=0; // immediate+80의 앞선 사본은 그대로 보존한다.
        front.clockSynchronization.initializeServer(front.transport.dispatch);
    }
    request.consumed=true;need(effects.initializeRenderer)();owner.playerState.playerKnown=0;front.uiMode=2;
    if(owner.services.adoptInitializedPlayers||effects.uiMode||effects.battlePalette||effects.startingProgress)need(effects.uiMode)(2);else need(effects.refresh)();
    resetAmbientSoundDeadline({set deadline(value){local.activityEnd().value=value;}},effects.wallSeconds);blocks.immediate[1]=20;front.state.request(8);
    if(blocks.current[33]){local.savedGame().value=true;need(effects.selectReconnectFort)();need(effects.progress)(LocalMissionProgress.ReconnectStarting,0);}
    else{
        if(owner.core.processState.server){const aux=owner.gameplayGlobals.gameAux();front.options.initializeDensity(owner.random,reference(aux,'archipelagoMinimum'),reference(aux,'archipelagoMaximum'),reference(aux,'archipelagoPercent'));}
        need(owner.services.ai.participation.clearChat)(0x40);need(owner.services.ai.participation.clearChat)(0x80);need(effects.progress)(LocalMissionProgress.ConnectingStarting,0);
    }
    need(effects.battlePalette)();
}
