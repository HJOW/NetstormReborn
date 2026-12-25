// 같은 실제 앱/일반 Fort·큐·Html/TextEntry로 LAN 선택과 주소 복귀·반납을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName,replaceInput} from './netstorm-multiplayer-connect-support.mjs';
import {NetstormLanChoice,lanHtmlText} from '../src/editor/netstorm-lan-choice.js';
import {MultiplayerOptionsWindowNode} from '../src/network/client-multiplayer-options.js';

// 실제 Connect0의 큐/State6/이름 확정으로 준비하며 직접 World/loaded 값을 쓰지 않는다.
function scene(t) {
    const s=multiplayerFortScene(t),app=s.app;
    app._gameData.set('lastMultiplayerFort','LanChoice');app._runScriptCommand({name:'Connect',argument:'0'});frame(app);s.poll();acceptPlayerName(app,'ChoiceOwner');frame(app);return s;
}
// 같은 호스트 입력 단계이며 모달 반납 뒤 복귀도 이 위치에서 수행한다.
function frame(app) { return app.platform.extensions.invoke('input.frame',()=>assert.fail('실제 입력 프레임 필요'),app); }
// 원래 HTML 단추 callback을 거쳐 큐에 넣고 일반 Guide/Gump 뒤 실제 사건을 소비한다.
function choose(app,value) { app._mainMenu.dialog.onCommand({name:'Connect',argument:String(value)});assert.equal(app._clientInputQueue.peek().y,value);app._runCampaignInputFrame(); }
// 원문 실제 Connect1도 먼저 큐에 들어가며 현재 Fort는 입력 소비 전까지 바뀌지 않는다.
function open(app) { const root=app._clientGump,token=[...root.createState().entries].find((value)=>value&&root.node(value) instanceof MultiplayerOptionsWindowNode&&!(root.node(value).flags&0x10004));assert.ok(token);const node=root.node(token);root.handle(token,0x0200002c,root.node(node.connect).serial,0);assert.equal(app._clientInputQueue.peek().y,1);app._runCampaignInputFrame();root.lifetime().cleanup();return app._mainMenu.dialog; }
// 현재 HTML 입력의 실제 취소 버튼 serial을 눌러 동일 공통 취소 부모를 사용한다.
function cancelInput(app) { const root=app._clientGump,token=app._campaignInputDialogOpen(),node=root.node(token);assert.ok(node);root.handle(token,0x0200002c,root.node(node.cancel).serial,0);frame(app); }

test('Native 주소 버튼 뒤 죽은 Tell은 같은 프레임에서 반납하고 실제 취소 버튼은 선택 창으로 돌아온다',async(t)=>{
    const s=scene(t),app=s.app;try{
        app._gameData.set('lanServerAddress','127.0.0.2');const first=open(app),point=app._mainMenu.controlPoint('Server Address');assert.ok(point);
        Object.assign(app._input.pointer,{x:point.x,y:point.y,inside:true,buttons:0});first.pointerDown(point.x,point.y);first.pointerUp(point.x,point.y);app._runCampaignInputFrame();
        assert.ok(app._campaignInputDialogOpen());assert.equal(first.closed,true);assert.equal(app._mainMenu.dialog,first);
        app._mainMenu.update(app._frameSeconds,app._input.pointer);assert.equal(app._mainMenu.dialog,null);assert.equal(app._tellDialog,null);
        assert.equal(app._escapeCloseTell(),false);cancelInput(app); // 닫힌 이전 Tell이 현재 입력의 키를 가로채지 않으며 원문의 실제 취소 부모를 사용한다.
        assert.equal(app._campaignInputDialogOpen(),0);assert.equal(app._gameData.get('lanServerAddress'),'127.0.0.2');assert.notEqual(app._mainMenu.dialog,first);assert.ok(app._mainMenu.controlPoint('Host Local Battle'));
    }finally{await s.finish();}
});

test('같은 Fort의 LAN 선택은 네 실제 Connect 단추·기본 주소를 표시하고 주소 확정 뒤 같은 World로 복귀한다',async(t)=>{
    const s=scene(t),app=s.app,world=app._campaignWorld,local=app._clientLocal,players=app._clientPlayers,queue=app._clientInputQueue;
    try {
        app._gameData.set('lanServerAddress','');const first=open(app);assert.deepEqual(first.buttons.map((button)=>button.command.argument),['2','3','4','7','9','6']);assert.equal(first.requested.width,440);assert.match(first.content.styleText,/127\.0\.0\.1/u);
        choose(app,4);assert.ok(app._campaignInputDialogOpen());assert.equal(first.closed,true);replaceInput(app,'192.168.0.12:2727');assert.equal(frame(app),true);const resumed=app._mainMenu.dialog;assert.notEqual(resumed,first);assert.match(resumed.content.styleText,/192\.168\.0\.12:2727/u);assert.equal(app._gameData.get('lanServerAddress'),'192.168.0.12:2727');assert.equal(app._campaignWorld,world);assert.equal(app._clientLocal,local);assert.equal(app._clientPlayers,players);assert.equal(app._clientInputQueue,queue);assert.equal(local.state().next[0],0);assert.equal(app._campaignInputDialogOpen(),0);
        choose(app,6);app._clientGump.lifetime().cleanup();assert.equal(resumed.closed,true);assert.equal(app._mainMenu.dialog,null);const tokens=[...app._clientGump.createState().entries].filter((token)=>token&&app._clientGump.node(token) instanceof MultiplayerOptionsWindowNode);assert.equal(tokens.length,1);
    } finally { await s.finish(); }
});

test('여섯 선택의 실제 위치가 모두 화면 안에 있고 다섯은 세로 메뉴·Cancel은 그 아래 단추다(2026-12-25 E3023)',async(t)=>{
    const s=scene(t),app=s.app;try{
        const dialog=open(app),labels=['Host Local Battle','Join Local Battle','Server Address','Connect to Multiplayer Server','Find Multiplayer Server','Cancel'],points=labels.map((label)=>app._mainMenu.controlPoint(label));
        // 폭이 넘치면 예전처럼 마지막 선택이 화면 밖으로 나간다.
        for(const [index,point] of points.entries()){assert.ok(point,labels[index]);assert.ok(point.x>0&&point.x<app._layout.logicalWidth&&point.y>0&&point.y<app._layout.logicalHeight,labels[index]);if(index)assert.ok(point.y>points[index-1].y,labels[index]+' 세로 순서');}
        Object.assign(app._input.pointer,{x:points[0].x,y:points[0].y,inside:true,buttons:0});dialog.pointerDown(points[0].x,points[0].y);dialog.pointerUp(points[0].x,points[0].y);app._runCampaignInputFrame();assert.equal(dialog.closed,true);
    }finally{await s.finish();}
});

test('LAN 주소 취소는 설정을 보존해 선택으로 복귀하고 옵션의 독립 주소 취소는 LAN을 열지 않는다',async(t)=>{
    const s=scene(t),app=s.app;
    try {
        app._gameData.set('lanServerAddress','OriginalHost');open(app);choose(app,4);cancelInput(app);assert.equal(app._campaignInputDialogOpen(),0);assert.match(app._mainMenu.dialog.content.styleText,/OriginalHost/u);assert.equal(app._gameData.get('lanServerAddress'),'OriginalHost');choose(app,6);
        app.platform.extensions.invoke('multiplayer.openInput',()=>assert.fail('실제 주소 입력 필요'),app,true);cancelInput(app);assert.equal(app._mainMenu.dialog,null);assert.equal(app._gameData.get('lanServerAddress'),'OriginalHost');
    } finally { await s.finish(); }
});

test('주소 설정 실패는 현재 모달/선택 수명을 보존하고 재확정 뒤에만 새 선택으로 돌아간다',async(t)=>{
    const s=scene(t),app=s.app,set=app._gameData.set;
    try {
        app._gameData.set('lanServerAddress','Before');open(app);choose(app,4);const token=app._campaignInputDialogOpen();
        app._gameData.set=function(key,value){if(key==='lanServerAddress')throw new Error('선택 주소 쓰기 실패');return set.call(this,key,value);};
        assert.throws(()=>replaceInput(app,'RetryHost'),/선택 주소 쓰기 실패/u);assert.equal(app._campaignInputDialogOpen(),token);assert.equal(app._gameData.get('lanServerAddress'),'Before');app._gameData.set=set;
        app._onKeyDown({key:'Enter',code:'Enter',repeat:false,preventDefault:()=>{}});frame(app);assert.equal(app._campaignInputDialogOpen(),0);assert.match(app._mainMenu.dialog.content.styleText,/RetryHost/u);
    } finally { app._gameData.set=set;await s.finish(); }
});

test('다음 Fort 설치와 Client 종료는 보류 LAN 선택/입력을 이전 World보다 먼저 닫고 재개하지 않는다',async(t)=>{
    const s=scene(t),app=s.app;const first=open(app);app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('실제 일반 Fort 요청 필요'),app,'NextChoice');s.poll();assert.equal(first.closed,true);assert.equal(app._mainMenu.dialog,null);assert.equal(app._clientFort.current(),'NextChoice');
    acceptPlayerName(app,'NextOwner');frame(app);open(app);choose(app,4);assert.ok(app._campaignInputDialogOpen());await s.finish();assert.equal(app._campaignWorld,null);assert.equal(app._campaignInputDialogOpen(),0);assert.equal(app._mainMenu.dialog,null);await s.finish();
});

test('LAN 선택의 host/join/Start는 실제 선택 인자를 전달하며 자기 창만 닫고 Client/World 교체를 거부한다',async(t)=>{
    const s=scene(t),app=s.app,calls=[],owner=new NetstormLanChoice(app,{start:(...args)=>calls.push(args),input:()=>calls.push('input'),options:()=>calls.push('options')});
    try {
        const dialog=owner.open();owner.event(2);owner.event(3);owner.event(5);assert.deepEqual(calls,[[true,false],[false,false],[true,true]]);app._openTell('Credits');const foreign=app._mainMenu.dialog;assert.notEqual(foreign,dialog);owner.close();assert.equal(dialog.closed,true);assert.equal(foreign.closed,false);assert.equal(app._mainMenu.dialog,foreign);app._mainMenu.setDialog(null);
        assert.throws(()=>owner.event(10),/범위/u);owner.open();const world=app._campaignWorld;app._campaignWorld=null;assert.throws(()=>owner.resume(),/일반 Fort/u);app._campaignWorld=world;const local=app._clientLocal;app._clientLocal={};assert.throws(()=>owner.open(),/교체/u);app._clientLocal=local;owner.dispose();owner.dispose();assert.throws(()=>owner.open(),/반납/u);
    } finally { owner.dispose();await s.finish(); }
});

test('CPP LAN 본문 보호는 주소의 태그/엔터티 네 문자를 그대로 텍스트로 보존한다',()=>{
    assert.equal(lanHtmlText('a&<b>"'),'a&amp;&lt;b&gt;&quot;');
});
