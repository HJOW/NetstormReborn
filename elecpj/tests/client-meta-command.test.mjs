// 실제 메타 명령의 진단 경고·존 확인창과 release 관문을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {dispatchClientMetaCommand} from '../src/network/client-meta-command.js';
// 현재 CS의 여덟 빈 좌석과 옵션에서 실제 Tell을 연다.
test('메타 명령은 현재 진단 경고와 존 확인 Tell을 연다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaCommands');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');client.challengeGlobals().prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.nsInfoGlobals().passedDiags=0;client.nsInfoGlobals().serverSelection=0;app._gameData.setInt('noShowWarnFailedDiags',0);assert.equal(dispatchClientMetaCommand(app,client,{code:0x0200006b,x:0,y:0x204}),true);assert.ok(app._mainMenu?.dialog);app._escapeCloseTell();assert.equal(dispatchClientMetaCommand(app,client,{code:0x820000e8,x:0,y:2}),true);assert.equal(app._mainMenu?.dialog,null);assert.equal(dispatchClientMetaCommand(app,client,{code:0x020000e8,x:0,y:2}),true);assert.ok(app._mainMenu?.dialog);app._escapeCloseTell();assert.equal(dispatchClientMetaCommand(app,client,{code:0x02000099,x:0,y:0}),false);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
