// 메타 참가자의 현재 CS·객체·Gump 표시를 원문 호출 순서로 갱신한다.
import {projectMetaObject} from './native-meta-projection.js';

// 실제로 선택한 하위 장치만 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('메타 참가자 표시의 실제 장치 미연결:'+name);return h[name];}
// 같은 원문 물리의 지정 폭을 낮은 바이트부터 읽는다.
function read(bytes,at,width=4){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 참가자 표시의 실제 읽기 물리 부족');let value=0;for(let i=0;i<width;i++)value|=bytes[at+i]<<(i*8);return value>>>0;}
// 지정 폭만 쓰고 주변 필드는 보존한다.
function put(bytes,at,value,width){if(!(bytes instanceof Uint8Array)||at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 참가자 표시의 실제 쓰기 물리 부족');for(let i=0;i<width;i++)bytes[at+i]=value>>>(i*8);}
// 같은 DWORD 비트를 단정도로 해석한다.
function float(value){const data=new DataView(new ArrayBuffer(4));data.setUint32(0,value,true);return data.getFloat32(0,true);}
// x86 NEG의 하위 DWORD를 유지한다.
function neg(value){return (-value)|0;}
// 참가자 이름의 실제 NUL까지만 읽는다.
function name(record){const tail=record.subarray(0xd8),end=tail.indexOf(0);if(end<0)throw new RangeError('메타 이름표의 실제 이름 NUL 없음');return Array.from(tail.subarray(0,end),byte=>String.fromCharCode(byte)).join('');}
// 현재 크기와 좌석에 맞추며 미선택 위치는 보존한다.
function labelPosition(record,label,mask){
 if(!(mask&6))return[label.x,label.y];
 const width=read(record,0xc4)|0,height=read(record,0xc8)|0,centerX=Math.fround(neg(Math.trunc(width/2))-label.baseWidth*0.5);
 if(!read(record,0xa4))return[centerX,Math.fround(neg(Math.trunc(height/2))-label.baseHeight*0.5)];
 const left=Math.fround(neg(width)-label.baseWidth),top=Math.fround(neg(height)-label.baseHeight);
 switch(read(record,0xa8)){
 case 0:return[centerX,0];case 1:return[centerX,top];case 2:return[left,Math.fround(neg(height))];case 3:return[0,Math.fround(neg(height))];
 case 4:return[Math.fround(-label.baseWidth),top];case 5:return[Math.fround(neg(width)),0];case 6:return[Math.fround(-label.baseWidth),0];case 7:return[Math.fround(neg(width)),top];default:return[label.x,label.y];
 }
}
// 현재 활성 참가자만 투영하고 이름표 내용과 가시성을 선택된 마스크에 따라 바꾼다.
export function updateNativeMetaParticipant(participant,mask,g,h){
 mask&=255;
 if(!g.playerKnown)return;const record=g.challenge.participant(participant);if(!(read(record,0x64,1)&1))return;
 const sid=read(record,0xb8);if(sid<1||sid>=g.capacity)return;const raw=need(h,'raw')(sid);if(read(raw,0xb,1)&1)return;
 let clipped=0;
 if((mask&1)&&!(read(raw,0x28,1)&8)){
  const placed=!(read(raw,0xb,1)&4);if(placed)need(h,'unpop')(sid,0);need(h,'setKind')(sid,participant);
  if(!(read(raw,0xb,1)&4))need(h,'assertion')('isVoid()','c:\\ns\\o\\squid.h',0x282);
  put(raw,0x28,read(raw,0x28,1)&0xfe,1);put(raw,0x1a,0,4);put(raw,0x23,0,1);need(h,'paintOwner')(sid,participant);
  const point=projectMetaObject(raw,g.challenge.projection(),g.view,g.screenFlags,float(read(record,0x9c)),float(read(record,0xa0)),0,false);clipped=point.clipped;if(placed)need(h,'move')(sid,point.position[0],point.position[1],0);
 }
 const token=read(record,0xd4),own=read(raw,0x22,1)===g.localOwner,label=need(h,'gump')(token);
 if(read(record,0xd0)!==label.serial)need(h,'assertion')('c->gumpHandle == tg->uniqueHandle','.\\Metadisplay.cpp',0x55d);
 need(h,'push')(token);const color=g.textColor,ownColor=g.ownColor,normalColor=g.normalColor;
 const ownContext=[2,0,ownColor,0,color,0,1,1],normalContext=[2,0,normalColor,0,color,0,1,1];
 // 안내 색은 앞선 가상 효과 뒤 원문 사용 위치마다 다시 읽는다.
 const notice=()=>[0,0,g.noticeColor,0,0,0,1,1];
 if(mask&4){
  need(h,'replaceText')(token,'',0);const flags=read(record,0x64);if(flags&0x1000)need(h,'appendText')(token,'BETA:',notice(),-1,0);else if(flags&0x100)need(h,'appendText')(token,'DEMO:',notice(),-1,0);
  label.textContext.set(own&&g.metadataMode?ownContext:normalContext);need(h,'parseName')(token,name(record));if(read(record,0x64,1)&4){const text=need(h,'translate')('BATTLEMASTER\n');need(h,'appendText')(token,text,notice(),-1,0);}need(h,'fit')(token,0,0);need(h,'scroll')(token,0);
 }
 const position=labelPosition(record,label,mask);if(!clipped)label.flags=(label.flags|1)>>>0;else label.flags=(label.flags&~1)>>>0;need(h,'attach')(token,position[0],position[1],g.attachParent,1);
}
