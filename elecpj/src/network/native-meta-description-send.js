// 전투 설명 확정과71h 송신의 현재 권한·문자 물리를 처리한다.
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
// 원문 한 번의 설명 입력에서 복사할 수 있는 최대 바이트다.
const MAX_DESCRIPTION=40;
// 도달한 실제 효과만 선택 지점에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('전투 설명 송신의 선택된 실제 장치 미연결');return h[name];}
// 같은 실제 원문 필드에서 선택한 폭을 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('전투 설명 송신의 실제 읽기 범위');let value=0;/* 낮은 바이트부터 지정 폭을 조립한다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 지정된 폭만 덮어쓰고 다른 할당 입력을 보존한다.
function put(bytes,at,value,width=4){if(at>bytes.length||width>bytes.length-at)throw new RangeError('전투 설명 송신의 실제 쓰기 범위');/* 지정한 바이트를 순서대로 쓴다. */for(let i=0;i<width;i++)bytes[at+i]=value>>>(8*i);}
// 원문256BYTE 복사본에서 마지막 NUL과 첫 LF를 적용하고 후행 공백은 보존한다.
export function confirmNativeMetaBattleDescription(copied){if(!(copied instanceof Uint8Array)||copied.length<256)throw new RangeError('설명 확정의256BYTE 실제 복사 버퍼 부족');const bytes=copied.slice(0,256);bytes[255]=0;let end=0;/* 첫 NUL 또는 줄바꿈 앞에서만 자른다. */while(bytes[end]!==0&&bytes[end]!==10)end++;return bytes.slice(0,end);}
// 현재 자기 참가자·방장 권한 뒤에만 입력 바이트와 실제 송신을 선택한다.
export function sendNativeMetaBattleDescription(challenge,globals,battle,description,parameter,h){battle|=0;if(battle< -1||battle>=10)need(h,'assertion')('battleId >= -1 && battleId < CL_NUM_CHAL_BATTLES','\\Ns\\O\\Ch.cpp',0x580);const own=challenge.participant(globals.localOwner>>>0);if(battle===-1)battle=read(own,0xa4)|0;if(!read(own,0xa4)||read(own,0xa4)!==(battle>>>0)||!(read(own,0x64,1)&4)){need(h,'denied')();return;}if(description===null||description===undefined)return;if(!(description instanceof Uint8Array))throw new TypeError('전투 설명 실제 바이트 입력 필요');let count=0;/* 첫 NUL과 원문 최대40BYTE만 사용한다. */while(count<description.length&&count<MAX_DESCRIPTION&&description[count])count++;const length=count+1,packet=new Uint8Array(10+length);currentAllocationBytes(packet);put(packet,0,1,1);put(packet,1,0x71,1);put(packet,2,0,2);put(packet,4,battle,1);put(packet,9,length,1);packet.set(description.subarray(0,count),10);packet[10+count]=0;put(packet,5,parameter);need(h,'send')(packet);}
