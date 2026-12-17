// 현재 CS의 전투 표시와 가상 장치 호출을 CPP 관측과 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {CameraView} from '../../webpj/www/render/camera-view.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {updateNativeMetaBattle} from '../src/network/native-meta-battle-display.js';

// 저장된 float32 비트를 직접 비교한다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}

// 독립된 다섯 장면의 실제 물리 전체와 호출 순서를 대조한다.
test('메타 전투 표시가 CPP의 현재 물리와 가상 호출 순서를 보존한다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-battle-display-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 const cases={inactive:[false,false,true,0],suppressed:[true,true,true,0],placed:[true,false,true,0],void:[true,false,false,0],clipped:[true,false,true,22],mutate:[true,false,true,0]};
 assert.equal(rows.length,Object.keys(cases).length);
 for(const row of rows){ // 각 입력은 독립 CS와 같은 초기 객체를 사용한다.
  const [name,expectedTrace,expectedRecord,expectedRaw]=row.split('\t'),[active,suppressed,placed,height]=cases[name],challenge=new ClientChallengeGlobals();challenge.prepare(()=>{});challenge.projection().camera.height=height;const record=challenge.battle(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength);record[0]=Number(active);data.setUint32(0x20,7,true);data.setFloat32(0x10,32.5,true);data.setFloat32(0x14,40.25,true);
  const raw=new Uint8Array(50);raw[11]=placed?0:4;raw[0x28]=suppressed?8:0;raw[8]=71;raw[9]=72;raw[0x1a]=73;raw[0x23]=74;const renderer=new CameraView();renderer.data.setInt32(28,17,true);renderer.data.setInt32(32,29,true);renderer.data.setFloat32(36,16,true);renderer.data.setFloat32(40,11,true);const g={challenge,view:{renderer,viewport:{left:10,top:20,right:790,bottom:570},width:1024,height:768},screenFlags:0};
  let trace='';const h={raw:sid=>{trace+=`R${sid};`;return raw;},unpop:(sid,value)=>{trace+=`U${sid}:${value};`;},setKind:(sid,kind)=>{trace+=`K${sid}:${kind};`;if(name==='mutate'){data.setFloat32(0x10,-12.75,true);raw[0x28]|=8;}},move:(sid,x,y,flags)=>{trace+=`M${sid}:${bits(x)}:${bits(y)}:${flags};`;}};
  updateNativeMetaBattle(2,g,h);assert.equal(trace||'-',expectedTrace,name);assert.equal(Buffer.from(record).toString('hex'),expectedRecord,name);assert.equal(Buffer.from(raw).toString('hex'),expectedRaw,name);challenge.dispose();
 }
});
