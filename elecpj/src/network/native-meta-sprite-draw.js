// 메타 참가자 이미지와 전투섬 오버레이의 원문 순서를 표시 장치에 위임한다.
import {cameraFtolLow} from '../../../webpj/www/render/camera-view.js';
// 원문 8자리 오버레이 순서다.
const SEAT_ORDER=Object.freeze([4,0,6,2,7,3,5,1]);
// 선택된 실제 효과만 도달 위치에서 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 Sprite Draw의 선택된 실제 장치 미연결');return h[name];}
// 선택한 폭을 낮은 바이트부터 조립한다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 Sprite Draw의 현재 필드 물리 범위');let value=0;/* 해당 바이트만 순서대로 읽는다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 설명 첫 NUL까지 현재 기록에서 읽는다.
function description(battle){let at=0xf9;/* 실제 기록의 첫 NUL을 찾는다. */while(at<battle.length&&battle[at])at++;if(at===battle.length)throw new RangeError('메타 Sprite 설명 NUL 물리 범위');return Array.from(battle.subarray(0xf9,at),byte=>String.fromCharCode(byte)).join('');}
// 고정 소수 상위14비트와 분수를 합치고 0만 1배로 바꾼다.
function scale(object){const value=((((read(object,0x1a)&0x3fff)<<16)>>>0)+read(object,8,2))>>>0;return (value||0x10000)|0;}
// 원문 32BYTE 글꼴 문맥을 만든다.
function context(font,color,shadow){return[2,font,color,0,0,shadow,1,1];}
// 먼저 측정하고 signed32 감김으로 중앙 좌표에 출력한다.
function center(text,point,ctx,offset,h){const size=need(h,'measure')(text,ctx),x=(point.x-Math.trunc(size[0]/2))|0,y=((point.y-Math.trunc(size[1]/2))-offset)|0;need(h,'text')(text,{x,y},ctx);}
// 원문 숨김·동적 이미지·전투섬 배율과 자리별 추가 출력을 처리한다.
export function drawNativeMetaSprite(object,point,g,h){const flags=read(object,0x1a);if(flags&0x4000)return;
 if(read(object,10,1)!==g.challenge.battleType){let image;if(flags&0x8000){const qa=read(object,0xc,2);if(!qa)throw new RangeError('메타 참가자 kill Image의 Native NULL 접근');image=need(h,'rigImage')(qa);}else{const qa=read(object,0xc,2);if(qa>=40)need(h,'assertion')('q >= 0 && q < CL_NUM_CHAL_PLAYERS','.\\Metadisplay.cpp',0x2fd);image=g.challenge.participant(read(object,0xc,2)).subarray(0xbc,0xd0);}if(!read(image,4))need(h,'assertion')('imgPtr->shape != NULL','.\\Metadisplay.cpp',0x305);const fixed=scale(object),product=Math.imul(fixed,11);need(h,'image')(image,point,fixed,Math.trunc(product/16));return;}
 let battle=null,maximum=-1,minimum=256,hasDescription=false;if(flags&0x8000){const qa=read(object,0xc,2);if(qa)need(h,'rigImage')(qa);}else{const qa=read(object,0xc,2);if(qa>=10)need(h,'assertion')('q >= 0 && q < CL_NUM_CHAL_BATTLES','.\\Metadisplay.cpp',0x27a);battle=g.challenge.battle(read(object,0xc,2));minimum=read(battle,0x1c)|0;maximum=read(battle,0x18)|0;hasDescription=read(battle,0xf9,1)!==0;}
 const fixed=scale(object),frame=read(object,0x24),type=need(h,'type')();need(h,'shape')(type,frame,point,fixed,fixed);const extended=fixed/65536,stored=Math.fround(extended),outside=!((extended>=0.9&&stored<=1.1)||stored===0);
 if(maximum>=0&&minimum<256&&!outside){if(maximum<=78&&minimum>=78){if(hasDescription)center(description(battle),point,context(6,g.normalColor,g.textColor),0,h);}else{const versionContext=context(0,g.ownColor,g.textColor),versions={37:'Netstorm 37',62:'Netstorm 62 Patch',63:'Netstorm 63 Alpha Patch',64:'Netstorm 64',65:'Dark Skies Expansion 65'},version=need(h,'translate')(versions[maximum]??'Incompatible');if(hasDescription)center(description(battle),point,context(6,g.normalColor,g.textColor),0,h);center(version,point,versionContext,15,h);}}
 if(!battle)return;const overlayType=need(h,'type')();/* 실제 좌석 8개를 원문 고정표 순서로 검사한다. */for(let seat=0;seat<SEAT_ORDER.length;seat++){if(!read(battle,0x38+seat*4))continue;const offset=SEAT_ORDER[seat],source=(need(h,'firstFrame')(overlayType,67)+offset)|0,muzzle=need(h,'muzzle')(overlayType,source),y=cameraFtolLow(muzzle[1]*stored+point.y),x=cameraFtolLow(muzzle[0]*stored+point.x),target=(need(h,'firstFrame')(overlayType,66)+offset)|0;need(h,'shape')(overlayType,target>>>0,{x,y},fixed,fixed);}}
