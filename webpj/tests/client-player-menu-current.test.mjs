// Player 메뉴의 정보 명령이 같은 소유 상태의 현재 값을 사용하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientPlayerMenu} from '../www/ui/client-player-menu.js';

// 원문 메뉴 상태는 생성 뒤 값이 바뀌어도 같은 소유자에서 다시 읽는다.
test('Player 메뉴 정보 명령은 현재 메뉴 상태를 읽는다',()=>{
 const state={viewInfo:0x0200009b},session={makePlayerMenu:()=>({state,open:subscriber=>subscriber})};
 const writer=Object.fromEntries(['beginFancy','beginVertical','separator','title','header','takeCurrent','submenu','entry','checked'].map(name=>[name,()=>{}]));
 const devices=Object.fromEntries(['translate','assertion','parseAddress','reliability','ignored','whispered'].map(name=>[name,()=>{}]));
 const menu=new ClientPlayerMenu(session,{},writer,devices);assert.equal(menu.viewInfoCommand(),0x0200009b);state.viewInfo=0x02000042;assert.equal(menu.viewInfoCommand(),0x02000042);assert.equal(menu.open(7),7);
});
