// 실제 cpppj의 메타 원근 좌표 및 저장 비트를 독립 JS 계산과 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {CameraView} from '../../webpj/www/render/camera-view.js';
import {MetaProjectionCamera,metaProjectionDenominator,metaViewportCenter,metaScreenCenter,projectMetaCoordinates} from '../src/network/native-meta-projection.js';

// 저장된 float32 비트는 문자열 변환 없이 원문 DWORD로 읽는다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}

// 실제 C++ 관측의 여섯 입력에서 두 중심·분모·좌표·클리핑·배율을 비교한다.
test('메타 카메라 투영은 CPP 관측의 float 비트와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-projection-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,6);
 const cases={flat:[0,0,0,4,false],high:[60,23,41,58,false],near:[20,21,27,20,false],low:[-3,-10,7,-2,false],clip:[22,31,17,0,false],overflow:[0,3,4,5,true]};
 for(const row of rows){ // 각 독립 입력의 실제 카메라와 Renderer 원점을 구성한다.
  const [name,...expected]=row.split('\t'),[height,x,y,z,overflow]=cases[name],renderer=new CameraView(),camera=new MetaProjectionCamera();renderer.data.setInt32(28,17,true);renderer.data.setInt32(32,29,true);renderer.data.setFloat32(36,16,true);renderer.data.setFloat32(40,11,true);camera.height=height;
  const view={renderer,viewport:{left:overflow?2147483640:10,top:20,right:overflow?100:790,bottom:570},width:1024,height:768},viewport=metaViewportCenter(view),screen=metaScreenCenter(view),point=projectMetaCoordinates(camera,view,x,y,z);
  assert.deepEqual([metaProjectionDenominator(camera),...viewport.map(bits),...screen.map(bits),...point.position.map(bits),point.clipped,bits(point.scale)],expected.map(Number),name);
 }
});
