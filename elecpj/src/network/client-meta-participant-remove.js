// 21h 참가자 제거를 현재 Client의 CS·화면·채팅·Rig에 연결한다.
import {receiveNativeMetaParticipantRemove,observeNativeMetaParticipantRemove} from './native-meta-participant-remove.js';
import {leaveNativeIslandRig} from './native-island-rig.js';

// 모드 조기 반환 이후에만 현재 Client 장치와 제거 효과를 빌린다.
export function receiveClientMetaParticipantRemove(app,client,packet){
 const surface=client.surfaceStorage();if(!surface.ownerMode.challenge)return;const challenge=client.challengeGlobals();if(!challenge.current)surface.assertDisplay('CS','.\\State.cpp',0xd04);
 receiveNativeMetaParticipantRemove(challenge,packet,{checking:()=>client.surfaceStorage().checking(),assertion:(...args)=>client.surfaceStorage().assertDisplay(...args),log:text=>client.writeDiagnosticLog(9,text),battle:id=>client.updateMetaBattle(id),chat:id=>{const channels=app._clientChatChannels;if(!channels||typeof channels.forget!=='function')throw new Error('메타 참가자 제거의 현재 Chat 장치 미연결');channels.forget(id);},leave:(object,down)=>leaveNativeIslandRig(client.acquireMetaIslandRig(object,0,1),down),refreshInfo:()=>client.menu().refreshNativePacketInfo()});
}
// 송신 관찰과 고정 수신 본문을 같은 등록표에 설치한다.
export function installClientMetaParticipantRemoveReceiver(client,dispatch){
 dispatch.observePacket(0x21,(packet,sending)=>observeNativeMetaParticipantRemove(packet,sending,(expression,line)=>client.surfaceStorage().assertDisplay(expression,'\\Ns\\O\\_p_packets.cpp',line)));dispatch.version(0x21,1,0);dispatch.requireLength(0x21,0xffff);
 dispatch.registerCanonicalDirect(0x21,0x004b46d0,(_sender,_connection,packet)=>{if(!client.surfaceStorage().ownerMode.challenge)return;if(typeof client.receiveMetaParticipantRemove!=='function')throw new Error('메타 참가자 현재 제거 장치 미연결');return client.receiveMetaParticipantRemove(packet);});
}
