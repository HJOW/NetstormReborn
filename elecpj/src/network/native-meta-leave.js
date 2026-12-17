// 메타 장면 이탈 시 존·참가자·전투의 실제 객체와 가변 배열을 원문 순서로 반납한다.
import {clearMetaZoneMarker,META_ZONE_COUNT} from '../../../webpj/www/core/raw-meta-zone-cleanup.js';
import {CHALLENGE_BATTLES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';

// 지정 필드만 현재 실제 물리에서 읽는다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 이탈의 실제 DWORD 읽기 부족');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true);}
// 지정 DWORD만 낮은 바이트부터 지운다.
function zero(bytes,at){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 이탈의 실제 DWORD 쓰기 부족');bytes.fill(0,at,at+4);}
// 선택된 삭제 장치만 실제 도달 위치에서 요구한다.
function destroy(h,sid,flags){if(typeof h?.destroy!=='function')throw new Error('메타 이탈의 실제 삭제 장치 미연결');h.destroy(sid,flags);}

// 존→참가자→전투 순서이며 callback 뒤 참가자/전투 기록을 다시 조회한다.
export function leaveNativeMetaDisplay(challenge,zones,h){
 for(let index=0;index<META_ZONE_COUNT;index++)clearMetaZoneMarker(zones,index,{destroy:(sid,flags)=>destroy(h,sid,flags)}); // 현재 51존의 활성 마커만 지운다.
 for(let index=0;index<CHALLENGE_PARTICIPANTS;index++){ // SID0 참가자의 배열은 원문처럼 건너뛴다.
  const sid=read(challenge.participant(index),0xb8);if(!sid)continue;destroy(h,sid,0);zero(challenge.participant(index),0xb8);challenge.clearArray(challenge.participant(index).subarray(0xbc,0xcc));
 }
 for(let index=0;index<CHALLENGE_BATTLES;index++){ // 삭제 callback 복귀 뒤 현재 기록에만 SID0을 쓴다.
  const sid=read(challenge.battle(index),0x20);if(!sid)continue;destroy(h,sid,0);zero(challenge.battle(index),0x20);
 }
}
