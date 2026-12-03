// Root의 CCh 직접 전달·일반/확장41h 안내·로그인 차단을 같은 현재 라우터에 연결한다. 근거: RootBroadcast.cpp.
import {readRootField as read,putRootField as put,copyRootBytes,rootChallengePacket} from './challenge-detail.js';
import {invokeRootPacketDirect} from './packet-dispatch-async.js';

// 실제 Root/local CCh·INVALID_SOCKET 관문 뒤 현재 receiver를 zone<<8/NULL로 직접 호출한다.
export async function sendRootChallenge(routing,challenge,packet,descriptor=-1) {
    challenge|=0;descriptor|=0;const state=routing._state;if(!(state.modeFlags&2))routing._assert('smModeFlags & smROOT',321);if(challenge<1||challenge>=state.challengeStateCount)return;const token=routing._token(challenge);if(!token||!(read(routing._challenges.bytes(token),4)&1))return;if(descriptor!==-1)routing._assert('fd == INVALID_SOCKET',325);const type=read(packet,1,1);if(type===0x7f||type===0x80)return;
    const dispatch=routing._transport.packetHandlers();if(type>0&&type<=dispatch.registrations.lastType&&dispatch.registration(type).receive)await invokeRootPacketDirect(dispatch,type,(challenge<<8)>>>0,null,packet);
}
// C문자열 경로는 첫NUL까지만 선택하고 종단 한BYTE를 실제 안내 길이에 포함한다.
export async function broadcastRootText(routing,text,extended=false) {
    const input=typeof text==='string'?new TextEncoder().encode(text):text;if(!(input instanceof Uint8Array))throw new TypeError('R Root 안내 실제 문자열 BYTE');const end=input.indexOf(0),selected=input.subarray(0,end<0?input.length:end),bytes=new Uint8Array(selected.length+1);bytes.set(selected);await broadcastRootBuffer(routing,bytes,extended);
}
// 명시 길이 본문은 첫NUL 뒤도 복사한다. observer를 거치지 않는 실제 직접 패킷의 선언 길이4도 유지한다.
export async function broadcastRootBuffer(routing,text,extended=false) {
    if(!(text instanceof Uint8Array)||!text.length||text.length>65535)throw new RangeError('R Root 안내의 실제 비어 있지 않은 WORD 본문 길이 필요');const packet=rootChallengePacket(0x41,text.length+20);put(packet,0,3,1);put(packet,5,extended?0x81:1,1);put(packet,6,0);put(packet,14,1,1);put(packet,12,text.length,2);put(packet,10,1,2);copyRootBytes(packet,16,text);put(packet,15,0,1);put(packet,16+text.length,0);
    // 전체51표의 현재 비영 항목을 순서대로 읽고 실제 local/개수 관문을 하위에서 재검사한다.
    for(let challenge=1;challenge<51;challenge++)if(routing._state.challenges[challenge])await routing.sendChallenge(challenge,packet,-1);
}
// 차단값 자체를10h의8BYTE 패킷에 쓰며 bool로 정규화하지 않는다.
export async function setRootLoginBlocked(routing,value) {
    const packet=rootChallengePacket(0x10,8,8);put(packet,4,value);
    // callback 복귀 뒤 다음 슬롯의 현재 token을 읽는다. 이미 읽은 표를 snapshot으로 복제하지 않는다.
    for(let challenge=1;challenge<51;challenge++)if(routing._state.challenges[challenge])await routing.sendChallenge(challenge,packet,-1);
}
// CCh 생성 전에 같은 hook 객체를 실제 라우터에 연결한다. 송신/직접 receiver 완료 Promise를 caller에 돌려준다.
export function bindRootRouting(routing,hooks) { hooks.relayRoot=(challenge,packet)=>routing.relay(challenge,packet);hooks.broadcastRoot=(bytes,extended)=>routing.broadcastBuffer(bytes,extended); }
