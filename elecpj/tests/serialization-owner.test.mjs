// CPP 공개 직렬화 owner 결합과 같은 현재 loadingDepth/대여 순서를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {RawSurfaceStorage} from '../../webpj/www/core/raw-surface-storage.js';
import {FortSerializationGlobals} from '../../webpj/www/core/fort-serialization-globals.js';
// 최종 새 관측의 원문 BYTE와 해시를 그대로 사용한다.
const file=process.env.NETSTORM_SERIALIZATION_OWNER_ORACLE||new URL('./fixtures/serialization-owner-cpp-20261206.tsv',import.meta.url),bytes=fs.readFileSync(file),metadata=JSON.parse(fs.readFileSync(process.env.NETSTORM_SERIALIZATION_OWNER_METADATA||new URL(file.href+'.json'),'utf8')),rows=bytes.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t')),decode=value=>value==='-'?'':Buffer.from(value,'hex').toString('utf8');
// 첫 오류 뒤 앞선 결합/쓰기를 유지한다.
const capture=work=>{try{work();return '';}catch(cause){return cause.message;}};
// 실제 Source/World 없는 장기 Storage다.
function storage(){const types=Array.from({length:188},()=>({}));return new RawSurfaceStorage(types,types.map(()=>({codes:[]})),types.map(()=>({})));}

test('CPP Storage 직렬화 owner는 같은 현재 DWORD를 빌리고 값/reset·Native 장치를 앞당기지 않는다',()=>{
 assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(rows.length,metadata.rows);
 // 실제 포인터 별칭이 고비트 DWORD를 쓰고 다시 읽는 정상 사례를 확인한다.
 const positive=rows.find(row=>row[0]==='0'&&row[1]==='2147483648'&&row[2]==='normal');assert.equal(positive[4],'-');assert.equal(positive[9],'1');assert.equal(positive[10],'2147483655');
 for(const [native,valueText,mode,before,first,retry,one,writtenRead,globalWritten,alias,two,after,sameError,otherError,others,states] of rows){ // 매 입력은 독립 실제 owner/장기 저장소와 공개 대여를 사용한다.
  const value=Number(valueText),s=storage(),globals=new FortSerializationGlobals(),other=new FortSerializationGlobals();let calls=0,lease;try{if(Number(native))s.bindTransmissionDevices({broadcast:()=>{calls++;throw new Error('unselected broadcast');},connected:()=>{calls++;throw new Error('unselected connection');},send:()=>{calls++;throw new Error('unselected send');}});globals.loadingDepth=value;globals.version=0x12345678;globals.scope=3;globals.ownerSavedMask=0xf123abcd;globals.battleSavedMask=0x81234567;const initial=s.loadingDepth;if(mode==='sameBorrowed')s.bindSerializationGlobals(globals);if(['sameBorrowed','borrowed','retryAfterRelease'].includes(mode))lease=s.acquirePrepared();if(mode==='preparedBefore')s.acquirePrepared().release();if(mode==='generalBefore')s.acquire().release();const caught=capture(()=>{s.bindSerializationGlobals(mode==='null'?null:globals);if(mode==='repeat')s.bindSerializationGlobals(globals);if(mode==='other')s.bindSerializationGlobals(other);if(mode==='nullAfterBound')s.bindSerializationGlobals(null);});let retryCaught='';if(mode==='null')retryCaught=capture(()=>s.bindSerializationGlobals(globals));if(mode==='retryAfterRelease'){lease.release();retryCaught=capture(()=>s.bindSerializationGlobals(globals));}const readOne=s.loadingDepth,written=(value^0xa5a55a5a)>>>0;s.loadingDepth=written;const readWritten=s.loadingDepth,globalAfterWritten=globals.loadingDepth,aliased=Number(globals.loadingDepth===written);globals.loadingDepth=(value+7)>>>0;const readTwo=s.loadingDepth;if(mode==='generalAfterBound')s.acquire().release();if(mode==='preparedAfterBound')s.acquirePrepared().release();const readAfter=s.loadingDepth,sameCaught=capture(()=>s.bindSerializationGlobals(globals)),otherCaught=capture(()=>s.bindSerializationGlobals(other));assert.deepEqual([initial,caught,retryCaught,readOne,readWritten,globalAfterWritten,aliased,readTwo,readAfter,sameCaught,otherCaught,[globals.version,globals.scope,globals.ownerSavedMask,globals.battleSavedMask].join(','),[Number(s.borrowed),s.generation,Number(s.usesNativeTransmissionDevices()),calls].join(',')],[Number(before),decode(first),decode(retry),Number(one),Number(writtenRead),Number(globalWritten),Number(alias),Number(two),Number(after),decode(sameError),decode(otherError),others,states],native+'/'+value+'/'+mode);
  }finally{lease?.release();s.dispose();}
 }
});
