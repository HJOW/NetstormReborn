// 일반 Connect의 실제 script/입력 큐·NoWorld/World 경계와 같은 다음 State6을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {NetstormMultiplayerFortUi,MULTIPLAYER_CONNECT} from '../src/editor/netstorm-multiplayer-fort-ui.js';
import {InputQueue,InputCode} from '../../webpj/www/core/input-queue.js';
import {ScriptStringRing} from '../../webpj/www/ui/script-command.js';
import {MainMenuScreen} from '../../webpj/www/ui/main-menu.js'; // 실제 원문 버튼 배치/누름의 같은 공유 부모다.
import {Netstorm} from '../../webpj/www/netstorm.js'; // 웹 기본 기능 선언을 함께 대조한다.

// 실제 앱의 호스트 입력 위치만 선택하며 파일/World 설치를 앞당기지 않는다.
const frame=(app)=>app.platform.extensions.invoke('input.frame',()=>assert.fail('같은 입력 프레임 미연결'),app);

test('제품 Multiplayer 돌 버튼은 같은 Connect0 큐/State6으로 들어가고 웹 기본은 버튼과 진입 제공자를 요구하지 않는다',async(t)=>{
    const s=multiplayerFortScene(t),app=s.app;
    try{
        assert.equal(app._canMultiplayer(),true);app._mainMenu=new MainMenuScreen({resources:app._resources,canMultiplayer:app._canMultiplayer(),onCommand:(command,label,point)=>app._onMenuCommand(command,label,point)});app._mainMenu.resize(1280,720);
        const point=app._mainMenu.controlPoint('Multiplayer');assert.ok(point);app._gameData.set('lastMultiplayerFort','ActualButton');app._mainMenu.pointerDown(point.x,point.y);app._mainMenu.pointerUp(point.x,point.y);assert.deepEqual(app._clientInputQueue.peek(),{code:MULTIPLAYER_CONNECT,x:0,y:0});assert.equal(app._campaignWorld,null);frame(app);assert.equal(app._clientLocal.state().next[0],6);s.poll();assert.equal(app._clientFort.current(),'ActualButton');assert.equal(app._campaignWorld.session().loaded,true);
        const web=new Netstorm();assert.equal(web._canMultiplayer(),false);const menu=new MainMenuScreen({resources:app._resources});menu.resize(1280,720);assert.equal(menu.controlPoint('Multiplayer'),null);
        const declared=new Netstorm({platform:{capabilities:{hasLan:true}}});assert.equal(declared._canMultiplayer(),false);const provider=new Netstorm({platform:{extensions:{'multiplayer.connect':()=>assert.fail('기능 선언 없는 웹 진입')}}});assert.equal(provider._canMultiplayer(),false);
    }finally{await s.finish();}
});

test('메뉴 Connect0은 마지막 Fort를 같은 큐에서 pending/next6에 예약하고 다음 Poll에서만 일반 Fort를 설치한다',async(t)=>{
    const s=multiplayerFortScene(t),app=s.app,state=app._clientLocal.state(),players=app._clientPlayers,connections=app._clientConnections;app._gameData.set('lastMultiplayerFort','MenuConnect');
    try{app.platform.extensions.invoke('multiplayer.connect',()=>assert.fail('실제 Connect 예약 미연결'),app);assert.deepEqual(app._clientInputQueue.peek(),{code:MULTIPLAYER_CONNECT,x:0,y:0});assert.equal(state.next[0],0);assert.equal(app._campaignWorld,null);assert.equal(frame(app),true);assert.equal(app._clientFort.pending(),'MenuConnect');assert.equal(app._clientFort.selectionMode().value,0);assert.equal(state.next[0],6);assert.equal(app._campaignWorld,null);s.poll();assert.equal(app._clientFort.current(),'MenuConnect');assert.equal(state.phase[0],6);assert.equal(state.next[0],0);assert.equal(app._clientGameplay.world.editor,0);assert.equal(app._campaignWorld.session().loaded,true);assert.equal(app._clientPlayers,players);assert.equal(app._clientConnections,connections);}finally{await s.finish();}
});

test('일반 Fort의 script Connect0도 Guide/Gump 뒤 입력에서만 다음6을 예약한다',async(t)=>{
    const s=multiplayerFortScene(t),app=s.app,state=app._clientLocal.state();
    try{app._gameData.set('lastMultiplayerFort','BeforeConnect');app._runScriptCommand({name:'Connect',argument:'0'});assert.equal(frame(app),true);s.poll();acceptPlayerName(app,'ConnectOwner');const before=app._campaignWorld;app._gameData.set('lastMultiplayerFort','AfterConnect');assert.equal(app._runScriptCommand({name:'cOnNeCt',argument:'0'}),true);assert.equal(state.next[0],0);app._runCampaignInputFrame();assert.equal(state.next[0],6);assert.equal(app._campaignWorld,before);assert.equal(app._clientFort.pending(),'AfterConnect');s.poll();assert.notEqual(app._campaignWorld,before);assert.equal(app._clientFort.current(),'AfterConnect');assert.equal(app._campaignWorld.session().loaded,true);}finally{await s.finish();}
});

test('Connect 경로 조회 실패는 먼저 쓴 모드0과 이전 pending/next를 보존하고 실제 재예약으로 재시도한다',async(t)=>{
    const s=multiplayerFortScene(t),app=s.app,state=app._clientLocal.state(),pathSpec=app._gameData.pathSpec,pending=app._clientFort.pending();
    try{app._clientFort.selectionMode().value=2;app._gameData.pathSpec=function(key,...args){if(key==='lastMultiplayerFort')throw new Error('현재 경로 조회 실패');return pathSpec.call(this,key,...args);};app._runScriptCommand({name:'Connect',argument:'0'});assert.throws(()=>frame(app),/현재 경로 조회 실패/u);assert.equal(app._clientFort.selectionMode().value,0);assert.equal(app._clientFort.pending(),pending);assert.equal(state.next[0],0);assert.equal(app._campaignWorld,null);app._gameData.pathSpec=pathSpec;app._gameData.set('lastMultiplayerFort','RetriedConnect');app._runScriptCommand({name:'Connect',argument:'0'});assert.equal(frame(app),true);assert.equal(state.next[0],6);assert.equal(app._clientFort.pending(),'RetriedConnect');assert.equal(app._campaignWorld,null);}finally{app._gameData.pathSpec=pathSpec;await s.finish();}
});

test('비영 LAN 선택은 World 없는 큐에서 뒤 Connect0보다 먼저 남고 release는 파일/State 없이 소비한다',async(t)=>{
    const s=multiplayerFortScene(t),app=s.app,state=app._clientLocal.state();
    try{app._runScriptCommand({name:'Connect',argument:'1'});app._runScriptCommand({name:'Connect',argument:'0'});assert.equal(frame(app),false);assert.equal(app._clientInputQueue.peek().y,1);assert.equal(state.next[0],0);assert.equal(app._campaignWorld,null);}finally{await s.finish();}
    const queue=new InputQueue(),calls=[],owner=new NetstormMultiplayerFortUi({_clientLocal:{},_clientInputQueue:queue,_campaignWorld:null},(name)=>calls.push(name));queue.push((MULTIPLAYER_CONNECT|InputCode.release)>>>0,7,5);assert.equal(owner.frame(),true);assert.deepEqual(calls,[]);assert.equal(queue.empty,true);owner.dispose();
});

test('Connect HTML 인자는 원문 parser의 숫자 선두와 같은80문자열 토큰 구분을 보존한다',()=>{
    const queue=new InputQueue(),strings=new ScriptStringRing(),owner=new NetstormMultiplayerFortUi({_clientLocal:{},_clientInputQueue:queue,_campaignWorld:null},()=>{},undefined,strings);
    try{owner.queueConnect('2tail');assert.deepEqual(queue.pop(false),{code:MULTIPLAYER_CONNECT,x:2,y:2});owner.queueConnect('-2');const negative=queue.pop(false);assert.equal(strings.resolve(negative.y>>>0),'-2');assert.equal(negative.x,negative.y);owner.queueConnect(undefined);const empty=queue.pop(false);assert.equal(strings.resolve(empty.y>>>0),'');}finally{owner.dispose();}
});
