// 실제 CPP Storage 공개 Graph/Neighbors와 같은 장기 물리/현재 TYPE·프레임 값을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {RawSurfaceStorage} from '../../webpj/www/core/raw-surface-storage.js';
import {TypeFlag1} from '../../webpj/www/assets/type-flags.js';
// 최종 새 수집의 원문 BYTE/해시만 사용한다.
const file=process.env.NETSTORM_SURFACE_SPATIAL_ORACLE||new URL('./fixtures/surface-spatial-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_SURFACE_SPATIAL_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8');
// 실제 첫 예외 뒤 선행 효과를 유지한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 원문 float32/DWORD 입력 및 출력 비트다.
const bits=value=>{const raw=new DataView(new ArrayBuffer(4));raw.setFloat32(0,value,true);return raw.getUint32(0,true);},put=(raw,at,value)=>new DataView(raw.buffer,raw.byteOffset+at,4).setUint32(0,value,true);
// 실제 Source/World 없는 같은 Storage를 만든다.
function storage(changeInput=false){const types=Array.from({length:188},()=>({})),frames=Array.from({length:188},()=>({codes:[{side:72,variant:65,number:0,flags:0}]}));types[70]={flags1:TypeFlag1.surface,footX:1,footY:1};const result=new RawSurfaceStorage(types,frames,types.map(()=>({})));if(changeInput)frames[70].codes=[{side:71,variant:65,number:0,flags:0}];return result;}
// 실제 할당 슬롯의 공통 자산/좌표를 입력한다.
function object(s,sid){const raw=s.pool.allocated(sid);put(raw,0,0x501dd0);raw[10]=70;raw[11]=0;put(raw,14,bits(20));put(raw,18,bits(21));}
// 현재 장치를 실행하지 않고 같은 전체 물리와 삭제 상태를 기록한다.
function snapshot(s){return s.graph.records.map(row=>`${row.surfaces},${row.inUse},${row.reserved};`).join('')+'|'+Array.from(s.graph.stack,value=>value+',').join('')+'|'+[s.deletionState.selected,Number(s.deletionState.rebuildGraph),bits(s.deletionState.readLostX()),bits(s.deletionState.readLostY()),Number(s.postPopState.graphsEnabled)].join(',');}

test('CPP 장기 Graph/Neighbors는 같은 물리·현재 TYPE와 최초 프레임 값·fresh/prepared 경계를 보존한다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 // 유효 삭제 입력이 실제 두 시각 읽기에 도달했음을 먼저 확인한다. 선행 정책 실패를 정상 관측으로 세지 않는다.
 const positive=rows.find(row=>row[0]==='enabled');assert.equal(positive[13],'-');assert.equal(decode(positive[14]),'clock:1;clock:2;');
 for(const [mode,...expected] of rows){ // 각 입력에서 실제 공개 getter와 실제 Pool/Hash/Graph를 사용한다.
  const s=storage(mode==='inputFramesAfter');try{s.graph.records[0]={surfaces:5,inUse:1,reserved:9};s.graph.records[254]={surfaces:0x7dfd,inUse:0x7dfd,reserved:13};s.graph.stack[1]=0x12345678;s.deletionState.selected=0x1234;s.deletionState.rebuildGraph=true;s.gameAux.lostX=1.25;s.gameAux.lostY=2.5;let sid=s.pool.allocate();object(s,sid);if(mode==='typeBefore')s.types[70].footX=s.types[70].footY=3;if(mode==='framesBefore')s.frames[70]={codes:[{side:71,variant:65,number:0,flags:0}]};if(mode==='codesBefore')s.codes[70][0].side=87;if(mode==='lostOverridePrepared'||mode==='lostOverrideGeneral'){s.deletionState.sharedLostX={value:3.75};s.deletionState.sharedLostY={value:4.5};}const before=snapshot(s),graph=s.graphRuntime,neighbors=s.neighbors,after=snapshot(s);if(mode==='typeAfter')s.types[70].footX=s.types[70].footY=5;if(mode==='framesAfter')s.frames[70]={codes:[{side:71,variant:65,number:0,flags:0}]};if(mode==='codesAfter')s.codes[70][0].side=87;
   if(mode==='prepared'||mode==='lostOverridePrepared')s.acquirePrepared().release();if(mode==='general'||mode==='generalSecond'||mode==='lostOverrideGeneral'){s.acquire().release();if(mode==='generalSecond'){s.acquire().release();sid=s.pool.allocate();object(s,sid);}}
   const typeError=capture(()=>graph.validateTypes(s.types)),foot=neighbors.footprint(sid),center=neighbors.center(sid),frame=graph.frame(sid),neighborFrame=neighbors.frames(70)[0];let trace='',clocks=0,operation='';s.bindGraphClock(()=>{trace+=`clock:${++clocks};`;if(mode==='clockChanges')s.deletionState.rebuildGraph=true;if((mode==='clockFirstThrows'&&clocks===1)||(mode==='clockSecondThrows'&&clocks===2))throw new Error('clock stopped');return 17.5;});s.bindGraphTrace((level,text)=>{trace+=`trace:${level}:${text};`;});if(['disabled','enabled','rebuild','clockChanges','clockFirstThrows','clockSecondThrows'].includes(mode)){s.postPopState.graphsEnabled=mode!=='disabled';s.deletionState.rebuildGraph=mode==='rebuild';s.hash.setCell(0,20,21,sid);s.pool.allocated(sid)[11]|=2;operation=capture(()=>graph.detach(sid,false,1));}
   assert.deepEqual([Number(before===after),Number(graph===s.graphRuntime),Number(neighbors===s.neighbors),Number(graph.pool===s.pool),Number(neighbors.pool===s.pool),Number(neighbors.hash===s.hash),Number(graph.records()===s.graph.records),Number(graph.floodStack()===s.graph.stack),Number(neighbors.types()===s.types),typeError,[foot.left,foot.top,foot.right,foot.bottom,...center].map(bits).join(','),[frame.side,neighborFrame.side].join(','),operation,trace,snapshot(s),[s.generation,Number(s.borrowed),s.pool.freeCount].join(',')],[...expected.slice(0,9).map(Number),decode(expected[9]),expected[10],expected[11],decode(expected[12]),decode(expected[13]),expected[14],expected[15]],mode);
  }finally{s.dispose();}
 }
});
