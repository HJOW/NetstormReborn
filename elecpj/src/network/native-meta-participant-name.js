// 원본 메타 참가자의 길드 이름표와 88h 수신을 현재 CS 기록에 적용한다.
import {CHALLENGE_PARTICIPANTS} from './raw-challenge-state.js';

// 선택된 원본 효과를 실행할 때 실제 장치가 있는지 확인한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 참가자 이름의 실제 장치 미연결');return h[name];}
// 비정렬 필드를 낮은 바이트부터 선택한 폭만 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 참가자 이름의 실제 필드 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;} // 각 바이트를 순서대로 합친다.
// 첫 NUL 앞의 원문 바이트를 한 글자당 한 바이트인 문자열로 빌린다.
function text(bytes,at){if(!(bytes instanceof Uint8Array)||at>bytes.length)throw new RangeError('메타 참가자 문자열 시작 범위');const end=bytes.indexOf(0,at);if(end<0)throw new RangeError('메타 참가자 문자열 NUL 물리 부족');return Array.from(bytes.subarray(at,end),value=>String.fromCharCode(value)).join('');}
// 원본 서식의 문자열·정수와 이스케이프를 순서대로 채운다.
function format(pattern,values){let out='',arg=0;for(let i=0;i<pattern.length;i++){if(pattern[i]!=='%'){out+=pattern[i];continue;}const spec=pattern[++i];if(spec==='%'){out+='%';continue;}if(arg>=values.length||(spec!=='s'&&spec!=='d'))throw new Error('메타 이름표 서식 오류');out+=spec==='d'?String(values[arg++]|0):values[arg++];}return out;}
// 번역·기술 값 호출 뒤 길드만 줄여 이름표 버퍼와 종료 NUL을 지킨다.
export function writeNativeMetaParticipantLabel(record,prefix,h){
 const warning=(read(record,0x64)&0x800)?'~[IfortGump.L1]':'',pattern=need(h,'translate')('~j%s%s~w%s\n~yLevel ~w%d ~yRank ~w%d\n'),rank=read(record,0x58,1)+1,level=need(h,'weight')(record.subarray(0x54,0x5e)),name=text(record,0x26);if(record.length<0xd8)throw new RangeError('메타 이름표 시작 범위');const destination=record.subarray(0xd8);let guild=prefix;
 for(;;){ // 실제 목적지 길이에 맞을 때까지 원본과 같은 길드 끝 문자를 줄인다.
  const output=format(pattern,[guild,warning,name,level,rank]);if(Array.from(output).some(char=>char.charCodeAt(0)>255))throw new RangeError('메타 이름표 실제 바이트 범위');
  if(destination.length){const written=Math.min(output.length,destination.length-1);for(let i=0;i<written;i++)destination[i]=output.charCodeAt(i);destination[written]=0;} // snprintf처럼 실패한 시도도 잘린 출력과 NUL을 남긴다.
  if(output.length<destination.length)return;
  if(guild.length>3&&guild.endsWith(':'))guild=guild.slice(0,-2)+':';else if(guild.length)guild='';else throw new RangeError('메타 참가자 이름표의 실제 CS 문자열 물리 초과');
 }
}
// 현재 길드 기록을 접두사로 바꾸어 같은 이름표를 다시 쓴다.
export function rebuildNativeMetaParticipantLabel(record,h){const guild=text(record,8);writeNativeMetaParticipantLabel(record,guild?`~a${guild}:`:'',h);}
// 매 반복 현재 CS의 활성 참가자를 읽고 표시 및 NSInfo를 차례로 갱신한다.
export function refreshNativeMetaPlayers(challenge,h){for(let i=0;i<CHALLENGE_PARTICIPANTS;i++){const record=challenge.participant(i);if(!(read(record,0x64,1)&1))continue;rebuildNativeMetaParticipantLabel(record,h);need(h,'update')(i,0xff);need(h,'refreshInfo')();}} // 하위 장치가 CS를 바꾸면 다음 반복은 새 CS를 조회한다.
// 88h 송신자를 찾아 활성 기록에 원문 순서로 길드를 복사하고 표시를 갱신한다.
export function receiveNativeMetaParticipantName(challenge,packet,h){const participant=challenge.findParticipantBySubscriber(read(packet,4));if(participant===null)throw new RangeError('88h subscriber의 실제 CS 참가자 포인터 없음');const record=challenge.participant(participant);if(!(read(record,0x64,1)&1))return;
 for(let offset=0;;offset++){const value=read(packet,8+offset,1);if(8+offset>=record.length)throw new RangeError('88h 이름 복사의 실제 CS 물리 초과');record[8+offset]=value;if(!value)break;} // 입력을 먼저 읽고 같은 바이트를 쓰고서 NUL을 확인한다.
 rebuildNativeMetaParticipantLabel(record,h);need(h,'update')(read(record,0),0xff);need(h,'refreshInfo')();
}
