// 실제 CPP 공통 Root의 signed 현재 count/포인터·압축 꼬리와 첫 예외 뒤 부분 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {SquidUnpop} from '../../webpj/www/core/squid-unpop.js';
import {RawSquidDestroy} from '../../webpj/www/core/squid-destroy.js';
import {SquidPostPopState} from '../../webpj/www/core/squid-postpop-state.js';
import {SquidDeletionState,SquidDestroyLifecycle} from '../../webpj/www/core/squid-destroy-lifecycle.js';
// 새 관측 BYTE와 최종 출처를 보존하며 기존 fixture를 바꾸지 않는다.
const file=new URL('./fixtures/deletion-lists-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8');
// 실제 선택된 첫 예외만 관찰한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 현재 raw DWORD의 little endian 입력이다.
const put=(raw,at,value)=>new DataView(raw.buffer,raw.byteOffset+at,4).setUint32(0,value,true);
// 실제 두 배열과 현재 count만 소유하며 getter/쓰기의 순서와 횟수를 관찰한다.
class View {
 // 전체 비활성 꼬리를 포함한 두 물리 배열·실제 count와 호출 계수다.
 a; b; count=5; reads=0; capacities=0; storages=0; writes=0; name; mode; scene;
 // 같은 SID와 변형으로 독립 현재 목록을 구성한다.
 constructor(sid,name,mode,scene){this.a=[sid,9,sid,7,sid,999];this.b=[19,sid,23,sid,29,777];this.name=name;this.mode=mode;this.scene=scene;if(mode==='zero')this.count=0;if(mode==='negative')this.count=0xffffffff;if(mode==='minNegative')this.count=0x80000000;if(mode==='maxPositive')this.count=0x7fffffff;if(mode==='short')this.a.length=3;if(mode==='empty'){this.a.length=0;this.count=2;}if(mode==='grow')this.count=3;if(mode==='allDuplicates')for(let i=0;i<5;i++)this.a[i]=sid; // 실제 중복 입력만 바꾼다.
 if(mode==='noDuplicate')this.a=[8,9,10,7,6,999];}
 // 현재 저장소/용량/개수/쓰기 장치를 공개 목록에 연결한다.
 binding(){return {storage:()=>{this.storages++;this.scene.trace+=this.name+'s'+this.storages+';';if(['zero','negative','minNegative','storageThrows'].includes(this.mode)||(this.mode==='secondStorageThrows'&&this.storages===2))throw new Error('storage stopped');return this.mode==='flip'&&this.storages%2===0?this.b:this.a;},capacity:()=>{this.capacities++;this.scene.trace+=this.name+'c;';if(this.mode==='capacityThrows')throw new Error('capacity stopped');return this.mode==='capacityZero'?0:this.a.length;},readCount:()=>{this.reads++;this.scene.trace+=this.name+'r'+this.reads+';';if(this.mode==='countThrows'&&this.reads===2)throw new Error('count stopped');if(this.mode==='shrink'&&this.reads===3)this.count=1;if(this.mode==='grow'&&this.reads===3)this.count=5;return this.count;},writeCount:value=>{this.writes++;this.scene.trace+=this.name+'w:'+value+';';if(this.mode==='writeThrows')throw new Error('write stopped');this.count=value;}};}
 // 최종 관측은 현재 장치를 다시 실행하지 않는다.
 state(){return `${this.count},${this.reads},${this.capacities},${this.storages},${this.writes}:${this.a.map(value=>value+',').join('')}:${this.b.map(value=>value+',').join('')}`;}
}
// 매 행 실제 같은 Pool/Unpop/Root와 세 목록·장부를 새로 소유한다.
function run(native,path,mode){const pool=new SidPool(),types=Array.from({length:188},()=>({})),hash=new SquidHash(),spots=new Uint8Array(65536),destroy=new RawSquidDestroy(pool,new SquidUnpop(pool,hash,spots),types),book=new SquidPostPopState(),state=new SquidDeletionState(),sid=pool.allocate(),raw=pool.allocated(sid),s={trace:''};types[70]={name:'root',cost:1000,group:0,flags1:path==='provider'||path==='all'?0x10000000:0,flags2:path==='provider'?0:0x200};types[71]={cost:750,group:0};put(raw,0,0x501dd0);raw[10]=70;raw[11]=4;raw[34]=1;if(path==='owner')raw[40]=1;book.localOwner=1;book.totalCost=2000;book.localCounts()[70]=10;book.globalCounts()[70]=20;const owner=new View(sid,'o',mode,s),providers=new View(sid,'p',mode,s),factories=new View(sid,'f',mode,s);book.ownerFactories[1].bindCurrent(owner.binding());book.currentProviders().bindCurrent(providers.binding());book.currentFactories().bindCurrent(factories.binding());if(native)destroy.bindPatchDiagnostics({assertion:()=>{throw new Error('unselected assertion');},trace:(level,text)=>{s.trace+='log:'+level+':'+text+';';}});const body=new SquidDestroyLifecycle(pool,types,book,state,destroy,{emit:()=>{throw new Error('unselected effect');},forward:()=>{throw new Error('unselected forward');}});body.bindPatchAiNotice((player,target,removed)=>{s.trace+=`ai:${player}:${target}:${Number(removed)};`;if(mode==='aiSwitch')pool.allocated(sid)[10]=71;if(mode==='aiThrows')throw new Error('ai stopped');});const error=capture(()=>destroy.destroy(sid,0x02200010,body.hooks()));return [error,s.trace,owner.state(),providers.state(),factories.state(),book.totalCost,book.productionDirty,book.localCounts()[70],book.globalCounts()[70],destroy.preDepth,destroy.postDepth,pool.freeCount,Buffer.from(pool.slot(sid)).toString('hex')];}

test('CPP 실제 Native 목록은 signed count·현재 물리·같은 반복 포인터와 압축 꼬리를 보존한다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 // 정상 세 목록이 압축/반납에 도달하고 음수 count는 용량/포인터를 읽지 않는지 오라클 자체도 확인한다.
 const positive=rows.find(row=>row[0]==='1'&&row[1]==='all'&&row[2]==='normal'),negative=rows.find(row=>row[0]==='1'&&row[1]==='all'&&row[2]==='negative'),physical=rows.find(row=>row[0]==='1'&&row[1]==='all'&&row[2]==='maxPositive');assert.equal(positive[3],'-');assert.equal(positive[14],'32763');assert.match(positive[5],/^2,7,0,5,1:9,7,15000,7,15000,999,/);assert.equal(negative[3],'-');assert.match(negative[5],/^4294967295,2,0,0,1:/);assert.equal(decode(physical[3]),'PATCH 삭제 목록의 현재 DWORD 물리 부족');
 for(const [native,path,mode,error,events,owner,providers,factories,...numbers] of rows){ // 모든 Native/typed 입력에서 전체 물리/효과/장부·깊이를 대조한다.
  const expected=[decode(error),decode(events),owner,providers,factories,...numbers.slice(0,-1).map(Number),numbers.at(-1)];assert.deepEqual(run(Number(native),path,mode),expected,native+'/'+path+'/'+mode);
 }
});
