// R 송신 부모의 observer/현재 기록·집합 포인터·부분 쓰기와 실제 TCP/UDP 루프백을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RawPacketDispatch} from '../../webpj/www/core/raw-packet-dispatch.js';
import {RootTransceiverNode} from '../src/root/transceiver-internals.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {sendRootTransceiver,flushRootTransceiver,setRootTransceiverBuffered} from '../src/root/transceiver-send.js';

// 실제 main 소켓은 마지막 두 시험에서만 사용한다. 앞의 시험은 부분 반환/실패 장치 계약을 분리한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 실제 헤더/본문을 가진 현재 가변 길이 패킷이다.
function packet(length=5) { const bytes=new Uint8Array(length).fill(9);bytes.set([1,0x21,length&255,length>>>8]);return bytes; }
// 실제 IPv4/LAN20BYTE 목적지를 고정한다.
const destination=()=>new RootAddressCodec().parse('udp,127.0.0.1:6799');
// await의 실제 완료를 임의 시간 대신 시험이 직접 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }
// 실제 등록표/Node를 사용하고 OS 반환만 명시한다. _emit은 동기 flush의 상위 통지 요청을 관측한다.
function protocol(tcp=true) {
    const events=[],node=new RootTransceiverNode();node.token=1;node.input=new Uint8Array(32).fill(255);node.write=new Uint8Array(16).fill(255);node.bufferSize=16;node.connection.flags=0x24;node.connection.sender=3;
    node.socket={flags:()=>tcp?0x54:0x62,send:(bytes)=>{events.push(['send',bytes.slice()]);return bytes.length;},sendTo:async(bytes,address)=>{events.push(['sendTo',bytes.slice(),address.slice()]);return bytes.length;}};
    const owner={activeCalls:0,collect:()=>events.push('collect'),_get:(token)=>{if(token!==1)throw new RangeError('token');return node;},_hooks:{log:(...args)=>events.push(['log',...args]),assertion:(...args)=>events.push(['assert',...args]),record:(direction,connection,bytes,length)=>events.push(['record',direction,connection.sender,bytes.slice(),length])},_emit:(current,type)=>events.push(['emit-request',type])};
    const hooks={now:()=>1,record:()=>{},terminate:()=>{},close:()=>{node.destroyed=true;},release:()=>{node.retired=true;}},handlers=new RawPacketDispatch(hooks);handlers.register(2,()=>events.push('control2'));owner.packetHandlers=()=>handlers;owner._dispatchHooks=()=>hooks;return{owner,node,events,handlers};
}
// 실제 OS 결과만 반복 조회하며 상태 플래그나 전송 성공을 쓰지 않는다.
async function until(read) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 송신 준비 기한 초과'); }
// 실제 owner/외부 socket을 전부 먼저 닫고 OS 반납을 함께 기다린다.
function actual(t) {
    const devices=[],events=[],make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},connections=createRootConnectionState(),owner=new RootTransceiverTransport(connections,createRootNetworkState(),{now:()=>1,captureNow:()=>2,record:(direction,connection,bytes,length)=>events.push(['record',direction,bytes.slice(),length]),assertion:()=>{throw new Error('unexpected assert');},log:(...args)=>events.push(['log',...args])},{createSocket:make});
    // 종료 때 owner와 모든 소켓을 반납하도록 예약하고 시험 도구를 돌려준다.
    t.after(async()=>{owner.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});return{owner,connections,events,devices,make};
}
// TCP에는 패킷 경계가 없으므로 실제 수신 BYTE를 필요한 길이까지만 모은다.
async function receive(socket,length) { const output=new Uint8Array(length);let used=0;await until(()=>{const count=socket.receive(output.subarray(used));if(count<0)throw new Error('TCP receive:'+socket.lastError());used+=count;return used===length;});return output; }

test('직접 송신은 observer 뒤 현재 길이로 쓰고 OS 복귀 뒤 현재 sender/헤더로 기록한다',async()=>{
    const{owner,node,events,handlers}=protocol(),bytes=packet();handlers.observePacket(0x21,(current,sending)=>{assert.equal(sending,1);current[4]=7;events.push('observer');});node.socket.send=(current)=>{events.push(['send',current.slice()]);bytes[2]=4;node.connection.sender=99;return current.length;};await sendRootTransceiver(owner,1,bytes);assert.equal(events[0],'observer');assert.deepEqual([...events[1][1]],[1,0x21,5,0,7]);const record=events.find((entry)=>Array.isArray(entry)&&entry[0]==='record');assert.equal(record[1],true);assert.equal(record[2],99);assert.equal(record[4],4);assert.equal(owner.activeCalls,0);
    const invalid=packet();invalid[2]=6;await assert.rejects(()=>sendRootTransceiver(owner,1,invalid),/선언\/물리/u);
});

test('직접 TCP 짧은 쓰기는 무기록이고 UDP 짧은 쓰기는 통지 뒤 생존하면 기록한다',async()=>{
    const tcp=protocol();tcp.node.socket.send=()=>0;await sendRootTransceiver(tcp.owner,1,packet());assert.ok(tcp.events.some((entry)=>Array.isArray(entry)&&entry[0]==='log'&&entry[2]==='write buffer underflow from R transceiver\n'));assert.equal(tcp.events.includes('control2'),true);assert.equal(tcp.events.some((entry)=>Array.isArray(entry)&&entry[0]==='record'),false);
    const udp=protocol(false);udp.node.socket.sendTo=async()=>0;await sendRootTransceiver(udp.owner,1,packet(),destination());assert.equal(udp.events.includes('control2'),true);assert.equal(udp.events.filter((entry)=>Array.isArray(entry)&&entry[0]==='record').length,1);
    const wrong=protocol();wrong.node.socket.sendTo=async()=>0;await sendRootTransceiver(wrong.owner,1,packet(),destination());const diagnostic=wrong.events.find((entry)=>Array.isArray(entry)&&entry[0]==='assert');assert.deepEqual(diagnostic.slice(1),['getFlags() & zoDGRAMBASED','c:\\ns\\zacket\\zacket.cpp',1032]);
});

test('UDP await는 목적지 사본/현재 sender/외곽 대여를 유지하고 늦은 완료가 반납한 Node를 기록하지 않는다',async()=>{
    const{owner,node,events}=protocol(false),hold=deferred(),entered=deferred(),address=destination(),original=address.slice();let selected;
    node.socket.sendTo=async(bytes,current)=>{selected=current;entered.resolve();await hold.promise;return bytes.length;};const pending=sendRootTransceiver(owner,1,packet(),address);await entered.promise;address.fill(0);node.connection.sender=7;assert.deepEqual(selected,original);assert.equal(owner.activeCalls,1);hold.resolve();await pending;assert.equal(events.find((entry)=>Array.isArray(entry)&&entry[0]==='record')[2],7);assert.equal(owner.activeCalls,0);
    const late=protocol(false),release=deferred(),ready=deferred();late.node.socket.sendTo=async()=>{ready.resolve();await release.promise;return -1;};const cancelled=sendRootTransceiver(late.owner,1,packet(),destination());await ready.promise;late.node.retired=true;late.node.destroyed=true;release.resolve();await cancelled;assert.equal(late.events.includes('control2'),false);assert.equal(late.events.some((entry)=>Array.isArray(entry)&&entry[0]==='record'),false);assert.equal(late.owner.activeCalls,0);
});

test('집합 재할당은 쓰기만 늘리고 초기 접두/현재 input을 보존하며 자기 별칭 재할당은 거부한다',async()=>{
    const{owner,node}=protocol();setRootTransceiverBuffered(owner,1,true);const input=node.input;await sendRootTransceiver(owner,1,packet(13));assert.equal(node.write.length,1041);assert.equal(node.bufferSize,1041);assert.equal(node.input,input);assert.equal(node.input.length,32);assert.deepEqual([...node.write.subarray(0,4)],[255,255,255,255]);assert.deepEqual(node.write.subarray(4,17),packet(13));assert.equal(node.write[17],0);setRootTransceiverBuffered(owner,1,true);assert.equal(node.cursor,4);assert.equal(node.aggregate,0);
    const alias=protocol();setRootTransceiverBuffered(alias.owner,1,true);const self=alias.node.write.subarray(0,12);self.set(packet(12));await assert.rejects(()=>sendRootTransceiver(alias.owner,1,self),/자체 별칭/u);assert.equal(alias.node.cursor,4);assert.equal(alias.owner.activeCalls,0);
});

test('집합 확정/부분5·대기0·잔여9 쓰기는 예약 헤더와 현재 확정 접두만 이동한다',async()=>{
    const{owner,node,events}=protocol();setRootTransceiverBuffered(owner,1,true);await sendRootTransceiver(owner,1,packet());await sendRootTransceiver(owner,1,packet());const counts=[5,0,9],sent=[];node.socket.send=(bytes)=>{sent.push(bytes.slice());return counts.shift();};flushRootTransceiver(owner,1);assert.equal(node.aggregate,9);assert.equal(node.cursor,13);assert.equal(sent[0][0],255);assert.deepEqual([...sent[0].subarray(1,4)],[4,14,0]);flushRootTransceiver(owner,1);assert.equal(node.aggregate,9);assert.equal(node.cursor,13);flushRootTransceiver(owner,1);assert.equal(node.aggregate,0);assert.equal(node.cursor,4);assert.deepEqual(sent[1],sent[0].subarray(5));assert.deepEqual(sent[2],sent[1]);assert.equal(events.filter((entry)=>Array.isArray(entry)&&entry[0]==='record').length,2);setRootTransceiverBuffered(owner,1,false);assert.equal(node.connection.flags&2,0);
});

test('송신 한계/65535 상한·물리 포인터·끄기 진단과 폐기 패킷은 실제 쓰기 성공을 합성하지 않는다',async()=>{
    const limited=protocol();setRootTransceiverBuffered(limited.owner,1,true);await sendRootTransceiver(limited.owner,1,packet());limited.node.writeLimit=1;flushRootTransceiver(limited.owner,1);assert.ok(limited.events.some((entry)=>Array.isArray(entry)&&entry[0]==='emit-request'));assert.equal(limited.events.some((entry)=>Array.isArray(entry)&&entry[0]==='send'),false);setRootTransceiverBuffered(limited.owner,1,false);assert.ok(limited.events.some((entry)=>Array.isArray(entry)&&entry[0]==='assert'&&entry[3]===1147));
    const overflow=protocol();setRootTransceiverBuffered(overflow.owner,1,true);overflow.node.write=new Uint8Array(65536);overflow.node.bufferSize=65536;overflow.node.cursor=65534;overflow.node.aggregate=65530;overflow.node.socket.send=()=>0;await sendRootTransceiver(overflow.owner,1,packet());assert.ok(overflow.events.some((entry)=>Array.isArray(entry)&&entry[0]==='log'&&entry[2]==='write buffer overflow from R transceiver\n'));assert.equal(overflow.events.some((entry)=>Array.isArray(entry)&&entry[0]==='record'),false);
    const physical=protocol();setRootTransceiverBuffered(physical.owner,1,true);physical.node.aggregate=9;assert.throws(()=>flushRootTransceiver(physical.owner,1),/포인터/u);assert.equal(physical.owner.activeCalls,0);
    const retired=protocol();await sendRootTransceiver(retired.owner,1,Uint8Array.of(0,0x7f,4,0));await sendRootTransceiver(retired.owner,1,Uint8Array.of(0,4,8,0,0,0x80,4,0));assert.deepEqual(retired.events,['collect','collect']);
});

test('실제 TCP 직접5BYTE와 집합14BYTE는 같은 Node/현재 기록으로 왕복한다',async(t)=>{
    const{owner,connections:c,make,devices,events}=actual(t),server=make();assert.equal(await server.listen(0),true);const local=server.localAddress(),id=await owner.connectStream('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c',new RootAddressCodec()),token=c.transceivers[id],peer=await until(()=>{const current=server.accept();return current.result===1&&current.device;});devices.push(peer);
    await sendRootTransceiver(owner,token,packet());assert.deepEqual(await receive(peer,5),packet());setRootTransceiverBuffered(owner,token,true);await sendRootTransceiver(owner,token,packet());await sendRootTransceiver(owner,token,packet());flushRootTransceiver(owner,token);const combined=await receive(peer,14);assert.deepEqual([...combined],[255,4,14,0,...packet(),...packet()]);assert.equal(owner._get(token).aggregate,0);assert.equal(owner._get(token).cursor,4);assert.equal(events.filter((entry)=>entry[0]==='record').length,3);setRootTransceiverBuffered(owner,token,false);
});

test('실제 UDP의 observer 뒤 BYTE·목적지/현재 source와 송신 기록을 보존한다',async(t)=>{
    const{owner,connections:c,make,events}=actual(t),id=await owner.openDatagram(0),token=c.transceivers[id],peer=make();assert.equal(await peer.openDatagram(0),true);owner.packetHandlers().observePacket(0x21,(bytes)=>{bytes[4]=7;});const local=peer.localAddress(),address=new RootAddressCodec().parse('udp,127.0.0.1:'+((local[2]<<8)|local[3]));await sendRootTransceiver(owner,token,packet(),address);const output=new Uint8Array(8),source=new Uint8Array(20);assert.equal(await until(()=>peer.receiveDatagram(output,source)),5);assert.deepEqual([...output.subarray(0,5)],[1,0x21,5,0,7]);assert.deepEqual(source.subarray(2,4),owner._get(token).socket.localAddress().subarray(2,4));const record=events.find((entry)=>entry[0]==='record');assert.equal(record[1],true);assert.equal(record[3],5);assert.equal(record[2][4],7);
});

test('공개 Send/Flush/SetBuffered와2번 종료는 남은 실제 집합을 먼저 보내고 OS를 닫는다',async(t)=>{
    const{owner,connections:c,make,devices,events}=actual(t),server=make();assert.equal(await server.listen(0),true);const local=server.localAddress(),id=await owner.connectStream('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c',new RootAddressCodec()),token=c.transceivers[id],node=owner._get(token),peer=await until(()=>{const current=server.accept();return current.result===1&&current.device;});devices.push(peer);
    await owner.send(token,packet());assert.deepEqual(await receive(peer,5),packet());owner.setBuffered(token,true);await owner.send(token,packet());await owner.send(token,packet());owner.flush(token);assert.deepEqual([...await receive(peer,14)],[255,4,14,0,...packet(),...packet()]);
    await owner.send(token,packet());owner.installTerminationReceiver();await owner.terminate(token);assert.deepEqual([...await receive(peer,9)],[255,4,9,0,...packet()]);await until(()=>peer.receive(new Uint8Array(1))===-1);assert.equal(node.destroyed,true);assert.equal(node.retired,true);assert.equal(c.transceivers[id],0);assert.equal(owner.tokenFor(node.connection),0);assert.equal(owner.callbacksActive(),false);assert.equal(events.filter((entry)=>entry[0]==='record').length,4);
    owner.dispose();await assert.rejects(()=>owner.send(token,packet()),/반납된/u);assert.throws(()=>owner.flush(token),/반납된/u);
});
