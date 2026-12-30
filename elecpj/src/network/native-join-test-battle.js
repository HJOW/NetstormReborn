// CPP NativeJoinTestBattle의 이름 관문과40BYTE 직접1bh 호출이다. wire 등록/전송/observer를 경유하지 않는다.
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
import {receiveBattleStartPeer} from './raw-state-battle-start.js';
import {InputCode} from '../../../webpj/www/core/input-queue.js';

// 허용 이름은 원문의 네 비교 순서다. 표시 이름 변환이나 현재 OS 언어에 의존하지 않는다.
const NAMES=['zsimpson','jgreer','kdemarest','tbratton'];
// 현재 좁은 BYTE 이름을 원문 ASCII 대소문자 규칙으로 비교한다. NUL 다음 물리는 읽지 않는다.
function sameName(bytes,name) {
    // NUL까지 대소문자를 무시하고 이름을 비교한다.
    for(let at=0;at<=name.length;at++){
        if(!(bytes instanceof Uint8Array)||at>=bytes.length)throw new RangeError('JoinTestBattle 현재 이름 물리 부족');
        let value=bytes[at];if(value>=65&&value<=90)value+=32;if(value!==(at===name.length?0:name.charCodeAt(at)))return false;
    } // 리터럴 NUL까지 일치한 경우만 허용한다.
    return true;
}

// 같은 Client의 현재 전역을 수신 본문에 연결한다. Source는 주소/포트/current7 쓰기가 끝난 Run 지점에서만 선택한다.
export function receiveClientBattleStartPeer(client,packet,selectSource) {
    const local=client.localStateGlobals(),game=client.gameplayGlobals(),record=client.packetRecordOwner(),storage=client.surfaceStorage(),globals={state:local.state(),get zonePending(){return local.zonePending().value;},get gamePort(){return game.gameServerPort().value;},get subscriber(){return game.subscribers().mySubscriber().value;},get recordRequested(){return record.requested;},get checking(){return storage.checking();}};
    return receiveBattleStartPeer(packet,globals,game.server().value,{
        assertion:(...args)=>client.surfaceStorage().assertDisplay(...args),openRecord:(name)=>record.open(name),
        run:()=>{
            if(typeof selectSource!=='function')throw new Error('current7의 실제 Source 선택 장치 미연결');
            const source=selectSource(),menu=client.menu();if(typeof menu?.dispatchNativeBattleStart!=='function')throw new Error('current7의 실제 UI State 부모 미연결');
            return menu.dispatchNativeBattleStart(source,true);
        }, // 선택 실패와 UI 부모 실패 모두 이미 기록한 현재7을 보존한다.
    });
}

// allocationBytes는 미작성 tail의 명시 입력이다. 기본 장치는 웹의 현재 할당 입력 적응을 그대로 사용한다.
export function joinNativeTestBattle(client,selectSource,{allocationBytes=currentAllocationBytes}={}) {
    const subscribers=client.gameplayGlobals().subscribers(),matches=[];
    for(const name of NAMES)matches.push(sameName(subscribers.handle(),name)); // 앞선 일치 여부와 관계없이 네 비교를 모두 수행한다.
    if(matches.every((match)=>!match)){client.writeDiagnosticLog(29,'To join test battle, you must be zsimpson, jgreer, tbratton, or kdemarest\n');return;}
    const game=client.gameplayGlobals(),local=client.localStateGlobals(),packet=new Uint8Array(40);allocationBytes(packet);
    packet[0]=0;packet[1]=0;packet[2]=0;packet[3]=0;
    const header=game.gameAux().battleStartPeerHeader(),length=Math.max(4,header.length&65535);packet[1]=header.message&255;packet[2]=length&255;packet[3]=length>>>8;packet[0]=header.protocol&0x7f;
    packet[4]=0;packet[5]=0;packet[6]=0;packet[7]=0;
    // 시험 전투 주소를 NUL까지 패킷에 복사한다.
    for(let at=0;;at++){
        const address=local.testBattleAddress();if(!(address instanceof Uint8Array)||at>=address.length||at>=packet.length-8)throw new RangeError('JoinTestBattle 현재 주소/지역32BYTE 물리 부족');
        const value=address[at];packet[8+at]=value;if(!value)break;
    } // 빈 주소와31문자+NUL은 그대로 전달하고32문자 뒤의 NUL은 실제 지역 물리 부족으로 실패한다.
    game.server().value=false;local.state().phase[0]=29;
    return receiveClientBattleStartPeer(client,packet,selectSource);
}

// CPP UberGump::DispatchNativeBattleStart의 제품 인계점이다. 고정 Source 정체성을 검증하고 실제 State 부모(parent)에 넘긴다.
// 부모가 없으면 World 생성을 합성하지 않고 실패한다. (2026-12-09 WB04-E1856, 2026-12-18 WB04-E2801 State 부모 연결)
export function dispatchProductNativeBattleStart(source, direct, parent) {
    if (!source || typeof source !== 'object' || !source.network || !source.device) throw new TypeError('Native 전투 Source 계약 위반');
    if (direct !== true && direct !== false) throw new TypeError('Native 전투 직접 실행 구분 위반');
    if (typeof parent !== 'function') throw new Error('Native 전투의 실제 State 부모 미연결(EL-9d)');
    return parent(source, direct);
}

// 일반 입력 부모가 Guide/Gump 우선 전달 뒤 호출한다. release는 저장/이름/Source를 전혀 선택하지 않는다.
export function dispatchNativeTestBattleInput(client,event,selectSource) {
    if(((event.code&0x03ffffff)>>>0)!==(client.localStateGlobals().joinTestBattleCommand().value>>>0))return false;
    if(event.code&InputCode.release)return true;
    client.prepareFortDescendSnapshot(event.y);joinNativeTestBattle(client,selectSource);return true;
}
