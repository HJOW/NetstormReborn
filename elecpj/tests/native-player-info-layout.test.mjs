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
 const h={player:()=>panel,node:token=>nodes.get(token),textFlags:()=>flags,participant:()=>own,battleRecord:()=>battle,read:()=>9,push:token=>events.push(`push:${token}`),replace:()=>{},append:(_token,text,_context,metadata)=>events.push(`append:${text}:${metadata}`),appendDefault:()=>{},enabled:(token,value)=>events.push(`enabled:${token}:${value}`),value:(token,value)=>events.push(`value:${token}:${value}`),readyButton:token=>nodes.get(token),parse:(_token,text)=>events.push(`parse:${text}`),rankPicture:()=> 'rank',attach:(token,x,y)=>events.push(`attach:${token}:${x}:${y}`),requestTop:()=>{},fitContent:()=>{}};
 return {panel,nodes,flags,events,h};
}

test('빈 슬롯은 준비 버튼을 끄고 같은 자식 기하를 적용한다',()=>{
 const {panel,nodes,events,h}=setup(false);layoutNativeMetaPlayerInfo(9,{owner:1},h);assert.ok(events.includes('append:Slot empty\n:0'));assert.ok(events.includes('enabled:2:false'));assert.equal(panel.baseHeight,12);assert.equal(nodes.get(1).baseWidth,88);assert.ok(events.includes('attach:3:40:12'));
});

test('준비된 마스터는 시작·준비 버튼과 이름 메타데이터를 표시한다',()=>{
 const {panel,nodes,flags,events,h}=setup(true);layoutNativeMetaPlayerInfo(9,{owner:1},h);assert.equal(flags.value&0x18,0x18);assert.equal(nodes.get(2).entry,1);assert.ok(events.includes('enabled:3:true'));assert.ok(events.includes('append:A:1'));assert.ok(events.includes('parse:~[IfortGump.L9]'));assert.equal(panel.baseHeight,16);assert.deepEqual(nodes.get(1).textContext,[7]);
});
