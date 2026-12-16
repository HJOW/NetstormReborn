// 실제 cpppj 그림 갱신 관측과 호출 순서·부분 물리를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {refreshNativeMetaSprite,refreshNativeSprite} from '../src/network/native-meta-sprite-refresh.js';

// 원문의 비정렬 필드를 같은 낮은 바이트 순서로 기록한다.
function put(bytes,at,value,width=4){for(let i=0;i<width;i+=1)bytes[at+i]=value>>>(8*i);}

test('CPP 여섯 배율·종류·진단·일반 Sprite의 표시와 Form 순서가 같다',()=>{
 const bytes=fs.readFileSync(new URL('./fixtures/meta-sprite-refresh-cpp-20261217.tsv',import.meta.url));assert.equal(createHash('sha256').update(bytes).digest('hex'),'e91e60eeac956e683f2c0cc959238a7569db89431bf3f24d39022ffc95dc01cb');const expected=bytes.toString('utf8').trimEnd().split(/\r?\n/u);
 for(let scenario=0;scenario<6;scenario+=1){ // 독립 CPP 입력과 같은 물리를 각 사례에서 만든다.
  const object=new Uint8Array(50),a=new Uint8Array(50),b=new Uint8Array(50),c=new Uint8Array(50);object[10]=scenario===1?109:scenario===2?107:108;object[11]=scenario===4?2:0;put(object,6,1,2);put(object,8,scenario===0?0:0x8000,2);put(object,0x1a,scenario===0?0:scenario===3?0x3fff:1);put(a,4,2,2);a[10]=3;put(a,0x12,17);put(b,4,3,2);b[10]=20;put(b,0x12,18);c[10]=4;put(c,0x12,19);
  let trace='';const h={bounds:()=>{trace+='bounds;';return{left:-41,top:-20,right:81,bottom:60};},dirty:r=>{trace+=`dirty:${r.left},${r.top},${r.right},${r.bottom};`;},raw:id=>{trace+=`raw:${id};`;return id===1?a:id===2?b:c;},redrawGump:id=>{trace+=`redraw:${id};`;},assertion:(_expression,_file,line)=>{trace+=`assert:${line};`;}};
  const g={challenge:{battleType:109,participantType:108},excludedType:4,processTypeEnd:40,checking:1,metamap:false,boss:false};
  if(scenario===5)refreshNativeSprite(object,g,h);else refreshNativeMetaSprite(object,g,h);
  assert.equal(`${scenario}\t${trace}\t${object[0x23]}`,expected[scenario]);
 }
});

test('Form 다음 SID는 갱신 효과 전에 저장하며 순환과 장치 누락을 거부한다',()=>{
 const object=new Uint8Array(50),child=new Uint8Array(50);put(object,6,1,2);put(child,4,2,2);child[10]=3;let visited=[];
 const g={challenge:{battleType:109,participantType:108},excludedType:4,processTypeEnd:40,checking:0,metamap:true,boss:false};
 const h={bounds:()=>({left:0,top:0,right:1,bottom:1}),dirty:()=>{},raw:id=>{visited.push(id);if(id===2)return new Uint8Array(50);return child;},redrawGump:()=>put(child,4,1,2)};
 refreshNativeMetaSprite(object,g,h);assert.deepEqual(visited,[1,2]);put(child,4,1,2);assert.throws(()=>refreshNativeMetaSprite(object,g,h),/순환/u);
 assert.throws(()=>refreshNativeMetaSprite(object,g,{bounds:h.bounds}),/dirty/u);
 // 원문은 1배에서도 현재 메타 TYPE을 읽고 일반 Sprite에서는 읽지 않는다.
 const unavailable={...g,challenge:{get battleType(){throw new Error('현재 TYPE 반납');}}};put(child,4,0,2);assert.throws(()=>refreshNativeMetaSprite(object,unavailable,h),/현재 TYPE 반납/u);assert.doesNotThrow(()=>refreshNativeSprite(object,unavailable,h));
});
