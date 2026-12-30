// 24h 전투섬 제거의 진입 CS·실제 패킷 ID·부분 효과를 보존한다.
import {CHALLENGE_BATTLE_OFFSET,CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLES,CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';
// 실제 선택 장치는 해당 효과 위치에서만 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 전투 삭제 실제 장치 미연결:'+name);return h[name];}
// 비정렬 BYTE·DWORD만 낮은 바이트부터 읽고 쓴다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 전투 삭제 실제 읽기 범위');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 범위를 검사해 DWORD를 리틀 엔디언으로 쓴다.
function put(bytes,at,value){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 전투 삭제 실제 쓰기 범위');for(let i=0;i<4;i++)bytes[at+i]=value>>>(8*i);}
// Rig 이탈과 이미지 반납 뒤 전투 기록 초기화·40참가자 진단을 실행한다.
export function receiveNativeMetaBattleRemove(challenge,packet,h){
 const id=read(packet,4,1),bytes=challenge.bytes();if(id>=CHALLENGE_BATTLES)throw new RangeError('메타 삭제 실제 전투10기록 범위');const record=bytes.subarray(CHALLENGE_BATTLE_OFFSET+id*CHALLENGE_BATTLE_BYTES,CHALLENGE_BATTLE_OFFSET+(id+1)*CHALLENGE_BATTLE_BYTES);
 if(!(read(record,0,1)&1)){need(h,'log')('ERROR in handleChalBattleDel: battle '+read(packet,4,1)+" doesn't exist!\n");return;}
 need(h,'leave')(read(record,0x20));challenge.clearArray(record.subarray(0x24,0x34));for(let word=0;word<0x49;word++)put(record,word*4,0); // 기존 전투의 73 DWORD 전체를 같은 순서로 지운다.
 put(record,0x18,0xffffffff);put(record,0x1c,0x100);for(let peer=0;peer<CHALLENGE_PARTICIPANTS;peer++)if(read(bytes,CHALLENGE_PARTICIPANT_OFFSET+peer*CHALLENGE_PARTICIPANT_BYTES+0xa4)===read(packet,4,1))need(h,'assertion')('chalPlayer[i].battle != z->battle','\\Ns\\O\\Ch.cpp',0x696); // 각 반복에서 현재 패킷 ID를 다시 읽는다.
}
