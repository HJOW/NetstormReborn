// 실제 일반 Session/보호 사용자 파일·등록2ah와 원격 manager/Changed의 부분 실패를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {createHash} from 'node:crypto';
import {replayGeneralBattleRemoteFort} from './general-battle-remote-fort-support.mjs';
import {generalBattleBeginInput,generalBattleBeginScene} from './general-battle-login-begin-support.mjs';
import {openGeneralBattleRemoteFort,readGeneralBattleRemoteFort} from '../src/network/general-battle-remote-fort.js';
import {createGeneralBattleSessionLogin} from '../src/network/general-battle-session-login-front.js';
import {decodeEditorManagerName} from '../../webpj/www/editor/new-fort-manager-devices.js';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import { originalInputUrl } from './original-input.mjs'; // 원본 입력의 저장소 사본이다.
// main 파일 장치는 Node 시험에서만 직접 구성하며 제품 renderer에는 노출하지 않는다.
const require=createRequire(import.meta.url),{EditorFiles}=require('../main/editor-files.js'),input=fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url));
// 실제 사용자 작업본과 읽기 전용 입력을 분리하고 같은 전체 Session 장치를 빌린다.
function scene(t){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-remote-fort-')),source=path.join(root,'source'),work=path.join(root,'작업 폴더'),events=[];fs.mkdirSync(source);fs.writeFileSync(path.join(source,'original.fort'),input);
    const files=new EditorFiles(work,{protectedRoots:[source]}),o=s.owner; o.services.remoteFortFiles=files;o.services.remoteFortPath=(slot,local)=>{events.push(['path',slot,local]);return'd/한글 Remote.fort';};o.services.ai.assertion=(expression)=>{events.push(['assert',expression]);throw new Error('원격 진단:'+expression);};
    t.after(()=>{s.dispose();assert.equal(path.dirname(root),parent);assert.ok(path.basename(root).startsWith('netstorm-remote-fort-'));fs.rmSync(root,{recursive:true});});
    return{...s,files,source,work,events};
}

test('실제 원격 준비는35섹션·preventSave1을 만들고 수신 Changed는 파일 저장/게임 완료를 앞당기지 않는다',(t)=>{
    const s=scene(t),o=s.owner;openGeneralBattleRemoteFort(o,2);assert.equal(o.templateStorage.sectionOrder(2).length,35);assert.equal(fs.existsSync(s.work),false);assert.equal(decodeEditorManagerName(o.templateStorage.name(2)),'d/한글 Remote.fort');let saved=0,changed=0;const notify=o.templateState.changed.bind(o.templateState);o.templateState.changed=(slot)=>{changed++;return notify(slot);};o.templateState.bindFileSave(()=>{saved++;});readGeneralBattleRemoteFort(o,2,input);assert.equal(changed,1);assert.equal(saved,0);assert.equal(fs.existsSync(s.work),false);assert.equal(o.loaded,false);assert.equal(s.session.localConnectionReady(),false);assert.deepEqual(s.events,[['path',2,1]]);
});

test('기존 원격 작업본만 실제 삭제하고 보호 입력과 UTF-8 manager 이름은 보존한다',(t)=>{
    const s=scene(t);s.files.prepare('d/한글 Remote.fort',Uint8Array.of(1,2,3));openGeneralBattleRemoteFort(s.owner,2);assert.equal(s.files.exists('d/한글 Remote.fort'),false);assert.equal(s.owner.templateStorage.ownedImages(),1);assert.equal(decodeEditorManagerName(s.owner.templateStorage.name(2)),'d/한글 Remote.fort');assert.deepEqual(fs.readFileSync(path.join(s.source,'original.fort')),input);
});

test('서명 거부는 현재 작업 파일을 실제 삭제한 뒤 valid 진단에서 멈추고 같은 manager를 보존한다',(t)=>{
    const s=scene(t),o=s.owner;openGeneralBattleRemoteFort(o,2);s.files.prepare('d/한글 Remote.fort',Uint8Array.of(4,5));const damaged=new Uint8Array(input);damaged[0]^=1;assert.throws(()=>readGeneralBattleRemoteFort(o,2,damaged),/원격 진단:valid/);assert.equal(s.files.exists('d/한글 Remote.fort'),false);assert.equal(o.templateStorage.ownedImages(),1);assert.equal(o.templateStorage.sectionOrder(2).length,35);assert.deepEqual(fs.readFileSync(path.join(s.source,'original.fort')),input);assert.equal(o.loaded,false);
});

test('기존 manager 진단과 보호 namespace 실패는 실제 선택 위치의 헤더 접두만 남긴다',(t)=>{
    const s=scene(t),o=s.owner;openGeneralBattleRemoteFort(o,2);const before=o.headers.slice();assert.throws(()=>openGeneralBattleRemoteFort(o,2),/원격 진단:!tm/);assert.deepEqual(o.headers,before);o.services.remoteFortPath=()=>path.join(s.source,'original.fort');assert.throws(()=>openGeneralBattleRemoteFort(o,3),/루트|보호/);assert.deepEqual(fs.readFileSync(path.join(s.source,'original.fort')),input);assert.equal(new DataView(o.headers.buffer,o.headers.byteOffset).getUint32(3*20+16,true),1);
});

// 실제 일반 Login을 같은 등록표에 설치하고 가변 Fort 패킷을 등록된 몸체에 전달한다.
function register(s){
    const o=s.owner,dispatch=s.front.transport.dispatch;s.front.dispose();const lease=dispatch.registrations.bindSession(s.session),effects={...s.effects,transport:{...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()}},front=createGeneralBattleSessionLogin(o,effects,s.session,s.request);front.bindServer(()=>{throw new Error('미선택 World');});front.bindClient();front.registerReceivers();
    const packet=new Uint8Array(17+input.length),v=new DataView(packet.buffer);packet.set([1,0x2a]);v.setUint16(2,packet.length,true);v.setUint32(4,2,true);v.setUint32(12,input.length,true);packet.set(input,17);return{front,receive:()=>dispatch.invokeDirect(0x2a,0,new PacketConnection({sender:0}),packet),dispose:()=>{front.dispose();lease.detach();}};
}

test('등록된2ah 클라이언트는 원격 준비/이미지/Changed 뒤 전투 섬 장치 실패를 보존한다',(t)=>{
    const s=scene(t),r=register(s),o=s.owner;try{const before=o.revision;r.front.client.hooks.buildFort=()=>{throw new Error('명시 전투 섬 장치 실패');};assert.throws(()=>r.receive(),/전투 섬 장치 실패/);assert.equal(o.templateStorage.ownedImages(),1);assert.ok(o.templateStorage.sectionOrder(2).length>0);assert.equal(o.revision,before);assert.equal(o.loaded,false);r.dispose();assert.throws(()=>r.front.client.hooks.openFortImage(2),/반납/);}finally{r.dispose();}
});

test('서버와 숨긴 원격 owner의 실제 관문은 선택하지 않은 파일/이미지·전투 섬을 실행하지 않는다',(t)=>{
    for(const server of [true,false]){ // 서버는 전체 원격 설치를, 숨긴 클라이언트는 이미지/전투 섬만 생략한다.
        const s=scene(t),r=register(s),o=s.owner;try{o.core.processState.server=server;o.hiddenPlayers[2]=1;const before=o.revision;r.receive();assert.equal(o.revision,(before+1)>>>0);assert.equal(o.templateStorage.ownedImages(),server?0:1);assert.equal(s.events.length,server?0:1);assert.equal(o.loaded,false);}finally{r.dispose();}
    }
});

// 실제 CPP 전체 Session/사용자 파일·manager/전체 섹션의 고정 관측과 실행 출처다.
const fixture=new URL('./fixtures/general-battle-remote-fort-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
test('CPP16사례의 전체 Session/파일과 보호 입력/관측 도구 해시를 보존한다',()=>{
    assert.equal(rows.length,16);assert.equal(metadata.cases,16);assert.equal(sha(data),metadata.sha256);assert.match(metadata.exposureHeaderSha256,/^[a-f0-9]{64}$/u);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:16},(_,index)=>index));
    for(const[name,hash]of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP 해시는 실행 빌드 출처이며 OS의 원문 개행을 현재 변경으로 세지 않는다.
    for(const[name,hash]of Object.entries(metadata.inputs))assert.equal(sha(fs.readFileSync(originalInputUrl(name))),hash,name); // 원본/CD는 읽기 전용 입력이다.
});
for(const row of rows)test('CPP 실제 일반 Login 원격 Fort '+row.id,()=>{assert.deepEqual(replayGeneralBattleRemoteFort(row.id),row);}); // 실제 manager/모든 섹션16BYTE/물리 버퍼와 파일 전후·전체 World/부분 실패를 생략하지 않는다.
