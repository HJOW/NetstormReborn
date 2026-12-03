// CPP 관리 표/뉴스41행과 실제 파일 장치·선택/실패/현재 상태 접두를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {sharedScene,writeSharedFile,sharedDefaults,prepareSharedCase,runSharedCase,sharedState,sharedSaved} from './root-shared-files-support.mjs';

// 실제 OS 장치는 메인 모듈에서만 로드한다.
const {RootSharedFileWatch}=createRequire(import.meta.url)('../main/root-shared-file-watch.js');
// 원문 현재 공개 API/sscanf의 독립 CPP stdout이다.
const fixture=fs.readFileSync(new URL('./fixtures/root-shared-files-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-shared-files-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));

test('CPP 실제 관리 표/뉴스29사례의 전체 상태·로그·사용자 저장 BYTE와 일치한다',(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,41);
    // 각 경우는 실제 독립 파일/mtime/owner를 사용하며 완료한 접두를 정규화하지 않는다.
    for(const row of rows.filter((entry)=>entry[0]==='case')){const mode=Number(row[1]),s=sharedScene(t,mode);prepareSharedCase(s,mode);let status='ok',result='';try{result=runSharedCase(s,mode);}catch(error){status=error instanceof RangeError?'range':'failure';}assert.equal(status,row[2],mode+' status');assert.equal(result,row[3],mode+' result');assert.equal(sharedState(s),row[4],mode+' state');assert.equal(Buffer.from(s.events.join('')).toString('hex'),row[5],mode+' logs');assert.equal(sharedSaved(s),row[6],mode+' saved');}
});

test('독립 MSVC sscanf12관측의 overflow/선두 정수 정책을 실제 blacklist 읽기에 적용한다',(t)=>{
    // atoi의 signed32 포화와 달리 signed64 포화 뒤 lowDWORD가 실제 현재 표에 들어간다.
    for(const row of rows.filter((entry)=>entry[0]==='scan')){const s=sharedScene(t);writeSharedFile(path.join(s.data,'blacklist.txt'),Buffer.from(row[1],'hex'));s.files.checkBlacklist();assert.deepEqual(s.tables.blockedSubscribers,Number(row[2])===1?[Number(row[3])>>>0]:[],row[1]);}
});

test('실제 mtime0/2038 경계·binary NUL과 부분 read를 보존하고 모든 fd를 반납한다',(t)=>{
    const s=sharedScene(t),file=path.join(s.data,'binary.txt');writeSharedFile(file,Buffer.from([255,0,13,10]),2147483648.75);assert.equal(s.watch.modificationTime(file),-2147483648);assert.deepEqual([...s.watch.readWhole(file)],[255,0,13,10]);let closed=0;const partial=new RootSharedFileWatch({...fs,readSync:(fd,bytes,at,length,position)=>fs.readSync(fd,bytes,at,Math.min(length,1),position),closeSync:(fd)=>{closed++;fs.closeSync(fd);}});assert.deepEqual([...partial.readWhole(file)],[255,0,13,10]);assert.equal(closed,1);const short=new RootSharedFileWatch({...fs,readSync:()=>0,closeSync:(fd)=>{closed++;fs.closeSync(fd);}});assert.equal(short.readWhole(file),null);assert.equal(closed,2);const large=new RootSharedFileWatch({...fs,fstatSync:()=>({size:2147483648n}),closeSync:(fd)=>{closed++;fs.closeSync(fd);}});assert.throws(()=>large.readWhole(file),/signed DWORD/u);assert.equal(closed,3);assert.equal(new RootSharedFileWatch({statSync:()=>({mtimeNs:-1n})}).modificationTime('contract'),-1);assert.equal(new RootSharedFileWatch({statSync:()=>({mtimeNs:4294967296999999999n})}).modificationTime('contract'),0);
});

test('실제 파일/장치 실패는 변경 시각·기존 뉴스 반납의 접두와 checksum 순서를 보존한다',(t)=>{
    const s=sharedScene(t);writeSharedFile(path.join(s.data,'news.txt'),'new');s.devices.readWhole=()=>{throw new Error('readWhole IO');};assert.throws(()=>s.files.checkNews(),/readWhole IO/u);assert.equal(s.tables.newsTime,1700000000);assert.equal(s.messages.news,null);assert.equal(s.messages.newsChecksum,0xaabbccdd);assert.deepEqual(s.events,['29:Checking for new news..\n','29:New news!\n']);const invalid=sharedScene(t);invalid.devices.modificationTime=()=>undefined;assert.throws(()=>invalid.files.checkNews(),/signed DWORD/u);assert.equal(invalid.tables.newsTime,10);assert.deepEqual(invalid.messages.news,Buffer.from('old\0tail'));const bad=sharedScene(t);bad.devices.modificationTime=()=>0;bad.devices.readWhole=()=>Promise.resolve('bad');assert.throws(()=>bad.files.checkNews(),/소유 BYTE/u);assert.equal(bad.messages.news,null);assert.equal(bad.messages.newsChecksum,0xaabbccdd);
});

test('Config/CCh hook은 같은 현재 표/owner를 쓰고 중복 ban 저장·marked 첫삭제를 유지한다',(t)=>{
    let writes=0;const s=sharedScene(t,0,{fs:{...fs,openSync:(file,mode)=>{if(mode==='w')writes++;return fs.openSync(file,mode);}}}),config={},challenge={};s.files.bind(config,challenge);assert.equal(challenge.sharedFiles,s.files);assert.equal(s.files.tables(),s.tables);challenge.banAndSave(9);challenge.banAndSave(9);assert.equal(writes,2);assert.deepEqual(s.tables.blockedSubscribers,[9]);s.tables.markedSubscribers.push(8);s.files.markSubscriber(8,false);assert.deepEqual(s.tables.markedSubscribers,[8]);assert.equal(challenge.markedSubscriber(8),true);assert.equal(challenge.blockedSubscriber(8),false);const name=challenge.guildName(42);s.tables.guilds[0].name='Changed';assert.deepEqual(Buffer.from(name),Buffer.from('Old'));config.reloadModeration();assert.deepEqual(s.tables.guilds,[]);assert.equal(challenge.guildName(42),null);assert.throws(()=>s.files.createGuild('A','p',77),/미연결/u);
});

test('재해석 중 선택 실패는 실제 파일 순서와 끝난 숫자/주소 표만 남긴다',(t)=>{
    let closed=0;const s=sharedScene(t,0,{fs:{...fs,closeSync:(fd)=>{closed++;fs.closeSync(fd);}}});sharedDefaults(s);const original=s.storage.openWorking.bind(s.storage),calls=[];s.storage.openWorking=(name)=>{calls.push(name);if(name==='chatlist.txt')throw new Error('selected stat IO');return original(name);};assert.throws(()=>s.files.reload(),/selected stat IO/u);assert.deepEqual(calls,['blacklist.txt','ipbanlist.txt','chatlist.txt']);assert.deepEqual(s.tables.blockedSubscribers,[9,1,0xffffffff,2]);assert.equal(s.tables.blockedAddresses.length,2);assert.deepEqual(s.tables.markedSubscribers,[8]);assert.equal(s.tables.guilds[0].name,'Old');assert.equal(Buffer.from(s.tables.filter).toString(),'old');assert.equal(closed,2);
});
