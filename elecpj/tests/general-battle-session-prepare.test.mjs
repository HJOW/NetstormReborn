// 공개 Session 준비의 CPP 전체 관측과 실제 World의 Promise·실행 pin/정리 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {replayGeneralSessionPrepare,generalSessionPrepareScene} from './general-battle-session-prepare-support.mjs';
import {nativeEditorClientScene} from './editor-native-client-support.mjs';
import {editorCheckpointScene} from './editor-session-support.mjs';
import {CampaignGameWorld} from '../../webpj/www/core/campaign-game-world.js';
import {makeGeneralBattleWorldInstall} from '../src/network/general-battle-world-install.js';
import {ElectronCompositeMissionTransport} from '../src/network/composite-mission-transport.js';
// 가역 압축한 실제 CPP 관측과 수집/재생 원문 BYTE를 고정한다.
const fixture=new URL('./fixtures/general-battle-session-prepare-cpp-20261206.jsonl.gz',import.meta.url),archive=fs.readFileSync(fixture),raw=gunzipSync(archive),meta=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=raw.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(value)=>createHash('sha256').update(value).digest('hex');
test('CPP18사례의 실제 Session/모듈·전체 표와 관측 원문을 보존한다',()=>{
    assert.equal(rows.length,18);assert.equal(meta.cases,18);assert.equal(sha(raw),meta.sha256);assert.equal(sha(archive),meta.archiveSha256);assert.deepEqual(rows.map(row=>row.id),Array.from({length:18},(_,index)=>index));
    for(const [name,hash] of Object.entries(meta.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP는 기록된 빌드 출처이며 JS 관측/재생 원문은 현재 BYTE와 직접 대조한다.
});
// 관측 행마다 Session 전송 준비 비교 시험을 만든다.
for(const row of rows)test('CPP 실제 Session 전송/준비 '+row.id,async()=>{
    assert.deepEqual(await replayGeneralSessionPrepare(row),{input:row.input,result:row.result,error:row.error,events:row.events});
}); // 허용 범위137등록·State720·Player1620·동맹·Core·난수/SP·실제 모듈·준비/실패를 마스킹 없이 비교한다.

test('공개 전송 대여는 실제 Runtime 배송 중 Session 반납을 막고 detach 뒤 coordinator를 그대로 빌린다',async()=>{
    const s=generalSessionPrepareScene(rows[0].input);try{
        s.session.bindConnectionTransport(s.transport,s.session);const pin=s.context.gameplay.pinCurrentRuntime(s.session);
        try{assert.equal(pin.owner,s.session);assert.equal(s.session.connectionCallbackActive(),true);assert.throws(()=>s.session.dispose(),/콜백|배송/);s.session.detachConnectionTransport();assert.equal(s.session.sharedConnectionTransport(),s.transport);assert.equal(s.session.connectionCallbackActive(),true);}finally{pin.release();}
        assert.equal(s.session.connectionCallbackActive(),false);assert.equal(s.session.sharedConnectionTransport(),s.transport);
    }finally{await s.dispose();}
});

// 실제 전체 World와 같은 Client/요청을 구성하며 UI·OS 완료 대기는 명시 장치의 실제 Promise만 사용한다.
function worldScene(t){
    let native,world,request,extension;const events=[];
    const s=editorCheckpointScene(t,'new',({game})=>{
        native=nativeEditorClientScene(t,game);const c=native.context;c.local.state().current[0]=7;c.gameplay.server().value=false;c.gameplay.boss().value=false;c.missionOptions.fill(0);c.missionOptions[7]=1;c.gameplay.world.editor=0;c.gameplay.world.missionPost=false;c.storage.ownerMode.battle=true;c.storage.links.battle=true;c.coreData.select(c.gameplay.player,0,1,1);
        request={handle:'General',reconnect:false,zone:new Uint8Array(),storedZone:false,zoneToken:0,consumed:false,starting:{zonePending:0,gameTicks:0,sourceType:0}};extension=makeGeneralBattleWorldInstall(request);
        return{worldInstall:extension,adoptPreparedWorld:true,adoptInitializedPlayers:true,missionFortImage:undefined,missionFortFileSelect:()=>assert.fail('준비 중 Fort 파일'),gameplayGlobals:c.gameplay,surfaceStorage:c.storage,localStateGlobals:c.local,subscriberGlobals:c.subscribers,playerRecords:c.players,coreDataGlobals:c.coreData,randomGlobals:c.random,spGlobals:c.spGlobals,processKernel:c.kernel,templateStorage:c.templates,missionOptions:c.missionOptions,kencloudGlobals:c.kencloud,connectionRegistry:c.connections,connectionActivityGlobals:c.activity,
            localLogin:{configInt:(_key,fallback)=>fallback,initializeRenderer:()=>events.push('renderer'),uiMode:()=>events.push('ui'),wallSeconds:()=>100.25,progress:()=>events.push('progress'),battlePalette:()=>events.push('palette')}};
    },(...args)=>{world=new CampaignGameWorld(...args,{x:1280,y:720});return world.session();});
    const unused=()=>assert.fail('선택하지 않은 전송 효과'),transport=new ElectronCompositeMissionTransport('InternalMission',s.owner.players,()=>s.owner.core.processState.server,{now:unused,record:unused,terminate:unused,close:()=>{},release:()=>{}},native.context.connections,native.context);s.owner.services.ai.participation.clearChat=(mask)=>events.push(mask);
    s.session.bindConnectionTransport(transport,world);t.after(async()=>{world.dispose();await transport.dispose();});return{...s,native,world,transport,request,events,dispose:async()=>{world.dispose();await transport.dispose();}};
}

test('실제 GameWorld는 준비 Promise를 반환하고 완료 전 프레임·표시 공개와 반복 준비를 막는다',async(t)=>{
    const s=worldScene(t),local=s.native.context.local;try{local.simulconnect().value=true;let complete;
    const opening=new Promise(resolve=>{complete=resolve;});s.transport.listenLan=()=>opening;
    const starting=s.world.prepareLocalConnectionForState();assert.equal(typeof starting.then,'function');assert.equal(s.world.connecting,true);assert.equal(s.session.loaded,true);assert.equal(s.session.hasCursorRuntimeForState(),true);assert.equal(s.session.localConnectionReady(),false);assert.equal(s.request.consumed,false);assert.deepEqual(s.events,[]);assert.equal(s.world.completeLocalConnection(),false);assert.doesNotThrow(()=>s.world.runFrame());assert.throws(()=>s.world.prepareLocalConnectionForState(),/새 수명/);
    complete();await starting;assert.equal(s.request.consumed,true);assert.equal(local.state().immediate[0],8);assert.equal(s.world.connecting,true);assert.equal(s.world.completeLocalConnection(),false);assert.equal(s.session.sharedConnectionTransport(),s.transport);
    const pin=s.native.context.gameplay.pinCurrentRuntime(s.session);try{assert.equal(pin.owner,s.world);assert.throws(()=>s.world.dispose(),/콜백|배송/);assert.equal(s.world.session(),s.session);assert.ok(s.world.factoryDisplay());}finally{pin.release();}
    }finally{await s.dispose();}
});
