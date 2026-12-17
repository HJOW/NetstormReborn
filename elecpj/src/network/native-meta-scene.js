// 메타 존 장면의 선행 표시·두 링·이름표 순서를 현재 CS와 기록표에서 수행한다.
import {updateNativeMetaParticipant} from './native-meta-participant-display.js';
import {updateNativeMetaBattle} from './native-meta-battle-display.js';
import {metaProjectionDenominator,projectMetaObject} from './native-meta-projection.js';
import {clearMetaZoneMarker,META_ZONE_COUNT,META_ZONE_STRIDE} from '../../../webpj/www/core/raw-meta-zone-cleanup.js';
import {cameraFtolLow} from '../../../webpj/www/render/camera-view.js';
// 원문 PE의 PI·1/22와 전체 원주 상수다.
const PI=3.1415927410125732,INV22=0.04545454680919647,CIRCLE=6.2831854820251465;
// 도달한 선택 장치만 조회한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 장면 실제 장치 미연결:'+name);return h[name];}
// 실제 지정 폭을 낮은 바이트부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 장면 실제 읽기 물리 부족');let value=0;/* 지정 폭의 낮은 바이트부터 합친다. */for(let i=0;i<width;i++)value|=bytes[at+i]<<(8*i);return value>>>0;}
// 실제 DWORD 위치에만 값을 쓴다.
function put(bytes,at,value){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||4>bytes.length-at)throw new RangeError('메타 장면 실제 쓰기 물리 부족');/* 현재 네 바이트만 낮은 자리부터 덮는다. */for(let i=0;i<4;i++)bytes[at+i]=value>>>(8*i);}
// 현재 단정도 비트를 DWORD로 돌려준다.
function bits(value){const view=new DataView(new ArrayBuffer(4));view.setFloat32(0,value,true);return view.getUint32(0,true);}
// 선택한 144BYTE 존만 실제 표에서 빌린다.
function zone(records,index){const at=index*META_ZONE_STRIDE;if(!(records instanceof Uint8Array)||at>records.length||META_ZONE_STRIDE>records.length-at)throw new RangeError('메타 장면 실제 존 물리 부족');return records.subarray(at,at+META_ZONE_STRIDE);}
// 존 설명은 기록 안의 실제 NUL까지만 읽는다.
function description(record){const end=record.indexOf(0,0x5c);if(end<0)throw new RangeError('메타 존 설명의 실제 NUL 없음');return Array.from(record.subarray(0x5c,end),value=>String.fromCharCode(value)).join('');}
// 두 원문 링의 정원·반경과 현재 화면 중심을 계산한다.
function layout(g,extent,remaining){const d=g.display,geometry=d.challenge.geometry(),counts=[],radii=[],origin=[];if(g.geometryMode){origin.push(geometry.origin[0],geometry.origin[1]);const flags=d.screenFlags&16;/* 두 현재 반경에서 정원을 하나씩 줄인다. */for(let ring=0;ring<2;ring++){const radius=geometry.radii[ring],capacity=cameraFtolLow(PI/Math.asin(extent/radius)),selected=capacity<remaining?capacity:remaining;counts.push(selected);remaining=(remaining-selected)|0;radii.push(flags?radius*60*INV22:radius);}}else{origin.push(Math.fround(((g.target.limits[0]+d.view.width)|0)*0.03125),Math.fround(((g.target.limits[1]+d.view.height)|0)*INV22));const capacity=cameraFtolLow(PI/Math.asin(extent/22)),flags=d.screenFlags&16;/* 같은 고정 반경의 두 정원을 순서대로 채운다. */for(let ring=0;ring<2;ring++){const selected=capacity<remaining?capacity:remaining;counts.push(selected);remaining=(remaining-selected)|0;radii.push(flags?60:22);}}return{counts,radii,origin};}
// 256BYTE C 서식의 선택된 문자열·정수와 폭을 바이트 문자열로 처리한다.
function format(pattern,args){let output='',index=0;pattern=String(pattern).split('\0',1)[0];/* 서식의 바이트와 선택된 인자만 순서대로 쓴다. */for(let at=0;at<pattern.length;){if(pattern[at]!=='%'){output+=pattern[at++];}else{const match=/^%([-+ #0]*)(\d*)(?:\.(\d+))?([ds%])/u.exec(pattern.slice(at));if(!match)throw new Error('메타 존 CRT 서식 미복원');at+=match[0].length;if(match[4]==='%')output+='%';else{if(index>=args.length)throw new Error('메타 존 CRT 서식 인자 부족');const value=args[index++],width=Number(match[2]||0),precision=match[3]===undefined?null:Number(match[3]);if(width>255||(precision!==null&&precision>255))throw new RangeError('메타 존 원문256BYTE 서식 초과');let part;if(match[4]==='d'){if(typeof value!=='number')throw new TypeError('메타 존 정수 서식 인자 오류');const n=value|0;let digits=n===0&&precision===0?'':String(Math.abs(n));if(precision!==null)digits=digits.padStart(precision,'0');const sign=n<0?'-':match[1].includes('+')?'+':match[1].includes(' ')?' ':'';if(match[1].includes('0')&&!match[1].includes('-')&&precision===null)digits=digits.padStart(Math.max(0,width-sign.length),'0');part=sign+digits;}else{if(typeof value!=='string')throw new TypeError('메타 존 문자열 서식 인자 오류');part=precision===null?value:value.slice(0,precision);}output+=match[1].includes('-')?part.padEnd(width,' '):part.padStart(width,' ');}}if(output.length>=256)throw new RangeError('메타 존 원문256BYTE 서식 초과');}if([...output].some(char=>char.charCodeAt(0)>255))throw new RangeError('메타 존 실제 바이트 문자열 필요');return output;}
// 새 텍스트 또는 현재 serial의 기존 노드를 빌리고 가상 Push 뒤 내용을 비운다.
function label(serial,expression,line,h){if(!serial)return need(h,'createText')();const token=need(h,'findSerial')(serial);if(!token)need(h.display,'assertion')(expression,'.\\Metadisplay.cpp',line);need(h.display,'push')(token);need(h,'clearText')(token);return token;}
// 현재 Gump 크기·부모를 사용해 객체에 부착하고 깊이를 쓴다.
function attachLabel(token,sid,centered,g,h){need(h,'fitText')(token,0,0);const node=need(h.display,'gump')(token);node.flags=(node.flags|0x20000)>>>0;need(h,'reference')(token,sid);const x=Math.fround(node.baseWidth*-0.5),y=centered?Math.fround(node.baseHeight*-0.5):10;need(h.display,'attach')(token,x,y,g.display.attachParent,0);node.depth=19;}
// 원문 선행 갱신 뒤 현재 존만 차례로 만들고 마지막에 카메라 예약을 처리한다.
export function buildNativeMetaScene(g,h){const d=g.display;if(!d.playerKnown)return;need(h.display,'denominator')(metaProjectionDenominator(d.challenge.projection().camera));/* 같은 51개 존의 실제 마커를 먼저 지운다. */for(let i=0;i<META_ZONE_COUNT;i++)clearMetaZoneMarker(g.zones,i,{destroy:(...args)=>need(h.display,'destroy')(...args)});/* 실제 참가자 1~39를 현재 표에서 순회한다. */for(let i=1;i<40;i++)updateNativeMetaParticipant(i,0xff,d,h.display);/* 실제 전투 1~9를 현재 표에서 순회한다. */for(let i=1;i<10;i++)updateNativeMetaBattle(i,d,h.display);
 let count=0;/* 자기 존을 포함한 양수 기록 수만 센다. */for(let i=1;i<META_ZONE_COUNT;i++)if((read(zone(g.zones,i),0)|0)>0)count++;
 const white=g.white,green=g.green,black=g.black,textContext=[2,6,white,0,0,black,1,1],numberContext=[2,0,green,0,0,black,1,1],extent=need(h,'glyphExtent')(g.glyphType),rings=layout(g,extent,(count-1)|0);let ring=0,slot=0;
 /* 현재 기록을 다시 읽고 자기 존과 비활성 존은 건너뛴다. */for(let i=1;i<META_ZONE_COUNT;i++){const record=zone(g.zones,i),id=read(record,0);if((id|0)<=0||id===g.zone)continue;if(ring>=2){need(h.display,'assertion')('rIndex < CL_NUM_ZONE_RINGS','.\\Metadisplay.cpp',0x681);throw new RangeError('메타 존 두 링의 실제 지역배열 범위');}
  const old=read(record,0x4c);let sid=old;if(!old){sid=need(h,'create')(g.glyphType,2);put(record,0x4c,sid);put(record,0x50,0);put(record,0x54,0);put(record,0x58,0);const limit=need(h,'frameCount')(sid),raw=need(h.display,'raw')(sid);put(raw,0x24,need(h,'selectFrame')(limit));}
  const raw=need(h.display,'raw')(sid);if(old)need(h.display,'unpop')(sid,0);need(h.display,'setKind')(sid,i);const capacity=rings.counts[ring],flags=d.screenFlags&16,angle=CIRCLE/capacity*slot,x=Math.fround(Math.cos(angle)*rings.radii[ring]+rings.origin[0]),y=Math.fround(Math.sin(angle)*rings.radii[ring]+rings.origin[1]);put(record,0x88,bits(x));put(record,0x8c,bits(y));const projected=projectMetaObject(raw,d.challenge.projection(),d.view,d.screenFlags,x,y,flags?4:0,true);need(h.display,'move')(sid,projected.position[0],projected.position[1],0);
  if(!projected.clipped){const statistics=label(read(record,0x50),'tg[0] != NULL',0x6bf,h);if((read(record,4)|0)>0){const pattern=need(h.display,'translate')('Players:%d  Avg Level:%d'),text=format(pattern,[read(record,4)|0,read(record,8)|0]);need(h,'appendText')(statistics,text,textContext,-1);}attachLabel(statistics,sid,false,g,h);const desc=label(read(record,0x58),'tg[2] != NULL',0x6dd,h),pattern=need(h.display,'translate')('%s'),text=format(pattern,[description(record)]);need(h,'appendText')(desc,text,textContext,-1);attachLabel(desc,sid,false,g,h);const number=label(read(record,0x54),'tg[1] != NULL',0x713,h);need(h,'appendText')(number,format('%d',[id|0]),numberContext,-1);attachLabel(number,sid,true,g,h);}
  slot++;if(slot>=capacity){ring++;slot=0;}
 }
 if(g.pending){need(h,'resetCamera')();g.pending=0;}
}
