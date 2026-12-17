// F9는 메뉴막대와 같은 명시 부모를 선택하고 웹 기본 경로도 유지한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientGameMenuBar} from '../www/ui/client-game-menu-bar.js';
// Player 목록에 필요한 최소 공통 장치다.
function devices(global=()=>0){return{global,translate:x=>x,config:()=>0,demo:()=>false,player:()=>new Uint8Array(180),refreshPriest:()=>{},playerMenu:()=>0,enabled:()=>true,storeText:()=>0,about:()=>'',technicalHelp:()=>0,width:()=>1024};}
// Player 목록에서 선택한 부모와 원문 fancy 인자를 확인한다.
test('F9는 명시 호스트의 Players 부모를 선택한다',()=>{
 const calls=[],root={createState:()=>({entries:new Uint32Array(1)}),node:()=>null},menu={bindGameMenus:()=>{}},host={...devices(),createMenus:hooks=>{calls.push(hooks);return{players:fancy=>{calls.push(fancy);return 55;}};}};
 const bar=new ClientGameMenuBar(root,menu,host);assert.equal(bar.openPlayerList(),55);assert.equal(calls.length,2);assert.equal(calls[1],true);assert.equal(typeof calls[0].global,'function');
});
// 부모가 없거나 null이면 공통 웹 부모의 메타 조기 반환을 그대로 사용한다.
test('F9는 호스트 부모가 없을 때 기존 웹 부모를 사용한다',()=>{
 const root={createState:()=>({entries:new Uint32Array(1)}),node:()=>null},menu={bindGameMenus:()=>{}};
 /* 제공자 부재와 null을 각각 검사한다. */
 for(const extra of [{},{createMenus:()=>null}]){const bar=new ClientGameMenuBar(root,menu,{...devices(()=>1),...extra});assert.equal(bar.openPlayerList(),0);}
});
