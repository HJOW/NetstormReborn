// CPP 길드13/요청12 로더·조회5와 실제 저장소/부분 실패·현재 표 결합을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {rootGuildFor,rootGuildName,rootLoadGuilds,rootLoadGuildRequests} from '../src/root/shared-guild-files.js';

// 전체 실제 메인 저장소와 같은 사용자 우선 reader를 사용한다.
const {RootSharedGuildStorage}=createRequire(import.meta.url)('../main/root-shared-guild-storage.js');
// CPP의 독립 파일/논리 컨테이너 출력과 원천이다.
const fixture=fs.readFileSync(new URL('./fixtures/root-shared-guild-files-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-shared-guild-files-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 독립 임시 루트만 소유/정리하며 실제 표/장치를 같은 owner 참조에 둔다.
function scene(t,kind=false,options={}) { const directory=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-guild-files-')),working=path.join(directory,'cwd'),user=path.join(directory,'user');fs.mkdirSync(working);t.after(()=>{const absolute=path.resolve(directory);if(!absolute.startsWith(path.resolve(os.tmpdir())+path.sep)||!path.basename(absolute).startsWith('netstorm-guild-files-'))throw new Error('검사 길드 입력 임시 루트 정리 경계');fs.rmSync(absolute,{recursive:true,force:true});});return{directory,working,user,_storage:new RootSharedGuildStorage(working,path.join(directory,'data'),user,{platform:'win32',...options}),_tables:{blockedSubscribers:[77],guilds:kind?[{recruiting:1,name:'A',password:'pass',members:[42]},{recruiting:0,name:'B',password:'pass',members:[99]}]:[{recruiting:1,name:'Sentinel',password:'keep',members:[11]}],guildRequests:[{guild:'Old',playerName:'Keep',subscriber:77,approved:3}]}}; }
// 실제 binary 파일 입력을 준비한다.
function write(file,bytes) { fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,bytes); }
// 컨테이너 비교 전용 little endian DWORD/전체 문자열 BYTE 직렬화다. 제품 저장 형식과 구별한다.
function pack(tables,requests=false) {
    // 길드 표나 가입 요청 표의 항목들을 비교용 little endian 바이트로 직렬화한다.
    const output=[],put=(value)=>{for(let byte=0;byte<4;byte++)output.push((value>>>(byte*8))&255);},text=(value)=>{const bytes=typeof value==='string'?Buffer.from(value):value;put(bytes.length);output.push(...bytes);},entries=requests?tables.guildRequests:tables.guilds;put(entries.length);
    // CPP 도구와 같은 논리 필드/회원 순서만 직렬화한다.
    for(const entry of entries){if(requests){text(entry.guild);text(entry.playerName);put(entry.subscriber);put(entry.approved);}else{put(entry.recruiting);text(entry.name);text(entry.password);put(entry.members.length);for(const member of entry.members)put(member);}}return Buffer.from(output).toString('hex');
}

test('CPP 실제 길드13/요청12 입력의 전체 표·사용자 우선/부분 실패와 공개 조회5가 같다',(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,30);
    // 각 입력은 실제 파일/표를 독립 생성하고 완료한 행을 되돌리지 않는다.
    for(const row of rows){if(row[0]==='lookup')continue;const kind=row[0]==='requests',s=scene(t,kind),name=kind?'guildreq.txt':'guild.txt';if(Number(row[2]))write(path.join(s.working,name),Buffer.from(row[3],'hex'));if(Number(row[4]))write(path.join(s.user,'Saves',name),Buffer.from(row[5],'hex'));const call=()=>kind?rootLoadGuildRequests(s):rootLoadGuilds(s);if(row[6]==='range')assert.throws(call,RangeError);else call();assert.equal(pack(s._tables),row[7],row[0]+'/'+row[1]+' guilds');assert.equal(pack(s._tables,true),row[8],row[0]+'/'+row[1]+' requests');assert.deepEqual(s._tables.blockedSubscribers,[77]);}
    const current={_tables:{guilds:[{name:'First',members:[0,42,42]},{name:Buffer.from('Second\0tail'),members:[42,77,0xffffffff]}]}};
    //0번 optional/중복 회원·이름 tail은 원문 공개 조회 결과와 대조한다.
    for(const row of rows.filter((entry)=>entry[0]==='lookup')){const subscriber=Number(row[1]),index=rootGuildFor(current,subscriber),name=rootGuildName(current,subscriber);assert.equal(index===null?'none':String(index),row[2]);assert.equal(name===null?'none':Buffer.from(name).toString('hex'),row[3]);}
});

test('실제 길드/요청 writer→같은 reader·공통 추출 왕복은 회원/승인값과 중복 요청을 보존한다',(t)=>{
    const s=scene(t);s._storage.saveGuilds([{recruiting:2,name:'한글',password:'암호',members:[42,42,0xffffffff]}]);rootLoadGuilds(s);assert.equal(Buffer.from(s._tables.guilds[0].name).toString(),'한글');assert.deepEqual(s._tables.guilds[0].members,[42,42,0xffffffff]);s._storage.saveGuildRequests([{guild:'한글',playerName:'신청',subscriber:77,approved:0xffffffff},{guild:'한글',playerName:'중복',subscriber:77,approved:2},{guild:'한글',playerName:'회원',subscriber:42,approved:1}]);rootLoadGuildRequests(s);assert.deepEqual(s._tables.guildRequests.map((entry)=>[entry.subscriber,entry.approved]),[[77,0xffffffff],[77,2]]);
});

test('파일 선택 실패 전 현재 표를 비우고 열린 입력은 부분 실패 뒤에도 반납한다',(t)=>{
    let closed=0;const s=scene(t,false,{fs:{...fs,closeSync:(fd)=>{closed++;fs.closeSync(fd);}}});write(path.join(s.working,'guild.txt'),'2 1 Good pass 0 1 Broken');assert.throws(()=>rootLoadGuilds(s),RangeError);assert.equal(s._tables.guilds.length,1);assert.equal(Buffer.from(s._tables.guilds[0].name).toString(),'Good');assert.equal(closed,1);s._storage.openWorking=()=>{throw new Error('select IO');};assert.throws(()=>rootLoadGuilds(s),/select IO/u);assert.deepEqual(s._tables.guilds,[]);assert.equal(s._tables.guildRequests.length,1);assert.throws(()=>rootLoadGuildRequests(s),/select IO/u);assert.deepEqual(s._tables.guildRequests,[]);
});

test('조회는 현재 첫 길드/회원0을 읽고 optional 이름을 소유 복사한다',()=>{
    const name=Buffer.from('First\0tail'),s={_tables:{guilds:[{name,members:[0,77]},{name:'Second',members:[77]}]}};assert.equal(rootGuildFor(s,0),0);assert.equal(rootGuildFor(s,77),0);const selected=rootGuildName(s,77);name.fill(88);assert.deepEqual(Buffer.from(selected),Buffer.from('First\0tail'));s._tables.guilds.shift();assert.equal(rootGuildFor(s,77),0);assert.equal(Buffer.from(rootGuildName(s,77)).toString(),'Second');assert.equal(rootGuildFor(s,99),null);assert.equal(rootGuildName(s,99),null);
});
