// 88h 이름 수신을 같은 Client의 CS·번역·기술·표시에 연결한다.
import {receiveNativeMetaParticipantName} from './native-meta-participant-name.js';
import {coreTechnologyWeight} from '../../../webpj/www/core/raw-player-notification.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 원문의 88h에는 메타 모드 선행 관문이 없다.
export function receiveClientMetaParticipantName(client,packet){
 const storage=()=>client.surfaceStorage();
 receiveNativeMetaParticipantName(client.challengeGlobals(),packet,{
  translate:text=>Array.from(displayTextCodec.encode(client.translate(text)),byte=>String.fromCharCode(byte)).join(''),
  weight:core=>coreTechnologyWeight(core,{count:()=>storage().types.length,type:index=>({bit:storage().types[index].techBitIndex,level:storage().types[index].level})}),
  update:(participant,mask)=>client.updateMetaParticipant(participant,mask),refreshInfo:()=>client.menu().refreshNativePacketInfo()
 });
}

// 고정 수신 본문과 원래 프로토콜 정보를 같은 등록표에 보관한다.
export function installClientMetaParticipantNameReceiver(client,dispatch){
 dispatch.observe(0x88,()=>{});dispatch.version(0x88,1,0);dispatch.requireLength(0x88,98);
 dispatch.registerCanonicalDirect(0x88,0x004b4680,(_sender,_connection,packet)=>{if(typeof client.receiveMetaParticipantName!=='function')throw new Error('메타 참가자 이름의 현재 Client 수신 장치 미연결');return client.receiveMetaParticipantName(packet);});
}
