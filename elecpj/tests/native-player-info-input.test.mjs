// 같은 입력의 독립 cpppj 호출과 실제 패킷·옵션 BYTE를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {HudPlayerInfoNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {handleNativePlayerInfo} from '../src/editor/native-player-info-input.js';

// 비정렬 실제 DWORD만 낮은 BYTE부터 쓴다.
function put(bytes,at,value){new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value>>>0,true);}
// 각 실제 입력은 별도 노드와 CS·패킷을 소유하며 효과 순서를 기록한다.
function observe(mode,event,first,second){
 const node=new HudPlayerInfoNode();Object.assign(node,{player:3,button:22,start:23,text:21,reserved:mode==='reserved'?1:0});
 const record=new Uint8Array(460),alternate=new Uint8Array(460),battle=new Uint8Array(256),packet=new Uint8Array(12).fill(0xaa),trace=[];let participantCalls=0;put(record,4,0x12345678);put(alternate,4,0xdeadbeef);put(record,0x64,mode==='readyOff'?3:1);put(record,0xa4,1);put(record,0xa8,mode==='slotFail'||mode==='specialSlotFail'?0xffffffff:2);record.set([82,97,118,101,110],0x26);if(mode==='badName')record.fill(65,0x26);if(mode==='longName')record.fill(65,0x26,0x26+250);
 const add=text=>trace.push(text),h={command:address=>{add('cmd:'+address);return address===0x5427a8?0x0200002c:address===0x542790?0x02000101:address===0x54278c?0x02000102:0x020000ba;},
  serial:token=>{add('serial:'+token);return token+200;},owner:()=>{add('owner');return mode==='notOwner'||mode==='specialOther'?4:3;},subscriber:()=>{add('subscriber');return 0x01020304;},
  buttonValue:token=>{add('value:'+token);return mode==='readyOff'?0:1;},participant:player=>{add('participant:'+player);participantCalls+=1;return mode==='participantSwap'&&participantCalls>1?alternate:record;},battle:index=>{add('battle:'+index);return battle;},
  auxiliary:value=>add('aux:'+value),status:fill=>{add('status');if(mode==='statusThrow'||mode==='slotStatusThrow')throw new Error('status failure');if(mode==='specialMutate')put(record,0xa8,3);fill(packet);add('send');},
  data:(index,options,length)=>add(`data:${index}:${options.length}:${length}`),translate:text=>{add('translate:'+text);return text;},beginMenu:()=>add('begin'),title:text=>add('title:'+text),item:(text,command,parameter)=>add(`item:${text}:${command}:${parameter}`),attachMenu:()=>add('attach')};
 let outcome;try{outcome='ok:'+handleNativePlayerInfo(node,event,first,second,h);}catch(error){outcome='error:'+error.message;}
 return [mode,String(event),String(first),String(second),outcome,trace.join(';').replaceAll('\n','|'),Buffer.from(packet).toString('hex'),Buffer.from(record.subarray(0x64,0x68)).toString('hex'),Buffer.from(battle.subarray(0x59,0x59+0x57)).toString('hex'),String(node.reserved)];
}

// C++ 결과는 예측값이 아닌 독립 컴파일 관측을 사용한다.
test('PlayerInfo cpppj 독립 관측 스물세 입력의 순서와 쓰기가 같다',()=>{
 const lines=fs.readFileSync(new URL('./fixtures/player-input-cpp-20261216/observed.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(lines.length,23);
 // CPP 관측 23행의 입력을 다시 실행해 열 개 열이 모두 같은지 확인한다.
 for(const line of lines){const columns=line.split('\t');assert.equal(columns.length,10);assert.deepEqual(observe(columns[0],Number(columns[1]),Number(columns[2]),Number(columns[3])),columns);}
});

// 선택하지 않은 장치를 요구하지 않고 잘못된 물리와 인자는 오류로 남긴다.
test('선택 경로의 장치와 DWORD·참가자 물리 범위를 지킨다',()=>{
 const node=new HudPlayerInfoNode();node.player=3;node.text=21;const h={command:address=>address===0x5427a8?0x0200002c:address===0x542790?0x02000101:0x02000102,serial:()=>221,participant:()=>new Uint8Array(5)};
 assert.throws(()=>handleNativePlayerInfo(node,-1,0,0,h),/DWORD 범위/u);assert.throws(()=>handleNativePlayerInfo(node,0x02000101,221,303,h),/CS DWORD 부족/u);
 assert.equal(handleNativePlayerInfo(node,0x02000101,999,0,h),1);assert.throws(()=>handleNativePlayerInfo(node,0x0200002c,0,0,h),/실제 장치 미연결/u);
});
