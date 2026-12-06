// 공개 CPP Gump/Depend Native 현재 필드·실제 공장/가상 삭제 경계를 독립 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {SquidUnpop} from '../../webpj/www/core/squid-unpop.js';
import {SquidFactory} from '../../webpj/www/core/squid-factory.js';
import {RawSquidDestroy} from '../../webpj/www/core/squid-destroy.js';
import {GumpFormHost} from '../../webpj/www/core/gump-form-host.js';
import {DependFormHost} from '../../webpj/www/core/depend-form-host.js';
import {ContentFormHost} from '../../webpj/www/core/content-form-host.js';
import {ContentFormLifetime,ContentLifetimeState} from '../../webpj/www/core/content-form-lifetime.js';
import {typeConstructorAddress} from '../../webpj/www/core/squid-constructors.js';
// 새 관측의 원문 BYTE/출처도 같은 해시 검증을 거친다.
const file=process.env.NETSTORM_NATIVE_FORM_OWNERS_ORACLE||new URL('./fixtures/native-form-owners-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_NATIVE_FORM_OWNERS_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8');
// 첫 예외만 기록하고 이미 끝난 효과는 보존한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 실제 할당 입력의 지정 폭만 쓴다.
function put(raw,at,value,width=4){for(let i=0;i<width;i++)raw[at+i]=(value>>>(8*i))&255;}
// 같은 공개 제품 물리/공장/삭제기를 소유하며 기대 출력/가상 개수는 만들지 않는다.
function input(){const pool=new SidPool(),types=Array.from({length:188},(_,type)=>({constructorAddress:[1,2,3,6].includes(type)?typeConstructorAddress(type):0})),hash=new SquidHash(),unpop=new SquidUnpop(pool,hash,new Uint8Array(65536)),factory=new SquidFactory(pool,types,{unpop}),destroy=new RawSquidDestroy(pool,unpop,types),state={pool,types,hash,unpop,factory,destroy,trace:''};factory.bindDiagnostics({types,assertion:(expression,file,line)=>{state.trace+=`${expression}:${file}:${line};`;},detail:text=>{state.trace+=`detail:${text};`;}});state.fallback=()=>({selected:()=>{state.trace+='word;';return 0x1234;},selectedRaw:()=>{state.trace+='raw;';return 0xf1234567;},emit:()=>{state.trace+='fallback;';throw new Error('selected fallback');}});state.slot=(table,type=70)=>{const sid=pool.allocate(),raw=pool.allocated(sid);put(raw,0,table);raw[10]=type;raw[11]=4;return sid;};state.hex=sid=>Buffer.from(pool.slot(sid)).toString('hex');return state;}

test('CPP Gump 현재 장치 결합은 함수 누락·교체와 같은 전체 TYPE owner를 보존한다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 for(const [,mode,first,second,current,effects] of rows.filter(row=>row[0]==='gumpBind')){ // getter 값은 등록 뒤 바뀌며 바인딩은 이를 읽지 않는다.
  const s=input(),body=new GumpFormHost(s.pool,s.factory,s.types,s.destroy,{fallback:s.fallback()});let type=3,next=0xf123abcd;const error=capture(()=>body.bindCurrent(()=>type,mode==='missing'?null:()=>{s.trace+='destroy;';throw new Error('selected destroy');}));let again='';if(mode==='rebind'||mode==='failedRebind')again=capture(()=>body.bindCurrent(()=>next,mode==='failedRebind'?null:()=>{s.trace+='next;';throw new Error('selected next');}));type=6;assert.deepEqual([error,again,body.currentType(),s.trace],[decode(first),decode(second),Number(current),decode(effects)],mode);
 }
});

test('CPP Native Gump Create/Take는 같은 공장의 현재 전체 TYPE/생성자와 부분 물리를 보존한다',()=>{
 for(const [,action,type,error,result,free,effects,raw] of rows.filter(row=>row[0]==='gumpCreate')){ // 공개 공장 본체가 실제 생성/수신을 수행한다.
  const s=input(),body=new GumpFormHost(s.pool,s.factory,s.types,s.destroy);let current=3;body.bindCurrent(()=>current,()=>{s.trace+='destroy;';throw new Error('selected destroy');});current=Number(type);let sid=0;const caught=capture(()=>{sid=action==='create'?body.create(2):body.take(15000);});assert.deepEqual([Number(Boolean(caught)),sid,s.pool.freeCount,s.trace,s.hex(action==='create'?5:15000)],[Number(error),Number(result),Number(free),decode(effects),raw],action+'/'+type);
 }
});

test('CPP typed/Native Gump 필드는 현재 VT/TYPE·free/예약과 전체 소유 ID·가상 삭제 선택이 같다',()=>{
 for(const [,native,mode,action,error,value,effects,rawHex,free] of rows.filter(row=>row[0]==='gumpField')){ // 현재 물리만 바꾸며 Native 등록이 없으면 기존 typed 검사를 사용한다.
  const s=input(),allocated=s.slot(0x512188,3),raw=s.pool.allocated(allocated);put(raw,16,0x4321,2);put(raw,18,mode==='ownerZero'?0:0x87654321);if(mode==='wrongType')raw[10]=255;if(mode==='wrongVT')put(raw,0,0x501dd0);if(mode==='dead')raw[11]=6;if(mode==='free')s.pool.release(allocated);const sid=mode==='zero'?0:mode==='reserved'?4:allocated,body=new GumpFormHost(s.pool,s.factory,s.types,s.destroy,{notice:(owner,parent)=>{s.trace+=`notice:${owner}:${parent};`;},fallback:s.fallback()});if(Number(native))body.bindCurrent(()=>3,(target,flags)=>{s.trace+=`virtual:${target}:${flags};`;throw new Error('selected virtual');});let result=0;const caught=capture(()=>{if(action==='owner')result=body.owner(sid);if(action==='parent')result=body.parent(sid);if(action==='setOwner')body.setOwner(sid,0xf123abcd);if(action==='notify')body.notify(sid);if(action==='destroy')body.destroy(sid,0x80000010);});assert.deepEqual([Number(Boolean(caught)),result,s.trace,s.hex(sid),s.pool.freeCount],[Number(error),Number(value),decode(effects),rawHex,Number(free)],native+'/'+mode+'/'+action);
 }
});

test('CPP 세 Form 훅은 최초 함수 값을 소유하고 Native 선택 DWORD를 유지한다',()=>{
 for(const [,kind,present,word,raw,error,effects] of rows.filter(row=>row[0]==='selection')){ // 외부 입력 객체를 바꿔도 생성 시 함수 값은 유지한다.
  const s=input(),fallback=s.fallback(),body=kind==='gump'?new GumpFormHost(s.pool,s.factory,s.types,s.destroy,{fallback}):kind==='content'?new ContentFormLifetime(s.pool,s.types,new ContentFormHost(s.pool,s.types,()=>{s.trace+='notice;';throw new Error('selected content notice');}),s.destroy,new ContentLifetimeState(),{},fallback):new DependFormHost(s.pool,s.destroy,{fallback});fallback.selectedRaw=null;const hooks=body.hooks();let selected=0,full=0;const caught=capture(()=>{if(hooks.selected)selected=hooks.selected();if(hooks.selectedRaw)full=hooks.selectedRaw();});assert.deepEqual([Number(typeof hooks.selectedRaw==='function'),selected,full,caught,s.trace],[Number(present),Number(word),Number(raw),decode(error),decode(effects)],kind);
 }
});

test('CPP Depend Native 가상 삭제/검색 진단 결합은 누락을 등록 전에 거부한다',()=>{
 for(const [,mode,error,effects] of rows.filter(row=>row[0]==='dependBind')){ // 등록 자체로 가상 삭제나 검색 진단을 호출하지 않는다.
  const s=input(),body=new DependFormHost(s.pool,s.destroy),caught=capture(()=>body.bindVirtualDestroy(mode==='missingDestroy'?null:()=>{s.trace+='destroy;';},mode==='missingFind'?null:()=>{s.trace+='find;';}));assert.deepEqual([caught,s.trace],[decode(error),decode(effects)],mode);
 }
});

test('CPP Depend Native/typed는 현재 상대 VT/TYPE·검색/통지 진단·가상 삭제와 모든 물리/깊이가 같다',()=>{
 for(const [,native,mode,action,error,value,effects,watchedHex,watcherHex,formHex,partnerHex,free,pre,post] of rows.filter(row=>row[0]==='depend')){ // 네 실제 슬롯과 공개 호스트로 각 동기 호출을 독립 실행한다.
  const s=input(),watched=s.slot(0x501dd0),watcher=s.slot(0x501dd0),form=s.slot(0x512110,1),partner=s.slot(0x512110,1),raw=s.pool.allocated(form),other=s.pool.allocated(partner);put(raw,16,watched,2);put(raw,18,mode==='noPartner'?0:partner,2);put(raw,20,mode==='watchedField'||mode==='noticeClear'?partner:0,2);put(other,16,watcher,2);put(other,20,form,2);put(s.pool.allocated(watched),6,form,2);put(s.pool.allocated(watcher),6,partner,2);if(mode==='partnerAsset'){put(other,0,0x501dd0);put(other,14,0x2345,2);}if(mode==='partnerUnknown')put(other,0,0x12345678);if(mode==='wrongType')raw[10]=2;if(mode==='wrongVT')put(raw,0,0x512188);if(mode==='candidateAsset')raw[10]=70;if(mode==='watchedForm')s.pool.allocated(watched)[10]=2;if(mode==='watchedDead')s.pool.allocated(watched)[11]=6;let current=mode==='candidateAsset'?70:1;const body=new DependFormHost(s.pool,s.destroy,{notice:(receiver,target,selected)=>{s.trace+=`notice:${receiver}:${target}:${selected};`;if(mode==='noticeClear')put(s.pool.allocated(form),20,0,2);if(mode==='noticeThrow')throw new Error('notice stopped');},fallback:s.fallback()});body.bindCreation(s.factory,()=>current,(expression,file,line)=>{s.trace+=`${expression}:${file}:${line};`;if(mode==='assertThrow')throw new Error('assert stopped');});if(Number(native))body.bindVirtualDestroy((selected,flags)=>{s.trace+=`virtual:${selected}:${flags};`;throw new Error('virtual stopped');},parent=>{s.trace+=`find:${parent};`;if(mode==='findThrow')throw new Error('find stopped');});let result=0;const caught=capture(()=>{if(action==='watcher')result=body.watcher(form);if(action==='has')result=Number(body.has(watched,watcher));if(action==='remove')body.remove(watcher,watched,0x10);if(action==='notify')body.notify(form,watched);if(action==='destroy')body.destroy(form,0x80000010);});assert.deepEqual([Number(Boolean(caught)),result,s.trace,s.hex(watched),s.hex(watcher),s.hex(form),s.hex(partner),s.pool.freeCount,s.destroy.preDepth,s.destroy.postDepth],[Number(error),Number(value),decode(effects),watchedHex,watcherHex,formHex,partnerHex,Number(free),Number(pre),Number(post)],native+'/'+mode+'/'+action);
 }
});

// JS 비트 연산의 signed 표현도 CPP uint32_t 가상 경계와 같은 실제 DWORD로 전달한다.
test('CPP Native 가상 삭제는 signed JS 입력을 같은 unsigned DWORD로 전달한다',()=>{
 for(const [,kind,flags,error,effects,raw] of rows.filter(row=>row[0]==='virtualFlags')){ // 세 비트 패턴을 두 실제 호스트에서 비교한다.
  const s=input(),sid=s.slot(0x512188,3),body=kind==='gump'?new GumpFormHost(s.pool,s.factory,s.types,s.destroy):new DependFormHost(s.pool,s.destroy),destroy=(selected,value)=>{s.trace+=`virtual:${selected}:${value};`;throw new Error('virtual stopped');};if(kind==='gump')body.bindCurrent(()=>3,destroy);else body.bindVirtualDestroy(destroy,()=>{throw new Error('unselected find');});const caught=capture(()=>body.destroy(sid,Number(flags)|0));assert.deepEqual([caught,s.trace,s.hex(sid)],[decode(error),decode(effects),raw],kind+'/'+flags);
 }
});
