// 실제 BattleInfo의 옵션 출력과 스크롤·자식 배치를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {HudBattleInfoNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {layoutNativeMetaBattleInfo} from '../src/editor/native-battle-info-layout.js';

// 각 시험은 별도 노드·전투·장치와 출력 기록을 사용한다.
function setup(active){
 const panel=new HudBattleInfoNode();Object.assign(panel,{title:1,summary:2,body:3,battle:active?1:0,mode:2,baseWidth:100,baseHeight:80});
 const nodes=new Map([[1,{baseWidth:0,baseHeight:0,scale:1,y:0}],[2,{baseWidth:0,baseHeight:4,scale:1,y:0}],[3,{baseWidth:0,baseHeight:8,scale:1,y:0}]]),flags=new Map([[1,{value:0x18}],[3,{value:0x18}]]),record=new Uint8Array(0x59+87),events=[];record[0]=1;record[0x59+0x16]=1;record[0x59+0x17]=5;
 const h={battle:()=>panel,node:token=>nodes.get(token),textFlags:token=>flags.get(token),battleRecord:()=>record,push:token=>events.push(`push:${token}`),replace:(token,text)=>events.push(`replace:${token}:${text}`),scrollable:()=>{},slider:()=>{},parse:(token,text)=>events.push(`parse:${token}:${text}`),optionValue:(_options,index)=>`V${index}`,optionName:index=>`N${index}`,description:type=>`U${type}`,translate:text=>text,requestTop:token=>events.push(`top:${token}`),attach:(token,x,y,parent)=>{nodes.get(token).y=y;events.push(`attach:${token}:${x}:${y}:${parent}`);}};
 return {panel,nodes,flags,events,h};
}

test('활성 전투는 설정과 제외 목록을 작성하고 첫 스크롤 및 자식 배치를 한다',()=>{
 const {panel,nodes,flags,events,h}=setup(true);layoutNativeMetaBattleInfo(9,h);assert.equal(flags.get(1).value,8);assert.equal(flags.get(3).value,0);assert.equal(panel.bytes[0],1);assert.ok(events.some(value=>value.includes('~[T127]~N~wU5')));assert.ok(events.includes('top:1'));assert.ok(events.includes('top:3'));assert.ok(events.includes('attach:2:0:82:9'));assert.equal(nodes.get(3).y,88);
});

test('비활성 전투는 옵션 장치를 읽지 않고 기존 스크롤 위치를 보존한다',()=>{
 const {panel,events,h}=setup(false);panel.bytes[0]=1;delete h.battleRecord;delete h.optionValue;layoutNativeMetaBattleInfo(9,h);assert.ok(!events.some(value=>value.startsWith('parse:')));assert.ok(!events.some(value=>value.startsWith('top:')));
});
