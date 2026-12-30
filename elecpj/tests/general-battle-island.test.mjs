// 일반 Login의 실제 참가자 섬과 전체 CPP 전후 물리·부분 실패를 검사한다. 게임 창/Frame은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {replayGeneralBattleIsland} from './general-battle-island-support.mjs';
import {generalBattleBeginInput,generalBattleIslandScene} from './general-battle-island-scene.mjs';
import {createGeneralBattleSessionLogin} from '../src/network/general-battle-session-login-front.js';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import { originalInputUrl } from './original-input.mjs'; // 원본 입력의 저장소 사본이다.
// 실제 main 파일 장치는 Node 검사에서만 가져오며 보호 원본은 읽기만 한다.
const require=createRequire(import.meta.url),{EditorFiles}=require('../main/editor-files.js'),image=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 자기 임시 파일 경계가 맞는 경우에만 재귀 정리를 허용한다.
function removeRoot(root,parent){assert.equal(path.dirname(root),parent);assert.ok(path.basename(root).startsWith('netstorm-island-'));fs.rmSync(root,{recursive:true});}
// 같은 실제 Session/등록 대여에 일반 Login과 실제 원격 파일 장치를 연결한다.
function scene(t){
    const events=[],s=generalBattleIslandScene(generalBattleBeginInput(0),{player:{log:(level)=>events.push(['log',level])}}),o=s.owner,parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-island-'));
    o.services.remoteFortFiles=new EditorFiles(root);o.services.remoteFortPath=(slot)=>'d/remote'+slot+'.fort';o.services.ai.assertion=(expression)=>events.push(['assert',expression]);s.context.storage.bindDisplayDiagnostics({value:null},(expression)=>events.push(['display',expression]));
    o.services.missionFortFileSelect=()=>({fileName:'TEST01.fort',read:()=>image});o.services.missionFortLoad={readOnly:()=>true,rejectFile:()=>{throw new Error('보호 원본 서명 거부');}};
    const dispatch=s.front.transport.dispatch;s.front.dispose();const lease=dispatch.registrations.bindSession(s.session),effects={...s.effects,transport:{...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()}},front=createGeneralBattleSessionLogin(o,effects,s.session,s.request);front.bindServer(()=>{throw new Error('미선택 World 설치');});front.bindClient();front.registerReceivers();
    t.after(()=>{front.dispose();lease.detach();s.dispose();removeRoot(root,parent);});
    const receive=(owner)=>{const packet=new Uint8Array(17+image.length),view=new DataView(packet.buffer);packet.set([1,0x2a]);view.setUint16(2,packet.length,true);view.setUint32(4,owner,true);view.setUint32(12,image.length,true);packet.set(image,17);dispatch.invokeDirect(0x2a,0,new PacketConnection({sender:0}),packet);}; // 실제2ah 수신 등록표에 원문 파일 이미지만 전달한다.
    return{...s,front,events,receive};
}

test('실제 등록2ah는 자기 파일/이미지 뒤528개 지형을 생성하고 revision만 확정한다',(t)=>{
    const s=scene(t),o=s.owner,free=o.core.pool.freeCount,revision=o.revision,blocks=s.context.local.blocks().map((bytes)=>bytes.slice());s.receive(1);assert.equal(free-o.core.pool.freeCount,528+28);assert.equal(o.revision,(revision+1)>>>0);assert.ok(o.islands.exists(0));assert.equal(o.loaded,false);assert.equal(s.session.localConnectionReady(),false);assert.deepEqual(s.context.local.blocks(),blocks);assert.equal(o.objectState.loadingDepth,0);assert.ok(s.events.some(([kind,level])=>kind==='log'&&level===29));
});

test('실제 등록2ah의 원격 이미지와 서버에 설치한 같은 부모는 각 참가자의 현재 섬을 만든다',(t)=>{
    const s=scene(t),o=s.owner,free=o.core.pool.freeCount;s.receive(2);assert.equal(free-o.core.pool.freeCount,528);assert.ok(o.islands.exists(0));assert.equal(o.loaded,false);const before=o.core.pool.freeCount;o.core.processState.server=true;s.front.server.hooks.loadFortImage(3,image);s.front.server.hooks.makeBattleIsland(3);assert.ok(before>o.core.pool.freeCount);assert.equal(o.islands.count,2);assert.equal(o.islands.owner(1),3);assert.equal(new DataView(o.players.buffer,o.players.byteOffset).getUint32(3*180+0x78,true),1);assert.equal(o.loaded,false);assert.equal(s.session.localConnectionReady(),false);
});

test('현재 AI 진단의 교체/예외는 섬 생성 접두를 보존하고 반납 뒤 콜백은 차단한다',(t)=>{
    const s=scene(t),o=s.owner;s.front.server.hooks.loadFortImage(1,image);const calls=[],read=o.runtime.readTerritory.bind(o.runtime),width=o.chunks.xLength;o.services.ai.assertion=()=>{throw new Error('낡은 진단 장치');};o.runtime.readTerritory=(...args)=>{read(...args);o.chunks.xLength=0;o.services.ai.assertion=(expression)=>{calls.push(expression);throw new Error('현재 교체 진단 중단');};};try{assert.throws(()=>s.front.server.hooks.makeBattleIsland(1),/현재 교체 진단 중단/);assert.deepEqual(calls,['전투섬 IslandBuilder 진단']);}finally{o.chunks.xLength=width;}assert.equal(o.loaded,false);s.front.dispose();assert.throws(()=>s.front.server.hooks.makeBattleIsland(1),/반납/);assert.throws(()=>s.front.client.hooks.buildFort(1),/반납/);
});

// gzip은 전체 관측 원문을 가역 압축한다. 두 해시·실제 길이·출처를 모두 검사한다.
const fixture=new URL('./fixtures/general-battle-island-cpp-20261206.jsonl.gz',import.meta.url),archive=fs.readFileSync(fixture),data=gunzipSync(archive),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
test('CPP15사례의 압축 전후 전체 물리와 관측/재생 출처가 보존된다',()=>{
    assert.equal(rows.length,15);assert.equal(metadata.cases,15);assert.equal(data.length,metadata.bytes);assert.equal(archive.length,metadata.archiveBytes);assert.equal(sha(data),metadata.sha256);assert.equal(sha(archive),metadata.archiveSha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:15},(_,index)=>index));
    for(const hash of Object.values(metadata.exposureHeaders))assert.match(hash,/^[a-f0-9]{64}$/u); // 두 임시 헤더의 실제 빌드 해시다.
    for(const[name,hash]of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // 고정 재생 원문도 검증한다.
    for(const[name,hash]of Object.entries(metadata.inputs))assert.equal(sha(fs.readFileSync(originalInputUrl(name))),hash,name); // 원본/CD는 읽기 전용 입력이다.
});
// 값/키/길이는 모두 비교하며 큰 BYTE열의 오류 출력만 첫 차이 위치로 제한한다. 기대값이나 관측값은 바꾸지 않는다.
function wholeEqual(actual,expected,at='row'){
    if(actual===null||expected===null||typeof actual!=='object'||typeof expected!=='object'){
        // 긴 문자열은 다른 위치를 알리고, 객체는 키마다 재귀로 비교한다.
        if(typeof actual==='string'&&typeof expected==='string'&&actual.length>128){if(actual!==expected){let index=0;while(index<actual.length&&actual[index]===expected[index])index++;assert.fail(at+': 전체 문자열 차이 위치 '+index+' / 길이 '+actual.length+','+expected.length);}return;}
        assert.equal(actual,expected,at);return;
    }
    assert.equal(Array.isArray(actual),Array.isArray(expected),at);assert.deepEqual(Object.keys(actual),Object.keys(expected),at);
    for(const key of Object.keys(expected))wholeEqual(actual[key],expected[key],at+'.'+key); // 비활성 BYTE와 모든 현재 부모를 생략하지 않는다.
}
for(const row of rows)test('CPP 실제 일반 참가자 섬 '+row.id,()=>wholeEqual(replayGeneralBattleIsland(row.id),row)); // 성공/부분 실패와 전체 Pool·Graph·Template를 비교한다.
