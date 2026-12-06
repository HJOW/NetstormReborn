// 실제 CPP 자산/장기 공통 삭제 부모를 동일한 공개 입력과 Root/SP로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {realCaptureAssets} from '../../webpj/tests/capture-assets-support.mjs';
import {GameAssets} from '../../webpj/www/assets/game-assets.js';
import {buildTypeRecords} from '../../webpj/www/assets/type-flags.js';
import {FrameCodeTable} from '../../webpj/www/assets/terrain-tiles.js';
import {RawSurfaceStorage} from '../../webpj/www/core/raw-surface-storage.js';
import {FortSerializationGlobals} from '../../webpj/www/core/fort-serialization-globals.js';
import {GameRandom} from '../../webpj/www/core/random.js';
import {ScrambledSpStore} from '../../webpj/www/core/sp-store.js';
// 실제 CPP 공개 getter/삭제의 관측 행을 보존한다.
const file=process.env.NETSTORM_VIRTUAL_OWNER_ORACLE||new URL('./fixtures/virtual-owner-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_VIRTUAL_OWNER_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8'),encode=value=>value?Buffer.from(value).toString('hex'):'-';
// 실제 최초 GameAssets와 같은 로딩 순서를 사용한다.
const real=realCaptureAssets(),assets=new GameAssets(real.table,real.database);
// 실제188개 TYPE/프레임/셰이프와 선택한 Source를 연결한다.
function storage(source=assets){const types=buildTypeRecords(assets.typeTable.definitions),frames=types.map(()=>new FrameCodeTable([]));for(const type of assets.types())frames[70+type.block]=FrameCodeTable.fromDefinition(type.definition); // 실제116블록을 보존한다.
 return new RawSurfaceStorage(types,frames,real.shapes,{source});}
// 선택된 첫 예외만 관찰한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 원문 DWORD/float32 입력/출력 비트다.
const put=(raw,at,value)=>new DataView(raw.buffer,raw.byteOffset+at,4).setUint32(0,value,true),bits=value=>{const raw=new DataView(new ArrayBuffer(4));raw.setFloat32(0,value,true);return raw.getUint32(0,true);};
// 실제 Source/SP/현재 장치와 장기 owner를 새로 소유한다.
function scene(mode){const owner=storage(mode==='noSource'?null:assets),globals=new FortSerializationGlobals(),random=new GameRandom(0x12345678),s={owner,globals,random,mode,trace:'',selected:0,local:1,editor:{value:0}},sp=new ScrambledSpStore(random,()=>{s.trace+='seed;';return 0x13579bdf;});s.sp=sp;if(mode!=='noNative')owner.bindTransmissionDevices({broadcast:()=>{s.trace+='unexpected transport;';throw new Error('unexpected transport');},connected:()=>{s.trace+='unexpected connected;';throw new Error('unexpected connected');},send:()=>{s.trace+='unexpected send;';throw new Error('unexpected send');}});owner.bindDisplayDevices({view:()=>{s.trace+='view;';if(mode==='viewThrows')throw new Error('view stopped');return {cameraX:32,cameraY:64,zoom:65536,viewport:{left:0,top:0,right:1024,bottom:768}};},suppressed:()=>{throw new Error('unselected display suppression');},invalidate:()=>{throw new Error('unselected invalidate');}});owner.bindDisplayDiagnostics({value:null},(expression,file,line)=>{s.trace+=`assert:${expression}:${file}:${line};`;throw new Error('unselected assertion');});owner.bindGraphTrace((level,text)=>{s.trace+=`log:${level}:${text};`;});
 const reward=capture(()=>{if(mode!=='noSp')owner.bindRewardDevices({sp,editor:s.editor,refreshSp:()=>{s.trace+='refresh;';if(mode==='refreshThrows')throw new Error('refresh stopped');},creditWallet:(player,amount)=>{s.trace+=`wallet:${player}:${amount};`;if(mode==='walletThrows')throw new Error('wallet stopped');}});}),process=capture(()=>{if(mode!=='noProcess')owner.bindProcessDevices({selected:()=>{s.trace+=`select:${s.selected};`;return s.selected;},clearSelection:()=>{s.trace+='clear;';if(mode==='clearThrows')throw new Error('clear stopped');if(mode!=='clearNoOp')s.selected=0;}});}),post=capture(()=>{if(mode!=='noPost')owner.bindPostPopDevices({aiNotice:(player,sid,added)=>{s.trace+=`ai:${player}:${sid}:${Number(added)};`;if(mode==='aiThrows')throw new Error('ai stopped');},localOwner:()=>{s.trace+=`local:${s.local};`;return s.local;},recheckSelection:()=>{throw new Error('unselected recheck');}});}),deletion=capture(()=>{if(mode!=='noDeletion')owner.bindDeletionDevices({unitLost:sid=>{s.trace+=`sound:${sid};`;if(mode==='soundThrows')throw new Error('sound stopped');if(mode==='soundMoves'){const raw=owner.pool.allocated(sid);raw[10]=101;put(raw,14,bits(2.5));put(raw,18,bits(3.75));globals.loadingDepth=0x80000000;}},rememberPlacement:(x,y,type)=>{s.trace+=`remember:${x}:${y}:${type};`;if(mode==='rememberThrows')throw new Error('remember stopped');}});});s.binding=[reward,process,post,deletion].map(encode).join(',');if(mode!=='noGlobals')owner.bindSerializationGlobals(globals);owner.enablePatchDestroyDiagnostics();owner.gameAux.refundPercent=37;owner.gameAux.resourcePool=100;owner.gameAux.priestType=0xffffffff;return s;}

// 실제 장기 가상 삭제와 공통 부모를 같은 Pool/Graph/TYPE/현재 owner로 실행한다.
test('CPP 장기 가상 삭제 getter와 현재 다리 거부/공통 Root 및 오류 시점',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);assert.equal(rows.length,20);
 // 실제 성공/거부와 최초 자산 비용의 소비가 관측 자료에 도달했는지 확인한다.
 const normal=rows.find(row=>row[0]==='normal'),solid=rows.find(row=>row[0]==='solid'),small=rows.find(row=>row[0]==='small');assert.equal(normal[5],'1');assert.equal(normal[7].split(',')[0],'1500');assert.equal(normal.at(-1),'32763');assert.equal(solid[5],'0');assert.equal(solid.at(-1),'32762');assert.equal(small[5],'1');
 for(const [mode,first,eager,same,action,result,events,book,graph,rawHex,free] of rows){ // 실제 독립 입력만 구성하고 관측 결과는 합성하지 않는다.
  const s=scene(['noNative','noSp','noSource','viewThrows'].includes(mode)?mode:'normal'),owner=s.owner;try{
   for(const type of [82,100])Object.assign(owner.types[type],{name:'root',flags1:0,flags2:0,footX:1,footY:1,group:0,cost:-555}); // 최초 자산 비용과 별도인 현재 TYPE다.
   const frames=[{side:72,variant:65,number:0,flags:mode==='notSolid'?0:0x40}];owner.frames[82]=new FrameCodeTable(frames);owner.codes[82]=frames;Object.assign(owner.graph.records[0],{surfaces:['small','smallBadFrame'].includes(mode)?4:5,inUse:1,reserved:13});Object.assign(owner.graph.records[254],{surfaces:0x7dfd,inUse:0x7dfd,reserved:17});
   const sid=owner.pool.allocate(),raw=owner.pool.allocated(sid),bridge=!['normal','noNative','noSp','noSource','viewThrows'].includes(mode);put(raw,0,bridge?0x5034c8:0x501dd0);raw[10]=bridge?82:100;raw[11]=4;raw[34]=1;put(raw,14,bits(20));put(raw,18,bits(21));if(mode==='editorHigh')s.editor.value=0x80000000;if(mode==='bossFalse')owner.authority.boss=false;if(mode==='abstract')raw[40]=1;if(mode==='buried')raw[40]=8;if(mode==='invalidGraph')raw[30]=254;if(['invalidFrame','smallBadFrame'].includes(mode))put(raw,36,999);owner.postPopState.totalCost=2000;owner.postPopState.localCounts()[82]=owner.postPopState.localCounts()[100]=10;owner.postPopState.globalCounts()[82]=owner.postPopState.globalCounts()[100]=20;s.trace='';let body;const firstError=capture(()=>{body=owner.virtualDestroy;});const construction=s.trace;s.trace='';let returned=false,identical=false,actionError='';
   if(body){identical=body===owner.virtualDestroy;if(mode==='frameSnapshot')owner.frames[82]=new FrameCodeTable([{side:72,variant:65,number:0,flags:0}]);if(mode==='editorChanges')s.editor.value=0xffffffff;if(mode==='bossChanges')owner.authority.boss=false;if(mode==='prepared')owner.acquirePrepared().release();if(mode==='general')owner.acquire().release();if(mode!=='noSource')actionError=capture(()=>{returned=body.destroy(sid,0x02200010,owner.commonDeletion.hooks());});}
   const record=owner.graph.records[0];assert.deepEqual([firstError,construction,Number(identical),actionError,Number(returned),s.trace,[owner.postPopState.totalCost,owner.postPopState.localCounts()[82],owner.postPopState.localCounts()[100],owner.postPopState.globalCounts()[82],owner.postPopState.globalCounts()[100]].join(','),[record.surfaces,record.inUse,record.reserved].join(','),Buffer.from(owner.pool.slot(sid)).toString('hex'),owner.pool.freeCount],[decode(first),decode(eager),Number(same),decode(action),Number(result),decode(events),book,graph,rawHex,Number(free)],mode);
  }finally{owner.dispose();}
 }
});
