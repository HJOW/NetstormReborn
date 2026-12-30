// 고정 SURROUNDED 지역 Template의 실제 읽기/반납·전체 월드와 등록72h 수신을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {GameFiles} from '../../webpj/www/assets/game-files.js';
import {TaffArchive} from '../../webpj/www/assets/taff.js';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {replayGeneralBattleSurroundedCentral} from './general-battle-surrounded-central-support.mjs';
import {generalBattleBeginInput,generalBattleIslandScene} from './general-battle-island-scene.mjs';
import {createGeneralBattleSessionLogin} from '../src/network/general-battle-session-login-front.js';
import {loadGeneralBattleLocalFort} from '../src/network/general-battle-local-fort.js';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import { originalInputUrl } from './original-input.mjs'; // 원본 입력의 저장소 사본이다.

// CPP와 같은 보호 원본 아카이브를 실제 VFS에 등록한다. checkpoint 전용 거부 장치는 사용하지 않는다.
const files=new GameFiles({archives:[new TaffArchive(fs.readFileSync(new URL('../../assets/game-data/netstorm.tarc',import.meta.url)))]});
// 보호 원본의 실제 자기 Fort를 읽기 전용 입력으로 사용한다.
const image=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 같은 실제 Session/등록표·자기 Fort/배치와 고정 지역 Template를 사용한다. 외부 효과는 요청을 기록한다.
function scene(t){
    const events=[],s=generalBattleIslandScene(generalBattleBeginInput(0),{player:{log:(level)=>events.push('log:'+level)},ownership:{refreshProduction:()=>events.push('production'),themeMode:()=>0},construction:{refresh:()=>events.push('construction')},assets:{postPop:{playImpactSound:(sound)=>events.push('impact:'+sound)},queueCommand:(...command)=>events.push('queue:'+command.join(':'))},sound:{wallSeconds:()=>0,playLoopAt:()=>{throw new Error('미선택 반복 소리');},play:()=>{throw new Error('미선택 소리 재생');},stop:()=>{throw new Error('미선택 소리 정지');},isPlaying:()=>{throw new Error('미선택 소리 상태');},playOnceAt:(_x,_y,sound)=>{events.push('sound:'+sound);return sound;}}}),o=s.owner,dispatch=s.front.transport.dispatch,issued=[];
    o.assets.files=files;s.front.dispose();const lease=dispatch.registrations.bindSession(s.session),effects={...s.effects,log:(text)=>events.push(text),creatingIslands:()=>events.push('creating'),transport:{...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()}},front=createGeneralBattleSessionLogin(o,effects,s.session,s.request);
    o.services.ai.assertion=(expression)=>events.push(expression);s.context.storage.bindDisplayDiagnostics({value:null},(expression)=>events.push(expression));o.services.missionFortLoad={readOnly:()=>true,rejectFile:()=>{throw new Error('고정 원본 서명 거부');}};o.services.missionFortFileSelect=()=>({fileName:'TEST01.fort',read:()=>image});
    loadGeneralBattleLocalFort(o,1,(slot)=>front.reloadFortForLogin(slot));o.connectGameplayPlacement();front.bindServer(()=>{throw new Error('미선택 World 설치');});front.bindClient();front.registerReceivers();o.localStateGlobals.zone().set([4,1,0,130,0,0]);o.battleOptions[5]=2;
    const sibling=o.templateStorage.createSibling.bind(o.templateStorage);o.templateStorage.createSibling=()=>{const value=sibling();issued.push(value);return value;}; // 실제 sibling만 관찰하며 생성/반납을 대체하지 않는다.
    t.after(()=>{front.dispose();lease.detach();s.dispose();});events.length=0;
    // 같은 실제 등록72h가 layout2를 선택하게 하며 전체 게임 Ready/완료는 만들지 않는다.
    const receive=()=>dispatch.invokeDirect(0x72,0,new PacketConnection({sender:0}),Uint8Array.of(1,0x72,18,0,0,37,8,0,0,0,36,82,97,110,100,111,109,0));
    return{...s,front,events,issued,receive};
}

test('실제72h layout2는 고정 지역 Template의 전체 섬/객체를 만들고 같은 현재 Fort를 보존한다',(t)=>{
    const s=scene(t),o=s.owner,headers=o.headers.slice(),free=o.core.pool.freeCount,version=o.templateStorage.serializationVersion;s.receive();assert.ok(o.core.pool.freeCount<free);assert.ok(o.islands.count>0);assert.equal(o.localStateGlobals.centralCreated().value,0);assert.equal(o.gameplayGlobals.gameAux().archipelagoPercent,37);assert.deepEqual(o.gameplayGlobals.gameAux().centralPosition(),new Float32Array(2));assert.deepEqual(o.headers,headers);assert.ok(s.issued.length===1&&s.issued[0].headers().every((value)=>value===0));assert.equal(s.issued[0].ownedImages(),0);assert.notEqual(o.templateStorage.serializationVersion,version);assert.equal(o.loaded,false);assert.equal(s.session.localConnectionReady(),false);assert.equal(s.events.includes('creating'),true);assert.equal(s.events.some((text)=>text.startsWith('predictableCount = ')),false);
});

test('고정 파일 읽기 전의 정책 예외도 이미 공개한 지역 manager를 반납한다',(t)=>{
    const s=scene(t),o=s.owner,free=o.core.pool.freeCount,headers=o.headers.slice();o.services.missionFortLoad.readOnly=()=>{throw new Error('실제 정책 실패');};assert.throws(s.receive,/실제 정책 실패/);assert.equal(o.core.pool.freeCount,free);assert.deepEqual(o.headers,headers);assert.equal(o.gameplayGlobals.gameAux().archipelagoPercent,37);assert.equal(o.localStateGlobals.centralCreated().value,0);assert.equal(s.issued.length,1);assert.ok(s.issued[0].headers().every((value)=>value===0));assert.equal(s.issued[0].ownedImages(),0);
});

test('배치 뒤 부모 누락은 월드 접두를 남기고 지역 파일만 반납하며 낡은 Login은 차단한다',(t)=>{
    const s=scene(t),o=s.owner;o.normal=null;assert.throws(s.receive,/지형\/객체 부모/);assert.ok(o.islands.count>0);assert.equal(o.localStateGlobals.centralCreated().value,0);assert.equal(s.issued[0].ownedImages(),0);assert.ok(s.issued[0].headers().every((value)=>value===0));s.front.dispose();assert.throws(()=>s.front.metadata.hooks.surroundedCentral(),/반납/);
});

// gzip은 실제 CPP 전체 관측을 가역 압축한다. 기대값을 합성하거나 비활성 물리를 생략하지 않는다.
const fixture=new URL('./fixtures/general-battle-surrounded-central-cpp-20261206.jsonl.gz',import.meta.url),archive=fs.readFileSync(fixture),data=gunzipSync(archive),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
test('CPP16사례의 전체 관측·압축 전후 해시·관측과 재생 출처가 보존된다',()=>{
    assert.equal(rows.length,16);assert.equal(metadata.cases,16);assert.equal(data.length,metadata.bytes);assert.equal(archive.length,metadata.archiveBytes);assert.equal(sha(data),metadata.sha256);assert.equal(sha(archive),metadata.archiveSha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:16},(_,index)=>index));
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
for(const row of rows)test('CPP 실제 Surrounded 중앙섬 '+row.id,()=>wholeEqual(replayGeneralBattleSurroundedCentral(row.id),row)); // 정상·옵션·회전·부분 실패의 전체 결과다.
