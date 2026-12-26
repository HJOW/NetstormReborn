// 자기 일반 Fort의 실제 선택·하위 읽기/생성과 실패 접두를 전체 Session에서 검사한다. 창/프레임은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {replayGeneralBattleLocalFort} from './general-battle-local-fort-support.mjs';
import {generalBattleBeginInput,generalBattleBeginScene} from './general-battle-login-begin-support.mjs';
import {loadGeneralBattleLocalFort} from '../src/network/general-battle-local-fort.js';
import {createGeneralBattleSessionLogin} from '../src/network/general-battle-session-login-front.js';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import { originalInputUrl } from './original-input.mjs'; // 원본 입력의 저장소 사본이다.

// 보호 원본은 읽기 전용 입력으로만 사용한다. manager의 readOnly1도 이 입력 정책이며 게임 완료 표식이 아니다.
const fortBytes=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 실제 일반 World와 파일 reader를 구성하고 선택된 원문 효과의 순서만 관측한다.
function scene(){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),o=s.owner,events=[],storage=o.templateStorage;
    const badges=storage.selectBadges.bind(storage),technology=storage.selectTechnology.bind(storage),section=storage.selectSection.bind(storage),create=o.player.create.bind(o.player);
    storage.selectBadges=(...args)=>{events.push('badges');return badges(...args);};storage.selectTechnology=(...args)=>{events.push('technology');return technology(...args);};storage.selectSection=(slot,name,...args)=>{if(name==='CoreData')events.push('core');if(name==='Deck')events.push('deck');return section(slot,name,...args);};o.player.create=(owner)=>{events.push('player:'+owner);return create(owner);};
    const reload=(slot)=>{events.push('reload');storage.loadFile(slot,{},'TEST01.fort',{read:()=>{events.push('read');return fortBytes;},readOnly:()=>{events.push('readOnly');return true;},sameName:(a,b)=>a.toLowerCase()===b.toLowerCase(),typeCount:()=>o.core.types.length,currentSlot:()=>o.playerState.templateOwner,refreshTitle:()=>events.push('title'),wrongName:()=>{throw new Error('선택한 현재 파일 이름 불일치');},tooManyTypes:()=>{throw new Error('선택한 TYPE 수 범위');},rejectFile:()=>{throw new Error('보호 원본 서명 거부');}});}; // 원본은 절대 수정/삭제하지 않으며 잘못된 입력도 보호한다.
    return{...s,events,reload};
}

// TEST01의 빈 CoreData 대신 실제 manager에10BYTE의 명시 입력을 공급해 최소 병합/실패 경계를 선택한다.
function withCore(s){return(slot)=>{s.reload(slot);s.owner.templateStorage.writeSection(s.owner.templateStorage.createSection(slot,'CoreData'),Uint8Array.of(12,0,34,0,7,1,2,3,4,5));};}

test('보호 자기 Fort는 파일→배지→현재 Player→최소 Core→기술→덱을 읽고 World/상태 완료를 앞당기지 않는다',()=>{
    const s=scene(),o=s.owner;try{const free=o.core.pool.freeCount,phase=s.context.local.state().phase.slice(),next=s.context.local.state().next.slice();loadGeneralBattleLocalFort(o,1,s.reload);assert.deepEqual(s.events,['reload','readOnly','read','title','badges','player:1','core','technology','deck']);assert.ok(o.core.pool.freeCount<free);assert.ok(o.player.currentTechnology());assert.equal(o.fortTypeConversion.current().value,0);assert.equal(o.objectState.loadingDepth,0);assert.equal(o.loaded,false);assert.deepEqual(s.context.local.state().phase,phase);assert.deepEqual(s.context.local.state().next,next);assert.equal(s.session.localConnectionReady(),false);}finally{s.dispose();}
});

test('파일 선택 실패와 선택 뒤 World 누락은 앞선 manager만 남기며 Player를 생성하지 않는다',()=>{
    for(const afterRead of [false,true]){ // 실제 파일을 읽기 전과 읽은 뒤의 서로 다른 실패 위치다.
        const s=scene(),o=s.owner,runtime=o.runtime,free=o.core.pool.freeCount;try{const reload=afterRead?(slot)=>{s.reload(slot);o.runtime=null;}:()=>{throw new Error('현재 파일 장치 실패');};assert.throws(()=>loadGeneralBattleLocalFort(o,1,reload),afterRead?/World\/Player/:/파일 장치 실패/);assert.equal(o.core.pool.freeCount,free);assert.equal(s.events.includes('player:1'),false);if(afterRead)assert.ok(new DataView(o.headers.buffer,o.headers.byteOffset,o.headers.byteLength).getUint32(20,true));}finally{o.runtime=runtime;s.dispose();}
    }
});

test('Core UI 실패는 실제 앞선 Player/Core/배지를 보존하고 기술·덱 선택을 실행하지 않는다',()=>{
    const s=scene(),o=s.owner;try{const free=o.core.pool.freeCount;o.services.fortTechnologyUi=()=>{throw new Error('현재 랭크 장치 중단');};assert.throws(()=>loadGeneralBattleLocalFort(o,1,withCore(s)),/랭크 장치 중단/);assert.ok(o.core.pool.freeCount<free);assert.equal(o.coreDataGlobals.active,1);assert.equal(o.objectState.loadingDepth,0);assert.ok(s.events.includes('core'));assert.equal(s.events.includes('technology'),false);assert.equal(s.events.includes('deck'),false);assert.equal(o.loaded,false);}finally{s.dispose();}
});

test('기술 선택 실패는 실제 Core/Player 뒤에서 멈추고 깊이를 반납하며 덱을 읽지 않는다',()=>{
    const s=scene(),o=s.owner,select=o.templateStorage.selectTechnology.bind(o.templateStorage);try{o.templateStorage.selectTechnology=(...args)=>{select(...args);throw new Error('현재 기술 읽기 중단');};assert.throws(()=>loadGeneralBattleLocalFort(o,1,s.reload),/기술 읽기 중단/);assert.ok(s.events.includes('player:1'));assert.ok(s.events.includes('core'));assert.ok(s.events.includes('technology'));assert.equal(s.events.includes('deck'),false);assert.equal(o.objectState.loadingDepth,0);assert.equal(o.loaded,false);}finally{s.dispose();}
});

test('배지 선택 중 바뀐 현재 Player 번호는 실제 Create 위치에서 다시 읽는다',()=>{
    const s=scene(),o=s.owner,select=o.templateStorage.selectBadges.bind(o.templateStorage);try{o.templateStorage.selectBadges=(...args)=>{const stream=select(...args);o.playerState.battleOwner=2;return stream;};assert.throws(()=>loadGeneralBattleLocalFort(o,1,withCore(s)),/getPlayerId/);assert.ok(s.events.includes('player:2'));assert.equal(s.events.includes('player:1'),false);assert.equal(s.events.includes('technology'),false);assert.equal(s.events.includes('deck'),false);assert.equal(o.loaded,false);}finally{s.dispose();}
});

// 같은 실제 등록표에 일반 Login을 설치해 2ah 등록 수신기가 자기 Fort 장치를 선택하게 한다.
function packetScene(){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),o=s.owner,dispatch=s.front.transport.dispatch;s.front.dispose();
    const lease=dispatch.registrations.bindSession(s.session),effects={...s.effects,transport:{...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()}},selected=[];
    o.services.missionFortFileSelect=(name)=>{selected.push(name);return{fileName:'TEST01.fort',read:()=>fortBytes};};o.services.missionFortLoad={...o.services.missionFortLoad,readOnly:()=>true,rejectFile:()=>{throw new Error('보호 원본 거부');}};
    const front=createGeneralBattleSessionLogin(o,effects,s.session,s.request);front.bindServer(()=>{throw new Error('미선택 전투 World');});front.bindClient();front.registerReceivers();
    const packet=new Uint8Array(17);packet.set([1,0x2a,17,0]);new DataView(packet.buffer).setUint32(4,1,true);
    return{...s,front,selected,receive:()=>dispatch.invokeDirect(0x2a,0,new PacketConnection({sender:0}),packet),dispose:()=>{front.dispose();lease.detach();s.dispose();}};
}

test('실제 일반 Login의 등록된2ah 수신기는 공통 파일 선택과 자기 Fort를 읽고 서버 revision만 증가한다',()=>{
    const s=packetScene(),o=s.owner;try{o.core.processState.server=true;const free=o.core.pool.freeCount,before=o.revision;s.receive();assert.equal(s.selected.length,1);assert.ok(o.core.pool.freeCount<free);assert.equal(o.revision,(before+1)>>>0);assert.equal(o.loaded,false);assert.equal(s.session.localConnectionReady(),false);assert.equal(s.context.local.state().current[0],7);s.front.dispose();assert.throws(()=>s.front.reloadFortForLogin(1),/반납|수명/);}finally{s.dispose();}
});

test('실제 클라이언트 수신은 자기 Fort 접두 뒤 이미지 장치 실패에서 멈추고 revision을 확정하지 않는다',()=>{
    const s=packetScene(),o=s.owner;try{const free=o.core.pool.freeCount,before=o.revision;s.front.client.hooks.readFortImage=()=>{throw new Error('명시 이미지 장치 실패');};assert.throws(()=>s.receive(),/이미지 장치 실패/);assert.equal(s.selected.length,1);assert.ok(o.core.pool.freeCount<free);assert.equal(o.revision,before);assert.equal(o.loaded,false);assert.equal(o.objectState.loadingDepth,0);}finally{s.dispose();}
});

// 실제 CPP LocalFort의 전체 입력/결과와 보호 자산·관측 도구 출처를 보존한다.
const fixture=new URL('./fixtures/general-battle-local-fort-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(value)=>createHash('sha256').update(value).digest('hex');
test('CPP32사례의 실제 자기 Fort 전체 관측과 입력 자산/관측 도구 해시가 보존된다',()=>{
    assert.equal(rows.length,32);assert.equal(metadata.cases,32);assert.equal(sha(data),metadata.sha256);assert.match(metadata.exposureHeaderSha256,/^[a-f0-9]{64}$/u);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:32},(_,index)=>index));
    for(const[name,hash]of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP 해시는 실제 실행 빌드 출처이며 OS 개행을 현재 제품 변경으로 세지 않는다.
    for(const[name,hash]of Object.entries(metadata.inputs))assert.equal(sha(fs.readFileSync(originalInputUrl(name))),hash,name); // 보호 자산은 읽기만 한다.
});
for(const row of rows)test('CPP 실제 자기 일반 Fort '+row.id,()=>{assert.deepEqual(replayGeneralBattleLocalFort(row.config),{input:row.input,result:row.result,error:row.error,events:row.events});}); // SID50BYTE/Player·배지·템플릿/덱·공용 목록을 결과 마스킹 없이 전체 비교한다.
