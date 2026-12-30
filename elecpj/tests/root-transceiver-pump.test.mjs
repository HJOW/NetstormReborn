// R 전송 Pump의 현재 Node 어댑터/외곽 수명과 실제 UDP·두 owner TCP 왕복을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootTransceiverNode} from '../src/root/transceiver-internals.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {pumpRootTransceiver} from '../src/root/transceiver-pump.js';

// 실제 main OS 소켓이며 renderer/전역에는 전달하지 않는다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// await 경계를 임의 sleep 대신 명시적으로 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }
// 같은 현재 Node/표와 가상 select 결과만 관측하는 부모 계약이다.
function protocol() {
    const events=[],connections=createRootConnectionState(),network=createRootNetworkState(),nodes=new Map();
    // callback 뒤 일반 슬롯이 새 token으로 바뀌는 경우까지 같은 실제 Node 계약을 준비한다.
    for(const token of [11,22,33]){const node=new RootTransceiverNode();node.connection.received=100;node.socket={flags:()=>0x54,status:()=>1,handle:()=>token*10};nodes.set(token,node);}
    connections.transceivers[1]=11;connections.pending[1]=22;connections.pendingCount=2;
    const owner={activeCalls:0,_pumping:false,_connections:connections,_network:network,_hooks:{captureNow:()=>{events.push('clock');return 100;},log:(...args)=>events.push(['log',...args]),assertion:(...args)=>events.push(['assert',...args]),formatAddress:()=>{events.push('address');return 'current';}},_get:(token)=>nodes.get(token),collect:()=>events.push('collect'),terminate:(token)=>{events.push(['end',token]);connections.transceivers[1]=0;},lifecycle:()=>({close:(token)=>events.push(['close',token])}),receiveOne:async(token,dispatch)=>events.push(['receive',token,dispatch]),flush:(token)=>events.push(['flush',token])};
    return{owner,connections,network,nodes,events};
}
// 실제 OS 결과/현재 표만 유한하게 조회한다.
async function until(read) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 Pump 준비 기한 초과'); }
// 한 시험의 여러 owner와 socket은 모두 먼저 닫고 실제 OS 반납을 함께 기다린다.
function actual(t) {
    const devices=[],owners=[],events=[],make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;};
    const create=()=>{const connections=createRootConnectionState(),network=createRootNetworkState();let captures=0;const owner=new RootTransceiverTransport(connections,network,{now:()=>100,captureNow:()=>{captures++;return 100;},record:()=>events.push('record'),assertion:()=>{throw new Error('unexpected assert');},log:(...args)=>events.push(['log',...args])},{createSocket:make,select:RootSocketDevice.select});owner.packetHandlers().requireLength(0x21,0xffff);owner.packetHandlers().version(0x21,1,0);owner.packetHandlers().register(0x21,()=>events.push('receive'));owners.push(owner);return{owner,connections,network,captures:()=>captures};};
    // 종료 때 전송 owner와 소켓을 반납하고 닫힘을 기다리도록 예약한다.
    t.after(async()=>{for(const owner of owners)owner.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});return{devices,owners,events,make,create};
}
// 원문의 실제5BYTE 가변 패킷이다.
const packet=()=>Uint8Array.of(1,0x21,5,0,9);
// 이 시험에는 Challenge/보조 소켓이 없으며 해당 미선택 경로만 명시 false다.
const upper=()=>({auxiliaryActive:()=>false});

test('Pump는 실제 Node getter·한 시각·값 복사 upper와 select 오류 뒤 현재 수신/flush를 연결한다',async()=>{
    const{owner,connections:c,events}=protocol(),initialClock=()=>999,provided=Object.freeze({...upper(),clock:initialClock});owner.receiveOne=async(token,dispatch)=>{events.push(['receive',token,dispatch]);if(token===22)c.transceivers[1]=33;};
    const result=await pumpRootTransceiver(owner,7,provided,(highest,sets,wait)=>{assert.equal(highest,221);assert.equal(wait,7);assert.deepEqual(sets.read.sockets.slice(0,sets.read.count),[110,220]);return -1;});assert.deepEqual(result,{selected:-1,sockets:2,challengeParticipants:0});assert.deepEqual(events,['clock',['receive',22,true],['receive',33,true],['flush',33],'collect']);assert.equal(provided.clock,initialClock);assert.equal(owner._pumping,false);assert.equal(owner.activeCalls,0);
});

test('Pump timeout은 현재 주소/옵션·실제 종료·음수 pending 반납 부모를 거친다',async()=>{
    const{owner,network,nodes,connections:c,events}=protocol();network.mainTimeout=10;network.pendingTimeout=10;nodes.get(11).connection.received=0;nodes.get(22).connection.received=0;
    const result=await pumpRootTransceiver(owner,0,upper(),()=>-1);assert.equal(result.sockets,0);assert.equal(c.transceivers[1],0);assert.equal(c.pending[1],0);assert.equal(c.pendingCount,1);assert.deepEqual(events,['clock','address',['log',9,'Main transceiver timeout current\n'],['end',11],'address',['log',9,'Pending transceiver timeout current\n'],['close',22],'collect']);
});

test('실제 await/수신 실패 동안 재진입과 수거를 막고 정상/예외 모두 같은 관문을 반납한다',async()=>{
    const{owner,events}=protocol(),hold=deferred(),entered=deferred();owner.receiveOne=async()=>{throw new Error('receive IO');};const pending=pumpRootTransceiver(owner,0,upper(),()=>{entered.resolve();return hold.promise;});await entered.promise;assert.equal(owner.activeCalls,1);assert.equal(owner._pumping,true);await assert.rejects(()=>pumpRootTransceiver(owner,0,upper(),()=>0),/재진입/u);assert.equal(owner.activeCalls,1);hold.resolve(0);await assert.rejects(()=>pending,/receive IO/u);assert.equal(owner._pumping,false);assert.equal(owner.activeCalls,0);assert.equal(events.at(-1),'collect');owner.receiveOne=async()=>{};assert.equal((await pumpRootTransceiver(owner,0,upper(),()=>0)).sockets,2);
});

test('실제 UDP의 같은 Socket Select→ReceiveOne→flush와 캡처 한 번을 연결한다',async(t)=>{
    const runtime=actual(t),{owner,connections:c,captures}=runtime.create(),id=await owner.openDatagram(0),token=c.transceivers[id],node=owner._get(token),sender=runtime.make();assert.equal(await sender.openDatagram(0),true);const local=node.socket.localAddress(),address=new RootAddressCodec().parse('udp,127.0.0.1:'+((local[2]<<8)|local[3]));assert.equal(await sender.sendTo(packet(),address),5);const before=captures();let calls=0;
    await until(async()=>{calls++;const result=await owner.pump(0,upper());assert.equal(result.sockets,1);return runtime.events.includes('receive');});assert.equal(captures()-before,calls);assert.equal(owner.callbacksActive(),false);assert.equal(owner._pumping,false);assert.equal(node.connection.received,100);
});

test('두 실제 owner TCP의 listener/pending·echo/수신·연결 종료가 같은 Pump에서 왕복한다',async(t)=>{
    const runtime=actual(t),server=runtime.create(),client=runtime.create(),serverId=await server.owner.listen(0),listenerToken=server.connections.transceivers[serverId],local=server.owner._get(listenerToken).socket.localAddress(),clientId=await client.owner.connectStream('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c',new RootAddressCodec()),clientToken=client.connections.transceivers[clientId];server.owner.installTerminationReceiver();
    await until(async()=>{await server.owner.pump(0,upper());return server.connections.pending[1];});const pendingToken=server.connections.pending[1],pendingNode=server.owner._get(pendingToken);runtime.devices.push(pendingNode.socket);assert.equal(server.connections.pendingCount,2);assert.equal(pendingNode.connection.sender,0xffffffff);let echoed=false,received=false;
    server.owner.packetHandlers().register(0x21,async(sender,connection,bytes)=>{assert.equal(sender,0xffffffff);await server.owner.send(server.owner.tokenFor(connection),bytes);echoed=true;});client.owner.packetHandlers().register(0x21,(sender,connection,bytes)=>{assert.equal(sender,clientId);assert.deepEqual(bytes,packet());received=true;});await client.owner.send(clientToken,packet());await until(async()=>{await server.owner.pump(0,upper());return echoed;});await until(async()=>{await client.owner.pump(0,upper());return received;});
    client.owner.dispose();await until(async()=>{await server.owner.pump(0,upper());return server.connections.pending[1]===0;});assert.equal(server.connections.pendingCount,1);assert.equal(server.owner.tokenFor(pendingNode.connection),0);assert.equal(server.owner.callbacksActive(),false);assert.equal(server.owner._pumping,false);
});

test('공개 Pump는 주입한 select를 await하며 재진입·도중 최종 반납을 거부하고 예외 뒤 회복한다',async()=>{
    const hold=deferred(),entered=deferred();let calls=0;
    const owner=new RootTransceiverTransport(createRootConnectionState(),createRootNetworkState(),{now:()=>1,captureNow:()=>2,record:()=>{},assertion:()=>{},log:()=>{}},{select:async(highest,sets,wait)=>{calls++;assert.equal(highest,1);assert.equal(sets.read.count,0);assert.equal(wait,3);entered.resolve();await hold.promise;throw new Error('select failure');}});
    const pending=owner.pump(3,upper());await entered.promise;assert.equal(owner.callbacksActive(),true);await assert.rejects(()=>owner.pump(3,upper()),/재진입/u);assert.throws(()=>owner.dispose(),/복귀 전/u);hold.resolve();await assert.rejects(()=>pending,/select failure/u);assert.equal(owner._pumping,false);assert.equal(owner.callbacksActive(),false);assert.equal(calls,1);owner.dispose();await assert.rejects(()=>owner.pump(3,upper()),/반납된/u);
});
