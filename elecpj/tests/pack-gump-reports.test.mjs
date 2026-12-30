// 실제 원문에서 합성 수집 봉투를 만들고 파일 쓰기 경계와 대응 검증을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {gunzipSync} from 'node:zlib';
import {packGumpReports} from '../tools/pack-gump-reports.mjs';
// LAN Gump 보고 수집 원문이 있는 fixture 디렉터리이다.
const fixture=new URL('./fixtures/cpp-lan-gump-reports-e2396/',import.meta.url);

// 선택한 네 원문을 세 참가자 각각의 고유 MCP 응답과 CRLF 저장본으로 재구성한다.
test('같은 보고만 새 출력에 보존하고 기존 자료는 덮지 않는다',(t)=>{
 const parent=fs.realpathSync(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-gump-pack-'));t.after(()=>{const actual=fs.realpathSync(root);if(path.dirname(actual)!==parent||!path.basename(actual).startsWith('netstorm-gump-pack-'))throw new Error('시험 임시 루트 불일치');fs.rmSync(actual,{recursive:true,force:true});});
 const source=path.join(root,'source');fs.mkdirSync(source);
 for(const role of ['host','peer','remote']){ // 실제 원문은 입력으로만 읽고 시험 수집 디렉터리만 만든다.
  const folder=path.join(source,role);fs.mkdirSync(folder);const entries=[];let id=0;
  // host, peer, remote 역할별로 압축된 보고 원문을 풀어 수집 봉투 파일을 만든다.
  for(const label of ['fort','roster','begin','settled']){
   const text=gunzipSync(fs.readFileSync(new URL(`${role}.${label}.report.tsv.gz`,fixture))).toString('utf8');entries.push({request:{id:++id,params:{name:'netstorm_report'}},result:{content:[{text}]}});fs.writeFileSync(path.join(folder,label+'.tsv'),text.replace(/\n/gu,'\r\n'));
  }
  fs.writeFileSync(path.join(folder,'mcp.json'),JSON.stringify(entries));
 }
 const output=path.join(root,'out'),manifest=packGumpReports(source,output);assert.equal(Object.keys(manifest.files).length,12);
 assert.throws(()=>packGumpReports(source,output),/이미 있습니다/u);assert.throws(()=>packGumpReports(source,path.join(source,'inner')),/안에는/u);
 fs.appendFileSync(path.join(source,'host','fort.tsv'),'tamper');assert.throws(()=>packGumpReports(source,path.join(root,'bad')),/대응 실패/u);assert.equal(fs.existsSync(path.join(root,'bad')),false);
});
