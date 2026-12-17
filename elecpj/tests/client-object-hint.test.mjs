// 실제 Client의 텍스트·Form과 같은 생산 안내 장치를 사용한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 실제 전투 섬의 Form과 등록된 4초 안내를 확인한다.
test('객체 안내는 같은 Client 생산 안내·Form·벽시계 수명을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaObjectHint');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;const sid=app._surfaceStorage.createAsset(cs.battleType,2);app._surfaceStorage.popAsset(sid,20,30,0);const root=app._clientGump,ui=app._campaignProduction.ui,now=app._gameClock.wallSeconds();
 const token=ui.showObjectHint(sid,27,38,'Error'),node=root.node(token);assert.ok(node);assert.ok(node.flags&0x4000);assert.equal(node.depth,0xffffff9c);assert.ok(node.until>=now+4);assert.ok(node.head);assert.equal(node.x,27);assert.equal(node.y,38);const raw=app._surfaceStorage.pool.physical(sid),rawData=new DataView(raw.buffer,raw.byteOffset,raw.byteLength);assert.ok(rawData.getUint16(6,true));assert.throws(()=>ui.showObjectHint(sid,0,0,'X'.repeat(234)),/240BYTE/u);root.lifetime().kill(token);root.lifetime().cleanup();assert.equal(root.node(token),null);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
