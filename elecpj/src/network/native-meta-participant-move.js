// 22h 참가자 이동의 캡처 CS·현재 패킷과 선택된 효과 순서를 보존한다.
import {CHALLENGE_BYTES,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';
// 선택된 장치는 실제 호출 위치에서만 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 참가자 이동의 실제 장치 미연결:'+name);return h[name];}
// 지정한 원문 폭을 낮은 바이트부터 읽고 쓴다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 이동의 실제 읽기 물리 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 범위를 검사해 지정 폭의 값을 리틀 엔디언으로 쓴다.
function put(bytes,at,value,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 이동의 실제 쓰기 물리 부족');for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 진입 시 캡처한 같은 CS의 참가자 또는 전투를 빌린다.
function record(cs,id,battle){const count=battle?CHALLENGE_BATTLES:CHALLENGE_PARTICIPANTS,offset=battle?CHALLENGE_BATTLE_OFFSET:CHALLENGE_PARTICIPANT_OFFSET,stride=battle?CHALLENGE_BATTLE_BYTES:CHALLENGE_PARTICIPANT_BYTES;if(cs.length!==CHALLENGE_BYTES||id>=count)throw new RangeError('참가자 이동의 실제 캡처 CS 범위');return cs.subarray(offset+id*stride,offset+(id+1)*stride);}
// 부호 있는 WORD 플래그와 실제 전투 좌석을 해석한다.
function flags(packet){return (read(packet,5,2)<<16>>16)>>>0;}
// 좌석 번호(0~7)를 전투 기록 안의 좌석 위치로 바꾼다.
function slot(value){if(value>=8)throw new RangeError('참가자 이동의 실제 좌석8칸 물리 범위');return 0x38+value*4;}
// 같은 32비트 float 저장·비트를 변환한다.
function floating(bits){const v=new DataView(new ArrayBuffer(4));v.setUint32(0,bits,true);return v.getFloat32(0,true);}
// float32 값을 저장 비트 DWORD로 바꾼다.
function bits(value){const v=new DataView(new ArrayBuffer(4));v.setFloat32(0,value,true);return v.getUint32(0,true);}
// 표시 callback 뒤에도 진입 CS에서 현재 전투 버전을 집계한다.
function bounds(challenge,cs,battle,h){challenge.updateBattleVersionBoundsIn(cs,battle|0,(expression,line)=>need(h,'assertion')(expression,'\\Ns\\O\\Ch.cpp',line));}
// 같은 mutable 패킷을 직접 갱신하고 원문 순서의 좌석·표시·채팅 효과를 실행한다.
export function receiveNativeMetaParticipantMove(challenge,packet,subscriber,known,h){
 const cs=challenge.bytes(),r=record(cs,read(packet,4,1),false),owner=need(h,'owner')()>>>0,newBattle=read(packet,0xf,1),own=record(cs,owner,false),ownBattle=read(own,0xa4),oldBattle=read(r,0xa4),changed=oldBattle!==newBattle,refresh=(read(packet,4,1)===owner&&changed)||Boolean(ownBattle&&(ownBattle===oldBattle||ownBattle===newBattle));
 if(changed||read(r,0xa8)!==read(packet,0x10,1)){
  if(read(packet,5,1)&8){need(h,'kick')(oldBattle,read(r,0xa8));if(read(r,4)===(subscriber.value>>>0))need(h,'kickedSound')();if(!read(r,0xa4))need(h,'assertion')('p->battle != 0','\\Ns\\O\\Ch.cpp',0x5fb);}
  const from=read(r,0xa4);if(from){const b=record(cs,from,true);put(b,slot(read(r,0xa8)),0);need(h,'battle')(read(b,4));bounds(challenge,cs,read(r,0xa4),h);put(r,0x64,read(r,0x64)&0xfffffffb);}
  const to=read(packet,0xf,1);if(to){const id=read(packet,4,1),seat=read(packet,0x10,1),b=record(cs,to,true),at=slot(seat);if(read(b,at))need(h,'assertion')('!playerIds[slot]','\\Ns\\O\\Ch.cpp',0x1c8);put(b,at,id);need(h,'battle')(read(b,4));bounds(challenge,cs,read(packet,0xf,1),h);const y=read(r,0xa0),x=read(r,0x9c);need(h,'thunder')(floating(x),floating(y));if(known.value&&read(packet,4,1)===(need(h,'owner')()>>>0))need(h,'music')();}
 }
 put(packet,5,read(packet,5,1)&0xf7,1);const difference=(flags(packet)^read(r,0x64))>>>0;if((difference&2)&&read(packet,0xf,1)&&ownBattle===read(packet,0xf,1))need(h,'dropSound')();put(r,0x64,flags(packet));
 const battle=read(packet,0xf,1);let position=[read(packet,7),read(packet,0xb)];put(r,0xa4,battle);put(r,0xa8,read(packet,0x10,1));if(battle){const point=need(h,'seat')(r,battle,read(r,0xa8));position=[bits(point[0]),bits(point[1])];}
 if(floating(read(r,0x9c))!==floating(position[0])||floating(read(r,0xa0))!==floating(position[1])){put(r,0x9c,position[0]);put(r,0xa0,position[1]);need(h,'animate')(r);}put(r,0x9c,position[0]);put(r,0xa0,position[1]);
 if((difference&4)&&(read(packet,5,1)&4)&&read(packet,0xf,1)&&read(packet,4,1)===owner){need(h,'resetOptions')(record(cs,read(packet,0xf,1),true).subarray(0x59,0xb0));const current=read(packet,0xf,1);need(h,'sendOptions')(current,record(cs,current,true).subarray(0x59,0xb0));}
 if(changed){if(read(packet,4,1)===owner){need(h,'chatMode')(0);if(read(r,0xa4))need(h,'chatMode')(1);}else if(read(own,0xa4))need(h,'chatMembers')();}
 if(refresh)need(h,'refreshInfo')();need(h,'update')(read(packet,4,1),0xff);need(h,'refreshCore')();need(h,'rebuildName')(read(packet,4,1));
}
