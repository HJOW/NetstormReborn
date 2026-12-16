// 섬 Rig의 CPP 생성·목표·프레임 물리와 실제 선택 효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {CameraView} from '../../webpj/www/render/camera-view.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {NativeIslandRig,findOrCreateNativeIslandRig,enterNativeParticipantRig} from '../src/network/native-island-rig.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {SquidUnpop} from '../../webpj/www/core/squid-unpop.js';
import {RawSquidDestroy} from '../../webpj/www/core/squid-destroy.js';
import {SquidFactory} from '../../webpj/www/core/squid-factory.js';
import {typeConstructorAddress} from '../../webpj/www/core/squid-constructors.js';
import {Kernel} from '../../webpj/www/core/kernel.js';
import {SquidProcessHost,SquidProcessState} from '../../webpj/www/core/squid-process.js';

// 실제 CPP와 같은 CS·객체 및 현재 카메라 입력을 사용한다.
test('섬 Rig는 CPP 생성·목표·프레임의 전체 물리와 효과가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-island-rig-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cs=new ClientChallengeGlobals(),renderer=new CameraView(),raw=new Uint8Array(50);cs.prepare(()=>{});renderer.initialize();raw[10]=108;const data=new DataView(raw.buffer);data.setFloat32(0xe,2,true);data.setFloat32(0x12,3,true);
 let now=0,trace='';const display={challenge:cs,capacity:32768,view:{renderer,viewport:{left:0,top:0,right:800,bottom:600},width:800,height:600}},globals=()=>({meta:{display,checking:0,metamap:true,boss:false,excludedType:0,processTypeEnd:70},spring:{now:()=>now,fast:()=>0,cameraHeight:()=>cs.projection().camera.height}}),hooks={object:{raw:()=>{trace+='raw;';return raw;},unpop:()=>{trace+='unpop;';},move:()=>{trace+='move;';},assertion:(expression,_file,line)=>{trace+=`assert:${expression}:${line};`;}}};
 const rig=new NativeIslandRig(7,-12,0,globals,hooks);
 // 각 경계의 모든 Rig·객체 바이트와 선택 효과를 비교한다.
 const check=(index,label)=>{assert.equal(`${label}\t${trace}\t${Buffer.from(rig.fields()).toString('hex')}\t${Buffer.from(raw).toString('hex')}`,rows[index]);trace='';};
 check(0,'create');rig.target(0,0,0,8);rig.setDelay(30);check(1,'target');now=0.1;rig.runFrame();check(2,'frame');rig.destroy();
});

// 공통 Host의 실제 Form 부착과 완료 다음 프레임의 Kernel 반납을 검사한다.
test('섬 Rig는 실제 공통 Host에서 이미지를 복사하고 완료 뒤 반납된다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-island-host-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 const types=Array.from({length:188},(_,n)=>({cost:0,flags1:0,flags2:0,footX:0,footY:0,...([1,2,3,6].includes(n)?{constructorAddress:typeConstructorAddress(n)}:{})}));
 const pool=new SidPool(32768,{server:false}),factory=new SquidFactory(pool,types),unpop=new SquidUnpop(pool,new SquidHash(),new Uint8Array(65536)),destroy=new RawSquidDestroy(pool,unpop,types),kernel=new Kernel(),state=new SquidProcessState(),host=new SquidProcessHost(pool,types,kernel,destroy,state),cs=new ClientChallengeGlobals(),renderer=new CameraView();cs.prepare(()=>{});renderer.initialize();
 const source=cs.participant(2).subarray(0xbc,0xd0),sourceView=new DataView(source.buffer,source.byteOffset,source.byteLength),token=cs.allocateArray(1);cs.arrayBytes(token)[0]=73;sourceView.setUint32(0,token,true);sourceView.setUint32(8,1,true);sourceView.setUint32(12,1,true);
 const object=factory.create(74,2),raw=pool.physical(object);raw[10]=108;new DataView(raw.buffer,raw.byteOffset,raw.byteLength).setUint16(0xc,2,true);let now=0;
 const display={challenge:cs,capacity:32768,view:{renderer,viewport:{left:0,top:0,right:800,bottom:600},width:800,height:600}},globals=()=>({meta:{display,checking:0,metamap:true,boss:false,excludedType:0,processTypeEnd:70},spring:{now:()=>now,fast:()=>0,cameraHeight:()=>0}}),hooks={object:{raw:sid=>pool.physical(sid),unpop:()=>{},move:()=>{}}};
 const rig=findOrCreateNativeIslandRig(host,kernel,object,0,0,globals,hooks),pid=rig.pid,fields=new DataView(rig.fields().buffer),copy=fields.getUint32(0x78,true);assert.equal(kernel.get(pid),rig);assert.equal(fields.getUint32(8,true),object);assert.notEqual(copy,token);assert.deepEqual([...cs.arrayBytes(copy)],[73]);assert.equal(`attached\t${pid}\t${Buffer.from(rig.fields()).toString('hex')}\t${Buffer.from(raw).toString('hex')}`,rows[0]);
 const reused=findOrCreateNativeIslandRig(host,kernel,object,-12,0,globals,hooks);assert.equal(`reuse\t${Number(reused===rig)}`,rows[1]);enterNativeParticipantRig(rig,false,30);now=0.1;kernel.runFrame();assert.equal(`progress\t${Number(kernel.get(pid)===rig)}\t${Buffer.from(rig.fields()).toString('hex')}\t${Buffer.from(raw).toString('hex')}`,rows[2]);kernel.runFrame();assert.throws(()=>cs.arrayBytes(copy),/미등록/u);assert.equal(`done\t${Number(kernel.get(pid)===null)}\t${cs.arrayBytes(token)[0]}`,rows[3]);
 let destroyed=0;hooks.object.setKind=()=>{};hooks.object.destroy=()=>{destroyed+=1;};const dying=findOrCreateNativeIslandRig(host,kernel,object,0,0,globals,hooks);dying.setKill(1);assert.equal(`kill\t${Buffer.from(dying.fields()).toString('hex')}\t${Buffer.from(raw).toString('hex')}`,rows[4]);dying.runFrame();assert.equal(`destroy-request\t${destroyed}`,rows[5]);host.kill(dying,0);
});

// 원문 Gump finder가 동일한 Form을 숨기고 표시하고 삭제 요청하는지 대조한다.
test('섬 Rig의 Gump 숨김·표시·삭제 요청은 CPP 효과와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-island-gump-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cs=new ClientChallengeGlobals(),renderer=new CameraView(),raw=new Uint8Array(50),child=new Uint8Array(50),node={flags:1};cs.prepare(()=>{});renderer.initialize();raw[10]=108;const data=new DataView(raw.buffer);data.setFloat32(0xe,2,true);data.setFloat32(0x12,3,true);data.setUint16(6,100,true);child[10]=3;new DataView(child.buffer).setUint32(0x12,9,true);
 let now=0,trace='';const display={challenge:cs,capacity:32768,view:{renderer,viewport:{left:0,top:0,right:800,bottom:600},width:800,height:600}},globals=()=>({meta:{display,checking:0,metamap:true,boss:false,excludedType:0,processTypeEnd:70},spring:{now:()=>now,fast:()=>0,cameraHeight:()=>cs.projection().camera.height}}),hooks={object:{raw:id=>{trace+=`raw:${id};`;return id===100?child:raw;},unpop:()=>{trace+='unpop;';},move:()=>{trace+='move;';},findGump:id=>{trace+=`find:${id};`;return node;}},killGump:id=>{trace+=`kill:${id};`;}};
 const rig=new NativeIslandRig(7,-12,0,globals,hooks);rig.target(0,0,0,8);trace='';
 // 진단은 전체 Rig·객체 물리와 해당 Gump 플래그까지 관측한다.
 const check=(index,label,current)=>{assert.equal(`${label}\t${trace}\t${node.flags}\t${Buffer.from(current.fields()).toString('hex')}\t${Buffer.from(raw).toString('hex')}`,rows[index]);trace='';};
 now=0.1;rig.runFrame();check(0,'hide',rig);cs.projection().camera.height=-12;now=0.2;rig.runFrame();check(1,'show',rig);const dying=new NativeIslandRig(7,0,1,globals,hooks);check(2,'kill-gump',dying);rig.destroy();dying.destroy();
});
