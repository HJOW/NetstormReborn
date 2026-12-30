// 일반 중앙섬의 등록72h 소비자와 CPP 전체 월드·난수·부분 실패 관측을 대조한다. 게임 창/Frame은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {replayGeneralBattleCentralIsland} from './general-battle-central-island-support.mjs';
import {generalBattleBeginInput,generalBattleIslandScene} from './general-battle-island-scene.mjs';
import {createGeneralBattleSessionLogin} from '../src/network/general-battle-session-login-front.js';
import {RawCampaignSessionLoginFront} from '../../webpj/www/core/raw-campaign-session-login-front.js';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import { originalInputUrl } from './original-input.mjs'; // 원본 입력의 저장소 사본이다.

// 실제 같은 Session/등록 대여에 일반 Login을 교체하고 metadata가 읽을 현재 Zone6BYTE를 공급한다.
function scene(t){
    const s=generalBattleIslandScene(generalBattleBeginInput(0)),o=s.owner,events=[],dispatch=s.front.transport.dispatch;
    s.front.dispose();const lease=dispatch.registrations.bindSession(s.session),effects={...s.effects,log:(text)=>events.push(text),creatingIslands:()=>events.push('creating'),transport:{...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()}},front=createGeneralBattleSessionLogin(o,effects,s.session,s.request);
    o.services.ai.assertion=(expression)=>events.push(expression);s.context.storage.bindDisplayDiagnostics({value:null},(expression)=>events.push(expression));front.bindServer(()=>{throw new Error('미선택 World 설치');});front.bindClient();front.registerReceivers();o.localStateGlobals.zone().set([4,1,0,130,0,0]);
    t.after(()=>{front.dispose();lease.detach();s.dispose();});
    // 원문72h version1·길이18·군도 BYTE·$Random NUL을 실제 등록표로 수신한다.
    const receive=()=>dispatch.invokeDirect(0x72,0,new PacketConnection({sender:0}),Uint8Array.of(1,0x72,18,0,0,37,8,0,0,0,36,82,97,110,100,111,109,0));
    return{...s,front,events,receive};
}

test('실제 등록72h는 같은 World 중앙섬·중심/Graph를 만들고 metadata만 확정한다',(t)=>{
    const s=scene(t),o=s.owner,free=o.core.pool.freeCount,blocks=o.localStateGlobals.blocks().map((bytes)=>bytes.slice());s.receive();
    assert.ok(o.core.pool.freeCount<free);assert.ok(o.islands.count>0);assert.equal(o.localStateGlobals.centralCreated().value,1);assert.equal(o.gameplayGlobals.gameAux().archipelagoPercent,37);assert.ok(o.gameplayGlobals.gameAux().centralPosition().every((value)=>value>0));assert.equal(o.loaded,false);assert.equal(s.session.localConnectionReady(),false);assert.deepEqual(o.localStateGlobals.blocks(),blocks);assert.equal(s.events[0],'creating');assert.ok(s.events.some((text)=>text.startsWith('predictableCount = ')));
});

test('현재 Zone의 중앙섬 표지와 metadata 이름 관문은 생성/군도 쓰기보다 앞선다',(t)=>{
    const s=scene(t),o=s.owner,free=o.core.pool.freeCount;o.localStateGlobals.zone()[1]=0;s.receive();assert.equal(o.core.pool.freeCount,free);assert.equal(o.localStateGlobals.centralCreated().value,0);assert.equal(o.gameplayGlobals.gameAux().archipelagoPercent,0);assert.deepEqual(s.events,['No Central Island.\n']);
    o.localStateGlobals.zone()[1]=1;s.front.metadata.receiveMetadata(Uint8Array.of(1,0x72,11,0,0,99,1,0,0,0,65));assert.equal(o.core.pool.freeCount,free);assert.equal(o.gameplayGlobals.gameAux().archipelagoPercent,0);
});

test('생성 실패는 metadata 접두만 남기며 반납한 일반 Login의 중앙섬 콜백은 차단한다',(t)=>{
    const s=scene(t),o=s.owner;o.normal=null;assert.throws(s.receive,/지형 부모/);assert.equal(o.localStateGlobals.centralCreated().value,0);assert.equal(o.gameplayGlobals.gameAux().archipelagoPercent,37);assert.ok(o.islands.count>0);assert.equal(o.loaded,false);s.front.dispose();assert.throws(()=>s.front.metadata.hooks.randomCentral(Uint8Array.of(4,1,0,130,0,0)),/반납/);
});

test('웹 공통 Login은 기존 중앙섬 미지원 오류와 특수 중앙섬 경계를 유지한다',()=>{
    const devices=RawCampaignSessionLoginFront.prototype.centralIslandDevices();assert.throws(()=>devices.randomCentral(),/중앙섬 생성은 후속 단계/);assert.throws(()=>devices.surroundedCentral(),/특수 중앙섬 생성은 후속 단계/);
});

// gzip은 실제 CPP 전체 관측을 가역 압축한다. 기대값을 합성하거나 비활성 물리를 생략하지 않는다.
const fixture=new URL('./fixtures/general-battle-central-island-cpp-20261206.jsonl.gz',import.meta.url),archive=fs.readFileSync(fixture),data=gunzipSync(archive),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
test('CPP24사례의 전체 관측·압축 전후 해시·관측과 재생 출처가 보존된다',()=>{
    assert.equal(rows.length,24);assert.equal(metadata.cases,24);assert.equal(data.length,metadata.bytes);assert.equal(archive.length,metadata.archiveBytes);assert.equal(sha(data),metadata.sha256);assert.equal(sha(archive),metadata.archiveSha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:24},(_,index)=>index));
    for(const hash of Object.values(metadata.exposureHeaders))assert.match(hash,/^[a-f0-9]{64}$/u); // 임시 헤더의 실제 빌드 해시다.
    for(const[name,hash]of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // 고정 재생 원문도 확인한다.
    for(const[name,hash]of Object.entries(metadata.inputs))assert.equal(sha(fs.readFileSync(originalInputUrl(name))),hash,name); // 보호 원본은 읽기만 한다.
});
// 큰 문자열의 오류 출력만 첫 차이 위치로 제한한다. 비교 대상/키/길이/값은 변경하지 않는다.
function wholeEqual(actual,expected,at='row'){
    if(actual===null||expected===null||typeof actual!=='object'||typeof expected!=='object'){
        // 긴 문자열은 다른 위치를 알리고, 객체는 키마다 재귀로 비교한다.
        if(typeof actual==='string'&&typeof expected==='string'&&actual.length>128){if(actual!==expected){let index=0;while(index<actual.length&&actual[index]===expected[index])index++;assert.fail(at+': 전체 문자열 차이 위치 '+index+' / 길이 '+actual.length+','+expected.length);}return;}
        assert.equal(actual,expected,at);return;
    }
    assert.equal(Array.isArray(actual),Array.isArray(expected),at);assert.deepEqual(Object.keys(actual),Object.keys(expected),at);
    for(const key of Object.keys(expected))wholeEqual(actual[key],expected[key],at+'.'+key); // 전체 Pool·공간·Graph·현재 장부를 비교한다.
}
for(const row of rows)test('CPP 실제 일반 중앙섬 '+row.id,()=>wholeEqual(replayGeneralBattleCentralIsland(row.id),row)); // 정상·옵션·회전·부분 실패의 전체 결과다.
