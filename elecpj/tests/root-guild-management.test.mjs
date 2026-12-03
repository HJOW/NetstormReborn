// CPP 길드/요청 관리48사례와 실제 저장·현재 표/선택/실패 접두를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {RootSharedFiles,createRootSharedFileTables} from '../src/root/shared-files.js';
import {ROOT_SHARED_GUILD_MANAGEMENT_OPERATIONS as management,ROOT_GUILD_NAME_SOURCE as source} from '../src/root/guild-management.js';

// 같은 실제 일반/길드 전체 저장소를 메인 경계에서만 사용한다.
const {RootSharedGuildStorage}=createRequire(import.meta.url)('../main/root-shared-guild-storage.js');
// 모든 기대값은 실제 CPP 공개 API/파일 출력에서 읽는다.
const fixture=fs.readFileSync(new URL('./fixtures/root-guild-management-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-guild-management-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 같은 현재 표/실제 writer와 생성 시 고정한 전체 길드 본문을 구성한다.
function scene(t,mode=0,options={}) { const directory=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-guild-management-')),user=path.join(directory,'user'),tables=createRootSharedFileTables();Object.assign(tables,{guilds:[{recruiting:1,name:'First',password:'p1',members:[0,42,42]},{recruiting:2,name:'Second',password:'p2',members:[77]}],guildRequests:[{guild:'First',playerName:'Zero',subscriber:88,approved:0},{guild:'Second',playerName:'One',subscriber:88,approved:2},{guild:'First',playerName:'Two',subscriber:99,approved:0},{guild:'First',playerName:'Three',subscriber:88,approved:1}]});const storage=new RootSharedGuildStorage(path.join(directory,'cwd'),path.join(directory,'data'),user,{platform:'win32',...options}),files=new RootSharedFiles(tables,{news:null,newsChecksum:0},storage,()=>{},{},management);t.after(()=>{const absolute=path.resolve(directory);if(!absolute.startsWith(path.resolve(os.tmpdir())+path.sep)||!path.basename(absolute).startsWith('netstorm-guild-management-'))throw new Error('검사 길드 관리 임시 루트 정리 경계');fs.rmSync(absolute,{recursive:true,force:true});});if(mode===39)tables.guilds[0].name='';if(mode===40)tables.guilds.length=0;if(mode===41)tables.guildRequests[0].approved=1;if(mode===44)tables.guildRequests.length=1;if(mode===45)tables.guilds[0].recruiting=0;if(mode===46)tables.guilds[0].password='';return{directory,user,tables,storage,files}; }
// 비교 전용 little endian DWORD/전체 raw 문자열 출력이다.
function writer() { const bytes=[],put=(value)=>{for(let byte=0;byte<4;byte++)bytes.push((value>>>(byte*8))&255);},text=(value)=>{const input=typeof value==='string'?Buffer.from(value):value;put(input.length);bytes.push(...input);};return{bytes,put,text,hex:()=>Buffer.from(bytes).toString('hex')}; }
// 현재 두 논리 표를 CPP와 같은 필드/회원 순서로 직렬화한다.
function state(s) { const w=writer();w.put(s.tables.guilds.length);for(const guild of s.tables.guilds){w.put(guild.recruiting);w.text(guild.name);w.text(guild.password);w.put(guild.members.length);for(const member of guild.members)w.put(member);}w.put(s.tables.guildRequests.length);for(const request of s.tables.guildRequests){w.text(request.guild);w.text(request.playerName);w.put(request.subscriber);w.put(request.approved);}return w.hex(); }
// 실제 사용자 두 저장 파일의 존재/전체 BYTE를 비교한다.
function saved(s) { const w=writer();for(const name of ['guild.txt','guildreq.txt']){const file=path.join(s.user,'Saves',name),present=fs.existsSync(file);w.put(Number(present));if(present)w.text(fs.readFileSync(file));}return w.hex(); }
// CPP와 동일한 공개 API 입력만 선택한다. 제품 본문을 다시 계산하지 않는다.
function run(s,mode) { const f=s.files;switch(mode){
    case 0:return f.guildIndex('First');case 1:return f.guildIndex('First\0tail');case 2:return f.guildIndex('first');case 3:return f.guildIndex('Missing');case 4:return f.createGuild('New','p',42);case 5:return f.createGuild('First','other',88);case 6:return f.createGuild('','p',88,source.OriginalEmptyLiteral);case 7:return f.createGuild('','p',88);case 8:return f.createGuild('New','p\0tail',88);case 9:return f.createGuild('L'.repeat(33),'p',88);case 10:return f.removeGuild(0);case 11:return f.removeGuild(2);case 12:return f.addGuildMember(0,42);case 13:return f.addGuildMember(1,0xffffffff);case 14:return f.addGuildMember(99,42);case 15:return f.leaveGuild(0,42);case 16:return f.leaveGuild(1,77);case 17:return f.leaveGuild(0,88);case 18:return f.leaveGuild(99,42);case 19:return f.toggleGuildRecruiting(0);case 20:return f.toggleGuildRecruiting(1);case 21:return f.setGuildPassword(0,'new\0tail');case 22:return f.setGuildPassword(99,'new');case 23:return f.guildLogin('Second','p2',42);case 24:return f.guildLogin('First','p1',88);case 25:return f.guildLogin('First','wrong',77);case 26:return f.guildLogin('First','p1',77);case 27:return f.guildLogin('Missing','p1',42);case 28:return f.requestGuildJoin('Missing','Player',88);case 29:return f.requestGuildJoin('Second','Player',88);case 30:return f.requestGuildJoin('First','Player',42);case 31:return f.requestGuildJoin('First','Player',88);case 32:return f.requestGuildJoin('First','한글\0tail',123);case 33:return f.approveGuildRequest('First',88);case 34:return f.approveGuildRequest('Missing',88);case 35:return f.removeGuildRequest(1);case 36:return f.removeGuildRequest(99);case 37:return f.removeGuildRequestsFor(88);case 38:return f.removeGuildRequestsFor(0);case 39:return f.createGuild('','p',88,source.OriginalEmptyLiteral);case 40:{const first=f.createGuild('','p',88),second=f.createGuild('','p',99);return first+','+second;}case 41:return f.approveGuildRequest('First',88);case 42:return f.guildLogin('First\0tail','p1\0tail',42);case 43:return f.requestGuildJoin('First\0tail','P\0tail',123);case 44:return f.removeGuildRequestsFor(88);case 45:return f.requestGuildJoin('First','Player',42);case 46:return f.guildLogin('First','',77);case 47:return f.setGuildPassword(0,Buffer.from([255,128,0,116,97,105,108]));default:throw new Error('검사 미등록 길드 사례');} }

test('CPP48사례의 전체 반환/오류·현재 길드/요청 표·실제 사용자 저장 BYTE가 같다',(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,48);
    // 각 경우는 실제 파일/현재 표를 독립 소유하며 optional0과 NULL을 구별한다.
    for(const row of rows){const mode=Number(row[0]),s=scene(t,mode);let result='',status='ok';try{const value=run(s,mode);result=value===undefined?'':value===null?'none':typeof value==='boolean'?String(Number(value)):String(value);}catch(error){assert.ok(error instanceof RangeError);status='range';}assert.equal(status,row[1],mode+' status');assert.equal(result,row[2],mode+' result');assert.equal(state(s),row[3],mode+' state');assert.equal(saved(s),row[4],mode+' saved');}
});

test('원문 요청0번은 남기며 현재 실제 삭제마다 저장하고 이미 승인1인 첫 요청도 저장한다',(t)=>{
    let writes=0;const s=scene(t,0,{fs:{...fs,openSync:(file,mode)=>{if(mode==='w')writes++;return fs.openSync(file,mode);}}});s.files.removeGuildRequestsFor(88);assert.equal(writes,2);assert.deepEqual(s.tables.guildRequests.map((request)=>[request.playerName,request.subscriber]),[['Zero',88],['Two',99]]);s.tables.guildRequests[0].approved=1;assert.equal(s.files.approveGuildRequest('First',88),true);assert.equal(writes,3);assert.equal(s.tables.guildRequests[0].approved,1);
});

test('실제 저장 선택 실패는 변경한 현재 행/회원/승인 접두를 되돌리지 않는다',(t)=>{
    const s=scene(t);s.storage.saveGuilds=()=>{throw new Error('guild save IO');};assert.throws(()=>s.files.createGuild('New','pw',123),/guild save IO/u);assert.equal(s.tables.guilds.length,3);assert.deepEqual(s.tables.guilds[2].members,[123]);assert.throws(()=>s.files.leaveGuild(1,77),/guild save IO/u);assert.equal(s.tables.guilds.length,2);assert.equal(Buffer.from(s.tables.guilds[1].name).toString(),'New');s.storage.saveGuildRequests=()=>{throw new Error('request save IO');};assert.throws(()=>s.files.approveGuildRequest('First',88),/request save IO/u);assert.equal(s.tables.guildRequests[0].approved,1);
});

test('선택되지 않은 이름/암호 장치는 요구하지 않고 CString 필드는 소유 복사한다',(t)=>{
    const s=scene(t);assert.equal(s.files.createGuild(null,null,42),2);assert.equal(s.files.guildLogin(null,null,123),null);const password=Buffer.from('new\0tail');s.files.setGuildPassword(0,password);password.fill(88);assert.deepEqual(Buffer.from(s.tables.guilds[0].password),Buffer.from('new'));const name=Buffer.from('Owned\0tail'),secret=Buffer.from('p\0tail');assert.equal(s.files.createGuild(name,secret,123),1);name.fill(88);secret.fill(88);assert.deepEqual(Buffer.from(s.tables.guilds[2].name),Buffer.from('Owned'));assert.deepEqual(Buffer.from(s.tables.guilds[2].password),Buffer.from('p'));
});
