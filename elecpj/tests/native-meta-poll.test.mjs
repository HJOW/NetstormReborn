// CPP 메타 Poll의 실제 객체 물리와 효과 순서를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {CameraView} from '../../webpj/www/render/camera-view.js';
import {GumpCreateNode} from '../../webpj/www/ui/gump-create.js';
import {pollNativeMetaDisplay} from '../src/network/native-meta-poll.js';
// float32의 같은 저장 비트를 얻는다.
function bits(v){const b=new DataView(new ArrayBuffer(4));b.setFloat32(0,v,true);return b.getUint32(0,true);}
// 지정 폭의 정수만 낮은 바이트부터 쓴다.
function put(b,p,v,n=4){/* 원문 순서로 한 바이트씩 쓴다. */for(let i=0;i<n;i++)b[p+i]=v>>>(8*i);}
// 열다섯 독립 입력의 본문 호출 결과를 CPP 관측과 대조한다.
test('메타 Poll은 CPP의 조기 반환과 객체·존 투영 순서를 따른다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-poll-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 /* 각 입력은 이전 사례와 독립된 실제 CS와 객체를 사용한다. */for(const [mode,name] of ['unknown','still','screen','moving','active','hidden','zone','clipped','stopped','cycle','screen-zone','excluded','stopped-during-participant','bad-serial','dead-parent'].entries()){
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});cs.projection().camera.animating=mode>=3?1:0;cs.projection().camera.height=mode===7?22:0;const renderer=new CameraView();renderer.data.setInt32(28,17,true);renderer.data.setInt32(32,29,true);renderer.data.setFloat32(36,16,true);renderer.data.setFloat32(40,11,true);const display={challenge:cs,playerKnown:mode!==0,localOwner:1,metadataMode:0,screenFlags:mode===2||mode===10?16:mode===8?2:0,capacity:100,attachParent:1,ownColor:1,normalColor:2,noticeColor:3,textColor:4,view:{renderer,viewport:{left:10,top:20,right:790,bottom:570},width:1024,height:768}},zones=new Uint8Array(7344),g={display,zones,zone:1,excludedType:mode===11?5:0,processTypeEnd:0,checking:mode===14,metamap:mode!==14,boss:mode!==14},raw=Array.from({length:5},()=>new Uint8Array(64)),labels=Array.from({length:100},()=>new GumpCreateNode());let trace='';
 if(mode>=4){const p=cs.participant(2);p[0x64]=1;put(p,0xb8,1);put(p,0xd0,123);put(p,0xd4,77);put(p,0x9c,bits(32.5));put(p,0xa0,bits(40.25));labels[77].serial=mode===13?122:123;labels[77].flags=2;raw[1][11]=mode===5?4:0;if(mode===5)raw[1][0x28]=8;const b=cs.battle(2);b[0]=1;put(b,0x20,2);put(b,0x10,bits(20));put(b,0x14,bits(25));raw[2][11]=4;}
 if(mode>=6){put(zones,288,2);put(zones,288+0x4c,3);put(zones,288+0x88,bits(25));put(zones,288+0x8c,bits(26));if(mode===14)raw[3][11]=2;put(raw[3],6,4,2);put(raw[4],0x12,78);raw[4][10]=5;labels[78].flags=2;if(mode===9)put(raw[4],4,4,2);}
 const h={denominator:n=>{trace+=`D${n};`;},dirty:()=>{trace+='Y;';if(mode===8)cs.projection().camera.animating=0;},raw:id=>{trace+=`R${id};`;return raw[id];},unpop:id=>{trace+=`U${id};`;raw[id][11]|=4;if(mode===12)cs.projection().camera.animating=0;},setKind:(id,kind)=>{trace+=`K${id}:${kind};`;},paintOwner:(id,who)=>{trace+=`O${id}:${who};`;},move:(id,x,y)=>{trace+=`M${id}:${bits(x)}:${bits(y)};`;},gump:id=>labels[id],findGump:id=>{trace+=`F${id};`;return labels[id];},push:id=>{trace+=`P${id};`;},attach:id=>{trace+=`A${id};`;},assertion:(expression,file,line)=>{trace+=`E${line}:${expression}:${file};`;}};
 let error='-';try{pollNativeMetaDisplay(g,h);}catch(e){error=e.message;}const row=[name,error,trace||'-',`${labels[77].flags}:${labels[78].flags}`,`${raw.map(b=>Buffer.from(b).toString('hex')).join(':')}:`].join('\t');assert.equal(row,rows[mode]);cs.dispose();
 }
});
// 비활성 관문은 선택하지 않은 장치를 미리 읽지 않는다.
test('메타 Poll은 알 수 없는 플레이어에서 하위 장치를 조회하지 않는다',()=>{
 const g={display:{playerKnown:0}},h={get denominator(){return assert.fail('선택하지 않은 분모 장치');}};
 pollNativeMetaDisplay(g,h);
});
