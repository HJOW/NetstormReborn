// CPP 길드/요청 writer6사례와 실제 endl/실패 접두·현재 승인값·일반 reader 결합을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {requiredRootSharedInteger,requiredRootSharedChars} from '../src/root/shared-files-detail.js';

// 실제 메인 파일 장치만 사용한다. renderer에는 Node 객체를 노출하지 않는다.
const {RootSharedGuildStorage}=createRequire(import.meta.url)('../main/root-shared-guild-storage.js');
// 실제 CPP 전체 파일 출력과 출처다.
const fixture=fs.readFileSync(new URL('./fixtures/root-shared-guild-storage-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-shared-guild-storage-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 자기 소유 임시 루트만 생성/정리하며 생성자는 실제 사용자 폴더를 만들지 않는다.
function scene(t,options={}) { const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-guild-storage-')),user=path.join(root,'user'),storage=new RootSharedGuildStorage(path.join(root,'cwd'),path.join(root,'data'),user,{platform:'win32',...options});t.after(()=>{const absolute=path.resolve(root);if(!absolute.startsWith(path.resolve(os.tmpdir())+path.sep)||!path.basename(absolute).startsWith('netstorm-guild-storage-'))throw new Error('검사 길드 임시 루트 정리 경계');fs.rmSync(absolute,{recursive:true,force:true});});return{root,user,storage,file:(name)=>path.join(user,'Saves',name)}; }

test('CPP 길드/요청 writer6사례의 signed DWORD·첫NUL/UTF-8·공백/endl 전체 BYTE가 같다',(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,6);const s=scene(t);assert.equal(fs.existsSync(s.user),false);const guildCases=[[],[{recruiting:0xffffffff,name:'Alpha',password:'secret',members:[0,0xffffffff,0x80000000,0x7fffffff,77,77]},{recruiting:2,name:'한 글',password:'공백 암호',members:[42]}],[{recruiting:1,name:'Name\0Tail',password:'',members:[]}]],requestCases=[[],[{guild:'Alpha',playerName:'Player',subscriber:0xffffffff,approved:0xffffffff},{guild:'한 글',playerName:'사제',subscriber:0x80000000,approved:2}],[{guild:'A\0later',playerName:'P\0tail',subscriber:0,approved:1}]];
    // 현재 순서/중복/공백을 그대로 실제 파일에 쓰며 각 전체 결과만 CPP와 비교한다.
    for(const row of rows){if(row[0]==='guild')s.storage.saveGuilds(guildCases[Number(row[1])]);else s.storage.saveGuildRequests(requestCases[Number(row[1])]);const actual=fs.readFileSync(s.file(row[0]==='guild'?'guild.txt':'guildreq.txt'));assert.equal(actual.toString('hex'),row[2],row[0]+'/'+row[1]);}assert.equal(fs.existsSync(path.join(s.root,'cwd')),false);
});

test('전체 저장소는 같은 일반 writer/사용자 우선 reader와 공통 추출을 공유한다',(t)=>{
    const s=scene(t);s.storage.saveBlacklist([0xffffffff]);s.storage.saveGuilds([{recruiting:1,name:'Alpha',password:'pass',members:[42,42]}]);assert.equal(s.storage.dataFile('guild.txt'),s.file('guild.txt'));const input=s.storage.openWorking('guild.txt');try{assert.equal(requiredRootSharedInteger(input),1);assert.equal(requiredRootSharedInteger(input),1);assert.equal(Buffer.from(requiredRootSharedChars(input,32)).toString(),'Alpha');assert.equal(Buffer.from(requiredRootSharedChars(input,32)).toString(),'pass');assert.equal(requiredRootSharedInteger(input),2);assert.equal(requiredRootSharedInteger(input),42);assert.equal(requiredRootSharedInteger(input),42);}finally{input.close();}assert.equal(fs.readFileSync(s.file('blacklist.txt'),'utf8'),'-1\r\n');
});

test('요청 첫 줄 endl 뒤 현재 승인DWORD를 읽고 정확한 두 줄/실제 flush 순서를 유지한다',(t)=>{
    const request={guild:'A',playerName:'P',subscriber:42,approved:1},calls=[],s=scene(t,{fs:{...fs,writeSync:(fd,bytes,at,length)=>{calls.push(Buffer.from(bytes.subarray(at,at+length)).toString());const written=fs.writeSync(fd,bytes,at,length);if(calls.length===2)request.approved=7;return written;}}});s.storage.saveGuildRequests([request]);assert.deepEqual(calls,['1\r\n','A P 42\r\n',' 7\r\n']);assert.equal(fs.readFileSync(s.file('guildreq.txt'),'utf8'),'1\r\nA P 42\r\n 7\r\n');
});

test('범위/쓰기/open 실패는 이미 작성한 접두·필드 조회·반납을 보존한다',(t)=>{
    const s=scene(t);assert.throws(()=>s.storage.saveGuilds([{recruiting:1,name:'Alpha',password:'secret',members:{length:0x100000000}}]),/DWORD/u);assert.equal(fs.readFileSync(s.file('guild.txt'),'utf8'),'1\r\n1 Alpha secret ');let writes=0,closed=0,approved=0;const failed=scene(t,{fs:{...fs,writeSync:()=>{writes++;throw new Error('write IO');},closeSync:(fd)=>{closed++;fs.closeSync(fd);}}});failed.storage.saveGuildRequests([{guild:'A',playerName:'P',subscriber:42,get approved(){approved++;return 3;}}]);assert.equal(writes,1);assert.equal(approved,1);assert.equal(closed,1);const missing=scene(t,{fs:{...fs,openSync:()=>{throw new Error('open IO');}}});assert.doesNotThrow(()=>missing.storage.saveGuildRequests([{guild:'A',playerName:'P',subscriber:0,approved:2}]));assert.throws(()=>missing.storage.saveGuilds({length:0x100000000}),/DWORD/u);
});
