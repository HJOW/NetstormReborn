// 실제 CPP 참가자 표시의 물리·가상 호출·좌석 배치를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {CameraView} from '../../webpj/www/render/camera-view.js';
import {GumpCreateNode} from '../../webpj/www/ui/gump-create.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {updateNativeMetaParticipant} from '../src/network/native-meta-participant-display.js';

// 단정도 비트를 부호 없는 DWORD로 읽는다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}
// C 문자열의 1바이트 문자와 호출 순서를 비교한다.
function hex(text){return Buffer.from(text,'latin1').toString('hex');}

// 원문의 조기 반환과 모든 좌석에 같은 현재 CS·Gump를 구성한다.
test('메타 참가자 표시는 CPP 물리·이름표·여덟 좌석과 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-display-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,16);
 for(const row of rows){ // 각 원본 사례를 새 CS와 객체로 재생한다.
  const [name,expectedTrace,expectedFlags,expectedContext,expectedRecord,expectedRaw]=row.split('\t'),seat=name.startsWith('seat')?Number(name.slice(4)):name==='mask'?3:name==='clip'?2:0,mask=name==='mask'?0:7,known=name!=='unknown',active=name!=='inactive',dead=name==='dead',beta=name==='seat0',demo=name==='seat1',battle=name.startsWith('seat')||name==='mask'||name==='clip';
  const challenge=new ClientChallengeGlobals();challenge.prepare(()=>{});challenge.projection().camera.height=name==='clip'?22:0;const record=challenge.participant(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength);record[0x64]=active?5:0;record[0x65]=beta?0x10:demo?1:0;data.setFloat32(0x9c,32.5,true);data.setFloat32(0xa0,40.25,true);data.setUint32(0xa4,Number(battle),true);data.setUint32(0xa8,seat,true);data.setUint32(0xb8,7,true);data.setUint32(0xc4,41,true);data.setUint32(0xc8,25,true);data.setUint32(0xd0,123,true);data.setUint32(0xd4,77,true);record.set([66,111,98,0],0xd8);
  const raw=new Uint8Array(50);raw[11]=dead?5:(name==='placed'||name==='unpopchanged')?0:4;raw[0x22]=2;raw[0x28]=1;raw[8]=71;raw[9]=72;raw[0x1a]=73;raw[0x23]=74;const label=new GumpCreateNode();Object.assign(label,{serial:123,baseWidth:30,baseHeight:12,x:3,y:5,flags:8});
  const renderer=new CameraView();renderer.data.setInt32(28,17,true);renderer.data.setInt32(32,29,true);renderer.data.setFloat32(36,16,true);renderer.data.setFloat32(40,11,true);const g={challenge,playerKnown:Number(known),localOwner:2,metadataMode:1,screenFlags:0,capacity:100,attachParent:11,ownColor:12,normalColor:13,noticeColor:14,textColor:15,view:{renderer,viewport:{left:10,top:20,right:790,bottom:570},width:1024,height:768}};
  let trace='';const h={raw:sid=>{trace+=`R${sid};`;return raw;},unpop:()=>{trace+='U;';if(name==='unpopchanged')raw[11]|=4;},setKind:()=>{trace+='K;';},paintOwner:()=>{trace+='P;';},move:()=>{trace+='M;';},assertion:(_expression,_file,line)=>{trace+=`A${line};`;},gump:()=>{trace+='G;';return label;},push:()=>{trace+='I;';},replaceText:()=>{trace+='T;';},appendText:(_token,text)=>{trace+=`N${hex(text)};`;},parseName:(_token,text)=>{trace+=`L${hex(text)};`;},fit:()=>{trace+='F;';},scroll:()=>{trace+='S;';},translate:text=>{trace+='Q;';return text;},attach:(_token,x,y,parent,mode)=>{trace+=`D${bits(x)}:${bits(y)}:${parent}:${mode};`;}};
  updateNativeMetaParticipant(2,mask,g,h);assert.equal(trace||'-',expectedTrace,name);assert.equal(label.flags,Number(expectedFlags),name);assert.equal([...label.textContext].join(',')+',',expectedContext,name);assert.equal(Buffer.from(record).toString('hex'),expectedRecord,name);assert.equal(Buffer.from(raw).toString('hex'),expectedRaw,name);challenge.dispose();
 }
});
