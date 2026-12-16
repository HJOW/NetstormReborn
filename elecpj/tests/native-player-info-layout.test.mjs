// 참가자 정보 패널의 빈 슬롯과 현재 마스터 준비 배치를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {HudPlayerInfoNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {layoutNativeMetaPlayerInfo} from '../src/editor/native-player-info-layout.js';

// 실제 비정렬 DWORD를 낮은 BYTE부터 쓴다.
function put(bytes,at,value){new DataView(bytes.buffer).setUint32(at,value,true);}
// 각 시험은 독립된 CS와 네 자식의 동일 물리, 장치 효과를 사용한다.
function setup(selected){
 const panel=new HudPlayerInfoNode();Object.assign(panel,{text:1,button:2,start:3,master:4,player:selected?1:0,baseWidth:100,scale:1});
 const nodes=new Map([[1,{baseHeight:10,baseWidth:0,scale:1,flags:1,textContext:[7]}],[2,{baseHeight:8,baseWidth:10,scale:1,flags:1,entry:0,untouchedC0:0}],[3,{baseHeight:4,baseWidth:20,scale:1,flags:1}],[4,{baseHeight:3,baseWidth:15,scale:1,flags:1}]]),own=new Uint8Array(460),battle=new Uint8Array(0x59+87),flags={value:0},events=[];put(own,0x64,4|2|0x2000);put(own,0xa4,1);own[0x26]=65;put(battle,0x38,1);
 const h={player:()=>panel,node:token=>token===9?panel:nodes.get(token),textFlags:()=>flags,participant:()=>own,battleRecord:()=>battle,read:()=>9,push:token=>events.push(`push:${token}`),replace:()=>{},append:(_token,text,_context,metadata)=>events.push(`append:${text}:${metadata}`),appendDefault:()=>{},enabled:(token,value)=>events.push(`enabled:${token}:${value}`),value:(token,value)=>events.push(`value:${token}:${value}`),readyButton:token=>nodes.get(token),parse:(_token,text)=>events.push(`parse:${text}`),rankPicture:()=> 'rank',attach:(token,x,y)=>events.push(`attach:${token}:${x}:${y}`),requestTop:()=>{},fitContent:()=>{}};
 return {panel,nodes,flags,events,h};
}

test('빈 슬롯은 준비 버튼을 끄고 같은 자식 기하를 적용한다',()=>{
 const {panel,nodes,events,h}=setup(false);layoutNativeMetaPlayerInfo(9,{owner:1},h);assert.ok(events.includes('append:Slot empty\n:0'));assert.ok(events.includes('enabled:2:false'));assert.equal(panel.baseHeight,12);assert.equal(nodes.get(1).baseWidth,88);assert.ok(events.includes('attach:3:40:12'));
});

test('준비된 마스터는 시작·준비 버튼과 이름 메타데이터를 표시한다',()=>{
 const {panel,nodes,flags,events,h}=setup(true);layoutNativeMetaPlayerInfo(9,{owner:1},h);assert.equal(flags.value&0x18,0x18);assert.equal(nodes.get(2).entry,1);assert.ok(events.includes('enabled:3:true'));assert.ok(events.includes('append:A:1'));assert.ok(events.includes('parse:~[IfortGump.L9]'));assert.equal(panel.baseHeight,16);assert.deepEqual(nodes.get(1).textContext,[7]);
});

// 독립 C++ 관측의 같은 참가자 물리와 버튼·글자 효과를 비교한다.
test('cpppj 참가자 정보 배치 세 분기와 일치한다',async()=>{
 const {readFile}=await import('node:fs/promises');const lines=(await readFile(new URL('./fixtures/cpp-player-layout-e2483.tsv',import.meta.url),'utf8')).trim().split(/\r?\n/u);assert.equal(lines.length,3);
 for(const line of lines){ // 각 분기는 별도 실제 노드와 CS를 사용한다.
  const [id,expectedTrace,expectedValues,expectedNodes]=line.split('\t'),scenario=Number(id),{panel,nodes,flags}=setup(scenario!==0);panel.player=scenario===2?2:scenario;
  const own=new Uint8Array(460),other=new Uint8Array(460),battle=new Uint8Array(0x59+87);put(own,0x64,4|2|0x2000);put(own,0xa4,1);own[0x26]=65;put(battle,0x38,1);put(other,0x64,2|0x2000|0x800);put(other,0xa4,1);other[0x26]=66;let trace='';
  const h={player:()=>panel,node:token=>token===9?panel:nodes.get(token),textFlags:()=>flags,participant:id=>id===1?own:other,battleRecord:()=>battle,readyButton:token=>nodes.get(token),read:()=>9,push:token=>{trace+=`p${token};`;},replace:token=>{trace+=`r${token};`;},append:(token,text,context,metadata)=>{trace+=`n${token}:${text.replaceAll('\n','|')}:${context[2]}:${metadata};`;},enabled:(token,value)=>{trace+=`e${token}:${Number(value)};`;},value:(token,value)=>{trace+=`v${token}:${value};`;},parse:(token,text)=>{trace+=`t${token}:${text};`;},rankPicture:()=> 'rank',appendDefault:token=>{trace+=`d${token};`;},requestTop:token=>{trace+=`q${token};`;},fitContent:token=>{trace+=`f${token};`;},attach:(token,x,y)=>{trace+=`a${token}:${x}:${y};`;}};
  layoutNativeMetaPlayerInfo(9,{owner:1},h);assert.equal(trace,expectedTrace);const button=nodes.get(2),text=nodes.get(1);assert.equal(`${flags.value}:${button.entry}:${button.untouchedC0}:${panel.baseHeight}:${text.textContext[0]}`,expectedValues);assert.equal([...nodes.values()].map(node=>`${node.baseWidth}:${node.baseHeight}:${node.flags&1}`).join(','),expectedNodes);
 }
});
