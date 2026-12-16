// NSInfo 메타 루트의 대기실과 전투 패널 배치 순서를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {layoutNativeMetaNsInfo} from '../src/editor/native-ns-meta-layout.js';

// 원문과 같은 실제 DWORD 기록을 낮은 BYTE부터 쓴다.
function put(bytes,at,value){new DataView(bytes.buffer).setUint32(at,value,true);}
// 같은 노드와 CS 저장소 및 가상 부착 효과를 사용한다.
function setup(inBattle){
 const root={baseWidth:100,baseHeight:80,background:1,title:2,upperDivider:3,roster:4,lowerDivider:5,battle:6,players:[7,8,9,10,11,12,13,14]};
 const nodes=new Map();for(let token=1;token<=14;token+=1)nodes.set(token,{baseHeight:token===1?80:token===2?10:token===3?2:token===5?4:token===6?0:6,baseWidth:0,scale:1,flags:1,y:0,player:0,reserved:5,bytes:[1]}); // 각 토큰이 실제 동일 노드를 참조한다.
 const own=new Uint8Array(460),master=new Uint8Array(460),guest=new Uint8Array(460),battle=new Uint8Array(292);if(inBattle){put(own,0xa4,1);put(own,0x64,4);put(master,0x64,4);put(battle,0x38,2);put(battle,0x3c,3);}
 const records=new Map([[1,own],[2,master],[3,guest]]),trace=[];
 const h={root:()=>root,node:token=>nodes.get(token),player:token=>nodes.get(token),battle:token=>nodes.get(token),participant:id=>records.get(id),battleRecord:()=>battle,push:token=>trace.push(`push:${token}`),replace:()=>{},header:value=>String(value),parse:()=>{},fitHeight:()=>{},refreshRoster:()=>trace.push('roster'),attach:(token,x,y,parent)=>{nodes.get(token).y=y;trace.push(`attach:${token}:${x}:${y}:${parent}`);},helpText:()=>{},translate:text=>text,helpWord:()=>{}};
 return {root,nodes,trace,h};
}

test('대기실은 목록을 표시하고 모든 참가자 패널을 숨겨 부착한다',()=>{
 const {nodes,trace,h}=setup(false);layoutNativeMetaNsInfo(99,{owner:1},h);assert.ok(trace.includes('roster'));assert.equal(nodes.get(4).baseHeight,68);assert.equal(nodes.get(6).flags&1,0);assert.equal(nodes.get(6).bytes[0],0);
 for(let token=7;token<=14;token+=1){assert.equal(nodes.get(token).flags&1,0);assert.equal(nodes.get(token).reserved,0);assert.ok(trace.includes(`attach:${token}:0:0:1`));} // 실제 여덟 숨긴 자식을 확인한다.
});

test('전투에서는 마스터를 먼저 배치하고 같은 슬롯의 나머지를 따른다',()=>{
 const {nodes,trace,h}=setup(true);layoutNativeMetaNsInfo(99,{owner:1},h);assert.equal(nodes.get(4).flags&1,0);assert.equal(nodes.get(7).player,2);assert.equal(nodes.get(8).player,3);assert.equal(nodes.get(6).battle,1);assert.equal(nodes.get(6).changed,4);assert.equal(nodes.get(6).baseHeight,36);assert.ok(trace.includes('attach:7:3:15:1'));assert.ok(trace.includes('attach:8:3:23:1'));
});

// 독립 C++ 관측의 같은 기하·CS에서 호출 순서와 모든 자식 상태를 대조한다.
test('cpppj 메타 루트 두 분기와 일치한다',async()=>{
 const {readFile}=await import('node:fs/promises');const lines=(await readFile(new URL('./fixtures/cpp-ns-layout-e2477.tsv',import.meta.url),'utf8')).trim().split(/\r?\n/u);assert.equal(lines.length,2);
 for(const line of lines) { // 두 관측을 서로 독립된 현재 노드로 재생한다.
  const [id,expectedTrace,expectedNodes,expectedBattle,expectedPlayers]=line.split('\t'),{nodes,trace,h}=setup(Number(id)!==0);h.refreshRoster=()=>{};layoutNativeMetaNsInfo(99,{owner:1},h);
  const actualTrace=trace.map(value=>value.startsWith('push:')?`p${value.slice(5)};`:`a${value.slice(7)};`).join('');assert.equal(actualTrace,expectedTrace);
  const actualNodes=[...nodes.values()].map(node=>`${node.baseWidth}:${node.baseHeight}:${node.flags&1}:${node.y}`).join(',');assert.equal(actualNodes,expectedNodes);
  const battle=nodes.get(6);assert.equal(`${battle.battle}:${battle.changed}:${battle.bytes[0]}`,expectedBattle);assert.equal([...nodes.values()].slice(6).map(node=>`${node.player}:${node.reserved}`).join(','),expectedPlayers);
 }
});
