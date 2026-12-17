// 71h 전투 설명의 실제 부분 복사·정제·표시 순서를 수행한다.
// 원문의41BYTE 상한이며 마지막으로 복사한 바이트를 NUL로 덮는다.
const DESCRIPTION_CAPACITY=41;
// 도달한 효과만 원문 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('전투 설명 수신의 선택된 실제 장치 미연결');return h[name];}
// 비정렬 입력에서 선택한 폭만 낮은 바이트부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('전투 설명 수신의 실제 읽기 범위');let value=0;/* 선택된 바이트만 원문 순서로 조립한다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 이미 읽은 값을 같은 폭으로만 쓰고 주변 물리는 보존한다.
function put(bytes,at,value,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('전투 설명 수신의 실제 쓰기 범위');/* 각 바이트를 원문 순서대로 기록한다. */for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 잘못된 전투·길이에서 조기 반환하고 정상 입력은 현재 설명만 복사한다.
export function receiveNativeMetaBattleDescription(challenge,packet,h){const battle=challenge.battle(read(packet,4,1));if(!(read(battle,0,1)&1)){need(h,'log')(`ERROR in handleChatBattleUpdate: battle ${read(packet,4,1)} is not valid!\n`);return;}
 const length=read(packet,9,1);if(length>DESCRIPTION_CAPACITY){need(h,'log')(`ERROR in handleChatBattleUpdate: desc too long\n[bufferLen == 41, optionLen == ${length}]\n`);need(h,'updateBattle')(read(packet,4,1));return;}
 let at=0;/* 캐시한 크기의 완전한 DWORD를 읽은 뒤 순서대로 쓴다. */for(let words=length>>>2;words;words--,at+=4)put(battle,0xf9+at,read(packet,10+at));/* 나머지 바이트도 각각 읽은 뒤 같은 위치에 쓴다. */for(let bytes=length&3;bytes;bytes--,at++)put(battle,0xf9+at,read(packet,10+at,1),1);
 put(battle,0xf8+read(packet,9,1),0,1);at=0xf9;let value=read(battle,at,1);/* 첫 NUL까지 원문의 일곱 ASCII 제어 문자만 공백으로 바꾼다. */while(value){if(value===7||value===8||value===12||value===10||value===13||value===9||value===11)put(battle,at,32,1);at++;value=read(battle,at,1);}
 need(h,'refreshObject')(read(battle,0x20));need(h,'updateBattle')(read(packet,4,1));
}
