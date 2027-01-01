// 일반 State7의 실제 Client 저장소/전체 정리/내부 전송과 앱 Fort 반납을 검사한다. 게임 창은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {parseFort} from '../../webpj/www/assets/fort.js'; // 보호 writer가 실제 남긴 Fort 이미지도 같은 파서로 확인한다.
import {createFortTypes} from '../../webpj/www/assets/type-flags.js'; // 같은 실제 판본 TYPE 해시 변환표를 사용한다.
import {prepareGeneralBattleStartPrefix} from '../src/network/general-battle-start-prefix.js';
import {EditorLocalTransport} from '../../webpj/www/editor/editor-local-transport.js';
import {cleanupClientStateWorld} from '../../webpj/www/core/client-state-world-cleanup.js';
import {nativeEditorClientScene} from './editor-native-client-support.mjs';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';

// 실제 내부9를 열고 같은 현재7·장기 전역과 명시 외부 효과를 준비한다. 새 Session/성공값은 만들지 않는다.
function scene(t){
    const s=nativeEditorClientScene(t),c=s.context,state=c.local.state(),events=[];
    const transport=new EditorLocalTransport(c.players.records(),c.gameplay.server(),c.editor.hooks(),c.connections);c.editor.transport=transport;transport.open(6799);t.after(()=>{transport.closeOwnedConnections();transport.dispose();});
    state.current.fill(0x12345678);state.current[0]=7;state.current[32]=c.local.zonePackets().adopt(Uint8Array.of(1,2,3));state.current[33]=0;
    c.local.zonePending().value=0;c.local.gameTicks().value=0xfedcba98;c.local.sourceType().value=0x87654321;c.html.text.background.fill(0x55);
    c.gameplay.camera().denominator().defaultValue=23;c.gameplay.camera().denominator().current=37;c.kencloud.worldRedraw().value=19;
    const devices={hasMission:()=>false,loading:()=>events.push('loading'),cleanupWorld:(reason,meta)=>{events.push(['cleanup',reason,meta]);cleanupClientStateWorld(reason,c,s.devices.cleanup);},cdPresent:()=>{events.push('cd');return 0;},commandGump:()=>{events.push('command');return s.command.current;},bubbleGump:(...args)=>{events.push(['bubble',...args]);},startScene:(battle)=>events.push(['scene',battle]),currentWorld:()=>null,ensureFortFiles:()=>events.push('files')}; // UI/파일 선택은 명시 외부 효과이며 전체 상태 정리는 실제 몸체다.
    return{...s,c,state,events,transport,devices,request:{nativeState:false,storedZone:false,zoneToken:0,handle:'Before'}};
}

test('일반 앞단은 실제 전체 정리 뒤 남은 내부9를 반납하며 phase/next·소유 Zone을 확정하지 않는다',(t)=>{
    const s=scene(t),c=s.c,phase=c.local.state().phase.slice(),next=c.local.state().next.slice(),token=c.local.state().current[32],players=c.players.records();
    const saved=prepareGeneralBattleStartPrefix(c,s.request,{},s.devices);
    assert.deepEqual(saved,{zonePending:0,gameTicks:0,sourceType:0});assert.equal(s.request.starting,saved);assert.equal(c.html.text.background[0],0);assert.equal(c.html.text.background[1],0x55);assert.equal(c.gameplay.camera().denominator().current,23);assert.equal(c.kencloud.worldRedraw().value,1);
    assert.notEqual(c.players.records(),players);assert.equal(c.gameplay.borrowed(),false);assert.equal(c.storage.borrowed,false);assert.equal(c.storage.ownerMode.battle,true);assert.equal(c.storage.links.battle,true);assert.equal(c.editor.transport,null);assert.equal(s.transport.clientAlive,false);assert.equal(s.transport.listenerAlive,false);assert.equal(c.connections.cleanup().transceivers[9],0);
    assert.deepEqual(c.local.state().phase,phase);assert.deepEqual(c.local.state().next,next);assert.equal(c.local.state().current[0],7);assert.equal(c.local.state().current[32],token);assert.deepEqual(c.local.zonePackets().acquire(token),Uint8Array.of(1,2,3));assert.equal(s.request.consumed,undefined);
    assert.deepEqual(s.events,['loading',['cleanup',1,null],'cd','command',['scene',true],'files']);
});

test('실제 인계할 같은 내부 장치는 정리 뒤 재소유하지 않고 caller의 Source 수명에 남긴다',(t)=>{
    const s=scene(t),source={network:{editor:s.transport},meta:null},transport=s.transport,cleanup=s.devices.cleanupWorld;
    s.devices.cleanupWorld=(...args)=>{cleanup(...args);source.network.editor=null;}; // 정리 중 외부 그릇이 바뀌어도 앞서 지역 사본으로 보유한 실제 장치는 유지한다.
    prepareGeneralBattleStartPrefix(s.c,s.request,source,s.devices);assert.equal(s.c.editor.transport,null);assert.equal(source.network.editor,null);assert.equal(transport.clientAlive,true);assert.equal(s.c.connections.cleanup().transceivers[9]!==0,true);
});

test('캡처와 복원의 현재 +84 네 조합은 같은 장기 DWORD를 조건별로 읽는다',(t)=>{
    // 하위 두 비트의 네 조합을 모두 시험한다.
    for(let flags=0;flags<4;flags++){
        const s=scene(t),c=s.c,cleanup=s.devices.cleanupWorld;s.state.current[33]=flags&1;c.local.zonePending().value=3;
        s.devices.cleanupWorld=(...args)=>{cleanup(...args);s.state.current[33]=(flags>>>1)&1;c.local.gameTicks().value=41;c.local.sourceType().value=43;};
        const saved=prepareGeneralBattleStartPrefix(c,s.request,{},s.devices);
        assert.deepEqual(saved,{zonePending:3,gameTicks:flags&1?0xfedcba98:0,sourceType:flags&1?0x87654321:0});assert.equal(c.local.gameTicks().value,flags&2?saved.gameTicks:41);assert.equal(c.local.sourceType().value,flags&2?saved.sourceType:43);assert.equal(c.local.zonePending().value,0);
    } // 원문 복원 시점의 현재 표식을 최초 조건과 독립 입력으로 바꾼다.
});

test('Native 값 경계는 캡처 Zone/현재 token과 정리 뒤 현재 이름만 선택한다',(t)=>{
    // Zone 대기 값이 0과 5인 두 경우를 확인한다.
    for(const pending of [0,5]){
        const s=scene(t),cleanup=s.devices.cleanupWorld,meta={actual:'명시 외부 source'},token=s.state.current[32];s.request.nativeState=true;s.c.local.zonePending().value=pending;s.command.current=73;
        s.devices.hasMission=()=>assert.fail('Native 앞단은 미션 여부를 읽지 않음');s.devices.cleanupWorld=(reason,source)=>{assert.equal(source,meta);cleanup(reason,source);s.state.current[32]=0xdeadbeef;s.c.subscribers.handle().set(Uint8Array.of(0xc1,0xe9,0));};
        prepareGeneralBattleStartPrefix(s.c,s.request,{meta},s.devices);assert.equal(s.request.storedZone,pending!==0);assert.notEqual(s.request.zoneToken,0xdeadbeef);assert.equal(s.request.zoneToken,pending?token:0);assert.equal(s.request.handle,'\xc1\xe9');assert.ok(s.events.some((entry)=>Array.isArray(entry)&&entry[0]==='bubble'&&entry[2]===0x02000088));
    } // 이는 값/효과 경계 검사다. 실제 Meta 수신 중 정리/Source 인계는 다루지 않는다.
});

test('현재7/중복 캡처/미션 관문 실패는 분모·배경·Player를 변경하지 않는다',(t)=>{
    for(const mode of ['state','duplicate','mission']){const s=scene(t),players=s.c.players.records();if(mode==='state')s.state.current[0]=6;if(mode==='duplicate')s.request.starting={};if(mode==='mission')s.devices.hasMission=()=>true;assert.throws(()=>prepareGeneralBattleStartPrefix(s.c,s.request,{},s.devices),/현재 요청/);assert.deepEqual(s.events,[]);assert.equal(s.c.players.records(),players);assert.equal(s.c.html.text.background[0],0x55);assert.equal(s.c.gameplay.camera().denominator().current,37);} // 각 입력은 독립 Client의 같은 물리를 보존해야 한다.
});

test('정리·CD·명령·음악·World·파일·이름 실패는 각 위치까지의 원문 부분 효과를 유지한다',(t)=>{
    // 하위 단계를 하나씩 실패시켜 부분 효과를 확인한다.
    for(const selected of ['cleanupWorld','cdPresent','commandGump','startScene','currentWorld','ensureFortFiles','handle']){
        const s=scene(t);if(selected==='handle'){s.request.nativeState=true;s.c.subscribers.handle().fill(65);}else if(selected==='currentWorld')s.devices.currentWorld=()=>({actual:'잔류 World'});else s.devices[selected]=()=>{throw new Error('선택 실패:'+selected);};
        assert.throws(()=>prepareGeneralBattleStartPrefix(s.c,s.request,{},s.devices),selected==='handle'?/NUL/:selected==='currentWorld'?/대여 잔류/:/선택 실패/);assert.ok(s.request.starting);assert.equal(s.c.html.text.background[0],0);assert.equal(s.c.gameplay.camera().denominator().current,23);
        assert.equal(s.c.storage.ownerMode.battle,['startScene','currentWorld','ensureFortFiles','handle'].includes(selected));assert.equal(s.c.editor.transport===null,['ensureFortFiles','handle'].includes(selected));
    } // 성공한 앞단을 되돌리거나 다음 하위/소유 반납을 미리 실행하지 않는다.
});

test('실제 앱의 Connect0/일반 Fort는 같은 Native snapshot 뒤 World/HUD/내부9를 State7 앞단에서 반납한다',async(t)=>{
    const s=multiplayerFortScene(t),app=s.app;app._gameData.set('lastMultiplayerFort','BattlePrefixFort');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('일반 입력 필요'),app);s.poll();acceptPlayerName(app,'Prefix');
    const previous=app._campaignWorld,local=app._clientLocal,phase=local.state().phase.slice(),players=app._clientPlayers.records(),node=app._clientConnections.node(app._clientConnections.cleanup().transceivers[9]),source=app._clientConnections.packetSources().resolve(node),request={nativeState:false,handle:'Prefix',storedZone:false,zoneToken:0};
    const savedCalls=[],save=s.network.saveFortSnapshot.bind(s.network),file=s.files.resolve(app._gameData.pathSpec('fortSpec',app._clientFort.current())),slot=app._clientGameplay.player.templateOwner;s.network.saveFortSnapshot=(owner,battle)=>{savedCalls.push([owner,battle]);assert.equal(app._campaignWorld,previous);return save(owner,battle);}; // 같은 실제 Native writer를 감싸 호출 시점만 관측한다.
    assert.ok(previous.session().loaded);assert.ok(source.network.editor.clientAlive);local.state().current[0]=7;local.state().current[33]=1;local.gameTicks().value=0xfedcba98;local.sourceType().value=0x87654321;
    const saved=app.platform.extensions.invoke('battle.prepareLanPrefix',()=>assert.fail('실제 앞단 필요'),app,request,{});
    assert.deepEqual(saved,{zonePending:0,gameTicks:0xfedcba98,sourceType:0x87654321});assert.equal(app._campaignWorld,null);assert.equal(app._clientGameplay.borrowed(),false);assert.equal(app._surfaceStorage.borrowed,false);assert.notEqual(app._clientPlayers.records(),players);assert.equal(app._clientConnections.cleanup().transceivers[9],0);assert.equal(source.network.editor.clientAlive,false);assert.equal(source.network.editor.listenerAlive,false);assert.equal(app._surfaceStorage.ownerMode.battle,true);assert.equal(app._surfaceStorage.links.battle,true);assert.equal(local.cdPresent().value,0);assert.deepEqual(local.state().phase,phase);assert.equal(request.consumed,undefined);assert.deepEqual(savedCalls,[[slot,false]]);assert.ok(parseFort(fs.readFileSync(file),createFortTypes(app._gameAssets.typeTable)).sections.length>0);
    await s.finish();
});
