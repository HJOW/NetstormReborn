// 실제 공통 ProcessHost·Kernel에서 카메라 Rig 부착과 완료 반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {SquidUnpop} from '../../webpj/www/core/squid-unpop.js';
import {RawSquidDestroy} from '../../webpj/www/core/squid-destroy.js';
import {SquidFactory} from '../../webpj/www/core/squid-factory.js';
import {typeConstructorAddress} from '../../webpj/www/core/squid-constructors.js';
import {Kernel} from '../../webpj/www/core/kernel.js';
import {SquidProcessHost,SquidProcessState} from '../../webpj/www/core/squid-process.js';
import {MetaProjectionCamera} from '../src/network/native-meta-projection.js';
import {NativeCameraRig,retargetNativeCameraRig} from '../src/network/native-camera-rig.js';

// 현재 물리 부모의 종속 Form에 붙여 Kernel 프레임이 끝나면 실제 소멸하는지 본다.
test('카메라 Rig는 실제 ProcessHost에 붙고 완료 뒤 같은 Kernel에서 반납된다',()=>{
 const types=Array.from({length:188},(_,n)=>({cost:0,flags1:0,flags2:0,footX:0,footY:0,...([1,2,3,6].includes(n)?{constructorAddress:typeConstructorAddress(n)}:{})}));
 const pool=new SidPool(32768,{server:false}),factory=new SquidFactory(pool,types),unpop=new SquidUnpop(pool,new SquidHash(),new Uint8Array(65536)),destroy=new RawSquidDestroy(pool,unpop,types),kernel=new Kernel(),state=new SquidProcessState(),host=new SquidProcessHost(pool,types,kernel,destroy,state);
 const parent=factory.create(74,2),camera=new MetaProjectionCamera(),refresh={value:0},rebuild={value:0};let now=0;camera.height=10;
 const rig=new NativeCameraRig(0,0,{camera,refresh,rebuild,spring:{now:()=>now,fast:()=>0,cameraHeight:()=>camera.height}},{denominator:()=>{}});
 assert.equal(host.attach(rig,53,parent,0x10),rig);const pid=rig.pid,form=rig.form;assert.equal(kernel.get(pid),rig);assert.equal(rig.parent,parent);assert.equal(new DataView(rig.fields().buffer).getUint32(4,true),form);
 now=0.1;kernel.runFrame();assert.equal(kernel.get(pid),rig);assert.equal(camera.height,0);assert.equal(camera.animating,1);
 kernel.runFrame();assert.equal(kernel.get(pid),null);assert.equal(camera.animating,0);assert.equal(refresh.value,1);
});

// 공장은 현재 Form TYPE·부모를 검색하고 부모가 사라지면 새 객체를 반납한다.
test('카메라 공장은 현재 Rig를 재사용하고 두 번째 부모가 없으면 반납한다',()=>{
 const types=Array.from({length:188},(_,n)=>({cost:0,flags1:0,flags2:0,footX:0,footY:0,...([1,2,3,6].includes(n)?{constructorAddress:typeConstructorAddress(n)}:{})}));
 const pool=new SidPool(32768,{server:false}),factory=new SquidFactory(pool,types),unpop=new SquidUnpop(pool,new SquidHash(),new Uint8Array(65536)),destroy=new RawSquidDestroy(pool,unpop,types),kernel=new Kernel(),state=new SquidProcessState(),host=new SquidProcessHost(pool,types,kernel,destroy,state);
 const parent=factory.create(74,2),camera=new MetaProjectionCamera(),globals={camera,refresh:{value:0},rebuild:{value:0},type:()=>53,spring:{now:()=>0,fast:()=>0,cameraHeight:()=>camera.height}};
 let owners=[parent,parent],calls=0;const hooks={currentObject:()=>{calls+=1;return owners.shift();},raw:sid=>pool.slot(sid),kernel:()=>kernel,host:()=>host,denominator:()=>{}};
 const observed=fs.readFileSync(new URL('./fixtures/meta-camera-factory-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 retargetNativeCameraRig(-12,0,globals,hooks);const rig=kernel.get(1);assert.ok(rig instanceof NativeCameraRig);assert.equal(camera.animating,1);assert.equal(calls,2);
 assert.equal(`create\t${calls}\t${camera.animating}\t${Number(rig instanceof NativeCameraRig)}\t${rig.parent}`,observed[0]);
 owners=[parent];calls=0;retargetNativeCameraRig(-50,4,globals,hooks);assert.equal(kernel.get(1),rig);assert.equal(camera.animating,1);assert.equal(calls,1);assert.equal(new DataView(rig.fields().buffer).getFloat32(0x18,true),4);
 assert.equal(`reuse\t${calls}\t${camera.animating}\t${Number(rig===kernel.get(1))}\t${new DataView(rig.fields().buffer).getFloat32(0x18,true)}`,observed[1]);
 owners=[parent+1,0];calls=0;retargetNativeCameraRig(-12,0,globals,hooks);assert.equal(camera.animating,1);assert.equal(calls,2);assert.equal(kernel.get(2),null);
 assert.equal(`missing\t${calls}\t${camera.animating}\t${Number(kernel.get(2)===null)}`,observed[2]);
 host.kill(rig,0);assert.equal(`destroy\t${camera.animating}`,observed[3]);
});
