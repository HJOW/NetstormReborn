// 실제 공개 Graph 진단을 교체한 뒤 Storage checking을 재결합하는 현재 장치 선택을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {RawSurfaceStorage} from '../../webpj/www/core/raw-surface-storage.js';
// 새 관측의 원문 BYTE와 해시만 소비한다.
const file=process.env.NETSTORM_CHECKING_REFRESH_ORACLE||new URL('./fixtures/checking-refresh-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_CHECKING_REFRESH_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8');
// 첫 예외 뒤 이미 선택한 효과와 부분 상태를 유지한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 실제 Source/World 없는 장기 owner다.
function storage(){const types=Array.from({length:188},()=>({}));return new RawSurfaceStorage(types,types.map(()=>({codes:[]})),types.map(()=>({})));}

test('CPP checking 재결합은 기존 Graph의 기본 실제 진단 장치를 다시 설치한다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 // 실제 custom과 기본 진단/첫 예외가 각각 선택되어 물리 쓰기 전까지 도달했는지 확인한다.
 const positive=rows.find(row=>row[0]==='override'&&row[1]==='0'),failure=rows.find(row=>row[0]==='throwDefault'&&row[1]==='1');assert.match(decode(positive[4]),/^custom:/);assert.equal(positive[5],'0,0,13');assert.equal(decode(failure[3]),'base stopped');assert.equal(failure[5],'11,7,13');
 for(const [mode,original,current,error,events,record,same] of rows){ // 같은 실제 Graph/기록과 현재 owner를 사용한다.
  const s=storage(),initial={value:1},value={value:Number(original)};let trace='';try{s.bindDisplayDiagnostics({value:null},(expression,file,line)=>{trace+=`base:${expression}:${file}:${line};`;if(mode==='throwDefault')throw new Error('base stopped');});s.bindChecking(()=>initial.value);const graph=s.graphRuntime;if(mode!=='normal')graph.bindDiagnostics({checking:()=>1,assertion:(expression,file,line)=>{trace+=`custom:${expression}:${file}:${line};`;}});if(mode!=='override')s.bindChecking(()=>value.value);if(mode==='clearChecking')value.value=0;if(mode==='copyCurrent')value.value=0x80000000;s.graph.records[0]={surfaces:11,inUse:7,reserved:13};const caught=capture(()=>graph.free(0)),row=s.graph.records[0];assert.deepEqual([value.value,caught,trace,[row.surfaces,row.inUse,row.reserved].join(','),Number(graph===s.graphRuntime)],[Number(current),decode(error),decode(events),record,Number(same)],mode+'/'+original);
  }finally{s.dispose();}
 }
});
