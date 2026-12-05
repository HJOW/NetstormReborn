// RawCampaignSessionLogin.inc::BeginGeneral의 후반만 옮긴다. 외부 State7 부모가 공통 확정과 다음8을 계속 소유한다.
import {LocalMissionProgress} from '../../../webpj/www/core/raw-local-mission-state.js';
import {resetAmbientSoundDeadline} from '../../../webpj/www/core/raw-ambient-sound.js';

// 선택 위치에서만 실제 장치를 요구하며 앞선 Zone/상태 쓰기를 되돌리지 않는다.
function need(device){if(typeof device!=='function')throw new Error('일반 State7 후반의 실제 로그인 장치 미연결');return device;}
// 현재 군도 전역을 복제하지 않고 원문 밀도 호출에 읽기/쓰기 참조로 빌린다.
function reference(owner,key){return{get value(){return owner[key];},set value(value){owner[key]=value;}};}

// 같은 실제 Login의 등록표/옵션/Zone/State와 준비된 World를 빌린다. 생성·공통 Begin 앞단·수신/전송·완료는 별도 부모의 책임이다.
function* beginGeneralBattleLoginSteps(front,owner,effects,request,parentRunning){
    const local=owner.localStateGlobals,blocks=local.state(); // 다섯 블록은 장기 Client와 같은720BYTE이며 복사하지 않는다.
    if(!parentRunning||!request||request.consumed||!request.starting||blocks.current[0]!==7||!effects.transport||owner.globals.missionPost||owner.objectState.mission)throw new Error('일반 LAN의 외부 State7/같은 요청/실제 전송 계약');
    if(!request.storedZone&&(!(request.zone instanceof Uint8Array)||(request.starting.zonePending!==0)===(request.zone.length===0)))throw new Error('일반 LAN의 정리 전 Zone 표식/가변 이미지 불일치');
    if(local.simulconnect().value)yield need(front.transport.listen)((yield need(effects.configInt)('gameServerPort',6799))>>>0);
    if(request.starting.zonePending){
        if(request.storedZone){
            const zone=local.zonePackets().acquire(blocks.current[32]);yield front.installZone(zone); // 설치에는 당시 token의 실제 소유 BYTE를 빌린다.
            const released=blocks.current[32];local.zonePackets().release(released);if(request.zoneToken===released)request.zoneToken=0; // 복귀 뒤 현재 token을 재조회해 원문 free 위치에서 반납한다.
        }else{yield front.installZone(request.zone);request.zone=new Uint8Array(0);} // 독립/복구 입력의 실제 소유 벡터도 설치가 돌아온 뒤에만 비운다.
        blocks.current[32]=0;blocks.next[32]=0; // immediate+80의 앞선 사본은 그대로 보존한다.
        front.clockSynchronization.initializeServer(front.transport.dispatch);
    }
    request.consumed=true;yield need(effects.initializeRenderer)();owner.playerState.playerKnown=0;front.uiMode=2;
    if(owner.services.adoptInitializedPlayers||effects.uiMode||effects.battlePalette||effects.startingProgress)yield need(effects.uiMode)(2);else yield need(effects.refresh)();
    resetAmbientSoundDeadline({set deadline(value){local.activityEnd().value=value;}},()=>{const value=need(effects.wallSeconds)();if(pending(value)){void Promise.resolve(value).catch(()=>{});throw new TypeError('일반 State7 시계는 동기 값이어야 합니다.');}return value;});blocks.immediate[1]=20;front.state.request(8);
    if(blocks.current[33]){local.savedGame().value=true;yield need(effects.selectReconnectFort)();yield need(effects.progress)(LocalMissionProgress.ReconnectStarting,0);}
    else{
        if(owner.core.processState.server){const aux=owner.gameplayGlobals.gameAux();front.options.initializeDensity(owner.random,reference(aux,'archipelagoMinimum'),reference(aux,'archipelagoMaximum'),reference(aux,'archipelagoPercent'));}
        yield need(owner.services.ai.participation.clearChat)(0x40);yield need(owner.services.ai.participation.clearChat)(0x80);yield need(effects.progress)(LocalMissionProgress.ConnectingStarting,0);
    }
    yield need(effects.battlePalette)();
}

// 실제 비동기 완료와 단순 값/void를 구별한다. 미완료 장치를 성공으로 처리하지 않는다.
function pending(value){return value!==null&&value!==undefined&&typeof value.then==='function';}
// 동기 원문 몸체는 비동기 장치가 선택되면 그 접두에서 중단한다. 기존 CPP44사례는 같은 실행기를 사용한다.
export function beginGeneralBattleLogin(...args){
    const steps=beginGeneralBattleLoginSteps(...args);try{for(let item=steps.next();!item.done;item=steps.next(item.value)){if(pending(item.value)){void Promise.resolve(item.value).catch(()=>{});throw new TypeError('일반 State7 동기 호출에 비동기 장치: 실제 외부 부모 대기 필요');}}}finally{steps.return();} // 실제 중단 위치 뒤의 token 반납/상태 확정을 실행하지 않는다.
}
// owner 검사는 동기여야 하며 미완료 Promise를 참/성공 값으로 사용하지 않는다.
function checkCurrent(check){const result=check();if(pending(result)){void Promise.resolve(result).catch(()=>{});throw new TypeError('일반 State7 현재 owner 검사는 동기 함수여야 합니다.');}}
// 외부 부모는 매 OS 완료 뒤 같은 실제 owner/현재 명령을 검사한 다음에만 원문 쓰기를 이어 간다.
export async function beginGeneralBattleLoginAsync(front,owner,effects,request,parentRunning,assertCurrent){
    if(typeof assertCurrent!=='function')throw new TypeError('일반 State7 비동기 부모의 실제 현재 owner 검사 필요');
    const local=owner.localStateGlobals,state=local.state(),names=['old','phase','immediate','current','next'],blocks=names.map((name)=>state[name]); // 기다리기 전 실제 다섯 물리와 소유자만 보관한다.
    const validate=()=>{checkCurrent(assertCurrent);if(owner.localStateGlobals!==local||local.state()!==state||names.some((name,index)=>state[name]!==blocks[index]))throw new Error('일반 State7 OS 완료 뒤 실제 물리 블록 교체');if(state.current[0]!==7)throw new Error('일반 State7 OS 완료 뒤 현재 명령 교체');}; // 완료 뒤 잘못된 새 물리에 원문 쓰기를 이어 가지 않는다.
    validate();const steps=beginGeneralBattleLoginSteps(front,owner,effects,request,parentRunning);try{for(let item=steps.next();!item.done;){if(pending(item.value)){const value=await item.value;validate();item=steps.next(value);}else item=steps.next(item.value);}}finally{steps.return();} // 동기 장치는 불필요한 await 없이 원래 순서를 유지한다.
}
