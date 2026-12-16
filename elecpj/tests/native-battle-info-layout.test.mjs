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

// 같은 CS와 현재 글자 장치로 독립 C++ 배치 결과를 비교한다.
test('cpppj 전투 정보 배치 두 분기와 일치한다',async()=>{
 const {readFile}=await import('node:fs/promises');const {prepareMetaBattleSettings}=await import('../src/editor/native-battle-settings.js');const lines=(await readFile(new URL('./fixtures/cpp-battle-layout-e2480.tsv',import.meta.url),'utf8')).trim().split(/\r?\n/u);assert.equal(lines.length,2);
 for(const line of lines){ // 비활성과 활성 전투는 각각 독립된 물리를 사용한다.
  const [id,expectedTrace,expectedFlags,expectedNodes]=line.split('\t'),scenario=Number(id),panel=new HudBattleInfoNode();Object.assign(panel,{title:1,summary:2,body:3,battle:scenario,mode:1,baseWidth:100,baseHeight:80});prepareMetaBattleSettings(panel,0);
  const record=new Uint8Array(0x59+87);record[0]=1;const options=record.subarray(0x59);for(let i=1;i<22;i+=1)options[i]=panel.settings[i][0]; // 원본 관측기의 기본 선택 물리와 같다.
  options[1]=0;options[0x16]=1;options[0x17]=5;
  const nodes=[null,{baseWidth:0,baseHeight:0,scale:1,y:0},{baseWidth:0,baseHeight:4,scale:1,y:0},{baseWidth:0,baseHeight:8,scale:1,y:0}],flags=[null,{value:0x18},null,{value:0x18}];let trace='';
  const h={battle:()=>panel,node:token=>nodes[token],textFlags:token=>flags[token],battleRecord:()=>record,push:token=>{trace+=`p${token};`;},replace:token=>{trace+=`r${token};`;},scrollable:(token,value)=>{trace+=`s${token}:${value};`;},slider:(token,value)=>{trace+=`l${token}:${value};`;},parse:(token,text)=>{trace+=`t${token}:${text.replaceAll('\n','|')};`;},optionValue:(_bytes,index)=>index===0?'Netstorm Standard':'2',optionName:()=> 'Bridge Slots',description:type=>`U${type}`,translate:text=>text,requestTop:token=>{trace+=`q${token};`;},attach:(token,x,y,parent)=>{nodes[token].y=y;trace+=`a${token}:${x}:${y}:${parent};`;}};
  layoutNativeMetaBattleInfo(9,h);assert.equal(trace,expectedTrace);assert.equal(`${flags[1].value}:${flags[3].value}:${panel.bytes[0]}`,expectedFlags);assert.equal(nodes.slice(1).map(node=>`${node.baseWidth}:${node.baseHeight}:${node.y}`).join(','),expectedNodes);
 }
});

// 현재 번역 문자열도 원문 표시 BYTE 크기 안에서 같은 파서에 전달한다.
test('한국어 옵션 설명을 같은 메타 배치에 전달한다',()=>{
 const {events,h}=setup(true);h.optionValue=()=> '보통';h.optionName=()=> '옵션';h.description=()=> '유닛';h.translate=()=> '추가';layoutNativeMetaBattleInfo(9,h);assert.ok(events.some(value=>value.includes('보통')));assert.ok(events.some(value=>value.includes('유닛')));
});
