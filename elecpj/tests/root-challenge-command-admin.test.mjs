// 실제 CPP 관리자 페이지38사례의 물리/파일·TCP 응답과 선택 실패 접두를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {RootCommandPage,RootCommandPages} from '../src/root/command-pages.js';
import {ROOT_CHALLENGE_COMMAND_ADMIN_OPERATIONS,rootCommandPlayer,rootCommandPlayerRow} from '../src/root/challenge-command-admin.js';
import {rootCommandFiles,rootCommandPage} from '../src/root/challenge-command-common.js';
import {readRootField as read,putRootField as put,putRootText} from '../src/root/challenge-detail.js';
import {makeLaunchScene,attachLaunchTcp,collectLaunchTcp,launchHex as hex} from './root-challenge-launch-support.mjs';
import {sharedScene} from './root-shared-files-support.mjs';

// 원본 출력과 출처 해시이며 빈 peer 마지막 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-command-admin-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-command-admin-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 같은 현재 템플릿은 실제 OS 시각을 확장하되 TIME를 출력하지 않는다.
const SOURCE='[PlayerList]L{LOCALZONE}:{VIEWMIN}:{VIEWMAX}|{PLAYERLIST}|{NAVMENU}[END][Player]R{IP},{ID},{NAME},{MAJOR},{MINOR},{ADMIN},{BATTLE},{SLOT},{SHUTUP},{ZONE},{SID},{MCOLOR},{ACOLOR};[END][NEXTPLAYER]N{START},{ZONE},{MAXPLAYERS},{BACK}[END][Fallback]F{ZONELIST}[END][Empty][END]';
// 같은 현재 CCh/두 TCP와 실제 사용자 파일·달력/존 장치를 조립한다.
async function scene(t) {
    const s=makeLaunchScene(t,ROOT_CHALLENGE_COMMAND_ADMIN_OPERATIONS),f=sharedScene(t),bytes=s.store.bytes(s.challenge);bytes.fill(0);put(bytes,0,1);put(bytes,0x2b7c,0xa5a5a5a5);f.tables.blockedSubscribers=[9];f.tables.markedSubscribers=[9,77,77];f.tables.blockedAddresses=[];s.challengeHooks.sharedFiles=f.files;const pages=new RootCommandPages(s.state,f.storage);s.challengeHooks.expandCommandPage=(page)=>{s.events.push('expand\t'+hex(page.bytes()));pages.expand(page);};const peers=await attachLaunchTcp(s);
    // 원천과 같은 필드/범위·raw FF80 이름을 설정한다.
    for(let id=1;id<=2;id++){const player=rootCommandPlayer(s.runtime,s.challenge,id);put(player,0,id);put(player,4,id===1?0xfffffffe:77);putRootText(player,0x26,id===1?'Source':Buffer.from([255,128,...Buffer.from('{SID}')]));putRootText(player,0x76,id===1?'10.0.0.1':'10.0.0.2');put(player,0x64,1);put(player,0xb0,65535,2);put(player,0xb2,32768,2);put(player,0xa4,0xffffffff);put(player,0xa8,0x80000000);}put(rootCommandPlayer(s.runtime,s.challenge,1),0x75,1,1);return{...s,f,pages,peers};
}
// 원문의 세 사용자 저장 파일 존재/전체 BYTE를 보존한다.
function saved(s) { let output='';for(const name of ['blacklist.txt','chatlist.txt','ipbanlist.txt']){const file=path.join(s.f.user,'Saves',name),present=fs.existsSync(file);output+=Number(present)+':'+(present?hex(fs.readFileSync(file)):'')+';';}return output; }
// CPP와 같은 독립 입력만 설정한다. 실제 관리자 본문은 제품 함수다.
function prepare(s,mode) {
    let command='GETPLAYER',argument='1X1',section='Fallback',source=SOURCE,participant=1;const caller=rootCommandPlayer(s.runtime,s.challenge,1),target=rootCommandPlayer(s.runtime,s.challenge,2);
    if(mode===0)put(caller,0x75,0,1);if(mode===2)argument='1X0';if(mode===3)argument='1X40';if(mode===4)argument='0X1';if(mode===5)argument='51X1';if(mode===6)argument='-1X1';if(mode===7)argument='1X2147483645';if(mode===8)argument='1';if(mode===9)argument='1x1';if(mode===10)put(caller,0x75,2,1);
    if(mode>=11&&mode<=18){command=mode<=12?'ADMIN':mode<=14?'SHUTUP':mode===15?'KICK':mode===16?'FORTBAN':mode===17?'IPBAN':'ADMIN';argument='1X2';}if(mode===11)put(target,0x75,2,1);if(mode===14)put(target,0x74,2,1);if(mode===18)put(target,0x64,0);if(mode===19){command='SHUTUP';argument='0X2';}if(mode===20||mode===21){command='UNKNOWN';if(mode===21)section='Empty';}if(mode===22)source='';if(mode===23)argument=Buffer.from('1\0X2');if(mode===24){command='KICK';argument='bad';}if(mode===25){command='FORTBAN';argument='1X2';s.challengeHooks.sharedFiles=null;}if(mode===26||mode===27){delete s.challengeHooks.expandCommandPage;if(mode===27)command='UNKNOWN';}if(mode===28||mode===29){participant=mode===28?40:41;argument='1X2147483645';if(mode===28)put(rootCommandPlayer(s.runtime,s.challenge,40),0x75,2,1);}if(mode===30)argument='1X2';if(mode===31){argument='2X1';s.state.challenges[2]=s.challenge;}if(mode===32)argument='1X-1';if(mode===33)argument='1X-2147483648';if(mode===34)argument='1X2147483647';if(mode===35)command=Buffer.from('GETPLAYER\0tail');if(mode===36)argument='1XX2';if(mode===37){participant=0;put(rootCommandPlayer(s.runtime,s.challenge,0),0x75,2,1);}return[participant,source,command,argument,section];
}
// 긴 물리는 첫 차이 위치/폭으로 제한해 표시하되 전체를 비교한다.
function equalBytes(actual,expected,label) { const bytes=Buffer.from(expected,'hex');assert.equal(actual.length,bytes.length,label+' 폭');assert.equal(actual.findIndex((value,index)=>value!==bytes[index]),-1,label+' 최초 차이'); }

test('CPP 관리자 페이지38사례의 전체 CCh/scratch/확장·wire/파일·TCP2peer가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,38);
    // CRT 미작성 객체1..3만 관측 host 입력으로 빌리고 작성할5BYTE는 독립 A5로 오염시킨다.
    for(const row of rows){const mode=Number(row[0]),s=await scene(t),args=prepare(s,mode),events=Buffer.from(row[4],'hex').toString('utf8').replace(/\n$/u,'').split('\n').filter(Boolean),wire=events.find((entry)=>entry.startsWith('wire\t'));s.challengeHooks.allocate=(length)=>{assert.equal(length,8);const bytes=new Uint8Array(8).fill(0xa5);if(wire)bytes.set(Buffer.from(wire.split('\t')[2],'hex').subarray(16,19),1);return bytes;};const run=()=>s.runtime.invoke('adminPageCommand',s.challenge,...args);if(row[1]==='ok')await run();else await assert.rejects(run,/범위|미연결/u);if(mode===28){await assert.rejects(async()=>s.store.flush(s.challenge),/범위/u);s.events.push('flush-range');}else await s.store.flush(s.challenge);equalBytes(s.store.bytes(s.challenge),row[2],mode+' CCh');equalBytes(s.runtime.sharedPacket(),row[3],mode+' scratch');assert.deepEqual(s.events,events,mode+' events');assert.equal(saved(s),row[5],mode+' files');const tokens=[read(s.store.bytes(s.challenge),0x2adc),read(s.store.bytes(s.challenge),0x2ae0)];for(const token of tokens)await s.transport.close(token);
        // OS EOF까지의 바이트는 논리 record와 별도로 대조한다.
        for(let index=0;index<2;index++)equalBytes(await collectLaunchTcp(s.peers[index]),row[6+index],mode+' peer'+index);
    }
});

test('명령 참가자 조회는 모듈러 DWORD/실제 잔여 물리이며40칸 관문을 추가하지 않는다',async(t)=>{
    const s=await scene(t),bytes=s.store.bytes(s.challenge);assert.equal(rootCommandPlayer(s.runtime,s.challenge,40).byteOffset-bytes.byteOffset,0x2ad8);assert.throws(()=>rootCommandPlayer(s.runtime,s.challenge,41),/물리 범위/u);assert.equal(rootCommandPlayer(s.runtime,s.challenge,0x80000001).byteOffset-bytes.byteOffset,0xd78+188);const row=rootCommandPlayerRow(s.runtime,1,2,'{NAME}:{SID}:{BATTLE}:{SLOT}');assert.deepEqual(row.bytes(),Uint8Array.from([255,128,...Buffer.from('77:77:-1:-2147483648')]));assert.equal(rootCommandPlayerRow(s.runtime,0,0,'row').raw(),'');assert.throws(()=>rootCommandPlayerRow(s.runtime,-1,0,'row'),/존 표 범위/u);
});

test('권한/쌍 실패는 장치를 요구하지 않고 실제 페이지/파일 완료와 실패 접두를 유지한다',async(t)=>{
    const s=await scene(t),caller=rootCommandPlayer(s.runtime,s.challenge,1);put(caller,0x75,0,1);delete s.challengeHooks.expandCommandPage;delete s.challengeHooks.sharedFiles;await s.runtime.invoke('adminPageCommand',s.challenge,1,null,null,null,null);put(caller,0x75,2,1);await s.runtime.invoke('adminPageCommand',s.challenge,1,null,'SHUTUP','bad',null);assert.throws(()=>rootCommandFiles(s.runtime),/미연결/u);let expanded=false;s.challengeHooks.expandCommandPage=async(page)=>{await Promise.resolve();RootCommandPages.replace(page,'{VALUE}','done');expanded=true;};const page=await rootCommandPage(s.runtime,'[A]{VALUE}[END]','A');assert.equal(expanded,true);assert.equal(page.raw(),'done');delete s.challengeHooks.expandCommandPage;assert.equal((await rootCommandPage(s.runtime,'[A]{VALUE}[END]','A',false)).raw(),'{VALUE}');
    s.challengeHooks.sharedFiles=s.f.files;const target=rootCommandPlayer(s.runtime,s.challenge,2);s.f.storage.saveSubscribers=()=>{throw new Error('사용자 저장 실패');};await assert.rejects(()=>s.runtime.invoke('adminPageCommand',s.challenge,1,SOURCE,'SHUTUP','1X2','Fallback'),/사용자 저장 실패/u);assert.equal(read(target,0x74,1),1);assert.deepEqual(s.f.tables.markedSubscribers,[9,77,77]);assert.equal(s.events.some((entry)=>entry.startsWith('wire\t')),false);
});

test('하위 TCP만 닫은 뒤 같은 token/참가자를 남기고 관리 저장 완료 뒤 닫기를 선택한다',async(t)=>{
    const s=await scene(t),token=read(s.store.bytes(s.challenge),0x2ae0),before=s.runtime.player(s.challenge,2).slice();s.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(0x6d);const original=s.f.files.banAndSave.bind(s.f.files);let completed=false;s.f.files.banAndSave=async(subscriber)=>{await Promise.resolve();original(subscriber);completed=true;};const close=s.transport.closeSocket.bind(s.transport);s.transport.closeSocket=async(current)=>{assert.equal(completed,true);await close(current);};await s.runtime.invoke('adminPageCommand',s.challenge,1,SOURCE,'FORTBAN','1X2','Fallback');const node=s.transport._get(token);assert.equal(node.socket.isOpen(),false);assert.equal(node.retired,false);assert.equal(node.destroyed,false);assert.equal(read(s.store.bytes(s.challenge),0x2ae0),token);assert.deepEqual(s.runtime.player(s.challenge,2),before);assert.equal(saved(s).startsWith('1:'),true);assert.deepEqual(s.f.tables.blockedSubscribers,[9,77]);assert.equal(s.events.filter((event)=>event.startsWith('wire\t')).length,1);assert.ok(new RootCommandPage('x').bytes() instanceof Uint8Array);
});
