// 21h 참가자 이탈의 실제 CS·배열·하위 효과 순서를 보존한다.
import {CHALLENGE_BYTES,CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';

// 실제 선택 장치만 호출 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 참가자 제거의 실제 장치 미연결:'+name);return h[name];}
// 비정렬 BYTE·WORD·DWORD를 낮은 바이트부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 제거의 실제 읽기 물리 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 원래 폭만 목적 기록에 쓴다.
function put(bytes,at,value,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('참가자 제거의 실제 쓰기 물리 부족');for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 진입 당시 CS 물리에서만 참가자 또는 전투를 빌린다.
function record(cs,id,battle){const count=battle?CHALLENGE_BATTLES:CHALLENGE_PARTICIPANTS,offset=battle?CHALLENGE_BATTLE_OFFSET:CHALLENGE_PARTICIPANT_OFFSET,stride=battle?CHALLENGE_BATTLE_BYTES:CHALLENGE_PARTICIPANT_BYTES;if(cs.length!==CHALLENGE_BYTES||id>=count)throw new RangeError('참가자 제거의 실제 캡처 CS 기록 범위');return cs.subarray(offset+id*stride,offset+(id+1)*stride);}
// 송신 관찰은 진단 뒤 현재 인원 수를 다시 읽는다.
export function observeNativeMetaParticipantRemove(packet,sending,assertion){if(!sending)return;if(read(packet,4,1)===255){if(typeof assertion!=='function')throw new Error('21h 현재 진단 장치 미연결');assertion('numPlayers != (unsigned char)-1',0x586);}put(packet,2,read(packet,4,1)+5,2);}
// 실제 Rig 이탈과 이미지 반납 후 같은 기록의 115 DWORD를 지운다.
export function destroyNativeMetaParticipant(p,challenge,h){const downward=(read(p,0x64,1)&0xa0)===0;need(h,'leave')(read(p,0xb8),downward);challenge.clearArray(p.subarray(0xbc,0xcc));for(let at=0;at<CHALLENGE_PARTICIPANT_BYTES;at+=4)put(p,at,0);}
// 참가자 범위·활성·전투 좌석·채팅·제거를 실제 순서로 수행한다.
export function removeNativeMetaParticipant(cs,id,challenge,h){
 id|=0;if(id<1||id>39){need(h,'assertion')('0 < pId && pId < CL_NUM_CHAL_PLAYERS','\\Ns\\O\\Ch.cpp',0x499);need(h,'log')('Cannot delete illegal player number '+id+'\n');return;}
 const p=record(cs,id,false);if(need(h,'checking')()&&!(read(p,0x64,1)&1))need(h,'assertion')('p->isValid()','\\Ns\\O\\Ch.cpp',0x4a1);
 if(!(read(p,0x64,1)&1)){need(h,'log')('Cannot delete invalid player number '+id+'\n');return;}
 const battle=read(p,0xa4);if(battle){const b=record(cs,battle,true),slot=read(p,0xa8);if(slot>=8)throw new RangeError('참가자 제거의 실제 좌석8칸 범위');put(b,0x38+slot*4,0);need(h,'battle')(read(b,4));challenge.updateBattleVersionBoundsIn(cs,read(p,0xa4)|0,(expression,line)=>need(h,'assertion')(expression,'\\Ns\\O\\Ch.cpp',line));}
 need(h,'chat')(read(p,4));destroyNativeMetaParticipant(p,challenge,h);
}
// 입력 개수를 하위 호출 뒤 재조회하며 빈 입력도 NSInfo를 갱신한다.
export function receiveNativeMetaParticipantRemove(challenge,packet,h){const cs=challenge.bytes();let index=0;while(index<read(packet,4,1)){removeNativeMetaParticipant(cs,read(packet,5+index,1),challenge,h);index++;}need(h,'refreshInfo')();}
