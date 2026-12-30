// 독립 C++ 세 참가자 12개 실제 MCP 응답과 잘못된 구조 거부를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {gunzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import {parseCppGumpReport,observeJsGumpCounters,compareGumpCounters} from '../tools/gump-report.mjs';
// C++ Gump 보고 자료의 폴더와 manifest이다.
const directory=new URL('./fixtures/cpp-lan-gump-reports-e2396/',import.meta.url),manifest=JSON.parse(fs.readFileSync(new URL('manifest.json',directory),'utf8'));

// MCP 원문 해시를 검증하고 각 응답의 실제 부모와 세 역할의 관측 관계를 읽는다.
test('실제 세 참가자의 12개 보고에서 같은 Uber와 NSInfo를 읽는다',()=>{
 assert.equal(Object.keys(manifest.files).length,12);
 for(const [name,entry] of Object.entries(manifest.files)){ // 원래 각 요청의 압축 해제 바이트만 해석한다.
  const bytes=gunzipSync(fs.readFileSync(new URL(name,directory)));assert.equal(bytes.length,entry.bytes);assert.equal(createHash('sha256').update(bytes).digest('hex'),entry.sha256);
  const value=parseCppGumpReport(bytes.toString('utf8'));assert.equal(value.knowledge,value.nsRoot);assert.equal(value.nsOwned,50);assert.equal(value.chat-value.knowledge,142);
 }
});

// 필드 누락·중복·범위 및 실제 부모 불일치는 정상 관측으로 다루지 않는다.
test('원문 행의 누락과 중복 및 부모 불일치를 거부한다',()=>{
 const text=gunzipSync(fs.readFileSync(new URL('host.fort.report.tsv.gz',directory))).toString('utf8');
 assert.throws(()=>parseCppGumpReport(text.replace(/^raw_nsinfo_owned\t.*\n/mu,'')),/누락/u);
 assert.throws(()=>parseCppGumpReport(text+'raw_nsinfo_owned\t50\n'),/중복/u);
 assert.throws(()=>parseCppGumpReport(text.replace(/^raw_nsinfo\t413\t/mu,'raw_nsinfo\t414\t')),/부모 불일치/u);
 assert.throws(()=>parseCppGumpReport(text.replace(/^RawButtons\t0\t201\t592/mu,'RawButtons\t0\t4294967296\t592')),/범위/u);
});

// 합성 Client 상태를 빌린 어댑터가 수치 차이를 감추지 않는지 검사한다.
test('합성 JS 카운터를 복사해 차이를 보존한다',()=>{
 const state={count:71,serial:166},actual=observeJsGumpCounters({_clientGump:{createState:()=>state}}),expected=parseCppGumpReport(gunzipSync(fs.readFileSync(new URL('host.fort.report.tsv.gz',directory))).toString('utf8'));
 assert.deepEqual(compareGumpCounters(expected,actual),[{field:'count',expected:201,actual:71},{field:'serial',expected:592,actual:166}]);assert.deepEqual(state,{count:71,serial:166});
 assert.throws(()=>observeJsGumpCounters({}),/미연결/u);assert.throws(()=>observeJsGumpCounters({_clientGump:{createState:()=>({count:-1,serial:0})}}),/미연결/u);
});
