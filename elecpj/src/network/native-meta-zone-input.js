// 메타 존의 메뉴와 확인 요청을 현재 원문 존 기록에 연결한다.
import {formatNativeMetaText} from './native-meta-crt-format.js';
// 실제 존 기록 하나의 고정 바이트 크기다.
const ZONE_BYTES=144;
// 선택된 장치만 원문 도달 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 객체 입력의 선택된 실제 장치 미연결');return h[name];}
// 선택한 실제 BYTE 폭만 낮은 자리부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 객체 입력의 현재 필드 물리 범위');let value=0;/* 지정 폭만 원문 바이트 순서로 조립한다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 배율 관문 뒤 현재 존 제목·하강·도움말 메뉴를 원문 순서로 연다.
export function inputNativeMetaZoneObject(sid,object,event,zones,h){const fixed=((((read(object,0x1a)&0x3fff)<<16)>>>0)+read(object,8,2))>>>0;if(fixed&&fixed!==0x10000)return false;need(h,'begin')();const offset=read(object,0xc,2)*ZONE_BYTES;if(!(zones instanceof Uint8Array)||offset>zones.length||ZONE_BYTES>zones.length-offset)throw new RangeError('메타 영역 메뉴의 실제51기록 물리 범위');const region=zones.subarray(offset,offset+ZONE_BYTES),pattern=need(h,'translate')('Challenge Area (id %d)\n'),title=formatNativeMetaText(pattern,[read(region,0)|0]);need(h,'title')(title);
 const label=need(h,'translate')('Decend to this Level'),command=need(h,'command')(0x542a94);need(h,'item')(label,command,read(region,0));if(need(h,'helpWord')()==null)need(h,'assertion')('helpWord','.\\Metadisplay.cpp',0x390);const type=read(object,10,1),helpCommand=need(h,'command')(0x542754),help=need(h,'helpWord')();if(help==null)throw new Error('메타 영역 진단복귀 뒤 Native NULL helpWord 접근');need(h,'item')(help,helpCommand,type);need(h,'reference')(sid,{x:event.x,y:event.y});return true;}
// 선택된 눌림에서만 signed 존 번호의 실제 확인을 요청한다.
export function dispatchNativeMetaZoneRequest(event,tell){if(((event.code>>>0)&0x03ffffff)!==0x020000e8)return false;if(!((event.code>>>0)&0x80000000)){if(typeof tell!=='function')throw new Error('메타 객체 입력의 선택된 실제 장치 미연결');tell(`QueryDecendToChalLevel(${event.y|0})`);}return true;}
