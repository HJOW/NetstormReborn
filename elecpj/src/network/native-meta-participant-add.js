// 20h 수신에서 진입 당시 CS 기록과 하위 장치의 원문 호출 순서를 유지한다.
import {CHALLENGE_BYTES,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';

// 선택한 장치만 호출 지점에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('참가자 수신의 실제 장치 미연결:'+name);return h[name];}
// 원래 폭의 비정렬 필드만 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 수신의 실제 읽기 물리 부족');let value=0;for(let i=0;i<width;i+=1)value|=bytes[at+i]<<(i*8);return value>>>0;}
// 현재 기록에 지정 DWORD만 쓴다.
function put(bytes,at,value){if(at>bytes.length||4>bytes.length-at)throw new RangeError('참가자 수신의 실제 쓰기 물리 부족');for(let i=0;i<4;i+=1)bytes[at+i]=value>>>(i*8);}
// 원래 진입 CS의 기록을 빌리며 이후 현재 CS 교체와 구분한다.
function record(cs,index,battle){const count=battle?CHALLENGE_BATTLES:CHALLENGE_PARTICIPANTS,offset=battle?CHALLENGE_BATTLE_OFFSET:CHALLENGE_PARTICIPANT_OFFSET,stride=battle?CHALLENGE_BATTLE_BYTES:CHALLENGE_PARTICIPANT_BYTES;if(cs.length!==CHALLENGE_BYTES||index>=count)throw new RangeError('참가자 수신의 캡처 CS 기록 범위');return cs.subarray(offset+index*stride,offset+(index+1)*stride);}

// 생성 뒤 갱신된 참가자·전투 정보를 다시 읽어 채팅·화면에 전달한다.
export function receiveNativeMetaParticipantAdd(challenge,packet,h){
 const cs=challenge.bytes(),r=record(cs,read(packet,4,1),false);
 if(read(r,0x64,1)&1)need(h,'assertion')('!p->isValid()','\\Ns\\O\\Ch.cpp',0x5b4);
 need(h,'construct')(r,packet);
 const battle=read(r,0xa4);
 if(battle){
  const seat=read(r,0xa8),participant=read(packet,4,1),b=record(cs,battle,true);if(seat>=8)throw new RangeError('참가자 수신의 실제 전투 좌석8칸 범위');
  if(read(b,0x38+seat*4))need(h,'assertion')('!playerIds[slot]','\\Ns\\O\\Ch.cpp',0x1c8);
  put(b,0x38+seat*4,participant);need(h,'battle')(read(b,4));challenge.updateBattleVersionBoundsIn(cs,read(r,0xa4)|0,(expression,line)=>need(h,'assertion')(expression,'\\Ns\\O\\Ch.cpp',line));
 }
 const currentBattle=read(r,0xa4);
 if(currentBattle){const position=need(h,'seat')(r,currentBattle,read(r,0xa8)),bits=new DataView(new ArrayBuffer(8));bits.setFloat32(0,position[0],true);bits.setFloat32(4,position[1],true);put(r,0x9c,bits.getUint32(0,true));put(r,0xa0,bits.getUint32(4,true));}
 if(!(packet instanceof Uint8Array)||packet.length<0x35)throw new RangeError('참가자 Chat 이름의 실제 packet 물리 부족');
 need(h,'chat')(read(packet,5),packet.subarray(0x35),0x20);need(h,'update')(read(packet,4,1),0xff);need(h,'refreshInfo')();
}
