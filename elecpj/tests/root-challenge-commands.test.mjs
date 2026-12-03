// 실제 CPP87h 모든 명령과 두 TCP/실제 파일·현재 표/통지·실패 접두를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {RootCommandPage} from '../src/root/command-pages.js';
import {readRootField as read,putRootField as put,putRootText} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {rootCommandPlayer} from '../src/root/challenge-command-admin.js';
import {rootGuildRequestRows,rootOpenGuildRows} from '../src/root/challenge-commands.js';
import {collectLaunchTcp,launchHex as hex} from './root-challenge-launch-support.mjs';
import {commandScene,commandPacket,commandSource,prepareCommand,commandTables,commandSaved} from './root-challenge-commands-support.mjs';

// 독립 원천 stdout/출처이며 빈 peer/마지막 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-commands-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-commands-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 큰 물리를 첫 차이/폭으로 표시하며 전체를 비교한다.
function equalBytes(actual,expected,label) { const bytes=Buffer.from(expected,'hex');assert.equal(actual.length,bytes.length,label+' 폭');assert.equal(actual.findIndex((value,index)=>value!==bytes[index]),-1,label+' 최초 차이'); }

test('CPP87h50사례의 전체 CCh/scratch/입력/길드·요청/파일/이벤트·TCP2peer가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,50);
    // 실제 객체1..3/88h 미작성 tail만 빌리고 header/subscriber/이름/종단은 독립 값으로 쓴다.
    for(const row of rows){const mode=Number(row[0]),s=await commandScene(t),{participant,packet}=prepareCommand(s,mode),events=Buffer.from(row[4],'hex').toString('utf8').replace(/\n$/u,'').split('\n').filter(Boolean),wire=events.filter((event)=>event.startsWith('wire\t')).map((event)=>Buffer.from(event.split('\t')[2],'hex'));s.challengeHooks.allocate=(length)=>{const bytes=new Uint8Array(length).fill(0xa5),current=wire[s.events.filter((event)=>event.startsWith('wire\t')).length];if(length===8){if(current)bytes.set(current.subarray(16,19),1);}else{assert.equal(length,98);const written=mode===30?12:9;if(current)bytes.set(current.subarray(written),written);}return bytes;};const run=async()=>{await invokeRootPacketDirect(s.transport.packetHandlers(),0x87,256+participant,null,packet);if(mode===40){const target=path.join(s.f.user,'Saves','Admin.server');fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,'[View]second[END]');await invokeRootPacketDirect(s.transport.packetHandlers(),0x87,257,null,packet);}};if(row[1]==='ok')await run();else await assert.rejects(run,/범위|미연결|NUL 없음/u);await s.store.flush(s.challenge);equalBytes(s.store.bytes(s.challenge),row[2],mode+' CCh');equalBytes(s.runtime.sharedPacket(),row[3],mode+' scratch');assert.deepEqual(s.events,events,mode+' events');assert.equal(commandSaved(s),row[5],mode+' saved');assert.equal(commandTables(s),row[6],mode+' tables');equalBytes(packet,row[7],mode+' input');for(const token of [read(s.store.bytes(s.challenge),0x2adc),read(s.store.bytes(s.challenge),0x2ae0)])await s.transport.close(token);
        // 논리 기록과 별도로 실제 두 peer의 EOF까지 전체 접두를 비교한다.
        for(let index=0;index<2;index++)equalBytes(await collectLaunchTcp(s.peers[index]),row[8+index],mode+' peer'+index);
    }
});

test('템플릿 완료 뒤 네 CString을 소유하고 뒤 치환/저장 실패는 현재 접두만 남긴다',async(t)=>{
    const s=await commandScene(t),packet=commandPacket('GUILDSUBMIT','first{SUBID}','99');let loaded=false;s.challengeHooks.commandTemplates=async()=>{await Promise.resolve();loaded=true;putRootText(packet,0x72,'late{SUBID}');return commandSource();};s.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(0x6d);delete s.challengeHooks.expandCommandPage;await s.runtime.invoke('command',s.challenge,1,packet);assert.equal(loaded,true);const wire=Buffer.from(s.events.find((event)=>event.startsWith('wire\t')).split('\t')[2],'hex');assert.ok(wire.includes(Buffer.from('slate99:99:{TIME}:{ZONELIST}')));
    s.f.storage.saveGuilds=()=>{throw new Error('실제 길드 저장 실패');};const changed=commandPacket('GUILDCHANGEIT','kept');await assert.rejects(()=>s.runtime.invoke('command',s.challenge,1,changed),/실제 길드 저장 실패/u);assert.equal(Buffer.from(s.f.tables.guilds[0].password).toString(),'kept');assert.equal(s.events.filter((event)=>event.startsWith('wire\t')).length,1);delete s.challengeHooks.commandTemplates;await assert.rejects(()=>s.runtime.invoke('command',s.challenge,41,new Uint8Array()),/미연결/u);
});

test('목록은 확장 완료 뒤 현재 표를 읽고 full string 이름/승인·정확한 모집1을 구별한다',async(t)=>{
    const s=await commandScene(t);s.challengeHooks.expandCommandPage=async()=>{await Promise.resolve();s.f.tables.guildRequests=[{guild:Buffer.from('A\0x'),playerName:'hidden',subscriber:1,approved:0},{guild:'A',playerName:'shown',subscriber:0xffffffff,approved:9}];};const row=await rootGuildRequestRows(s.runtime,commandSource(),'A',1,6);assert.equal(row.raw(),'r1:shown:-1;');delete s.challengeHooks.expandCommandPage;await assert.rejects(()=>rootOpenGuildRows(s.runtime,commandSource(),42,1,6),/미연결/u);s.challengeHooks.expandCommandPage=()=>{};assert.equal((await rootOpenGuildRows(s.runtime,commandSource(),42,2,2)).raw(),'g2:B:1:42;');assert.equal((await rootOpenGuildRows(s.runtime,commandSource(),42,1,-1)).raw(),'');assert.ok(row instanceof RootCommandPage);
});

test('탈퇴 응답 완료 뒤 현재 subscriber를 다시 읽고 원문88h는 나머지 BYTE를 보존한다',async(t)=>{
    const s=await commandScene(t),caller=rootCommandPlayer(s.runtime,s.challenge,1);s.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(0x6d);const send=s.transport.send.bind(s.transport);let changed=false;s.transport.send=async(token,packet)=>{await send(token,packet);if(!changed&&packet[1]===0x41){changed=true;await Promise.resolve();put(caller,4,1234);}};await s.runtime.invoke('command',s.challenge,1,commandPacket('GUILDQUIT'));const packets=s.events.filter((event)=>event.startsWith('wire\t')).map((event)=>Buffer.from(event.split('\t')[2],'hex')),cleared=packets.filter((packet)=>packet[1]===0x88);assert.equal(cleared.length,2);assert.ok(cleared.every((packet)=>read(packet,4)===1234&&packet[8]===0&&packet.subarray(9).every((byte)=>byte===0x6d)));assert.deepEqual(s.f.tables.guilds[0].members,[77,42]);assert.equal(hex(packets[1]),hex(packets[2]));
});
