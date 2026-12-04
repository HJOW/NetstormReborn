// CPP RawChallengeLoginReply와 ClientCampaignTransport의1Dh 고정 F를 같은 장기 Client에 연결한다.
import {checkClientMetaVersion} from './client-root-reply-receiver.js';

// 선택된 현재 패킷의 x86 폭만 읽고 앞선 로그/쓰기를 실패 시에도 유지한다.
function read(packet,at,width) { if(!(packet instanceof Uint8Array)||at>packet.length||width>packet.length-at)throw new RangeError('1Dh 로그인 응답의 실제 패킷 부족');let value=0;for(let byte=0;byte<width;byte++)value|=packet[at+byte]<<(8*byte);return value>>>0; } // 낮은 BYTE부터 현재 필드를 조합한다.
// 원문 로그→subscriber→응답코드/28→버전 거부12→같은 Run 순서다. 부모의 실제 Promise도 호출자에게 돌려준다.
export function receiveChallengeLoginReply(packet,state,subscriber,hooks) {
    hooks.log('Received ZChalLoginReply, code='+read(packet,12,1)+'\n');subscriber.value=read(packet,8,4);state.current[0x38/4]=read(packet,12,1);state.current[0]=28;
    if(!hooks.version(read(packet,4,2),read(packet,6,2))){state.current[0]=12;state.current[0x38/4]=0;}
    return hooks.run();
}
// nullable sender/연결/phase/known 관문을 추가하지 않고 현재 UI는 실제 사용 위치에서 조회한다.
export function installClientChallengeReplyReceiver(client,dispatch) {
    dispatch.observePacket(0x1d,()=>{});dispatch.version(0x1d,1,0);dispatch.requireLength(0x1d,13);
    dispatch.registerCanonicalDirect(0x1d,0x004b8ac0,(_sender,_connection,packet)=>receiveChallengeLoginReply(packet,client.localStateGlobals().state(),client.gameplayGlobals().subscribers().mySubscriber(),{
        log:(text)=>client.writeDiagnosticLog(0x1d,text),
        version:(major,minor)=>checkClientMetaVersion(client,(section)=>{const menu=client.menu();if(typeof menu?.showNativePacketTell!=='function')throw new Error('1Dh 버전 안내의 현재 실제 UI 없음');menu.showNativePacketTell(section);},major,minor),
        run:()=>{const menu=client.menu();if(typeof menu?.runNativePacketState!=='function')throw new Error('1Dh 현재 State Run의 실제 UI 없음');return menu.runNativePacketState();},
    }));
}
