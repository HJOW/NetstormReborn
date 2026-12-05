// RawCampaignSession 생성자의 GeneralBattle 분기를 명시 World 설치 확장으로 연결한다.
// 준비된 Client의 모드/Player/Core를 빌리며 파일·로그인·완료 상태는 해당 후속 부모가 소비한다.
import {samePointer} from '../../../webpj/www/core/raw-player-core-data.js'; // CPP의 실제 span 시작 주소 비교를 같은 버퍼/오프셋으로 보존한다.
import {createGeneralBattleSessionLogin} from './general-battle-session-login-front.js'; // 실제 같은 요청을 소비하는 일반 Login 공장이다.
import {prepareGeneralBattleSession} from './general-battle-session-prepare.js'; // 미션 파일 Load를 거치지 않는 원문 게임 모듈 준비다.

// request의 좁은 BYTE 이름을 읽는다. LAN 캡처의64BYTE NUL 버퍼와 Native의 값형 문자열을 같은 계약에 맞춘다.
function handleBytes(value){
    if(value instanceof Uint8Array){const end=value.indexOf(0);if(end<0)throw new RangeError('일반 전투 요청 이름의 실제 NUL 누락');return value.subarray(0,end);}
    if(typeof value!=='string')throw new TypeError('일반 전투 요청의 좁은 이름 입력 필요');
    const bytes=new Uint8Array(value.length);for(let index=0;index<value.length;index++){const code=value.charCodeAt(index);if(code===0)throw new Error('일반 전투 요청 이름의 내부 NUL');if(code>255)throw new TypeError('일반 전투 요청의 BYTE 이름 범위');bytes[index]=code;}return bytes; // 원문 std::string의 바이트를 UTF-8 재부호화나 절삭으로 바꾸지 않는다.
}

// 실제 State7 요청을 값으로 복제하지 않고 같은 수명의 설치에 보관한다. 생성 자체는 World/Template/Player를 바꾸지 않는다.
export function makeGeneralBattleWorldInstall(request){
    if(!request||typeof request!=='object')throw new TypeError('일반 World의 같은 실제 State7 요청 필요');
    const state={configured:false,bound:false};let current=null; // 한 번의 실제 owner와 Template 미선택/준비 경계다.
    const check=(owner)=>{if(!state.configured||current?.deref()!==owner)throw new Error('일반 World 설치의 같은 실제 owner 수명 필요');}; // 다른 Session에서 이 설치를 재사용하지 못하게 한다.
    return{
        state,
        configureOwner:(owner)=>{
            if(state.configured)throw new Error('일반 World 모드의 한 번 준비 계약');state.configured=true;current=new WeakRef(owner);
            const services=owner.services,mode=owner.core.ownerMode,local=owner.localStateGlobals,player=owner.playerState; // 첫 파생 모듈 전에 같은 실제 Client 필드만 조회한다.
            if(!services.adoptPreparedWorld||!services.adoptInitializedPlayers||!services.localLogin||owner.loaded||owner.runtime||local.state().current[0]!==7||!mode.battle||mode.fort||mode.challenge||owner.core.bridgeState.mission||owner.globals.missionPost||owner.globals.editor||typeof services.missionFortFileSelect!=='function')throw new Error('일반 World의 실제 State7/준비 대여/비미션·파일 선택 계약');
            owner.state.assetState.localOwner=player.battleOwner&255;
            owner.world.configureInstallModes(mode.fort,mode.battle,mode.challenge,false);
            Object.assign(owner.objectState,{mission:false,fort:false,special:false,chaffMode:false});Object.assign(owner.finishState,{chaffMode:false,special:false,fort:false});
            const name=handleBytes(request.handle),reconnect=Boolean(request.reconnect); // 앞선 모드 쓰기 뒤 실제 요청 이름/현재 복구 표식을 검사한다.
            if(reconnect!==(local.state().current[33]!==0)||(!reconnect&&!name.length)||name.length>=owner.handle.length)throw new Error('일반 World의 실제 복구 표식/사용자 이름 범위');
            owner.handle.set(name);owner.handle[name.length]=0;
            const core=owner.coreDataGlobals,selected=core.current; // 현재 Core는 같은 cleanup이 선택한 Player1+6c의10BYTE여야 한다.
            if(!(selected instanceof Uint8Array)||selected.length!==10||!samePointer(selected,owner.players.subarray(180+0x6c))||!(core.players instanceof Uint8Array)||!samePointer(core.players,owner.players))throw new Error('일반 World의 실제 cleanup Core 선택 불일치');
        },
        prepareTemplate:(owner)=>{check(owner);if(state.bound)throw new Error('일반 World Template 준비의 반복 호출');state.bound=true;if(owner.services.missionFortImage)throw new Error('지연 일반 Fort 선택에 선행 이미지 중복');}, // 원문의 파일 선택/로그인 분기는 여기서 Install/Clear/읽기를 실행하지 않는다.
        existingFort:null, // 일반 Fort/전투섬은 후속 Native 로그인 부모가 같은 Runtime 밖에서 적재하므로 child 부재를 명시한다.
        prepareLogin:(owner)=>{check(owner);prepareGeneralBattleSession(owner);}, // 생성 뒤 실제 Begin이 선택한 시점에만 같은 게임 모듈을 준비한다.
        createLogin:(owner,effects,session)=>{check(owner);return createGeneralBattleSessionLogin(owner,effects,session,request);}, // 실제 전송 대여 뒤 같은 World/요청으로 일반 Front를 생성한다.
    };
}
