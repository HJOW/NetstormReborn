// 공개 CPP 공통 삭제의 공유 전역/실제 SP와 최초 비용 view를 독립 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {RawGraph} from '../../webpj/www/core/raw-graph.js';
import {TypeFlag1} from '../../webpj/www/assets/type-flags.js';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {SquidUnpop} from '../../webpj/www/core/squid-unpop.js';
import {RawSquidDestroy} from '../../webpj/www/core/squid-destroy.js';
import {SquidPostPopState} from '../../webpj/www/core/squid-postpop-state.js';
import {SquidDeletionState,SquidDestroyLifecycle,SQUID_DELETION_EFFECT} from '../../webpj/www/core/squid-destroy-lifecycle.js';
import {SquidRewardState,SquidReward} from '../../webpj/www/core/squid-reward.js';
import {GameRandom} from '../../webpj/www/core/random.js';
import {ScrambledSpStore} from '../../webpj/www/core/sp-store.js';
// 새 수집도 원문 BYTE/출처 해시를 적용한다.
const file=process.env.NETSTORM_DELETION_GLOBALS_ORACLE||new URL('./fixtures/deletion-globals-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_DELETION_GLOBALS_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8');
// 실제 첫 예외만 기록하며 선행 쓰기는 유지한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 원시 입력/float32 출력 비트다.
const put=(raw,at,value)=>new DataView(raw.buffer,raw.byteOffset+at,4).setUint32(0,value,true),floatBits=value=>{const raw=new DataView(new ArrayBuffer(4));raw.setFloat32(0,value,true);return raw.getUint32(0,true);};
// 실제 같은 Root/Pool/장부·현재 전역을 구성한다.
function input(){const pool=new SidPool(),types=Array.from({length:188},()=>({})),loaded=Array.from({length:188},()=>({}));types[70]={name:'root',cost:1000,group:0};types[71].cost=750;types[71].group=0;loaded[70].cost=100;loaded[71].cost=75;const hash=new SquidHash(),spots=new Uint8Array(65536),unpop=new SquidUnpop(pool,hash,spots),destroy=new RawSquidDestroy(pool,unpop,types),book=new SquidPostPopState(),state=new SquidDeletionState(),s={pool,types,loaded,hash,spots,unpop,destroy,book,state,local:1,loading:{value:0},fort:{value:false},silent:{value:0xffffffff},special:{value:157},replacement:{value:162},large:{value:162},suppressed:false,trace:''},sid=pool.allocate(),raw=pool.allocated(sid);s.sid=sid;put(raw,0,0x501dd0);raw[10]=70;raw[11]=4;raw[34]=1;put(raw,14,floatBits(20.25));put(raw,18,floatBits(21.5));book.localOwner=1;book.totalCost=2000;book.localCounts()[70]=book.localCounts()[71]=10;book.globalCounts()[70]=book.globalCounts()[71]=20;state.sharedLoadingDepth=s.loading;state.sharedFortMode=s.fort;state.sharedSilentType=s.silent;state.sharedSpecialSurfaceType=s.special;state.sharedReplacementSurfaceType=s.replacement;state.sharedLargeSurfaceType=s.large;book.sharedSuppressed=()=>s.suppressed;s.diagnostics=()=>({assertion:(expression,file,line)=>{s.trace+=`${expression}:${file}:${line};`;},trace:(level,text)=>{s.trace+=`log:${level}:${text};`;},loadedCostTypes:s.loaded});s.hex=()=>Buffer.from(pool.slot(sid)).toString('hex');return s;}

test('CPP 공유 억제/소리는 실제 환불/SP 효과 뒤 현재 전역·좌표·최초 비용을 소비한다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 // 실제 Native 정상 사례가 logger/실제 wallet·SP/소리/반납까지 도달했는지 관측 자체도 확인한다.
 const positive=rows.find(row=>row[0]==='global'&&row[1]==='1'&&row[2]==='normal');assert.equal(positive[3],'-');assert.match(decode(positive[4]),/wallet:1:40;refresh;/);assert.match(decode(positive[4]),/effect:2;/);
 const costPositive=rows.find(row=>row[0]==='cost'&&row[1]==='1'&&row[2]==='normal');assert.equal(costPositive[3],'-');assert.equal(costPositive[4],'1900');

 for(const [,native,mode,error,events,loading,fort,silent,suppressed,x,y,cost,counts,spBits,rng,resource,calls,pre,post,free,rawHex] of rows.filter(row=>row[0]==='global')){ // 실제 SP와 Root를 매 사례마다 독립 소유한다.
  const s=input();if(mode==='localHighLoss')s.local=0x10001;if(mode==='loadingHigh')s.loading.value=0x80000000;if(mode==='fortTrue')s.fort.value=true;if(mode==='silentEqual')s.silent.value=70;if(mode==='silentHigh')s.silent.value=0x10046;if(mode==='sharedSuppressed'||mode==='sharedSuppressedClears')s.suppressed=true;const diag=s.diagnostics();if(Number(native))s.destroy.bindPatchDiagnostics(diag);if(mode==='diagContainerMutates')diag.loadedCostTypes=[];const random=new GameRandom(0x12345678),sp=new ScrambledSpStore(random,()=>0x13579bdf);sp.set(1,0x42c80000);const rewards=new SquidRewardState();rewards.percent=40;const reward=new SquidReward(s.pool,s.types,s.book,rewards,sp,{refreshSp:()=>{s.trace+='refresh;';if(mode==='refreshLoading')s.loading.value=0x80000000;if(mode==='refreshFort')s.fort.value=true;if(mode==='refreshSilent')s.silent.value=70;if(mode==='costShift')s.loaded[70].cost=200;if(mode==='refreshStop')throw new Error('refresh stopped');}});reward.bindCurrentTypes(s.types);reward.bindLoadedCosts(s.loaded);reward.bindPatchWallet((owner,amount)=>{s.trace+=`wallet:${owner}:${amount};`;if(mode==='suppressAfterWallet')s.suppressed=true;if(mode==='walletOwnerShift'){s.pool.allocated(s.sid)[34]=2;s.local=2;}if(mode==='walletStop')throw new Error('wallet stopped');});
  const body=new SquidDestroyLifecycle(s.pool,s.types,s.book,s.state,s.destroy,{localOwner:()=>{s.trace+=`local:${s.local};`;return s.local;},selectedRaw:()=>{if(mode==='sharedSuppressedClears')s.suppressed=false;return 0;},emit:event=>{s.trace+=`effect:${event.effect===SQUID_DELETION_EFFECT.unitLostSound?2:event.effect===SQUID_DELETION_EFFECT.refund?1:0};`;if(event.effect!==SQUID_DELETION_EFFECT.unitLostSound)throw new Error('unselected UI/refund event');if(mode==='soundMoves'){s.loading.value=0x80000000;const raw=s.pool.allocated(s.sid);raw[10]=71;put(raw,14,floatBits(2.5));put(raw,18,floatBits(3.75));}},forward:()=>{throw new Error('unselected forward');}},null,reward),caught=capture(()=>s.destroy.destroy(s.sid,0x02010010,body.hooks()));
  assert.deepEqual([caught,s.trace,s.loading.value,Number(s.fort.value),s.silent.value,Number(s.suppressed),floatBits(s.state.readLostX()),floatBits(s.state.readLostY()),s.book.totalCost,[s.book.localCounts()[70],s.book.localCounts()[71],s.book.globalCounts()[70],s.book.globalCounts()[71]].join(','),sp.get(1),random.state,rewards.currentGeyserPool(),reward.virtualCountCalls,s.destroy.preDepth,s.destroy.postDepth,s.pool.freeCount,s.hex()],[decode(error),decode(events),Number(loading),Number(fort),Number(silent),Number(suppressed),Number(x),Number(y),Number(cost),counts,Number(spBits),Number(rng),Number(resource),Number(calls),Number(pre),Number(post),Number(free),rawHex],native+'/'+mode);
 }
});

test('CPP post 비용은 현재 view/진단 값 복사·재결합과 실패 뒤 부분 상태를 보존한다',()=>{
 for(const [,native,mode,error,cost,pre,post,free,rawHex] of rows.filter(row=>row[0]==='cost')){ // 경제 효과를 선택하지 않는 실제 Root의 post 지점을 비교한다.
  const s=input();if(mode==='empty')s.loaded.length=0;if(mode==='short')s.loaded.length=10;if(mode==='nan')s.loaded[70].cost=NaN;if(mode==='infinite')s.loaded[70].cost=Infinity;if(mode==='overflow')s.loaded[70].cost=2147483648;if(mode==='negative')s.loaded[70].cost=-123.75;const diag=s.diagnostics();if(Number(native))s.destroy.bindPatchDiagnostics(diag);if(mode==='mutatedContainer')diag.loadedCostTypes=[];const body=new SquidDestroyLifecycle(s.pool,s.types,s.book,s.state,s.destroy,{emit:()=>{throw new Error('unselected effect');},forward:()=>{throw new Error('unselected forward');}}),api=body.hooks(),emit=api.emit,alternate=s.types.map(type=>({...type}));alternate[70].cost=222.5;api.emit=event=>{emit(event);if(event.effect==='preDestroy'&&Number(native)&&mode==='rebind')s.destroy.bindPatchDiagnostics({loadedCostTypes:alternate});};const caught=capture(()=>s.destroy.destroy(s.sid,0x02200010,api));assert.deepEqual([caught,s.book.totalCost,s.destroy.preDepth,s.destroy.postDepth,s.pool.freeCount,s.hex()],[decode(error),Number(cost),Number(pre),Number(post),Number(free),rawHex],native+'/'+mode);
 }
});

test('CPP 공유 상태는 기존 fallback BYTE와 다른 현재 전체 DWORD를 읽는다',()=>{
 for(const [,value,loading,fort,silent,special,replacement,large] of rows.filter(row=>row[0]==='state')){ // 실제 같은 box를 바꾸고 공개 getter만 조회한다.
  const s=input();s.loading.value=s.silent.value=s.special.value=s.replacement.value=s.large.value=Number(value);s.fort.value=Number(value)!==0;assert.deepEqual([Number(s.state.readLoadingSuppressed()),Number(s.state.readFortSuppressed()),s.state.readSilentType(),s.state.readSpecialSurfaceType(),s.state.readReplacementSurfaceType(),s.state.readLargeSurfaceType()],[loading,fort,silent,special,replacement,large].map(Number),value);
 }
});

// 명시 검증의 Native 무효과 관문과 typed의 기존 SID 검사를 실제 공개 API로 비교한다.
test('CPP Native 명시 검증은 현재 SID/비용 조회를 앞당기지 않는다',()=>{
 for(const [,native,method,sid,error,events,cost,pre,post] of rows.filter(row=>row[0]==='validate')){ // 예약/물리 밖 SID를 실제 두 공개 검증에 공급한다.
  const s=input();if(Number(native))s.destroy.bindPatchDiagnostics(s.diagnostics());const body=new SquidDestroyLifecycle(s.pool,s.types,s.book,s.state,s.destroy,{}),caught=capture(()=>method==='pre'?body.validatePre(Number(sid),0):body.validatePost(Number(sid),0));assert.deepEqual([Number(Boolean(caught)),s.trace,s.book.totalCost,s.destroy.preDepth,s.destroy.postDepth],[Number(error),decode(events),Number(cost),Number(pre),Number(post)],native+'/'+method+'/'+sid);
 }
});

// 실제 Graph의 현재 H 치환은 같은 전체 TYPE를 비교하고 선택된 대체 번호만 BYTE 범위를 요구한다.
test('CPP Graph의 공유 H 치환은 현재 전체 TYPE와 대체 BYTE 범위·빈 머리 자연 반환을 유지한다',()=>{
 // 정상 H 치환이 좌표 선검사를 넘어 실제 반납까지 도달하고, 범위 실패도 그 H 분기에 도달했음을 확인한다.
 const positive=rows.find(row=>row[0]==='graph'&&row[1]==='1'&&row[2]==='valid'),range=rows.find(row=>row[0]==='graph'&&row[1]==='1'&&row[2]==='tooLarge');assert.equal(positive[3],'-');assert.deepEqual(positive.slice(4,8),['1900','0','0','32763']);assert.equal(decode(range[3]),'삭제 Graph의 현재 대체 TYPE BYTE 범위');
 for(const [,native,mode,error,cost,pre,post,free,rawHex,records] of rows.filter(row=>row[0]==='graph')){ // 실제 해시/spot과 Graph를 같은 Pool에 연결한다.
  const s=input();put(s.pool.allocated(s.sid),14,floatBits(20));put(s.pool.allocated(s.sid),18,floatBits(21));s.types[70].flags1=TypeFlag1.surface;s.types[70].footX=s.types[70].footY=1;s.types[71].footX=s.types[71].footY=3;s.special.value=mode==='specialHigh'?0x10046:70;s.replacement.value=mode==='valid'?71:256;s.large.value=71;const frames=Array.from({length:188},()=>[]);frames[70]=[{side:mode==='notH'?71:72,variant:65,number:0,flags:0}];frames[71]=[{side:72,variant:65,number:0,flags:0}];const graph=new RawGraph(s.pool,s.hash,s.spots,s.types,frames);s.book.graphsEnabled=true;if(Number(native))s.destroy.bindPatchDiagnostics(s.diagnostics());const body=new SquidDestroyLifecycle(s.pool,s.types,s.book,s.state,s.destroy,{emit:()=>{throw new Error('unselected graph effect');},forward:()=>{throw new Error('unselected graph forward');}},graph),caught=capture(()=>s.destroy.destroy(s.sid,0x00200010,body.hooks()));assert.deepEqual([caught,s.book.totalCost,s.destroy.preDepth,s.destroy.postDepth,s.pool.freeCount,s.hex(),graph.records().map(row=>`${row.surfaces},${row.inUse},${row.reserved};`).join('')],[decode(error),Number(cost),Number(pre),Number(post),Number(free),rawHex,records],native+'/'+mode);
 }
});
