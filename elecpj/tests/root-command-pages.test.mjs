// CPP 명령 페이지46관측과 현재 파일/달력/존·BYTE 소유권을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {RootCommandPage,RootCommandPages} from '../src/root/command-pages.js';
import {createRootConnectionState} from '../src/root/connection-state.js';

// 실제 파일은 메인 경계에서만 열며 renderer에 Node API를 노출하지 않는다.
const {RootSharedFileStorage}=createRequire(import.meta.url)('../main/root-shared-file-storage.js');
// 독립 CPP stdout의 모든 입력/결과 BYTE와 OS 달력 입력 필드다.
const fixture=fs.readFileSync(new URL('./fixtures/root-command-pages-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-command-pages-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t')),bytes=(hex)=>Buffer.from(hex,'hex'),hex=(value)=>Buffer.from(value).toString('hex');
// 독립 임시 디렉터리만 만들고 확인한 자기 소유 경계 안에서 정리한다.
function scene(t,name='case') { const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-pages-js-')),working=path.join(root,name,'cwd'),user=path.join(root,name,'user'),moduleDirectory=path.join(root,'module');fs.mkdirSync(working,{recursive:true});t.after(()=>{const absolute=path.resolve(root);if(!absolute.startsWith(path.resolve(os.tmpdir())+path.sep)||!path.basename(absolute).startsWith('netstorm-pages-js-'))throw new Error('검사 페이지 임시 루트 정리 경계');fs.rmSync(absolute,{recursive:true,force:true});});return{root,working,user,moduleDirectory,storage:new RootSharedFileStorage(working,path.join(root,name,'data'),user,{moduleDirectory,platform:'win32'})}; }
// 실제 binary 입력이며 Windows 텍스트 규칙은 저장소의 명시 stream 장치가 적용한다.
function write(file,value) { fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,value); }

test('CPP 섹션15·겹침/limit 치환17·signed 정수4의 전체 BYTE/NUL tail과 실패가 같다',()=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,46);
    // 모든 기대값은 실제 CPP stdout에서 읽고 동일 입력만 실제 JS 본문에 전달한다.
    for(const row of rows){if(row[0]==='section'){const call=()=>RootCommandPages.section(bytes(row[2]),bytes(row[3]));if(row[4]==='range')assert.throws(call,/범위/u);else assert.equal(hex(call().bytes()),row[5],row[1]+' section');}else if(row[0]==='replace'){const page=new RootCommandPage(bytes(row[2])),call=()=>RootCommandPages.replace(page,bytes(row[3]),bytes(row[4]),Number(row[5]));if(row[6]==='invalid')assert.throws(call,/비어 있지 않은/u);else if(row[6]==='range')assert.throws(call,/범위/u);else call();assert.equal(hex(page.bytes()),row[7],row[1]+' replace');}else if(row[0]==='integer'){const page=new RootCommandPage('{N}/{N}/{N}');RootCommandPages.replaceInteger(page,'{N}',Number(row[1]),1);assert.equal(hex(page.bytes()),row[2],row[1]+' signed');}}
});

test('CPP 실제 파일 Load6·재읽기1은 현재 storage의 CRLF/NUL/CTRL-Z/사용자 우선과 같다',(t)=>{
    // 각 사례는 실제 독립 파일/stream을 사용하며 세 입력 사이에 LF를 합성하지 않는다.
    for(let mode=0;mode<6;mode++){const s=scene(t,String(mode));for(const[name,value]of [['Admin.server','BUNDLED-A'],['Update.server','BUNDLED-U'],['Guild.server','BUNDLED-G']])write(path.join(s.moduleDirectory,'server',name),value);if(mode!==3){write(path.join(s.working,'Admin.server'),mode===1?Buffer.from('pre\0tail'):mode===2?Buffer.from('prefix\x1atail'):'A\r\n');write(path.join(s.working,'Update.server'),mode===2?'한글':'B'.repeat(35));write(path.join(s.working,'Guild.server'),'G');}if(mode===4)write(path.join(s.user,'Saves/Admin.server'),'');const pages=new RootCommandPages(createRootConnectionState(),s.storage);assert.equal(hex(pages.load()),rows.find((row)=>row[0]==='load'&&Number(row[1])===mode)[2],mode+' load');if(mode===5){write(path.join(s.working,'Admin.server'),'new');assert.equal(hex(pages.load()),rows.find((row)=>row[0]==='reload')[1]);}}
});

test('CPP 현재 Expand와 독립 localtime 입력은 asctime19BYTE·현재0/2/50 링크와 같다',()=>{
    const expected=rows.find((row)=>row[0]==='expand');let matched=false;
    // clock 경계 앞/뒤 두 실제 localtime 필드 중 같은 반환을 공급한다. 제품 결과는 복사하지 않는다.
    for(const row of rows.filter((row)=>row[0]==='calendar')){const state=createRootConnectionState();state.challenges[0]=42;state.challenges[2]=7;state.challenges[50]=1;let calls=0;const fields=row.slice(2).map(Number),pages=new RootCommandPages(state,null,{calendar:()=>{calls++;return{weekday:fields[0],month:fields[1],day:fields[2],hour:fields[3],minute:fields[4],second:fields[5]};}}),page=new RootCommandPage('{TIME}|{ZONELIST}|{TIME}');pages.expand(page);assert.equal(calls,1);if(hex(page.bytes())===expected[3])matched=true;assert.ok(pages.zones().includes('herf="cmd:Tell,ZSEND(ADMIN,GETPLAYER,50X1">50</a>'));}assert.equal(matched,true);
});

test('생성/Bind는 IO를 하지 않고 TIME 치환 뒤 현재 존과 선택된 파일 장치만 조회한다',()=>{
    const state=createRootConnectionState();state.challenges[1]=1;let opened=0,clockCalls=0;const hooks={},pages=new RootCommandPages(state,{openWorking:()=>{opened++;throw new Error('selected file IO');}},{calendar:()=>{clockCalls++;state.challenges[1]=0;state.challenges[3]=7;return{weekday:0,month:0,day:1,hour:2,minute:3,second:4};}});pages.bind(hooks);assert.equal(opened,0);assert.equal(clockCalls,0);const page=new RootCommandPage('{TIME}{ZONELIST}');hooks.expandCommandPage(page);assert.equal(clockCalls,1);const output=Buffer.from(page.bytes()).toString();assert.ok(output.startsWith('Sun Jan  1 02:03:04: '));assert.ok(output.includes(',3X1">3</a>'));assert.equal(output.includes(',1X1'),false);assert.throws(()=>hooks.commandTemplates(),/selected file IO/u);assert.equal(opened,1);const noTags=new RootCommandPage('unchanged');pages.expand(noTags);assert.equal(clockCalls,2);assert.equal(Buffer.from(noTags.bytes()).toString(),'unchanged');
});

test('가변 페이지는 raw UTF-8/NUL tail을 소유하고 반환 BYTE와 바인딩을 복제하지 않는다',()=>{
    const input=Buffer.from('한글{X}\0tail'),page=new RootCommandPage(input);input.fill(0);RootCommandPages.replace(page,'{X}','값');assert.deepEqual(Buffer.from(page.bytes()),Buffer.from('한글값\0tail'));const copy=page.bytes();copy.fill(0);assert.notEqual(page.bytes()[0],0);assert.throws(()=>RootCommandPages.replace('text','t','x'),/mutable/u);assert.throws(()=>RootCommandPages.replace(page,'','x'),/비어 있지 않은/u);const invalid=new RootCommandPages(createRootConnectionState(),null,{calendar:()=>({weekday:7})});assert.throws(()=>invalid.time(),/asctime/u);assert.throws(()=>new RootCommandPages(createRootConnectionState(),null,{calendar:null}).time(),/미연결/u);
});
