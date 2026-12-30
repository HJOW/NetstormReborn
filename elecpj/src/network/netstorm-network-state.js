// 자연 Client의 같은 다섯144BYTE를 실제 비동기 메타 부모와 프레임에 연결한다. 메타 장면/미연결 부모를 성공으로 대신하지 않는다.
import {RawLocalMissionState} from '../../../webpj/www/core/raw-local-mission-state.js';
import {assertDeliveryOwner} from './delivery-owner.js'; // Raw 상태 검사에 비동기 확인 함수를 감추지 않는다.

// 선택된 실제 메타 UI/장치만 요구한다.
function need(ui,name) { if(typeof ui?.[name]!=='function')throw new Error('자연 메타 상태의 실제 부모 미연결:'+name);return ui[name]; }
// 원문의 메타 큰 상태 범위이며 도킹/편집/미션의 기존 Poll 소유권과 구분한다.
function metaState(value) { return value>=19&&value<=38; }

// 생성만으로 상태/소켓/난수를 진행하지 않는다. 활성화 caller가 이미 준비한 실제 Runtime과 UI를 빌린다.
export class NetstormNetworkState {
    // 같은 Client·Runtime·현재 수명 검사와 실제 큰 부모의 장기 대여다.
    #client;#runtime;#assertOwner;#ui;#machine;#local;#pending=null;#disposed=false;
    // Client, Runtime, 수명 검사, UI를 받아 메타 상태 기계를 준비한다.
    constructor(client,runtime,assertOwner,ui) {
        if(typeof assertOwner!=='function')throw new TypeError('자연 메타 상태의 수명 검사 필요');
        this.#client=client;this.#runtime=runtime;this.#assertOwner=assertOwner;this.#ui=ui;this.#local=client.localStateGlobals();
        const local=this.#local,storage=client.surfaceStorage(),globals={player:client.gameplayGlobals().player,get metamap(){return storage.ownerMode.challenge;},get metaRebuild(){return local.metaRebuild().value;},set metaRebuild(value){local.metaRebuild().value=value;},get metaRefresh(){return local.metaRefresh().value;},set metaRefresh(value){local.metaRefresh().value=value;}}; // 실제 장기 getter/쓰기만 빌리고 상태 사본을 만들지 않는다.
        this.#machine=new RawLocalMissionState(local.state(),globals,{logState:(value)=>client.writeDiagnosticLog(0,'State '+value),parentState:(value)=>this.#parent(value),invalidState:(value)=>{throw new Error('자연 메타의 미연결 Native State:'+value);},assertion:()=>need(ui,'assertion')(),metaFirst:()=>need(ui,'metaFirst')(),metaSecond:()=>need(ui,'metaSecond')(),metaThird:()=>need(ui,'metaThird')()});
    }
    // OS 대기 뒤에도 같은 앱/Client/local을 사용해야 한다.
    #live() { if(this.#disposed)throw new Error('반납한 자연 메타 상태');assertDeliveryOwner(this.#assertOwner);if(this.#client.localStateGlobals()!==this.#local)throw new Error('교체한 자연 메타 상태'); }
    // 실제 선택한 큰 몸체의 Promise를 그대로 공통 Run에 돌려준다.
    #parent(selected) {
        this.#live();
        if(selected>=20&&selected<=27)return this.#runtime.runLoginState(selected);
        if(selected>=28&&selected<=33)return this.#runtime.runConnectedState(selected);
        if(selected===34||selected===35)return this.#runtime.runLocalServerSearchState(selected);
        if(selected===36||selected===38)return this.#runtime.runLocalConnectionState(selected);
        if(selected===37)return this.#runtime.launchLocalServer();
        return need(this.#ui,'parentState')(selected);
    }
    // 실제 phase/current/next 또는 메타 장면이 있을 때만 이 상태 owner가 프레임을 맡는다.
    active() { this.#live();const state=this.#local.state();return Boolean(this.#pending||this.#client.surfaceStorage().ownerMode.challenge||metaState(state.phase[0])||metaState(state.current[0])||metaState(state.next[0])); }
    // 같은 메타 수명이 예약한 범위 밖 next만 알려준다.12는 원문 공통 확정이므로 이 Raw owner가 처리한다.
    destination() { this.#live();if(this.#pending||!this.active())return 0;const selected=this.#local.state().next[0];return selected&&!metaState(selected)&&selected!==12?selected:0; }
    // 수신 FIFO는 이 실제 Run 완료를 기다리며 가짜 완료/별도 상태 번호를 만들지 않는다.
    pending() { this.#live();return this.#pending; }
    // 같은 원문 immediate만 기록한다.
    request(value) { this.#live();this.#machine.request(value); }
    // 재진입 검사는 Raw 접두 쓰기 전에 실행한다. 실패 뒤에는 같은 물리로 명시 재시도할 수 있다.
    #execute(polling) {
        this.#live();if(this.#pending)throw new Error('자연 메타 상태 Run/Poll 재진입');
        const pending=polling?this.#machine.pollAsync(()=>this.#live()):this.#machine.runAsync(()=>this.#live());this.#pending=pending;
        pending.then(()=>{if(this.#pending===pending)this.#pending=null;},()=>{if(this.#pending===pending)this.#pending=null;});return pending;
    }
    // slot2는 선택된 실제 상태만 맡고 편집/미션 Poll은 호출자에게 돌려준다.
    poll() { if(!this.active())return false;return this.#execute(true).then(()=>true); }
    // canonical 수신기가 이미 쓴 현재 상태를 같은 Run/공통 확정으로 실행한다.
    run() { return this.#execute(false); }
    // callback이 없는 최종 반납에서만 owner를 닫는다. 진행 중 OS/Raw 완료는 상위가 기다린다.
    dispose() { this.#disposed=true;this.#client=this.#runtime=this.#assertOwner=this.#ui=this.#machine=this.#local=null;return this.#pending; }
}
