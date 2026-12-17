// 메타 전투 좌석의 현재 float 계산과 포구 조회 순서를 CPP와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {CameraView} from '../../webpj/www/render/camera-view.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {nativeMetaSeatPosition} from '../src/network/native-meta-seat.js';

// 저장 단정도의 원문 비트를 읽는다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}
// 네 입력과 여덟 좌석의 결과 비트와 재진입 경계를 직접 대조한다.
test('메타 좌석 위치는 CPP의 좌석·포구·단정도 결과와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-seat-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,32);
 for(const row of rows){ // 독립 CPP와 같은 현재 CS와 Renderer를 만든다.
  const [scenarioText,seatText,expectedTrace,expectedX,expectedY,expectedByte]=row.split('\t'),scenario=Number(scenarioText),seat=Number(seatText),challenge=new ClientChallengeGlobals();challenge.prepare(()=>{});const participant=challenge.participant(2),battle=challenge.battle(3),p=new DataView(participant.buffer,participant.byteOffset,participant.byteLength),b=new DataView(battle.buffer,battle.byteOffset,battle.byteLength);p.setInt32(0xc4,scenario===1?-43:41,true);p.setInt32(0xc8,25,true);b.setFloat32(0x10,32.5,true);b.setFloat32(0x14,-40.25,true);
  const camera=new CameraView();camera.data.setFloat32(36,scenario===2?7.5:16,true);camera.data.setFloat32(40,scenario===2?8.25:11,true);camera.data.setFloat32(44,16,true);camera.data.setFloat32(48,11,true);let trace='';const hooks={firstFrame:type=>{trace+=`F${type};`;if(scenario===3)p.setInt32(0xc4,900,true);return 30;},muzzle:(type,frame)=>{trace+=`M${type}:${frame};`;return[-18,23];}};
  const result=nativeMetaSeatPosition(challenge,participant,3,seat,camera,hooks);assert.equal(trace,expectedTrace,row);assert.equal(bits(result[0]),Number(expectedX),row);assert.equal(bits(result[1]),Number(expectedY),row);assert.equal(participant[0xc4],Number(expectedByte),row);challenge.dispose();
 }
});
