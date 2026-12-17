// 준비 World의 명시 Core 선택기는 유효한 실제 10BYTE만 허용한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RawCampaignSessionTables} from '../www/core/raw-campaign-session-tables.js';

// Core 검사 앞까지 실제 결선이 요구하는 최소 소유자를 만든다.
function ownerWith(selection){
 const players=new Uint8Array(1620),current=players.subarray(288,298);
 return {players,playersReady:true,state:{},services:{adoptPreparedWorld:true,worldInstall:{preparedCore:selection}},coreDataGlobals:{players,current},world:{storage:{gameAux:{squidTransmission:{forms:[],deletion:[],buffer:new Uint8Array(2048)}}}}};
}

// 선택 장치 자체와 선택한 물리의 종류·길이를 검증한다.
test('명시 Core 선택 장치의 잘못된 형식과 물리를 거부한다',()=>{
 /* 오류 형식과 잘못된 뷰를 각각 독립된 테이블에서 검사한다. */
 for(const selection of [null,123,()=>null,()=>undefined,()=>new Uint8Array(9),()=>new Uint8Array(10)]){
  const tables=new RawCampaignSessionTables(ownerWith(selection));
  assert.throws(()=>tables.bind(),/준비.*Core/);
 }
});
