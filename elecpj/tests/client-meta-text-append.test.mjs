// 같은 Client의 한 줄 Gump에 명시된 글자 문맥을 추가한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 현재 공통 TextGump의 실제 조각·문맥·정리 수명을 확인한다.
test('현재 한 줄 TextGump는 명시 문맥의 문자열을 추가하고 정리한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app}=scene;
 try{app._gameData.set('lastMultiplayerFort','MetaText');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const root=app._clientGump,text=app._campaignProduction.ui.borrowNsInfoParts().text,token=text.allocate();text.construct(token,0,0,0,0);const bytes=app._resources.fonts.encode('Zone'),terminated=new bytes.constructor(bytes.length+1);terminated.set(bytes);const context=Uint32Array.of(2,0,7,0,0,5,1,1);text.appendText(token,terminated,context,-1);text.fit(token,0,0);const node=root.node(token);assert.ok(node.head);assert.deepEqual([...text.styleState().fragments.get(node.head).context],[...context]);assert.ok(node.baseWidth>0);text.clear(token);assert.equal(node.head,0);root.lifetime().kill(token);root.lifetime().cleanup();}finally{await scene.finish();}
});
