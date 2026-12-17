// 서로 독립된 실제 C++·Electron LAN 관측의 Core와 표시 레벨 범위를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {coreTechnologyWeight} from '../../webpj/www/core/raw-player-notification.js';
import {parseCppSurfaceTypes} from '../tools/cpp-surface-types.mjs';

// C++가 실제 세 창에서 출력한 Session 기록을 원래 압축 바이트와 함께 읽는다.
function cppCores(role,manifest){
 const file=`${role}.session.tsv.gz`,data=fs.readFileSync(new URL(`./fixtures/cpp-lan-scene-e2193/${file}`,import.meta.url));
 assert.equal(createHash('sha256').update(data).digest('hex'),manifest.files[file]);
 const rows=gunzipSync(data).toString('utf8').split('\n').map(line=>line.split('\t'));
 return [1,2,3].map(owner=>{const row=rows.find(value=>value[0]==='player'&&Number(value[1])===owner);assert.ok(row);return Buffer.from(row[2],'hex').subarray(0x6c,0x76);});
}
// 별도 C++ 전투에서 캡처한 전체 TYPE의 기술 비트와 레벨을 원래 폭으로 읽는다.
function cppTypes(){
 const file='host.settled.surface-types.tsv.gz',folder=new URL('./fixtures/cpp-lan-socket-input-e2396/',import.meta.url),manifest=JSON.parse(fs.readFileSync(new URL('manifest.json',folder),'utf8')),data=fs.readFileSync(new URL(file,folder));
 assert.equal(createHash('sha256').update(data).digest('hex'),manifest.files[file]);
 return parseCppSurfaceTypes(gunzipSync(data).toString('utf8')).map(row=>({level:Number(row[15])|0,bit:Number(row[16])|0}));
}
// 원문과 같은 TYPE 현재 표로 각 10BYTE의 기술 합계를 계산한다.
function weight(core,types){return coreTechnologyWeight(core,{count:()=>types.length,type:index=>types[index]});}

// 별도 실제 전투의 CPP 세 Client와 Electron 두 Client에서 자기 Core만 남은 관측을 보존한다.
test('실제 LAN 관측의 로컬 Core와 원격 빈 Core가 표시한 레벨을 설명한다',()=>{
 const fixture=JSON.parse(fs.readFileSync(new URL('./fixtures/players-lan-core-2751.json',import.meta.url),'utf8')),manifest=JSON.parse(fs.readFileSync(new URL('./fixtures/cpp-lan-scene-e2193/manifest.json',import.meta.url),'utf8')),types=cppTypes();
 /* CPP 세 관측은 서로 독립된 창과 동일한 원격 빈 Core 패턴이다. */
 for(const [index,role] of ['host','peer','remote'].entries()){
  const cores=cppCores(role,manifest),levels=cores.map(core=>weight(core,types));
  assert.deepEqual(levels,[1,2,3].map(owner=>Number(owner===index+1)));
  /* 현재 역할이 아닌 참가자의 Core는 원문 관측 전체 10BYTE가 0이다. */
  for(const [owner,core] of cores.entries())if(owner!==index)assert.equal(core.toString('hex'),'00000000000000000000');
 }
 /* Electron 두 실제 창의 보존된 입력과 표시값도 같은 계산으로 확인한다. */
 for(const row of fixture.roles){assert.deepEqual(row.cores.map(core=>weight(Buffer.from(core,'hex'),types)),row.levels);assert.ok(row.metadata.every(value=>value==='00000000000000000000000000000000'));assert.equal(row.cores[row.localOwner===1?1:0],'00000000000000000000');}
 assert.equal(fixture.roles[0].cores[0],cppCores('host',manifest)[0].toString('hex'));
});
