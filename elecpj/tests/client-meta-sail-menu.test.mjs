// 실제 공통 Gump의 메타 빈 공간 항해 메뉴를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {openClientMetaSailMenu} from '../src/editor/client-meta-sail-menu.js';
// 항해 명령·좌표와 실제 Gump 수명을 검사한다.
test('메타 항해 메뉴는 현재 공통 Gump에 정확한 명령과 좌표를 쓴다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app}=scene;
 try{app._gameData.set('lastMultiplayerFort','MetaSailMenu');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const root=app._clientGump,before=new Set(root.createState().entries);openClientMetaSailMenu(app,{x:201,y:131},0x80010203);const nodes=Array.from(root.createState().entries).filter(token=>token&&!before.has(token)).map(token=>root.node(token)).filter(Boolean),menu=nodes.find(node=>node.itemCount===1);assert.ok(menu);assert.equal(menu.items[0].command,0x0200006c);assert.equal(menu.items[0].parameter,0x80010203);assert.equal(menu.x,Math.trunc(201-menu.baseWidth*0.5));assert.equal(menu.y,Math.trunc(131-menu.baseHeight*0.5));assert.equal(menu.object,0);app._closeCampaignPopups();}finally{await scene.finish();}
});
