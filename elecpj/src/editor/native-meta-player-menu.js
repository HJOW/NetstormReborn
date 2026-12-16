// 현재 CS 참가자의 자기 메뉴·다른 Player 메뉴와 신뢰도를 원문 순서로 처리한다.
import {formatPlayerMenuText} from '../../../webpj/www/core/raw-player-menu.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';

// 실제 도달한 선택 장치만 요구한다.
function call(h,name,...args){if(typeof h?.[name]!=='function')throw new Error('메타 참가자 메뉴의 실제 장치 미연결');return h[name](...args);}
// 실제 CS의 BYTE·WORD·DWORD를 낮은 바이트부터 읽는다.
function read(bytes,offset,width=4){if(!(bytes instanceof Uint8Array)||offset>bytes.length||width>bytes.length-offset)throw new RangeError('메타 참가자 메뉴의 실제 필드 범위');let value=0;for(let index=0;index<width;index+=1)value=(value|(bytes[offset+index]<<(index*8)))>>>0;return value;} // 원문 폭만 순서대로 조립한다.
// 참가자 이름의 첫 NUL까지 원문 표시 바이트를 유지한다.
function name(record){if(!(record instanceof Uint8Array)||record.length<0x26)throw new RangeError('메타 참가자 이름 필드 범위');const end=record.indexOf(0,0x26);if(end<0)throw new RangeError('메타 참가자 이름의 실제 NUL 없음');return displayTextCodec.decode(record.subarray(0x26,end));}
// 자기 메뉴는 현재 스택에서, 다른 참가자는 직접 반환된 메뉴를 같은 객체에 부착한다.
export function openNativeMetaParticipantMenu(record,x,y,h){
 if(read(record,4)===(call(h,'subscriber')>>>0)){
  call(h,'beginFancy');if(read(record,4)){const pattern=call(h,'translate','Player %s\n'),value=formatPlayerMenuText(pattern,[name(record)]);if(displayTextCodec.encode(value).length>=256)throw new RangeError('메타 참가자 메뉴의 실제 256BYTE 제목 범위');call(h,'title',value);}
  if(read(record,0xa4)){const text=call(h,'translate','Leave this Battle'),command=call(h,'command',0x542714);call(h,'item',text,command,0);}
  const text=call(h,'translate','View your Player Info'),subscriber=read(record,4),command=call(h,'command',0x542960);call(h,'item',text,command,subscriber);call(h,'attachCurrentObject',read(record,0xb8),x,y);return;
 }
 const menu=call(h,'playerMenu',read(record,4)),parent=call(h,'root');call(h,'attachObject',menu,read(record,0xb8),Math.fround(x),Math.fround(y),parent,0);
}
// 메타가 아니거나 게임 수가 0이면 100이며 비정상 비율도 100으로 제한한다.
export function nativeMetaPlayerReliability(metamap,participant,record){
 if(!metamap)return 100;if(typeof record!=='function')throw new Error('메타 참가자 신뢰도의 실제 CS 미연결');const bytes=record(participant),games=read(bytes,0x54,2);if(!games)return 100;const value=Math.trunc(read(bytes,0x56,2)*100/games);return value<101?value:100;
}
