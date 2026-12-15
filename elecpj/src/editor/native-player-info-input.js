// 같은 현재 PlayerInfo·CS와 전투 옵션에 원문 준비/시작·슬롯·추방 확인 입력을 전달한다.
import {decreaseBattleSlotRank,decreaseBattleSlotColor,toggleBattleSlotSpecial,increaseBattleSlotColor,increaseBattleSlotRank} from '../../../webpj/www/core/raw-battle-option-slots.js';
import {formatSuffix} from '../../../webpj/www/core/raw-squid-name.js';

// 실제 도달한 효과만 요구하고 같은 장치 객체에서 호출한다.
function call(h,name,...args){if(typeof h?.[name]!=='function')throw new Error('PlayerInfo 입력의 실제 장치 미연결');return h[name](...args);}
// 콜백 DWORD는 같은 32비트 부호 없는 표현으로 좁힌다.
function word(value){if(!Number.isInteger(value)||value< -0x80000000||value>0xffffffff)throw new TypeError('PlayerInfo 실제 DWORD 반환 필요');return value>>>0;}
// 같은 CS 또는 송신 배열의 비정렬 DWORD를 낮은 BYTE부터 읽는다.
function read(bytes,at){if(!(bytes instanceof Uint8Array)||at>bytes.length||4>bytes.length-at)throw new RangeError('PlayerInfo 입력의 실제 CS DWORD 부족');return new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(at,true);}
// 실제 송신 또는 CS 물리의 네 BYTE만 쓴다.
function put(bytes,at,value){if(!(bytes instanceof Uint8Array)||at>bytes.length||4>bytes.length-at)throw new RangeError('PlayerInfo 입력의 실제 DWORD 쓰기 범위');new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value>>>0,true);}
// 실제 CS 꼬리에서 지정 위치까지 존재하는지 확인하고 같은 물리를 빌린다.
function tail(bytes,at){if(!(bytes instanceof Uint8Array)||at>bytes.length)throw new RangeError('PlayerInfo 입력의 실제 CS 꼬리 범위');return bytes.subarray(at);}
// 실제 참가자 이름의 첫 NUL 앞 바이트를 손실 없는 이진 문자열로 읽는다.
function name(record){const bytes=tail(record,0x26),end=bytes.indexOf(0);if(end<0)throw new RangeError('PlayerInfo 추방 이름의 실제 NUL 없음');let result='';/* 종료 전의 바이트를 순서대로 복사한다. */for(let i=0;i<end;i+=1)result+=String.fromCharCode(bytes[i]);return result;}

// 비특수 변경은 헤더 전에, 특수 변경은 헤더와 초기 payload 뒤에 같은 옵션에 쓴다.
function change(node,kind,h){
 const record=call(h,'participant',node.player),options=tail(call(h,'battle',read(record,0xa4)),0x59);
 if(kind!=='special'){const slot=read(record,0xa8)|0;({rankDown:decreaseBattleSlotRank,colorDown:decreaseBattleSlotColor,colorUp:increaseBattleSlotColor,rankUp:increaseBattleSlotRank})[kind](options,slot);}
 call(h,'status',packet=>{
  const subscriber=read(call(h,'participant',node.player),4);
  if(kind==='special'){
   put(packet,4,subscriber);put(packet,8,0);toggleBattleSlotSpecial(options,read(record,0xa8)|0);
   if(node.player===word(call(h,'owner'))){const at=(read(record,0xa8)+0x3f)>>>0;if(at>=options.length)throw new RangeError('PlayerInfo 특수 슬롯의 실제 BYTE 범위');call(h,'auxiliary',options[at]!==0?1:0);}
  } else {put(packet,8,0);put(packet,4,subscriber);}
  put(packet,8,read(record,0x64)|0x4000);
 });
 call(h,'data',read(record,0xa4),options,0x57);
}

// 확인 메뉴는 메뉴 시작 뒤 이름을 읽고 같은 번역과 명령을 원문 순서로 작성한다.
function kickoff(node,h){
 const record=call(h,'participant',node.player);call(h,'beginMenu');const pattern=call(h,'translate','Kickoff "%s"?\n');if(typeof pattern!=='string'||[...pattern].some(character=>character.charCodeAt(0)>255))throw new TypeError('PlayerInfo 추방 서식의 실제 BYTE 문자열 필요');const playerName=name(record);let title;try{title=formatSuffix(pattern,playerName);}catch(error){if(error instanceof RangeError)throw new RangeError('PlayerInfo 추방 제목의 실제256BYTE 범위',{cause:error});throw error;}call(h,'title',title);
 const yes=call(h,'translate','Yes'),participant=node.player,command=word(call(h,'command',0x5429dc));call(h,'item',yes,command,participant);
 const no=call(h,'translate','No');call(h,'item',no,word(call(h,'command',0x5429dc)),0);call(h,'attachMenu');
}

// 비교에만 26비트를 쓰고 자기 준비/시작과 양쪽 태그 사건의 원문 반환을 지킨다.
export function handleNativePlayerInfo(node,event,first,second,h){
 if(!node)throw new TypeError('PlayerInfo 실제 노드 필요');/* 세 입력의 DWORD 범위를 각각 검사한다. */for(const value of [event,first,second])if(!Number.isInteger(value)||value<0||value>0xffffffff)throw new RangeError('PlayerInfo 입력 DWORD 범위 오류');
 const code=(event&0x03ffffff)>>>0;
 if(code===word(call(h,'command',0x5427a8))&&node.player){
  const player=node.player,ready=word(call(h,'serial',node.button)),owner=word(call(h,'owner'));
  if(first===ready&&player===owner){const record=call(h,'participant',player);call(h,'status',packet=>{put(packet,4,word(call(h,'subscriber')));const value=word(call(h,'buttonValue',node.button));let flags=read(record,0x64);flags=value?(flags|2):(flags&0xfffffffd);put(record,0x64,flags);put(packet,8,flags);});return 1;}
  if(first===word(call(h,'serial',node.start))&&player===owner){if(!node.reserved){call(h,'status',packet=>{put(packet,4,word(call(h,'subscriber')));put(packet,8,0x12);});node.reserved=1;}return 1;}
 } else {
  if(code===word(call(h,'command',0x542790))){if(first===word(call(h,'serial',node.text))){const player=node.player>>>0;
   if(second===((player+300)>>>0)){change(node,'rankDown',h);return 1;}if(second===((player+100)>>>0)){change(node,'special',h);return 1;}if(second===((player+200)>>>0)){change(node,'colorDown',h);return 1;}if(second===((player+400)>>>0))kickoff(node,h);
  }return 1;}
  if(code===word(call(h,'command',0x54278c))){if(first===word(call(h,'serial',node.text))){const player=node.player>>>0;
   if(second===((player+100)>>>0)){change(node,'special',h);return 1;}if(second===((player+200)>>>0)){change(node,'colorUp',h);return 1;}if(second===((player+300)>>>0))change(node,'rankUp',h);
  }return 1;}
 }
 return 0;
}
