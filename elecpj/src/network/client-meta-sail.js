// 메타 항해를 같은 Client의 실제 연결표·SHP 좌석·섬 Rig에 연결한다.
import {joinNativeMetaBattle,sailNativeMetaParticipant,dispatchNativeMetaSailInput} from './native-meta-sail.js';
import {moveNativeParticipantRig} from './native-island-rig.js';

// 현재 참가자 기록의 비정렬 SID를 읽는다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 항해의 실제 참가자 SID 범위');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 각 효과가 같은 장기 Client와 연결표를 직접 조회하도록 실제 장치를 조립한다.
export function clientMetaSailDevices(client){
 return {subscriber:()=>client.currentSubscriber(),seat:(participant,battle,slot)=>client.metaSeatPosition(participant,battle,slot),send:packet=>client.connectionGlobals().sendMutableNative(11,packet,client.playerRecords().records(),(...args)=>client.surfaceStorage().assertDisplay(...args)),animate:participant=>moveNativeParticipantRig(client.acquireMetaIslandRig(read(participant,0xb8),0,0),participant)};
}
// 현 Client의 참가자·연결표만 사용하며 별도 송신 성공을 만들지 않는다.
export function joinClientMetaBattle(client,parameter){return joinNativeMetaBattle(client.challengeGlobals(),parameter,clientMetaSailDevices(client));}
// 송신 뒤에도 현재 Client의 subscriber를 다시 조회한다.
export function sailClientMetaParticipant(client,position){return sailNativeMetaParticipant(client.challengeGlobals(),position,clientMetaSailDevices(client));}
// 경고·설정·메뉴는 실제 호스트에 주입받고 선택된 입력만 현재 항해 장치로 넘긴다.
export function dispatchClientMetaSailInput(client,event,ui){return dispatchNativeMetaSailInput(event,{...ui,join:parameter=>joinClientMetaBattle(client,parameter),sail:position=>sailClientMetaParticipant(client,position)});}
