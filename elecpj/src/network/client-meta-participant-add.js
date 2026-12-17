// 20h 참가자 수신을 현재 Client의 CS·화면·채팅 장치에 연결한다.
import {receiveNativeMetaParticipantAdd} from './native-meta-participant-add.js';

// 현재 패킷의 선택된 비정렬 DWORD만 읽는다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 참가자 수신의 실제 DWORD 부족');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 이름 문자열은 원문처럼 첫 NUL까지만 물리에서 읽는다.
function text(bytes){const end=bytes.indexOf(0);if(end<0)throw new RangeError('20h Chat packet 이름의 실제 NUL 물리 부족');return Array.from(bytes.subarray(0,end),byte=>String.fromCharCode(byte)).join('');}

// 원문의 메타 관문과 자기 참가자 준비 뒤 실제 생성·좌석·채팅·표시를 실행한다.
export function receiveClientMetaParticipantAdd(app,client,packet,gumps){
 const surface=client.surfaceStorage();if(!surface.ownerMode.challenge)return;
 const challenge=client.challengeGlobals();if(!challenge.current)surface.assertDisplay('CS','.\\State.cpp',0xd0d);
 if(read(packet,5)===client.currentSubscriber()){
  if(packet.length<5)throw new RangeError('20h 자기 참가자 BYTE 물리 부족');const game=client.gameplayGlobals();client.coreDataGlobals().select(game.player,Number(surface.ownerMode.challenge),packet[4],1);
  const local=client.localStateGlobals(),pending=local.metaPending(),refresh=local.metaRefresh();pending.value=(pending.value+1)>>>0;refresh.value=(refresh.value+1)>>>0;
 }
 const h={assertion:(...args)=>client.surfaceStorage().assertDisplay(...args),construct:(record,source)=>{if(typeof gumps!=='function')throw new Error('메타 참가자 현재 Gump 소유자 미연결');return client.constructMetaParticipant(gumps(),record,source);},battle:id=>client.updateMetaBattle(id),seat:(record,battle,slot)=>client.metaSeatPosition(record,battle,slot),
  chat:(subscriber,name,flags)=>{const channels=app._clientChatChannels;if(!channels)throw new Error('메타 참가자 현재 Chat 채널 미연결');return channels.add(subscriber,subscriber===client.currentSubscriber()?null:text(name),flags);},
  update:(participant,mask)=>client.updateMetaParticipant(participant,mask),refreshInfo:()=>client.menu().refreshNativePacketInfo()};
 receiveNativeMetaParticipantAdd(challenge,packet,h);
}

// 장기 수신표에 원문의 고정 진입점을 설치하며 기존 20h 관찰기는 보존한다.
export function installClientMetaParticipantAddReceiver(client,dispatch){
 dispatch.registerCanonicalDirect(0x20,0x004b4710,(_sender,_connection,packet)=>{if(!client.surfaceStorage().ownerMode.challenge)return;if(typeof client.receiveMetaParticipantAdd!=='function')throw new Error('메타 참가자 현재 Client 수신 장치 미연결');return client.receiveMetaParticipantAdd(packet);});
}
