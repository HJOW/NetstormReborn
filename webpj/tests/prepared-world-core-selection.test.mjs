// 준비 World의 명시 Core 선택기는 유효한 실제 10BYTE만 허용한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RawCampaignSessionTables, preparedWorldCoreMatches} from '../www/core/raw-campaign-session-tables.js';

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

// 같은 Player/현재 Core와 일반 전투의 실제 모드·직전 phase를 독립 입력으로 준비한다.
function pendingOwner(phase = 33) {
 const owner = ownerWith(undefined);
 owner.core = {ownerMode:{battle:true,fort:false,challenge:false}};
 owner.localStateGlobals = {state:()=>({phase:Uint32Array.of(phase)})};
 owner.playerState = {playerKnown:0,battleOwner:0,templateOwner:1};
 owner.coreDataGlobals.current = null; owner.coreDataGlobals.active = 0;
 return owner;
}

test('준비 Core: 메타 이탈의 NULL과 owner0/1을 관측만 하고 보존한다', () => {
 for (const phase of [29, 33]) { // 두 실제 전환의 current7이 아닌 직전 phase를 고정한다.
  const owner = pendingOwner(phase), before = structuredClone(owner.playerState);
  assert.equal(preparedWorldCoreMatches(owner), true); assert.equal(owner.coreDataGlobals.current, null);
  assert.deepEqual(owner.playerState, before); assert.equal(owner.coreDataGlobals.active, 0);
 }
});

test('준비 Core: NULL 허용을 일반 Fort·메타 캐시·다른 phase로 확장하지 않는다', () => {
 // 설치 종류나 직전 phase 중 하나만 달라도 준비 Core가 불일치인지 확인한다.
 for (const change of [o=>{o.localStateGlobals={state:()=>({phase:Uint32Array.of(6)})};},o=>{o.core.ownerMode.battle=false;},o=>{o.core.ownerMode.fort=true;},o=>{o.core.ownerMode.challenge=true;}]) {
  const owner = pendingOwner(); change(owner); assert.equal(preparedWorldCoreMatches(owner), false);
 } // 실제 설치 종류/직전 phase 가운데 하나만 달라도 기존10BYTE 포인터 검사를 요구한다.
});

test('준비 Core: 메타 이탈의 불완전 상태와 다른 Player 물리·빈 뷰를 거부한다', () => {
 // 현재 상태가 하나라도 어긋난 owner는 Core 일치로 보지 않는지 확인한다.
 for (const change of [o=>{o.coreDataGlobals.active=1;},o=>{o.playerState.playerKnown=1;},o=>{o.playerState.battleOwner=1;},o=>{o.playerState.templateOwner=0;},o=>{o.coreDataGlobals.current=new Uint8Array(0);},o=>{o.coreDataGlobals.players=o.players.slice();}]) {
  const owner = pendingOwner(); change(owner); assert.equal(preparedWorldCoreMatches(owner), false);
 } // 포인터 정체성과 현재 장기 상태는 모두 맞아야 한다.
});

test('준비 Core: 명시 캐시와 일반 Player1의 같은10BYTE만 허용한다', () => {
 const owner = pendingOwner(6), cache = new Uint8Array(10);
 owner.coreDataGlobals.current = owner.players.subarray(288,298); assert.equal(preparedWorldCoreMatches(owner), true);
 owner.coreDataGlobals.current = cache; assert.equal(preparedWorldCoreMatches(owner), false);
 owner.core.ownerMode={battle:false,fort:false,challenge:true}; assert.equal(preparedWorldCoreMatches(owner,cache), true);
 assert.equal(preparedWorldCoreMatches(owner,cache.slice()), false); assert.equal(preparedWorldCoreMatches(owner,null), false);
});
