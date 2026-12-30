// CPP41h24사례와 실제 TCP3peer·시계/현재 수신자·실패 앞 효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {ROOT_CHALLENGE_CHAT_OPERATIONS} from '../src/root/challenge-chat.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {readRootField as read,putRootField as put,putRootText,rootChallengePacket} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {makeLaunchScene,collectLaunchTcp} from './root-challenge-launch-support.mjs';

// Node 소켓은 메인/검사 전용이며 renderer 전역에는 올리지 않는다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 실제 CPP stdout/출처를 읽고 빈 peer 출력 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-chat-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-chat-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 실제 OS accept 반환만 유한 기한에 기다린다.
async function until(readValue) { const end=performance.now()+10000;while(performance.now()<end){const value=readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 채팅 TCP 준비 시간 초과'); }
// 같은 CCh/전송/채팅 본문과 독립 TCP3peer를 준비한다.
async function scene(t,clock=()=>0) {
    const s=makeLaunchScene(t,ROOT_CHALLENGE_CHAT_OPERATIONS),bytes=s.store.bytes(s.challenge);bytes.fill(0);put(bytes,0,1);put(bytes,0x2b7c,0xa5a5a5a5);Object.assign(s.runtime._options,{multiLineLimit:6,spamTime:2,spamCount:3});s.challengeHooks.participantClock=clock;s.hooks.exit=(code)=>s.events.push('exit\t'+code);const listener=new RootSocketDevice();s.devices.push(listener);assert.equal(await listener.listen(0),true);const local=listener.localAddress(),port=(local[2]<<8)|local[3],peers=[],tokens=[];
    // 현재1..3 참가자를 실제 accepted stream에 게시하며 각 peer 소유권은 독립이다.
    for(let id=1;id<=3;id++){const peer=new RootSocketDevice();s.devices.push(peer);peers.push(peer);assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')),true);const socket=await until(()=>{const result=listener.accept();if(result.result<0)throw new Error('실제 채팅 accept 실패');return result.result===1&&result.device;});s.devices.push(socket);const token=s.transport.adoptTransferredStream(socket);tokens.push(token);s.transport.connection(token).sender=256+id;s.transport.setBuffered(token,true);put(bytes,0x2ad8+id*4,token);const player=s.runtime.player(s.challenge,id);put(player,0,id);put(player,4,id===1?42:id===2?77:99);putRootText(player,0x26,id===1?'Source':id===2?'Other':'Observer');put(player,0x64,1);}listener.close();return{...s,peers,tokens};
}
// 원문의 가변41h 물리와 두 수신자 입력이다.
function request(message='hello',targets=[77,42]) { const text=new TextEncoder().encode(message),input=rootChallengePacket(0x41,128,128);put(input,0,3,1);put(input,5,1,1);put(input,6,42);put(input,10,7,2);put(input,12,text.length+1,2);put(input,14,targets.length,1);putRootText(input,15,'Source');putRootText(input,22,text);for(let index=0;index<targets.length;index++)put(input,23+text.length+index*4,targets[index]);return input; }
// 전체 물리는 최초 다른 BYTE와 폭으로 비교해 큰 실패 출력을 제한한다.
function equalBytes(actual,expected,label) { const bytes=Buffer.from(expected,'hex');assert.equal(actual.length,bytes.length,label+' 폭');assert.equal(actual.findIndex((value,index)=>value!==bytes[index]),-1,label+' 최초 차이'); }

test('CPP41h24사례의 전체 CCh/scratch/입력/이벤트·실제 TCP3peer EOF 바이트가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,24);
    // 실제 CPP의 두 CRT clock 반환만 host 입력으로 사용하고 제품 출력은 정규화하지 않는다.
    for(const row of rows){const mode=Number(row[0]),expected=Buffer.from(row[2],'hex'),clocks=[read(expected,0xd78+188+0x68),read(expected,0xd78+188+0x6c)];let clockIndex=0;const s=await scene(t,()=>{assert.ok(clockIndex<2);return clocks[clockIndex++];}),message=mode===1?'prefix .test suffix':mode===2?'.test1':mode===3||mode===11?'one\ntwo\nthree':mode===4?'한글~4a~4b':'hello',input=request(message,[mode===7?123456:77,mode===15?77:mode===16?99:42]),targets=23+new TextEncoder().encode(message).length,player=s.runtime.player(s.challenge,1);
        if(mode===0){put(input,14,1,1);put(input,targets,0);}if(mode===3)s.runtime._options.multiLineLimit=1;if(mode===5)s.runtime._options.spamCount=1;if(mode===6)s.runtime._options.spamTime=0;if(mode===8)put(player,0x74,1,1);if(mode===9||mode===16)put(s.runtime.player(s.challenge,3),0x75,mode===16?2:1,1);if(mode===10)put(s.runtime.player(s.challenge,2),0x64,0);if(mode===11){put(player,0x75,1,1);s.runtime._options.multiLineLimit=0;s.runtime._options.spamCount=1;put(player,0x70,4);}if(mode===12){put(input,10,0,2);put(input,12,6,2);putRootText(input,15,'hello');put(input,21,77);put(input,25,42);}if(mode===13)put(input,10,0xfff0,2);if(mode===14)put(input,12,65535,2);if(mode===17)s.state.exitRequested=true;if(mode===18)s.state.modeFlags=0;if(mode===20)s.state.challengeStateCount=100;if(mode===21)put(s.runtime.player(s.challenge,0),4,77);if(mode===22){put(player,0x75,2,1);s.runtime._options.spamCount=1;}if(mode===23){put(input,10,0xffff,2);put(input,12,8,2);put(input,14,1,1);put(input,22,77);}
        // 사례별 0x41 채팅 패킷을 실행해 CCh, 버퍼, 입력, 사건 기록을 CPP 관측과 비교하고 연결을 닫는다.
        const run=()=>invokeRootPacketDirect(s.transport.packetHandlers(),0x41,mode===19?0xffffff00:mode===20?13057:257,null,input);if(row[1]==='ok')await run();else await assert.rejects(run,mode===17?/_exit/u:/범위/u);await s.store.flush(s.challenge);equalBytes(s.store.bytes(s.challenge),row[2],mode+' CCh');equalBytes(s.runtime.sharedPacket(),row[3],mode+' scratch');equalBytes(input,row[4],mode+' input');assert.deepEqual(s.events,Buffer.from(row[5],'hex').toString('utf8').replace(/\n$/u,'').split('\n').filter(Boolean),mode+' events');for(const token of s.tokens)await s.transport.close(token);
        // 논리 송신과 별개로 세 실제 채널을 EOF까지 모아 대조한다.
        for(let index=0;index<3;index++)equalBytes(await collectLaunchTcp(s.peers[index]),row[6+index],mode+' peer'+index);
    }
});

test('빈도는 signed DWORD 차의 정수초/동률과 별도 두 번째 CRT 시각으로 재시작한다',async(t)=>{
    const clocks=[5000,7000],s=await scene(t,()=>clocks.shift()),player=s.runtime.player(s.challenge,1);put(player,0x6c,1000);put(player,0x70,3);s.runtime._options.spamTime=4;await s.runtime.invoke('chat',s.challenge,1,request());assert.equal(read(player,0x68),5000);assert.equal(read(player,0x6c),7000);assert.equal(read(player,0x70),0);assert.equal(clocks.length,0);
    let count=0;s.challengeHooks.participantClock=()=>{count++;return 1999;};put(player,0x6c,1000);s.runtime._options.spamTime=0.5;await s.runtime.invoke('chat',s.challenge,1,request());assert.equal(count,1);assert.equal(read(player,0x70),1);assert.equal(read(player,0x6c),1000);s.runtime._options.spamTime=NaN;await s.runtime.invoke('chat',s.challenge,1,request());assert.equal(read(player,0x70),2);
});

test('직접 송신 완료 뒤 현재 수신자/관리자를 다시 읽고 마지막 대상 DWORD를 감시자에게 전달한다',async(t)=>{
    const s=await scene(t),input=request(),originalSend=s.transport.send.bind(s.transport),at=28;let changed=false;s.transport.send=async(token,packet)=>{await originalSend(token,packet);if(!changed){changed=true;await Promise.resolve();put(input,at+4,99);put(s.runtime.player(s.challenge,3),0x75,2,1);}};await s.runtime.invoke('chat',s.challenge,1,input);const sent=s.events.filter((event)=>event.startsWith('wire\t')).map((event)=>{const fields=event.split('\t'),bytes=Buffer.from(fields[2],'hex');return[Number(fields[1]),read(bytes,28)];});assert.deepEqual(sent,[[258,77],[259,99]]);assert.equal(read(input,28),99);assert.equal(input[14],1);
});

test('명령은 원문 부분 검색/대소문자를 유지하고 줄 거부는 시각과 원문 물리를 변경하지 않는다',async(t)=>{
    const s=await scene(t,()=>{throw new Error('선택되면 안 되는 CRT 시각');}),command=request('prefix .test1 suffix'),before=command.slice();await s.runtime.invoke('chat',s.challenge,1,command);assert.deepEqual(command,before);s.runtime._options.multiLineLimit=0;const rejected=request('a\nb'),snapshot=rejected.slice();await s.runtime.invoke('chat',s.challenge,1,rejected);assert.deepEqual(rejected,snapshot);const bytes=s.events.filter((event)=>event.startsWith('wire\t')).map((event)=>Buffer.from(event.split('\t')[2],'hex'));assert.ok(bytes[1].includes(Buffer.from([0x72,0x92,0x73])));assert.equal(bytes[1].includes(Buffer.from([0xc2,0x92])),false);assert.equal(await s.runtime.invoke('chatCommand',s.challenge,1,'.TEST'),false);
});
