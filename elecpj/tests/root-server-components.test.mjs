// 최종 고정 함수 표의 실제 TCP 전투/87h·파일·관리 통합과 선택 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {ROOT_CHALLENGE_OPERATIONS,createRootSharedFiles} from '../src/root/server-components.js';
import {RootCommandPages} from '../src/root/command-pages.js';
import {readRootField as read,putRootField as put} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {makeAssembledScene,launchHex as hex,launchReadyRequest,attachLaunchTcp,collectLaunchTcp} from './root-assembled-support.mjs';
import {sharedScene} from './root-shared-files-support.mjs';
import {commandSource,commandPacket} from './root-challenge-commands-support.mjs';

// 원문 실제 TCP 전투 시작/종료의 독립 관측이며 임의 재계산 기대값이 아니다.
const base=new URL('./fixtures/root-challenge-launch-cpp-20261204',import.meta.url),tcp=fs.readFileSync(new URL(base.href+'-tcp.tsv')),metadata=JSON.parse(fs.readFileSync(new URL(base.href+'.json'),'utf8')),rows=tcp.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));

test('최종 고정 표의 실제 TCP2peer Ready→Start→EndParticipant가 CPP 전체 상태/wire/EOF와 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(tcp).digest('hex'),metadata.tcpSha256);const s=makeAssembledScene(t),peers=await attachLaunchTcp(s),connect=Buffer.from(rows.find((row)=>row[0]==='wire'&&row[2].slice(2,4)==='1b')[2],'hex'),end=connect.indexOf(0,8);connect.fill(0xa5,0,end+1);s.challengeHooks.allocate=(length)=>{assert.equal(length,38);return Uint8Array.from(connect);};const input=launchReadyRequest(0xfffffffe,0x12);await invokeRootPacketDirect(s.transport.packetHandlers(),0x1f,257,null,input);assert.deepEqual(s.events,rows.filter((row)=>['wire','address','local','log','relay','assert'].includes(row[0])).map((row)=>row.join('\t')));assert.equal(hex(s.store.bytes(s.challenge)),rows.find((row)=>row[0]==='state')[1]);assert.equal(hex(s.runtime.sharedPacket()),rows.find((row)=>row[0]==='scratch')[1]);assert.equal(s.random.state(),Number(rows.find((row)=>row[0]==='random')[1]));assert.equal(hex(input),rows.find((row)=>row[0]==='input')[1]);
    // 각 실제 채널은 EOF까지 관측하고 전체 함수 표는 외부에서 교체할 수 없다.
    for(let index=0;index<peers.length;index++)assert.equal(hex(await collectLaunchTcp(peers[index])),rows.find((row)=>row[0]==='peer'&&Number(row[1])===index+1)[2]);assert.equal(s.transport.callbacksActive(),false);assert.equal(Object.isFrozen(ROOT_CHALLENGE_OPERATIONS),true);assert.throws(()=>{ROOT_CHALLENGE_OPERATIONS.command=()=>{};},TypeError);assert.throws(()=>s.runtime.invoke('unknown'),/하위 본문 미연결/u);
});

test('같은 고정 부모의 실제87h 길드 생성/88h·관리자 SHUTUP과 사용자 파일 재읽기를 연결한다',async(t)=>{
    const s=makeAssembledScene(t),f=sharedScene(t),peers=await attachLaunchTcp(s),config={};Object.assign(s.runtime._messages,{news:null,newsChecksum:0});const files=createRootSharedFiles(f.tables,s.runtime._messages,f.storage,f.files._log,f.devices);files.bind(config,s.challengeHooks);assert.equal(s.challengeHooks.sharedFiles,files);assert.equal(files.tables(),f.tables);fs.writeFileSync(path.join(f.working,'Admin.server'),commandSource());const pages=new RootCommandPages(s.state,f.storage);pages.bind(s.challengeHooks);s.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(0x6d);await invokeRootPacketDirect(s.transport.packetHandlers(),0x87,257,null,commandPacket('GUILDNEW','New','p'));assert.equal(files.guildFor(0xfffffffe),1);assert.equal(Buffer.from(files.guildName(0xfffffffe)).toString(),'New');assert.ok(fs.readFileSync(path.join(f.user,'Saves','guild.txt'),'utf8').includes('New p 1 -2'));assert.equal(s.events.filter((event)=>event.startsWith('wire\t')).length,3);
    // 관리자 SHUTUP 명령이 상대 표시와 채팅 차단 파일에 반영되고 다시 읽히는지 확인한다.
    put(s.runtime.player(s.challenge,1),0x75,2,1);await invokeRootPacketDirect(s.transport.packetHandlers(),0x87,257,null,commandPacket('ADMIN','SHUTUP','1X2'));assert.equal(read(s.runtime.player(s.challenge,2),0x74,1),1);assert.deepEqual(f.tables.markedSubscribers,[8,43]);assert.equal(fs.readFileSync(path.join(f.user,'Saves','chatlist.txt'),'utf8'),'8\n43\n'.replaceAll('\n','\r\n'));config.reloadModeration();assert.equal(files.guildFor(0xfffffffe),1);assert.equal(s.challengeHooks.markedSubscriber(43),true);for(const token of [read(s.store.bytes(s.challenge),0x2adc),read(s.store.bytes(s.challenge),0x2ae0)])await s.transport.close(token);
    // 반환 시 실제 두 peer의 종료까지 기다리며 제품 파일/뉴스는 같은 owner를 유지한다.
    for(const peer of peers)assert.ok((await collectLaunchTcp(peer)).length>0);assert.equal(files._messages,s.runtime._messages);
});

test('고정 조립은 선택된 실제 장치의 누락/실패를 빈 성공으로 바꾸지 않는다',async(t)=>{
    const s=makeAssembledScene(t);delete s.challengeHooks.commandTemplates;await assert.rejects(()=>s.runtime.invoke('command',s.challenge,1,new Uint8Array()),/미연결/u);put(s.runtime.player(s.challenge,1),0x75,2,1);await assert.rejects(()=>s.runtime.invoke('adminPageCommand',s.challenge,1,'','GETPLAYER','1X1',''),/범위/u);const f=sharedScene(t),files=createRootSharedFiles(f.tables,f.messages,f.storage,f.files._log,f.devices);f.storage.saveGuilds=()=>{throw new Error('실제 저장 실패');};assert.throws(()=>files.createGuild('kept','p',123),/실제 저장 실패/u);assert.equal(files.guildFor(123),1);assert.equal(Buffer.from(files.guildName(123)).toString(),'kept');
});
