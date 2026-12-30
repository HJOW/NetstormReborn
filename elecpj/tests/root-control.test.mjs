// CPP 인사/LAN24사례의 현재 번호표/입력/실제 TCP2peer·UDP 공지와 async 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootControl,rootLocalServerDiscoveryPacket} from '../src/root/root-control.js';
import {readRootField as read,putRootField as put,rootChallengePacket} from '../src/root/challenge-detail.js';
import {createRootConnectionState} from '../src/root/connection-state.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {makeControlScene,controlState,controlHex as hex,collectControlTcp} from './root-control-support.mjs';

// 실제 CPP stdout/출처와 빈 마지막 UDP 열을 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-control-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-control-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// CPP와 같은 명시 입력만 준비하며 실제 수신/전송·반납은 제품 부모가 실행한다.
async function prepare(s,mode) { let packet=rootChallengePacket(0x0b,12,12),type=0x0b,sender=1,connection=s.transport.connection(s.tokens[0]),receiver;put(packet,8,0);if(mode===1)connection=null;if(mode===2||mode===3){s.state.transceivers[1]=0;if(mode===2)connection=null;}if(mode===4){sender=0xffffffff;connection=null;s.state.pending[1]=s.tokens[0];s.state.pendingCount=2;}if(mode===5)sender=256;if(mode===6){sender=0x80000000;connection=null;}if(mode===7||mode===9)s.state.exitRequested=1;if(mode===8||mode===9){type=0x0c;packet=new Uint8Array();}
    if(mode>=10){type=0x66;packet=rootLocalServerDiscoveryPacket(mode===16?1:0,0x12345678);if(mode===11||mode===14){sender=mode===11?0xffffffff:0xffffffe0;s.state.transceivers[1]=0;s.state.pending[1]=s.tokens[0];s.state.pendingCount=2;s.transport.connection(s.tokens[0]).sender=0xffffffff;}if(mode===12)sender=0;if(mode===13)sender=256;if(mode>=15)s.state.modeFlags=2;if(mode===15)packet=packet.slice(0,4);if(mode===18){s.state.modeFlags=0;packet=new Uint8Array();sender=0;}if(mode===19){s.state.modeFlags=0;s.state.exitRequested=1;packet=new Uint8Array();}
        if(mode>=20){receiver=s.socketFactory();assert.equal(await receiver.openDatagram(0),true);const address=receiver.localAddress();s.options.broadcastPort=(address[2]<<8)|address[3];const udp=await s.transport.openDatagram(0);s.state.udpBroadcastId=udp;s.tokens.push(s.state.transceivers[udp]);if(mode===22)s.state.ipxBroadcastId=256;if(mode===23)s.transport.packetHandlers().observePacket(0x66,(bytes,sending)=>{if(sending)put(bytes,8,(read(bytes,8)+1)>>>0);});}
    }return{packet,type,sender,connection,receiver};
}

test('CPP24사례의 모든 번호표/카운터·입력/이벤트·TCP2peer/실제 UDP가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,24);
    // 각 실제 수신 포트는 OS가 선택하며 패킷/현재 번호표는 정규화하지 않는다.
    for(const row of rows){const mode=Number(row[0]),s=await makeControlScene(t),{packet,type,sender,connection,receiver}=await prepare(s,mode);let result='ok';try{if([20,22,23].includes(mode))await s.control.announce();else await invokeRootPacketDirect(s.transport.packetHandlers(),type,sender,connection,packet);}catch(error){assert.ok(error instanceof Error);result=error instanceof RangeError?'range':'failure';}assert.equal(result,row[1],mode+' result');assert.equal(controlState(s),row[2],mode+' state');assert.equal(hex(packet),row[3],mode+' input');assert.deepEqual(s.events,Buffer.from(row[4],'hex').toString('utf8').replace(/\n$/u,'').split('\n').filter(Boolean),mode+' events');for(const token of s.tokens){try{await s.transport.close(token);}catch(error){assert.ok(error instanceof RangeError);}}for(let index=0;index<s.peers.length;index++)assert.equal(hex(await collectControlTcp(s.peers[index])),row[5+index],mode+' peer'+index);let count=0;const chunks=[];
        // UDP는 실제 세 데이터그램을 개별 수신하고 CPP와 같은 wire 순서로 합친다.
        if(receiver){const deadline=performance.now()+2000;while(count<3&&performance.now()<deadline){const buffer=new Uint8Array(8192),source=new Uint8Array(20),received=receiver.receiveDatagram(buffer,source);if(received<0)throw new Error('실제 Root UDP 수신 실패');if(received){chunks.push(buffer.slice(0,received));count++;}else await new Promise((resolve)=>setTimeout(resolve,2));}}assert.equal(count,Number(row[7]),mode+' UDP count');assert.equal(hex(Buffer.concat(chunks)),row[8],mode+' UDP bytes');
    }
});

test('인사 동일성 진단이 현재 표를 바꿔도 처음 조회한 실제 노드의 Send/Flush를 완료한다',async(t)=>{
    const s=await makeControlScene(t),original=s.transport.send.bind(s.transport);let completed=false;s.hooks.assertion=(expression,file,line)=>{assert.equal(line,462);assert.equal(expression,'t == _t');s.state.transceivers[1]=s.tokens[1];};s.transport.send=async(token,packet)=>{assert.equal(token,s.tokens[0]);await original(token,packet);await Promise.resolve();completed=true;};const flush=s.transport.flush.bind(s.transport);s.transport.flush=async(token)=>{assert.equal(completed,true);assert.equal(token,s.tokens[0]);await flush(token);};await s.control.receiveGreeting(1,null);assert.equal(s.state.transceivers[1],s.tokens[1]);assert.equal(s.events.filter((event)=>event.startsWith('wire\t1\t')).length,1);s.state.exitRequested=1;await assert.rejects(()=>s.control.receiveGreeting(1,null),/_exit 장치가 복귀/u);
});

test('공지의 같은 mutable12BYTE·처음 목적지/노드와 현재 다음 번호·실패 접두를 유지한다',async()=>{
    const state=createRootConnectionState(),options={basePort:-2,broadcastPort:0x12345},calls=[];state.transceivers[1]=11;state.udpBroadcastId=1;let first;const transport={lifecycle:()=>({}),sendTo:async(token,packet,destination)=>{await Promise.resolve();first??=packet;assert.equal(packet,first);calls.push([token,packet.slice(),destination.slice()]);put(packet,8,(read(packet,8)+1)>>>0);options.basePort=7;options.broadcastPort=9;state.transceivers[1]=99;if(calls.length===2)throw new Error('실제 SendTo 선택 실패');}},control=new RootControl(state,transport,options,null,null,null);await assert.rejects(()=>control.announce(),/SendTo 선택 실패/u);assert.equal(calls.length,2);assert.deepEqual(calls.map((call)=>call[0]),[11,11]);assert.deepEqual(calls.map((call)=>read(call[1],8)),[0xfffffffe,0xffffffff]);assert.ok(calls.every((call)=>call[2][2]===0x23&&call[2][3]===0x45&&read(call[2],4)===0xffffffff));assert.equal(read(first,8),0);
});

test('현재 등록/버전·빈0ch와 선택 진단 미연결은 source 경계를 구별한다',async(t)=>{
    // 패킷 종류별 등록의 버전이 1이고 가변 또는 12바이트 길이인지 확인한다.
    const s=await makeControlScene(t),dispatch=s.transport.packetHandlers();for(const type of [0x0b,0x0c,0x11,0x12,0x66]){assert.equal(dispatch.registration(type).version,1);assert.equal(dispatch.registration(type).length,type===0x0b||type===0x0c?0xffff:12);}await invokeRootPacketDirect(dispatch,0x0c,0,null,new Uint8Array());await assert.rejects(()=>invokeRootPacketDirect(dispatch,0x11,0,null,new Uint8Array()),/실제 진단 본문 미연결/u);assert.throws(()=>s.control.connect('tcp,127.0.0.1:6799,c'),/실제 진단 본문 미연결/u);assert.equal(s.events.length,0);
});
