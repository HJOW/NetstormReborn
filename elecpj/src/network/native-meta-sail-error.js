// 메타 항해 실패 25h의 첫 자기 기록·안내·표시 순서를 처리한다.
import {CHALLENGE_PARTICIPANT_OFFSET,CHALLENGE_PARTICIPANT_BYTES,CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';
// 선택한 효과만 실제 도달 지점에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('항해 오류의 실제 장치 미연결');return h[name];}
// 선택한 폭만 낮은 바이트부터 읽고 미일치 기록도 사용 지점에서 거부한다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('항해 오류의 실제 기록/패킷 물리 부족');let value=0;/* 지정된 바이트를 원문 순서로 조립한다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 원문 40기록의 첫 subscriber 일치만 선택하고 안내 뒤 같은 기록을 재조회한다.
export function receiveNativeMetaSailError(challenge,packet,globals,h){const owner=globals.subscriber>>>0,cs=challenge.bytes();let record=null;
 /* 비활성·0번도 제외하지 않고 첫 일치의 물리를 보관한다. */for(let index=0;index<CHALLENGE_PARTICIPANTS;index++){const at=CHALLENGE_PARTICIPANT_OFFSET+index*CHALLENGE_PARTICIPANT_BYTES,candidate=cs.subarray(at,at+CHALLENGE_PARTICIPANT_BYTES);if(read(candidate,4)===owner){record=candidate;break;}}
 let message='',section='';switch(read(packet,6,2)){case 1:message='You have been kicked off!';break;case 2:message='ERROR: Invalid battle id';break;case 3:message='ERROR: Invalid battle slot id';break;case 4:message='That battle began before you got there';break;case 5:section='TooManyPirates';break;case 6:section='BattleVersionMismatch';break;case 7:section='BattleFailedDiags';break;default:break;}
 if(message){const text=need(h,'translate')(message);need(h,'note')(read(record,0xb8),text);}else if(section)need(h,'tell')(section);need(h,'update')(read(record,0),0xff);
}
