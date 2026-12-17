// 실제 Client의 공유 TextGump·GumpForm으로 존 이름표 수명을 검사한다.
import test from 'node:test';
import {displayTextCodec} from '../../webpj/www/assets/display-text.js';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaSceneGumps} from '../src/editor/client-meta-scene-gumps.js';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
// 같은 전투 객체에 글자 Form을 붙이고 serial과 소유 수명을 확인한다.
test('메타 존 한 줄 이름표는 실제 GumpForm과 공유 글자 수명을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous,gumps;
 try{app._gameData.set('lastMultiplayerFort','MetaZoneText');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;const packet=new Uint8Array(20),v=new DataView(packet.buffer);packet[4]=2;v.setFloat32(12,20,true);v.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,packet);const battle=cs.battle(2),object=new DataView(battle.buffer,battle.byteOffset,battle.byteLength).getUint32(0x20,true),root=app._clientGump,ui=app._campaignProduction.ui;gumps=new ClientMetaSceneGumps(root,ui,app._resources.fonts);const token=gumps.createText(),node=root.node(token);assert.equal(gumps.findSerial(node.serial),token);gumps.appendText(token,'Zone',[2,0,7,0,0,5,1,1],-1);const korean=Array.from(displayTextCodec.encode('존'),byte=>String.fromCharCode(byte)).join('');gumps.appendText(token,korean,[2,0,7,0,0,5,1,1],-1);assert.throws(()=>gumps.appendText(token,'존',[2,0,7,0,0,5,1,1],-1),/바이트/u);gumps.fitText(token,0,0);assert.ok(node.baseWidth>0);gumps.reference(token,object);assert.ok(node.flags&0x2000);gumps.clearText(token);assert.equal(node.head,0);gumps.dispose();assert.throws(()=>gumps.findSerial(node.serial),/반납/u);
 }finally{gumps?.dispose();if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
