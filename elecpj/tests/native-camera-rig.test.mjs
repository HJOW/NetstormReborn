// 실제 cpppj CameraRig 관측의 내장 물리와 카메라 효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {NativeCameraRig} from '../src/network/native-camera-rig.js';
import {MetaProjectionCamera} from '../src/network/native-meta-projection.js';

// 현재 float32의 원문 DWORD를 읽는다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}
// 실제 C++의 생성·프레임·목표·반납 순서와 같은 현재 상자를 제공한다.
test('메타 카메라 Rig는 CPP 생성·진행·목표 변경 결과가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-camera-rig-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),camera=new MetaProjectionCamera(),refresh={value:0},rebuild={value:0},denominators=[];let now=0;camera.height=10;
 const rig=new NativeCameraRig(-12,0,{camera,refresh,rebuild,spring:{now:()=>now,fast:()=>0,cameraHeight:()=>camera.height}},{denominator:value=>denominators.push(value)});
 // 각 경계의 실제 카메라와 내장 바이트 전체를 관측한다.
 const check=(index,label)=>{const [name,height,count,refreshValue,rebuildValue,values,fields]=rows[index].split('\t');assert.equal(name,label);assert.deepEqual([bits(camera.height),camera.animating,refresh.value,rebuild.value],[height,count,refreshValue,rebuildValue].map(Number));assert.equal(denominators.length?denominators.join(',')+',':'-',values);assert.equal(Buffer.from(rig.fields()).toString('hex'),fields);};
 check(0,'created');now=0.1;rig.runFrame();check(1,'frame');rig.target(4);check(2,'retarget');now=0.2;rig.runFrame();check(3,'next');rig.destroy();assert.equal(rows[4],`destroy\t${camera.animating}`);
});
