// 같은 토큰의 실제 종류별 입력과 버튼·기본 장치 분배를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientNsInput} from '../src/editor/client-ns-input.js';
import {HudPlayerInfoNode,HudBattleInfoNode} from '../../webpj/www/ui/hud-ns-info-create.js';

test('선택된 입력만 현재 노드와 장치를 요구한다',()=>{
 const player=new HudPlayerInfoNode(), battle=new HudBattleInfoNode(), nodes=new Map([[2,player],[3,battle]]), calls=[];
 const root={node:token=>nodes.get(token)},stones={buttons:()=>({handle:(...args)=>(calls.push(['button',...args]),7)})};
 const devices={root:token=>({command:()=>99,base:(...args)=>(calls.push(['root',token,...args]),4)}),player:()=>({command:()=>99}),battle:()=>({metamap:()=>0}),base:(...args)=>(calls.push(['base',...args]),8)};
 const input=new ClientNsInput(root,stones,devices); assert.equal(input.handle('button',1,2,3,4),7); assert.equal(input.handle('root',1,2,3,4),4);
 assert.equal(input.handle('player',2,2,3,4),0); assert.equal(input.handle('battle',3,2,3,4),0); assert.equal(input.handle('background',4,2,3,4),8);
 assert.deepEqual(calls,[['button',1,2,3,4],['root',1,2,3,4],['base',4,2,3,4]]); assert.throws(()=>input.handle('player',9,1,0,0),/현재 파생 노드 없음/u);
 assert.throws(()=>input.handle('unknown',1,0,0,0),/파생 종류 오류/u); assert.throws(()=>new ClientNsInput(root,stones,{}).handle('root',1,0,0,0),/장치 미연결/u);
});
