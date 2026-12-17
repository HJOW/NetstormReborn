// CPP 관측과 메타 Sprite의 선택·출력 순서를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {URL} from 'node:url';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {drawNativeMetaSprite} from '../src/network/native-meta-sprite-draw.js';
// 해당 폭의 원문 필드만 기록한다.
function put(bytes,at,value,width=4){/* 낮은 바이트부터 지정 폭만 기록한다. */for(let i=0;i<width;i++)bytes[at+i]=value>>>(i*8);}
// 각 사례에서 실제 CS와 독립된 표시 효과를 준비한다.
test('메타 Sprite 출력은 CPP의 이미지·설명·좌석 호출 순서와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-sprite-draw-cpp-20261217.tsv',import.meta.url),'utf8').replace(/^\ufeff/u,'').trim().split(/\r?\n/u),names=['battle','hidden','participant','missing-image','participant-kill','kill-null','battle-kill','compatible','version62','unknown','half','seats','below-09','above-09','battle-kill-null','all-seats','version37','version63','version64','version65','empty-description','below-11','above-11','participant-outside','battle-outside'];
 /* 각 조건은 별도의 CS·슬롯으로 검증한다. */for(const [mode,name] of names.entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const battle=cs.battle(2),person=cs.participant(3),object=new Uint8Array(64),rig=new Uint8Array(64);object[10]=mode>=2&&mode<=5?108:109;put(object,0xc,mode===5||mode===6?7:mode>=2&&mode<=4?3:2,2);put(object,0x24,9);put(battle,0x18,78);put(battle,0x1c,78);battle[0xf9]=72;battle[0xfa]=105;put(person,0xc0,55);put(rig,4,66);if(mode===1)put(object,0x1a,0x4000);if(mode===3)put(person,0xc0,0);if(mode===4||mode===6)put(object,0x1a,0x8000);if(mode===5){put(object,0x1a,0x8000);put(object,0xc,0,2);}if(mode===8)put(battle,0x18,62);if(mode===9)put(battle,0x18,42);if(mode===10)put(object,8,0x8000,2);if(mode===11){put(battle,0x38,11);put(battle,0x3c,12);put(battle,0x54,13);}if(mode===12){put(object,8,0xe666,2);put(battle,0x18,62);}if(mode===13){put(object,8,0xe667,2);put(battle,0x18,62);}if([8,9,12,13].includes(mode))put(battle,0x1c,60);if(mode===15){/* 모든 좌석을 같은 원문 기록에 쓴다. */for(let i=0;i<8;i++)put(battle,0x38+i*4,i+1);}if(mode>=16&&mode<=19){put(battle,0x18,[37,63,64,65][mode-16]);put(battle,0x1c,60);}if(mode===20)battle[0xf9]=0;if(mode===21||mode===22){put(object,0x1a,1);put(object,8,mode===21?0x1999:0x199a,2);put(battle,0x18,62);put(battle,0x1c,60);}if(mode===23){object[10]=108;put(object,0xc,40,2);}if(mode===24)put(object,0xc,10,2);if(mode===14){put(object,0x1a,0x8000);put(object,0xc,0,2);}let trace='',error='-';
 const h={rigImage:qa=>(trace+=`R${qa};`,rig),type:()=>(trace+='T;',109),shape:(type,frame,p,sx,sy)=>{trace+=`S${type}:${frame}:${p.x}:${p.y}:${sx}:${sy};`;},image:(image,p,sx,sy)=>{trace+=`I${image[4]}:${p.x}:${p.y}:${sx}:${sy};`;},firstFrame:(_type,letter)=>(trace+=`F${letter};`,letter===67?100:200),muzzle:(_type,frame)=>(trace+=`M${frame};`,[frame-102,99-frame]),translate:text=>(trace+=`X${text};`,text),measure:(text,ctx)=>(trace+=`W${text}:${ctx[1]}:${ctx[2]};`,[11,7]),text:(text,p,ctx)=>{trace+=`D${text}:${p.x}:${p.y}:${ctx[1]};`;},assertion:(_expression,_file,line)=>{trace+=`A${line};`;}};
 try{drawNativeMetaSprite(object,{x:100,y:50},{challenge:cs,normalColor:7,ownColor:5,textColor:0},h);}catch(e){error=e instanceof RangeError?'range':e.message;}assert.equal([name,error,trace||'-'].join('\t'),rows[mode]);cs.dispose();}
});
// 숨김 관문은 다른 장치를 조회하지 않는다.
test('숨긴 메타 Sprite는 나머지 장치를 조회하지 않는다',()=>{const object=new Uint8Array(64);put(object,0x1a,0x4000);const forbidden=new Proxy({}, {get:()=>assert.fail('숨긴 Sprite의 장치 조회')});drawNativeMetaSprite(object,{x:0,y:0},forbidden,forbidden);});
