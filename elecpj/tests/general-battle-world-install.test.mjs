// 일반 World 생성자의 첫 모드/이름/같은 Client 대여와 Template 미선택을 실제 외곽 Session에서 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {replayGeneralBattleWorld} from './general-battle-world-support.mjs'; // 독립 CPP가 기록한 전체 입력/생성/반납과 같은 실제 외곽을 비교한다.
import {makeGeneralBattleWorldInstall} from '../src/network/general-battle-world-install.js';
import {prepareGeneralBattleStartPrefix} from '../src/network/general-battle-start-prefix.js';
import {nativeEditorClientScene} from './editor-native-client-support.mjs';
import {editorCheckpointScene} from './editor-session-support.mjs';
import {cleanupClientStateWorld} from '../../webpj/www/core/client-state-world-cleanup.js';
import {samePointer} from '../../webpj/www/core/raw-player-core-data.js';

// 실제 State7 준비 뒤 같은 Client를 완전한 RawCampaignSession 생성자에 빌린다. 파일/로그인은 생성 단계에서 선택되면 실패한다.
function scene(t,{name='General',reconnect=false,mark=Number(reconnect),phase=6,change=()=>{},loginFactory}={}){
    let native,extension,request,owner,before,session;t.after(()=>session?.dispose()); // 같은 Client 저장소의 종료 검사보다 먼저 짧은 Session 대여를 반납한다.
    const s=editorCheckpointScene(t,'existing',({game})=>{
        native=nativeEditorClientScene(t,game);const c=native.context;c.local.state().current[0]=7;c.local.state().current[33]=mark;c.local.state().phase[0]=phase;
        request={handle:name,reconnect};prepareGeneralBattleStartPrefix(c,request,{}, {hasMission:()=>false,loading:()=>native.events.push('loading'),cleanupWorld:(reason)=>cleanupClientStateWorld(reason,c,native.devices.cleanup),cdPresent:()=>0,commandGump:()=>null,startScene:(battle)=>native.events.push(['scene',battle]),currentWorld:()=>null,ensureFortFiles:()=>native.events.push('files')});
        change(c,request);before={players:c.players.records(),core:c.coreData.current,coreBytes:c.coreData.current?.slice(),headers:c.templates.headers().slice(),phase:c.local.state().phase.slice(),next:c.local.state().next.slice()};extension=makeGeneralBattleWorldInstall(request);const configure=extension.configureOwner;extension.configureOwner=(value)=>{owner=value;configure(value);};if(loginFactory)extension.createLogin=loginFactory;
        return{adoptPreparedWorld:true,adoptInitializedPlayers:true,worldInstall:extension,localLogin:{configInt:()=>assert.fail('생성 중 로그인 설정 읽기')},missionFortImage:undefined,missionFortFileSelect:()=>assert.fail('생성 중 Fort 선택'),
            gameplayGlobals:c.gameplay,surfaceStorage:c.storage,localStateGlobals:c.local,subscriberGlobals:c.subscribers,playerRecords:c.players,coreDataGlobals:c.coreData,randomGlobals:c.random,spGlobals:c.spGlobals,processKernel:c.kernel,templateStorage:c.templates,missionOptions:c.missionOptions,kencloudGlobals:c.kencloud,connectionRegistry:c.connections,connectionActivityGlobals:c.activity};
    });
    session=s.session;return{...s,native,extension,request,owner,before};
}

test('일반 외곽 생성자는 실제 현재7/Player/Core/표면을 빌리며 Template/파일·Login/loaded를 앞당기지 않는다',(t)=>{
    const s=scene(t),o=s.owner,c=s.native.context;
    assert.equal(s.extension.state.configured,true);assert.equal(s.extension.state.bound,true);assert.equal(o.loaded,false);assert.equal(o.login,null);assert.equal(c.gameplay.borrowed(),true);assert.equal(c.storage.borrowed,true);assert.equal(o.world.storage,c.storage);assert.equal(o.players,s.before.players);assert.equal(c.players.records(),s.before.players);assert.equal(c.coreData.current,s.before.core);assert.deepEqual(c.coreData.current,s.before.coreBytes);assert.deepEqual(c.templates.headers(),s.before.headers);assert.deepEqual(c.local.state().phase,s.before.phase);assert.deepEqual(c.local.state().next,s.before.next);
    assert.deepEqual([o.core.ownerMode.fort,o.core.ownerMode.battle,o.core.ownerMode.challenge,o.core.bridgeState.mission],[false,true,false,false]);assert.deepEqual([o.objectState.mission,o.objectState.fort,o.objectState.special,o.objectState.chaffMode,o.finishState.chaffMode,o.finishState.special,o.finishState.fort],[false,false,false,false,false,false,false]);assert.equal(o.state.assetState.localOwner,c.gameplay.player.battleOwner&255);assert.ok(samePointer(o.coreDataGlobals.current,o.players.subarray(288)));assert.equal(String.fromCharCode(...o.handle.subarray(0,8)),'General\0');
    assert.equal(typeof s.extension.prepareLogin,'function');assert.equal(typeof s.extension.createLogin,'function');assert.equal(o.loaded,false);assert.equal(o.login,null);
    s.session.dispose();assert.equal(c.gameplay.borrowed(),false);assert.equal(c.storage.borrowed,false);
});

test('63BYTE 이름과 복구의 빈 이름·상위 DWORD 표식은 NUL 뒤 기존 BYTE를 보존한다',(t)=>{
    // 긴 이름, 빈 복구 이름, 비ASCII 바이트 이름을 차례로 시험한다.
    for(const input of [{name:'A'.repeat(63)},{name:'',reconnect:true,mark:0x80000000},{name:Uint8Array.of(0xc1,0xe9,0,99)}]){
        const s=scene(t,{...input,change:(c)=>c.subscribers.handle().fill(0x55)}),o=s.owner,length=typeof input.name==='string'?input.name.length:2;
        assert.equal(o.handle[length],0);if(length<63)assert.equal(o.handle[length+1],0x55);if(input.name instanceof Uint8Array)assert.deepEqual(o.handle.subarray(0,2),Uint8Array.of(0xc1,0xe9));assert.equal(o.playerState.playerKnown,1);
    } // 원문은 이름/NUL만 복사하며64BYTE 전체를 초기화하지 않는다.
});

test('잘못된 일반 모드·파일 선택·복구/이름·Core는 실제 생성 실패 뒤 준비 대여를 반납한다',(t)=>{
    // 생성이 거부돼야 하는 조건을 하나씩 만들어 예외를 확인한다.
    for(const change of [(c)=>{c.local.state().current[0]=6;},(c)=>{c.storage.ownerMode.fort=true;},(c)=>{c.storage.links.mission=true;},(c)=>{c.gameplay.world.editor=1;},(c)=>{c.gameplay.world.missionPost=true;},(_c,r)=>{r.handle='';},(_c,r)=>{r.handle='A'.repeat(64);},(_c,r)=>{r.handle='a\0b';},(_c,r)=>{r.reconnect=true;},(c)=>{c.coreData.current=c.coreData.cached();}]){
        assert.throws(()=>scene(t,{change}),/일반 (World|전투)/);
    } // 실제 RawCampaignSession 생성자의 실패 경로를 사용한다. 소유자 반납은 공통 장면의 종료 검사도 확인한다.
});

test('로그인 공장은 같은 실제 owner/외곽으로 선택되며 실패는 미션 로그인으로 대체되지 않는다',(t)=>{
    let selected;const s=scene(t,{loginFactory:(owner,effects,session)=>{selected={owner,effects,session};throw new Error('선택된 로그인 공장 중단');}});
    assert.throws(()=>s.session.prepareLocalConnectionForState(),/선택된 로그인 공장 중단/);assert.equal(selected.owner,s.owner);assert.equal(selected.session,s.session);assert.equal(selected.effects,s.owner.services.localLogin);assert.equal(s.owner.login,null);assert.equal(s.owner.loaded,true);assert.equal(s.session.hasCursorRuntimeForState(),true);
});

test('불완전한 로그인 공장의 실제 반납 장치도 검증 실패에서 한 번 호출한다',(t)=>{
    let disposed=0;const s=scene(t,{loginFactory:()=>({dispose:()=>{disposed++;}})});
    assert.throws(()=>s.session.prepareLocalConnectionForState(),/실제 로그인 수명 계약/);assert.equal(disposed,1);assert.equal(s.owner.login,null);assert.equal(s.owner.loaded,true);assert.equal(s.session.hasCursorRuntimeForState(),true);
});

// CPP 공개 생성자의 입력/생성·반납 결과와 불변 관측/재생 출처를 읽는다.
const fixture=new URL('./fixtures/general-battle-world-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(value)=>createHash('sha256').update(value).digest('hex');
const names=['일반 생성/반납','63BYTE 이름','복구 빈 이름','상위 복구 DWORD와 좁은 이름','현재6 거부','Fort 중복 모드','Meta 중복 모드','mission 링크','missionPost','editor','파일 선택 장치 누락','일반 빈 이름','64BYTE 이름','이름 내부 NUL','복구 요청/표식 불일치','일반 요청/복구 표식 불일치','캐시 Core 선택','SoundList 누락','초기화 Player 대여 누락','9BYTE 현재 Core','NULL 현재 Core','선행 Fort 이미지 중복','기존 복구 이름','다른 물리의 Core']; // CPP 입력이 선택한 실제 공개 경계다.
test('CPP24사례와 전체 공개 관측/재생 출처 해시가 보존된다',()=>{
    assert.equal(rows.length,24);assert.equal(names.length,24);assert.equal(metadata.cases,24);assert.equal(sha(data),metadata.sha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:24},(_,index)=>index));assert.ok(metadata.sources['cpppj/src/client/RawCampaignSession.cpp']);
    for(const [name,hash] of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP/라이브러리 해시는 관측 빌드의 출처다. 다른 OS의 CPP CRLF/LF를 제품 차이로 세지 않는다.
});
// 관측 행마다 일반 World 설치 비교 시험을 만든다.
for(const row of rows)test('CPP 일반 World '+row.id+': '+names[row.id],()=>{
    assert.deepEqual(replayGeneralBattleWorld(row),{created:row.created,result:row.result,error:row.error,events:row.events});
}); // 전체 State720/Player1620/동맹324/이름64/헤더180/Core장부·캐시/모드·난수·SP/풀·생성·대여와 실패/외부 효과를 마스킹 없이 비교한다.

// 실제 cleanup/prefix가 선택한 NULL을 대여하며 일반 Fort의 Player1과 구별한다.
for (const phase of [29, 33, 6]) {
    test(`준비 Core: 직전 phase${phase}의 실제 정리 결과를 로그인 전 그대로 보존한다`, t => {
        const s = scene(t, { phase }), c = s.native.context, pending = phase !== 6;
        assert.equal(s.owner.loaded, false); assert.equal(s.owner.login, null);
        assert.equal(c.coreData.current, s.before.core);
        assert.equal(c.coreData.active, 0);
        assert.deepEqual([c.gameplay.player.playerKnown, c.gameplay.player.battleOwner, c.gameplay.player.templateOwner], pending ? [0, 0, 1] : [1, 1, 1]);
        if (pending) assert.equal(c.coreData.current, null);
        else assert.ok(samePointer(c.coreData.current, c.players.records().subarray(288, 298)));
        assert.deepEqual(c.local.state().phase, s.before.phase); assert.deepEqual(c.templates.headers(), s.before.headers);
        assert.equal(c.coreData.players.buffer, c.players.records().buffer);
    });
}

// NULL 외의 포인터와 장기 상태 일부만 맞춘 조합은 정상 메타 이탈로 가장하지 못한다.
for (const phase of [29, 33]) {
    test(`준비 Core: phase${phase}의 잘못 남긴 포인터/Active/known/owner/Player를 거부한다`, t => {
        // 잘못 남은 준비 상태를 하나씩 만들어 거부되는지 확인한다.
        for (const change of [
            c => { c.coreData.current = c.players.records().subarray(288, 298); },
            c => { c.coreData.current = c.coreData.cached(); },
            c => { c.coreData.current = new Uint8Array(0); },
            c => { c.coreData.active = 1; },
            c => { c.gameplay.player.playerKnown = 1; },
            c => { c.gameplay.player.battleOwner = 1; },
            c => { c.gameplay.player.templateOwner = 0; },
            c => { c.coreData.players = c.players.records().slice(); },
        ]) assert.throws(() => scene(t, { phase, change }), /일반 World.*Core/); // 실제 전체 Session의 실패 반납도 기존 장면 종료 검사가 확인한다.
    });
}

test('준비 Core: 일반 Fort에서 NULL을 허용하지 않는다', t => {
    assert.throws(() => scene(t, { phase: 6, change: c => { c.coreData.current = null; } }), /일반 World.*Core/);
});
