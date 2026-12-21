// 명시 일반 Login의 공통 연결 앞단과 State7 후반을 같은 실제 Session/장치에 접합한다.
import {RawCampaignSessionLoginFront} from '../../../webpj/www/core/raw-campaign-session-login-front.js';
import {beginGeneralBattleLoginAsync} from './general-battle-login-begin.js';
import {loadGeneralBattleLocalFort} from './general-battle-local-fort.js';
import {openGeneralBattleRemoteFort,readGeneralBattleRemoteFort} from './general-battle-remote-fort.js';
import {buildGeneralBattleIsland} from './general-battle-island.js';
import {buildGeneralBattleCentralIsland} from './general-battle-central-island.js';
import {loadGeneralBattleSurroundedCentral} from './general-battle-surrounded-central.js';
import {initializeGeneralBattle} from './general-battle-completion.js';
import {writeGeneralBattleReconnect} from './general-battle-reconnect-write.js';
import {cleanupGeneralBattleReconnectClients} from './general-battle-reconnect-cleanup.js';

// Native Fort/완료의 추가 수신 정책과 제품 caller는 각 후속 부모에서 연결한다. 미션 Begin/86BYTE fallback은 선택하지 않는다.
export class GeneralBattleSessionLoginFront extends RawCampaignSessionLoginFront{
    #owner;#session;#request; // 같은 실제 World/Session과 정리 전 캡처를 보유한다.
    #reconnectEffects; // CPP 값형 File 장치 사본이며 실제 선택 전에는 파일을 열지 않는다.
    #completionEffects; // CPP 값형 Login 서비스가 보유하는 현재 status/동맹 콜백의 같은 복사본이다.
    #started=false;#disposed=false; // 한 번의 외부 Begin과 반납 뒤 OS 완료를 구별한다.
    // 생성은 기존 공통 Login의 같은 등록표/장치만 빌리며 listener/serve나 상태 확정을 실행하지 않는다.
    constructor(owner,effects,session,request){
        if(!session||typeof session.prepareLocalConnectionForState!=='function'||!request||typeof request!=='object')throw new TypeError('일반 Login의 같은 실제 Session/요청 필요');
        super(owner,effects,session);this.#owner=owner;this.#session=session;this.#request=request;this.#completionEffects={status:effects.status,queueAlliance:effects.queueAlliance};this.#reconnectEffects={...effects.reconnectFile};
    }
    // 실제 Login/전체 Session이 반납된 뒤 Fort 수신 콜백이 낡은 World를 쓰지 못하게 한다.
    #fortOwner(){if(this.#disposed)throw new Error('반납한 일반 Login Fort 장치');void this.#session.loaded;return this.#owner;}
    // CPP Connect의 실제 저장 문자열과 별도 포트를 같은 복합 TCP 장치에 전달하고 OS 완료를 반환한다.
    connectTextForState(text,port){
        this.#fortOwner();
        // 현재 World에 대여된 실제 연결 장치이며 문자열을 typed 주소로 다시 합성하지 않는다.
        const connect=this.transport.connectPeerText;
        if(typeof connect!=='function')throw new Error('일반 Login의 실제 문자열 주소 연결 장치 미연결');
        return connect(text,port);
    }
    // 실제 Login 타이머가 선택한 완료 위치에서만 같은 Core/Template·metadata 송신과 동맹 입력을 실행한다.
    generalStartDevices(){return{initializeGeneral:()=>initializeGeneralBattle(this.#fortOwner(),this.#completionEffects,()=>this.metadata)};}
    // 실제63h 수신이 선택한 현재 client 객체의 환불·가상 count·삭제를 같은 World에서 수행한다.
    cleanupReconnectClients(){return cleanupGeneralBattleReconnectClients(this.#fortOwner());}
    // 실제 로그인 타이머 완료가 선택한 같은 Session/SP 진단·현재 전역과 실제 파일 writer만 실행한다.
    reconnectSaveDevices(){return{saveReconnect:()=>writeGeneralBattleReconnect(this.#fortOwner(),this.#reconnectEffects)};}
    // 실제 시작/사제 갱신·Begin 소비가 끝난 타이머의 저장 경계에서만 같은 Session의 게시를 허용한다.
    reconnectTimerSaveDevices(){const devices=this.reconnectSaveDevices();return{...devices,saveReconnect:()=>{this.#fortOwner().reconnectCheckpointReady=true;return devices.saveReconnect();}};}
    // 등록72h metadata가 선택한 일반/특수 중앙섬을 같은 현재 World와 지역 파일 정책에 연결한다.
    centralIslandDevices(){return{randomCentral:(record)=>buildGeneralBattleCentralIsland(this.#fortOwner(),record),surroundedCentral:()=>loadGeneralBattleSurroundedCentral(this.#fortOwner(),(selected)=>this.fortFileHooks(selected))};}
    // 자기/원격 Fort 패킷을 같은 일반 World와 현재 사용자 파일 장치에 연결한다.
    clientFortDevices(){return{...super.clientFortDevices(),...this.reconnectSaveDevices(),localFort:(slot)=>loadGeneralBattleLocalFort(this.#fortOwner(),slot,(value)=>this.reloadFortForLogin(value)),openFortImage:(slot)=>openGeneralBattleRemoteFort(this.#fortOwner(),slot),readFortImage:(slot,image)=>readGeneralBattleRemoteFort(this.#fortOwner(),slot,image),buildFort:(slot)=>buildGeneralBattleIsland(this.#fortOwner(),slot)};}
    // 서버의 신규 원격 로그인은 같은 슬롯에 준비/이미지를 순서대로 읽고 현재 참가자 섬만 생성한다.
    serverFortDevices(){return{...super.serverFortDevices(),loadFortImage:(slot,image)=>{openGeneralBattleRemoteFort(this.#fortOwner(),slot);readGeneralBattleRemoteFort(this.#fortOwner(),slot,image);},makeBattleIsland:(slot)=>buildGeneralBattleIsland(this.#fortOwner(),slot)};}
    // 각 비동기 OS 완료 뒤에도 같은 Session의 현재 Login/State7인지를 확인한다.
    #assertCurrent(){
        if(this.#disposed||this.#owner.login!==this||this.#owner.localStateGlobals.state().current[0]!==7)throw new Error('일반 Login OS 완료 뒤 현재 Session/State7 소유자 변경');
        void this.#session.loaded; // 외곽 Session의 실제 반납 관문을 조회하며 loaded 성공을 쓰지 않는다.
    }
    // 공통 Begin의 실제 효과 묶음을 그대로 사용하고 큰 외부 부모가 완료 Promise를 기다리게 한다.
    begin(parentRunning=false){
        if(this.#started)throw new Error('일반 Login Begin의 반복 실행');const{owner,effects}=this.prepareBegin();this.#started=true;
        if(!parentRunning)throw new Error('일반 Login은 실제 외부 State7 부모에서 시작해야 합니다.');
        return beginGeneralBattleLoginAsync(this,owner,effects,this.#request,parentRunning,()=>this.#assertCurrent());
    }
    // 진행 중 OS 완료도 낡은 World를 다시 쓰지 못하게 한 뒤 실제 등록 대여를 반납한다.
    dispose(){if(this.#disposed)return;this.#disposed=true;super.dispose();}
}

// 명시 World 설치의 공장 서명에 같은 요청을 덧붙인다. 전체 게임 모듈 준비/제품 연결은 caller가 수행한다.
export function createGeneralBattleSessionLogin(owner,effects,session,request){return new GeneralBattleSessionLoginFront(owner,effects,session,request);}
