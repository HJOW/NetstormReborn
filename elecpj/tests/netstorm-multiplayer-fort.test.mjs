// 실제 앱/보호 파일·일반 State6/같은 Gump 옵션과 원문 Fort 선택 입력을 창 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {editorFileIpcScene} from './editor-files-ipc-support.mjs';
import {createElectronPlatform} from '../src/platform/game-platform.js';
import {MultiplayerOptionsWindowNode} from '../src/network/client-multiplayer-options.js';
import {NetstormMultiplayerFortUi} from '../src/editor/netstorm-multiplayer-fort-ui.js';
import {HostExtensions} from '../../webpj/www/platform/host-extensions.js'; // 미등록 선택 정리의 실제 fallback 계약도 같은 등록소로 검사한다.
import {MemoryColorMapFiles} from '../../webpj/www/core/color-map-files.js';
import {InputQueue} from '../../webpj/www/core/input-queue.js';
import {RawCampaignSessionConstruction} from '../../webpj/www/core/raw-campaign-session-construction.js';
import {displayTextCodec} from '../../webpj/www/assets/display-text.js'; // 현재 이름 UI 경계의 실제 표시 codec이다.
import {READ_FORT} from '../../webpj/www/editor/fort-selection.js';
import { RawCampaignSessionInstall } from '../../webpj/www/core/raw-campaign-session-install.js';
import { RawFortPriestPreparation } from '../../webpj/www/core/raw-fort-priest-preparation.js';
// 현재 고정 사용자 저장 파일은 실제 main 장치만 빌린다.
const {SavedStateFile}=createRequire(import.meta.url)('../main/saved-state-file.js');
// 실제 파일/목록 backend와 같은 앱을 조립하며 선택하지 않은 OS/네트워크 장치는 거부한다.
function scene(t) {
    const io=editorFileIpcScene(t),savedState=new SavedStateFile(io.metadataRoot),requests=[],results=[],unused=()=>{throw new Error('이 일반 Fort 검사에서 선택하지 않은 OS/네트워크');},host={...io.host,screenMode:undefined,savedState,editorCatalog:{list:(input)=>{requests.push({...input});const value=io.device.list(input);results.push(value);return value;},needsImport:()=>io.device.needsImport(),startImport:(input)=>io.device.startImport(input),stepImport:()=>io.device.stepImport(),cancelImport:()=>io.device.cancelImport()},storage:{getItem:unused,setItem:unused,removeItem:unused},resetAll:unused,quit:unused,display:{read:()=>({width:1280,height:720}),apply:unused},lan:{open:unused},rootServers:{load:unused,save:unused},packetRecord:{open:unused,write:unused,close:unused}},platform={...createElectronPlatform(host),createColorMapFiles:()=>new MemoryColorMapFiles()},native=netstormEditorClientScene(t,{platform}),app=native.app,buttons=[];
    t.after(()=>savedState.dispose());Object.assign(app._layout,{left:0,top:0,cssWidth:1280,cssHeight:720});app._root.clientWidth=1280;app._root.ownerDocument.createElement=()=>({style:{},setAttribute:()=>{},addEventListener:()=>{},removeEventListener:()=>{},getBoundingClientRect:()=>({width:70}),remove:()=>{}});app._root.appendChild=(button)=>buttons.push(button);
    // DOM 구독/rAF 스케줄링만 제공하며 실제 게임 시계·큐·World는 앱 본문이 진행한다.
    const listeners=new Map(),view={crypto:globalThis.crypto,location:{origin:'netstorm-app://game'},addEventListener:(name,listener)=>{if(!listeners.has(name))listeners.set(name,new Set());listeners.get(name).add(listener);},removeEventListener:(name,listener)=>listeners.get(name)?.delete(listener),requestAnimationFrame:(callback)=>setImmediate(()=>callback(performance.now()))};app._root.ownerDocument.defaultView=view;
    app._gameData.set('startupStateCheck',0);app._gameData.set('registeredSubId',12345);app._gameData.set('newFort','Default');app._gameData.set('handle','StateSix');app._clientLocal.state().phase[0]=3;const network=app.platform.extensions.invoke('client.ready',()=>assert.fail('실제 Client 준비 미연결'),app);
    return{...io,...native,host,network,requests,results,listeners,poll:()=>app.platform.extensions.invoke('state.poll',()=>assert.fail('실제 State Poll 미연결'),app),finish:()=>app.platform.extensions.invoke('client.dispose',()=>{},app)};
}

// 기본 Unnamed가 예약한 실제 이름 요청을 DOM 키 경계와 같은 문자 큐로 확정한다.
function acceptPlayerName(app,name){
    app._runCampaignInputFrame();assert.ok(app._campaignInputDialogOpen());replaceInput(app,name);assert.equal(Buffer.from(app._clientSubscriber.handle()).toString('latin1').split('\0')[0],name);
}
// 같은 실제 HTML 입력의 전체 선택 범위를 현재 키/문자 큐로 교체한다.
function replaceInput(app,name){
    const key=(value,code,shiftKey=false)=>app._onKeyDown({key:value,code,shiftKey,repeat:false,preventDefault:()=>{}}); // 실제 앱의 가상키/문자 분배만 사용한다.
    key('Home','Home');key('End','End',true);for(const letter of name)key(letter,'Key'+letter.toUpperCase()); // 원문 선택 범위를 덮어쓰며40칸 고리 상한 안에서 입력한다.
    key('Enter','Enter');app._runCampaignInputFrame();assert.equal(app._campaignInputDialogOpen(),0);
}

// 새 일반 Fort는 실제 공유 사제 목록을 조회해 최초 사제를 중복 생성하지 않는다.
test('새 일반 Fort는 섬 생성의 사제를 다시 찾아 한 명만 유지한다', async t => {
    const s = scene(t), app = s.app, trace = [];
    // 같은 Session 풀의 살아 있는 사제만 좌표와 소유자로 읽는다.
    const priests = () => {
        const pool = app._clientGameplay.requireSession().core().pool, bytes = pool.bytes(), result = [];
        // 보유 슬롯의 TYPE·상태를 확인하며 할당되지 않은 칸은 제외한다.
        for (let sid = 5; sid < pool.capacity; sid++) {
            const raw = bytes.subarray(sid * 50, sid * 50 + 50); if ((raw[11] & 1) || raw[10] !== 158) continue;
            const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); result.push({ sid, owner: raw[34], flags: raw[11], mark: raw[12], x: view.getFloat32(14, true), y: view.getFloat32(18, true) });
        }
        return result;
    };
    const prepare = RawCampaignSessionInstall.prototype.preparePriests, alternate = RawCampaignSessionInstall.prototype.populateAlternate, initial = RawCampaignSessionInstall.prototype.populateInitial, collect = RawFortPriestPreparation.prototype.collect;
    RawCampaignSessionInstall.prototype.preparePriests = function (...args) { trace.push({ step: 'prepare-before', priests: priests() }); const result = prepare.apply(this, args); trace.push({ step: 'prepare-after', priests: priests() }); return result; };
    RawCampaignSessionInstall.prototype.populateAlternate = function (...args) { trace.push({ step: 'alternate-before', priests: priests() }); const result = alternate.apply(this, args); trace.push({ step: 'alternate-after', priests: priests() }); return result; };
    RawCampaignSessionInstall.prototype.populateInitial = function (...args) { trace.push({ step: 'initial-before', region: args[0], priests: priests() }); const result = initial.apply(this, args); trace.push({ step: 'initial-after', region: args[0], priests: priests() }); return result; };
    RawFortPriestPreparation.prototype.collect = function (region, entries) { const count = collect.call(this, region, entries); trace.push({ step: 'collect', region, entries: entries.slice(0, count) }); return count; };
    try {
        app.platform.extensions.invoke('multiplayer.requestFort', () => assert.fail('실제 일반 Fort 요청 미연결'), app, 'FreshMP'); s.poll();
        const alternateResult = trace.find(entry => entry.step === 'alternate-after'), collected = trace.find(entry => entry.step === 'collect');
        assert.equal(alternateResult.priests.length, 1); assert.deepEqual(collected.entries, [alternateResult.priests[0].sid]);
        assert.equal(trace.some(entry => entry.step === 'initial-before'), false);
        const after = priests(); assert.equal(after.length, 1); assert.equal(after[0].sid, alternateResult.priests[0].sid); assert.equal(after[0].owner, 1);
    } finally {
        RawCampaignSessionInstall.prototype.preparePriests = prepare; RawCampaignSessionInstall.prototype.populateAlternate = alternate; RawCampaignSessionInstall.prototype.populateInitial = initial; RawFortPriestPreparation.prototype.collect = collect;
        await s.finish();
    }
});

test('실제 State6은 다음 Poll에서 같은 일반 Fort를 설치하고 공통 확정/loaded 뒤 원래 옵션 창을 유지한다',async(t)=>{
    const s=scene(t),app=s.app,local=app._clientLocal,state=local.state(),players=app._clientPlayers,registry=app._clientConnections,bind=RawCampaignSessionConstruction.prototype.bindGameplayPlacement,mayPlace=RawCampaignSessionConstruction.prototype.mayPlace;let bindings=0,placements=0;RawCampaignSessionConstruction.prototype.bindGameplayPlacement=function(){bindings++;assert.equal(app._campaignWorld.session().loaded,false);return bind.call(this);};RawCampaignSessionConstruction.prototype.mayPlace=function(query){placements++;return mayPlace.call(this,query);};
    try {
        app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('실제 일반 Fort 요청 미연결'),app,'FreshMP');assert.equal(app._campaignWorld,null);assert.equal(state.next[0],6);assert.equal(app._clientFort.pending(),'FreshMP');assert.equal(s.poll(),true);assert.ok(app._campaignWorld);assert.equal(app._campaignWorld.session().loaded,true);assert.equal(app._clientGameplay.world.editor,0);assert.equal(state.phase[0],6);assert.equal(state.current[0],0);assert.equal(state.next[0],0);assert.equal(app._clientPlayers,players);assert.equal(app._clientConnections,registry);
        const root=app._clientGump,windows=[...root.createState().entries].filter((token)=>token&&root.node(token) instanceof MultiplayerOptionsWindowNode);assert.equal(windows.length,1);const window=root.node(windows[0]);assert.equal(window.vtable,0x515c88);assert.ok(root.node(window.arrows[0]).serial);assert.equal(app._gameData.get('lastMultiplayerFort'),app._clientFort.current());assert.equal(s.poll(),false);assert.equal(app._campaignWorld.session().loaded,true);assert.equal(bindings,1);assert.ok(placements>0);
    }finally{RawCampaignSessionConstruction.prototype.bindGameplayPlacement=bind;RawCampaignSessionConstruction.prototype.mayPlace=mayPlace;await s.finish();}
});

test('일반 Fort ReadFort는 같은40칸 큐에서만 pending/next6을 예약하고 World 없는 frame도 순서대로 소비한다',()=>{
    const calls=[],local={},queue=new InputQueue(),app={_clientLocal:local,_clientInputQueue:queue,_campaignWorld:null},owner=new NetstormMultiplayerFortUi(app,(name)=>calls.push(name));owner.queueRead('Alpha');owner.queueRead('Beta');assert.deepEqual(calls,[]);assert.equal(queue.peek().code,READ_FORT);assert.equal(owner.frame(),true);assert.deepEqual(calls,['Alpha','Beta']);assert.equal(owner.frame(),false);owner.dispose();assert.throws(()=>owner.queueRead('After'),/반납/u);
});

// 실제 옵션 serial→Fort 목록0→같은 ReadFort 입력→다음 State6의 기존 파일 재설치를 검사한다.
test('실제 옵션 Fort 선택은 원문0 목록과 같은 큐를 거쳐 다음 프레임에 기존 일반 Fort를 다시 설치한다',async(t)=>{
    const s=scene(t),app=s.app,state=app._clientLocal.state();
    try{
        app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('일반 요청 미연결'),app,'FirstMP');s.poll();acceptPlayerName(app,'StateSix');const first=app._campaignWorld,current=app._clientFort.current(),path=app._gameData.pathSpec('fortSpec',current),image=s.files.work.read(path);assert.ok(image);s.files.work.prepare('d/SecondMP.fort',image);const root=app._clientGump,token=[...root.createState().entries].find((value)=>value&&root.node(value) instanceof MultiplayerOptionsWindowNode),node=root.node(token);root.handle(token,0x0200002c,root.node(node.arrows[0]).serial,0);const opened=app.platform.extensions.invoke('multiplayer.openFortList',()=>assert.fail('Fort 목록 미연결'),app);if(opened?.then)await opened;
        assert.equal(app._campaignWorld,first);assert.equal(app._clientFort.selectionMode().value,0);assert.equal(s.requests.at(-1).listMode,0);assert.ok(s.results.at(-1).rows.some((row)=>row.name==='SecondMP'&&row.enabled));assert.equal(s.results.at(-1).rows.some((row)=>row.name==='TEST01'),false);const pending=app._clientFort.pending();app._runScriptCommand({name:'ReadFort',argument:'SecondMP'});assert.equal(state.next[0],0);assert.equal(app._clientFort.pending(),pending);assert.equal(app._campaignWorld,first);app._runCampaignInputFrame();assert.equal(state.next[0],6);assert.equal(app._clientFort.pending(),'SecondMP');assert.equal(app._campaignWorld,first);s.poll();assert.notEqual(app._campaignWorld,first);assert.equal(app._clientFort.current(),'SecondMP');assert.equal(app._campaignWorld.session().loaded,true);assert.equal(app._clientGameplay.world.editor,0);assert.equal(state.phase[0],6);assert.equal(state.next[0],0);assert.deepEqual(s.files.source.tryRead('d/TEST01.fort'),new Uint8Array(s.original));
    }finally{await s.finish();}
});

// 실제 현재 옵션 serial의 주소 선택·확정·취소와 선택된 설정 실패의 부분 효과를 검사한다.
test('실제 이름/서버 모달은 현재 Subscriber 파일과 로컬 설정을 갱신하고 취소·실패 재시도를 보존한다',async(t)=>{
    const s=scene(t),app=s.app,state=app._clientLocal.state();
    try{
        app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('일반 요청 미연결'),app,'InputsMP');s.poll();const world=app._campaignWorld,root=app._clientGump,token=[...root.createState().entries].find((value)=>value&&root.node(value) instanceof MultiplayerOptionsWindowNode),node=root.node(token);acceptPlayerName(app,'ActualPlayer');
        assert.equal(app._gameData.get('fort.mySubHandle'),'ActualPlayer');assert.ok(Buffer.from(s.files.work.read(app._gameData.pathSpec('fortSpec',app._clientFort.current()))).includes(Buffer.from('ActualPlayer')));
        root.handle(token,0x0200002c,root.node(node.arrows[2]).serial,0);assert.ok(app._campaignInputDialogOpen());const modal=root.node(app._campaignInputDialogOpen()),entry=root.node(modal.entry);assert.equal(modal.vtable,0x517d00);assert.equal(entry.maxLength,41);assert.equal(entry.multiline,0);replaceInput(app,'192.168.0.12:2727');assert.equal(app._gameData.get('lanServerAddress'),'192.168.0.12:2727');assert.equal(app._campaignWorld,world);assert.equal(state.next[0],0);
        root.handle(token,0x0200002c,root.node(node.arrows[2]).serial,0);const cancelToken=app._campaignInputDialogOpen(),cancel=root.node(cancelToken);root.handle(cancelToken,0x0200002c,root.node(cancel.cancel).serial,0);app._runCampaignInputFrame();assert.equal(app._campaignInputDialogOpen(),0);assert.equal(app._gameData.get('lanServerAddress'),'192.168.0.12:2727');
        root.handle(token,0x0200002c,root.node(node.arrows[2]).serial,0);const retryToken=app._campaignInputDialogOpen(),set=app._gameData.set;app._gameData.set=function(key,value){if(key==='lanServerAddress')throw new Error('주소 설정 실패');return set.call(this,key,value);};
        try{assert.throws(()=>replaceInput(app,'RetryAddress'),/주소 설정 실패/u);assert.equal(app._campaignInputDialogOpen(),retryToken);assert.equal(app._gameData.get('lanServerAddress'),'192.168.0.12:2727');}finally{app._gameData.set=set;}
        app._onKeyDown({key:'Enter',code:'Enter',repeat:false,preventDefault:()=>{}});app._runCampaignInputFrame();assert.equal(app._campaignInputDialogOpen(),0);assert.equal(app._gameData.get('lanServerAddress'),'RetryAddress');assert.equal(app._campaignWorld,world);assert.equal(world.session().loaded,true);assert.equal(state.next[0],0);
    }finally{await s.finish();}
});

// 일반 Fort 목록의 신규 이름 흐름도 편집 모드2로 바뀌지 않고 같은 next6을 예약한다.
test('일반 목록의 NewFort는 실제 이름 모달 확인 뒤 일반 Fort State6을 예약한다',async(t)=>{
    const s=scene(t),app=s.app;
    try{
        app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('일반 요청 미연결'),app,'BeforeNew');s.poll();acceptPlayerName(app,'NewOwner');const opened=app.platform.extensions.invoke('multiplayer.openFortList',()=>assert.fail('일반 목록 미연결'),app);if(opened?.then)await opened;
        app._openTell('LOADLOADFORT');app._runCampaignInputFrame();assert.ok(app._campaignInputDialogOpen());replaceInput(app,'NewGeneral');assert.equal(app._clientFort.selectionMode().value,0);assert.equal(app._clientLocal.state().next[0],6);assert.equal(app._clientFort.pending(),'NewGeneral');s.poll();assert.equal(app._clientGameplay.world.editor,0);assert.equal(app._clientFort.current(),'NewGeneral');assert.equal(app._campaignWorld.session().loaded,true);
    }finally{await s.finish();}
});

// 최종 Client 반납은 현재 일반 Fort 입력의 비소유 World/Root 참조를 먼저 정리한다.
test('현재 일반 Fort 이름 모달을 연 채 종료해도 같은 World보다 먼저 UI를 반납한다',async(t)=>{
    const s=scene(t),app=s.app;app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('일반 요청 미연결'),app,'DisposeInput');s.poll();app._runCampaignInputFrame();assert.ok(app._campaignInputDialogOpen());assert.equal(app._campaignWorld.session().loaded,true);await s.finish();assert.equal(app._campaignWorld,null);assert.equal(app._campaignInputDialogOpen(),0);await s.finish();
});

// 실제 표시 codec의 확장BYTE 이름은 UI 경계에서 Unicode로 풀며 현재64BYTE 원본을 변경하지 않는다.
test('현재 옵션 이름 getter는 번역된 Unnamed와 같은 표시 문자열을 반환한다',()=>{
    const handle=new Uint8Array(64);handle.set(displayTextCodec.encode('무명'));const before=handle.slice();let context;
    const factory={show:(input)=>{context=input;return 42;}},extensions=new HostExtensions({'network.client':()=>({multiplayerWindow:()=>factory})}),app={_clientLocal:{},_campaignWorld:{},_clientGameplay:{world:{editor:0},player:{special:0}},_clientSubscriber:{handle:()=>handle},_clientFort:{current:()=> 'Current'},_gameData:{get:()=>'',set:()=>{}},_resources:{translate:(text)=>text==='Unnamed'?'무명':text},platform:{extensions}}; // UI 공장 경계만 관측하며 World/State 설치의 증빙으로 사용하지 않는다.
    const owner=new NetstormMultiplayerFortUi(app,()=>assert.fail('이름 표시에서 요청 금지'));try{assert.equal(owner.showOptions(),42);assert.equal(context.playerName(),context.translate('Unnamed'));assert.deepEqual(handle,before);}finally{owner.dispose();}assert.deepEqual(extensions.names(),['network.client']);
});

// 옵션 창의 최상위 Cancel은 창만 지우지 않고 LeaveBattle(2)→State3로 World를 반납해 메인 메뉴를 복원한다(EL-9-66).
test('일반 Fort 옵션 Cancel은 다음 입력/Poll에서 메인 메뉴로 돌아가며 프로필·설정을 보존한다',async(t)=>{
    const s=scene(t),app=s.app,local=app._clientLocal,state=local.state();
    try {
        app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('실제 일반 Fort 요청 미연결'),app,'FreshMP');assert.equal(s.poll(),true);assert.equal(state.phase[0],6);
        acceptPlayerName(app,'CancelMe'); // 기본 이름의 모달을 실제 입력으로 먼저 확정한다.
        const root=app._clientGump,token=[...root.createState().entries].find((id)=>id&&root.node(id) instanceof MultiplayerOptionsWindowNode),window=root.node(token),fort=app._gameData.get('lastMultiplayerFort'),name=Buffer.from(app._clientSubscriber.handle()).toString('latin1');
        root.handle(token,0x0200002c,root.node(window.cancel).serial,0);assert.ok(app._campaignWorld,'선택 callback 안에서 World를 파괴하지 않는다');
        app._runCampaignInputFrame();assert.equal(state.next[0],3);assert.ok(app._campaignWorld);
        assert.equal(s.poll(),true);assert.equal(app._campaignWorld,null);assert.equal(state.phase[0],3);
        // State3는 원문처럼 UI 마무리 State4를 이어 예약하므로 다음 Poll까지 소비한다.
        if(state.next[0]===4)assert.equal(s.poll(),true);assert.equal(state.next[0],0);assert.equal(app._campaignDisplayActive(),false);
        assert.equal(app._gameData.get('lastMultiplayerFort'),fort);assert.equal(Buffer.from(app._clientSubscriber.handle()).toString('latin1'),name);
    } finally { await s.finish(); }
});
