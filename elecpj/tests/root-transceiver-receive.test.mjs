// R 수신 부모의 부분 프레임/현재 콜백 계약과 실제 UDP/TCP 루프백을 구별해 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RawPacketDispatch} from '../../webpj/www/core/raw-packet-dispatch.js';
import {RootTransceiverNode} from '../src/root/transceiver-internals.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {receiveRootTransceiver} from '../src/root/transceiver-receive.js';

// 실제 OS 소켓은 아래 두 루프백 시험에만 사용한다. 앞의 계약 시험은 명시 장치 반환을 사용한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// await 완료를 명시 제어해 callback 수명을 검사한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }
// 실제 등록 가능한5BYTE 가변 패킷이다.
const packet=()=>Uint8Array.of(1,0x21,5,0,9);
// 같은 현재 Node/표/등록과 선택 OS 반환을 구성한다. 패킷 분배는 실제 공용 분배기를 사용한다.
function protocol(tcp=true) {
    const events=[],nodes=new Map(),node=new RootTransceiverNode(),connections=createRootConnectionState(),reads=[],datagrams=[],accepted=[],peer=new Uint8Array(20);peer[0]=2;peer.set([127,0,0,1],4);
    const socket={flags:()=>tcp?0x54:0x62,status:()=>1,queryPeerAddress:()=>peer.slice(),close:()=>events.push('socket-close'),accept:()=>{events.push('accept');return accepted.shift()??{result:0};},receive:(output)=>{const bytes=reads[0];if(!bytes)return 0;const count=Math.min(bytes.length,output.length);output.set(bytes.subarray(0,count));if(count===bytes.length)reads.shift();else reads[0]=bytes.subarray(count);return count;},receiveDatagram:(output,address)=>{const bytes=datagrams.shift();if(!bytes)return 0;output.set(bytes);address.set(peer);return bytes.length;}};
    node.token=1;node.socket=socket;node.input=new Uint8Array(16).fill(255);node.bufferSize=16;node.connection.flags=0x24;node.connection.sender=1;nodes.set(1,node);
    // 수신 시험에 필요한 연결 표, 노드 정리, 파괴 동작만 가진 owner 대역을 만든다.
    const owner={activeCalls:0,_connections:connections,_hooks:{log:(...args)=>events.push(['log',...args])},_get:(token)=>{const current=nodes.get(token);if(!current||current.destroyed||current.retired)throw new RangeError('node');return current;},collect(){events.push(['collect',this.activeCalls]);for(const [token,current] of nodes)if(current.retired)nodes.delete(token);},_destroy:(current)=>{current.destroyed=true;current.socket.close();},lifecycle:()=>({sender:(token,id)=>{nodes.get(token).connection.sender=id;events.push(['sender',token,id]);},assertion:(...args)=>events.push(['assert',...args])})};
    const hooks={now:()=>9,record:(connection,bytes,length)=>events.push(['record',bytes.slice(),length]),terminate:()=>{node.connection.flags|=0x40;},close:(connection)=>owner._destroy([...nodes.values()].find((current)=>current.connection===connection)),release:(connection)=>{[...nodes.values()].find((current)=>current.connection===connection).retired=true;}},handlers=new RawPacketDispatch(hooks);owner.packetHandlers=()=>handlers;owner._dispatchHooks=()=>hooks;
    handlers.requireLength(0x21,0xffff);handlers.version(0x21,1,0);handlers.register(0x21,()=>events.push('receiver'));handlers.register(1,()=>events.push('control1'));handlers.register(2,()=>events.push('control2'));
    return{owner,node,nodes,connections,events,reads,datagrams,accepted,handlers};
}
// 실제 OS/부모 결과만 반복해 대기하며 준비 상태를 직접 쓰지 않는다.
async function until(read) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 수신 준비 기한 초과'); }
// 실제 owner와 외부 시험 socket을 전부 논리 close한 뒤 OS 종료를 함께 기다린다.
function actual(t) {
    const devices=[],events=[],make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},connections=createRootConnectionState(),owner=new RootTransceiverTransport(connections,createRootNetworkState(),{now:()=>900,captureNow:()=>100,record:(...args)=>events.push(['record',...args]),assertion:(...args)=>events.push(['assert',...args]),log:(...args)=>events.push(['log',...args])},{createSocket:make});
    // 0x21 패킷의 길이, 버전, 비동기 수신 함수를 등록하고 종료 때 자원을 반납하게 한다.
    owner.packetHandlers().requireLength(0x21,0xffff);owner.packetHandlers().version(0x21,1,0);owner.packetHandlers().register(0x21,async()=>{await Promise.resolve();events.push('receiver');});t.after(async()=>{owner.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});return{owner,connections,devices,events,make};
}

test('TCP의2+2+1 실제 반환 단계는 부분 길이/최초 준비·현재 observer·빌린 최종 입력을 보존한다',async()=>{
    const{owner,node,reads,events,handlers}=protocol();let observed=0;handlers.observePacket(0x21,()=>observed++);reads.push(packet().subarray(0,2));assert.equal((await receiveRootTransceiver(owner,1)).kind,'sentinel');assert.equal(node.received,2);assert.equal(observed,0);reads.push(packet().subarray(2,4));assert.equal((await receiveRootTransceiver(owner,1)).kind,'sentinel');assert.equal(node.received,4);reads.push(packet().subarray(4));const result=await receiveRootTransceiver(owner,1);assert.equal(result.kind,'packet');assert.deepEqual(result.bytes,packet());assert.equal(node.received,0);assert.equal(observed,1);assert.equal(events.filter((entry)=>entry==='control1').length,1);assert.equal(events.filter((entry)=>entry==='receiver').length,1);result.bytes[4]=7;assert.equal(node.input[4],7);assert.equal(owner.activeCalls,0);
});

test('UDP의 실제 길이/논리 크기·폐기와 검증 실패는 기록/수신을 합성하지 않는다',async()=>{
    const{owner,node,datagrams,events,handlers}=protocol(false);datagrams.push(Uint8Array.of(1,0x21,5,0,9,88));assert.equal((await receiveRootTransceiver(owner,1)).kind,'stopped');assert.ok(events.some((entry)=>Array.isArray(entry)&&entry[2]==='udp packet size underflow\n'));assert.equal(events.includes('receiver'),false);
    events.length=0;node.connection.flags=0x24;node.bufferSize=5;datagrams.push(packet());assert.equal((await receiveRootTransceiver(owner,1)).kind,'stopped');assert.ok(events.some((entry)=>Array.isArray(entry)&&entry[2]==='packet overflow from R transceiver\n'));
    events.length=0;node.connection.flags=0x24;node.bufferSize=16;datagrams.push(Uint8Array.of(1,0x7f,5,0,9));assert.equal((await receiveRootTransceiver(owner,1)).kind,'sentinel');assert.equal(node.received,0);assert.equal(events.some((entry)=>entry==='receiver'||Array.isArray(entry)&&entry[0]==='log'),false);
    handlers.register(0x21,null);datagrams.push(packet());assert.equal((await receiveRootTransceiver(owner,1)).kind,'sentinel');assert.ok(events.some((entry)=>Array.isArray(entry)&&entry[2]==='Packet of type 33 failed handler validation\n'));
});

test('분배 false도 현재 observer와 길이를 갱신하되 시각/기록/receiver는 실행하지 않는다',async()=>{
    const{owner,node,datagrams,events,handlers}=protocol(false);handlers.observePacket(0x21,(bytes)=>{bytes[2]=6;});datagrams.push(packet());const result=await receiveRootTransceiver(owner,1,false);assert.equal(result.kind,'packet');assert.deepEqual([...result.bytes],[1,0x21,6,0,9,255]);assert.equal(node.connection.received,0);assert.equal(events.includes('receiver'),false);assert.equal(events.some((entry)=>Array.isArray(entry)&&entry[0]==='record'),false);
});

test('수신 callback await 동안 owner 대여/깊이를 유지하고 종료 뒤 최외곽에서만 반납한다',async()=>{
    const{owner,node,nodes,datagrams,events,handlers}=protocol(false),hold=deferred(),entered=deferred();handlers.register(0x21,async()=>{node.connection.flags|=0x40;entered.resolve();await hold.promise;});datagrams.push(packet());const pending=receiveRootTransceiver(owner,1);await entered.promise;assert.equal(owner.activeCalls,1);assert.equal(node.connection.depth,1);assert.equal(nodes.has(1),true);assert.equal(events.includes('socket-close'),false);hold.resolve();assert.equal((await pending).kind,'stopped');assert.equal(node.connection.depth,0);assert.equal(node.destroyed,true);assert.equal(nodes.has(1),false);assert.equal(owner.activeCalls,0);
});

test('listener는 현재 signed count/수락 capacity·음수 sender 등록을 지키고 오류/Adopt 실패를 정리한다',async()=>{
    const{owner,node,nodes,connections,accepted,events}=protocol();node.listener=true;node.acceptedCapacity=99;connections.pendingCount=30;let closes=0;const device={close:()=>closes++};accepted.push({result:1,device},{result:1,device});const result=await receiveRootTransceiver(owner,1,true,(socket,sender,capacity)=>{assert.equal(socket,device);assert.equal(sender,0);assert.equal(capacity,99);const child=new RootTransceiverNode();child.token=2;nodes.set(2,child);return 2;});assert.equal(result.kind,'stopped');assert.equal(connections.pending[1],2);assert.equal(connections.pendingCount,31);assert.equal(nodes.get(2).connection.sender,0xffffffff);assert.equal(events.filter((entry)=>entry==='accept').length,1);assert.equal(closes,0);
    connections.pendingCount=1;await assert.rejects(()=>receiveRootTransceiver(owner,1,true,()=>{throw new Error('adopt IO');}),/adopt IO/u);assert.equal(closes,1);accepted.push({result:-1});assert.equal((await receiveRootTransceiver(owner,1,true,()=>0)).kind,'stopped');assert.ok(events.some((entry)=>Array.isArray(entry)&&entry[2]==='listening socket shutdown\n'));assert.equal(owner.activeCalls,0);
});

test('지연/실패/이미 닫힌 Node의 선택 경로는 정상 패킷을 반환하지 않는다',async()=>{
    const{owner,node,events}=protocol();node.connection.delayed=true;await assert.rejects(()=>receiveRootTransceiver(owner,1),/지연 호출 큐/u);assert.equal(owner.activeCalls,0);node.connection.delayed=false;node.connection.flags=0x80000001;assert.equal((await receiveRootTransceiver(owner,1)).kind,'stopped');assert.equal(node.connection.flags,0x80000011);assert.equal(events.includes('control2'),true);node.connection.flags=(node.connection.flags|0x40)>>>0;assert.equal((await receiveRootTransceiver(owner,1)).kind,'stopped');assert.equal(node.destroyed,true);assert.equal(node.retired,true);
});

test('실제 UDP 루프백은 같은 owner/Node와 현재 source·async receiver·기록을 거친다',async(t)=>{
    const{owner,connections:c,make,events}=actual(t),id=await owner.openDatagram(0),token=c.transceivers[id],node=owner._get(token),sender=make();assert.equal(await sender.openDatagram(0),true);const local=node.socket.localAddress(),destination=new RootAddressCodec().parse('udp,127.0.0.1:'+((local[2]<<8)|local[3]));assert.equal(await sender.sendTo(packet(),destination),5);
    const result=await until(async()=>{const frame=await receiveRootTransceiver(owner,token);return frame.kind==='packet'&&frame;});assert.deepEqual(result.bytes,packet());assert.deepEqual([...node.connection.address.subarray(4,8)],[127,0,0,1]);assert.deepEqual(node.connection.address.subarray(2,4),sender.localAddress().subarray(2,4));assert.equal(node.connection.received,900);assert.equal(events.includes('receiver'),true);assert.equal(events.filter((entry)=>Array.isArray(entry)&&entry[0]==='record').length,1);
});

test('실제 TCP 루프백의2+2+1 OS 송신·수신과 EOF는 같은 현재 부분 길이를 보존한다',async(t)=>{
    const{owner,connections:c,make,devices}=actual(t),server=make();assert.equal(await server.listen(0),true);const local=server.localAddress(),id=await owner.connectStream('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c',new RootAddressCodec()),token=c.transceivers[id],node=owner._get(token),peer=await until(()=>{const value=server.accept();return value.result===1&&value.device;});devices.push(peer);
    assert.equal(peer.send(packet().subarray(0,2)),2);await until(async()=>{const frame=await receiveRootTransceiver(owner,token);return frame.kind==='sentinel'&&node.received===2;});assert.equal(peer.send(packet().subarray(2,4)),2);await until(async()=>{const frame=await receiveRootTransceiver(owner,token);return frame.kind==='sentinel'&&node.received===4;});assert.equal(peer.send(packet().subarray(4)),1);const result=await until(async()=>{const frame=await receiveRootTransceiver(owner,token);return frame.kind==='packet'&&frame;});assert.deepEqual(result.bytes,packet());assert.equal(node.received,0);peer.close();await until(async()=>(await receiveRootTransceiver(owner,token)).kind==='stopped');assert.equal(owner.socketFlags(token)&0x2000,0x2000);
});

test('실제 owner ReceiveOne은 listener→같은 Adopt/pending→async 수신→2번 종료를 연결한다',async(t)=>{
    const{owner,connections:c,make,devices,events}=actual(t),listenerId=await owner.listen(0,96),listenerToken=c.transceivers[listenerId],local=owner._get(listenerToken).socket.localAddress(),client=make();assert.equal(await client.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c')),true);
    await until(async()=>{assert.equal((await owner.receiveOne(listenerToken)).kind,'stopped');return c.pending[1];});const token=c.pending[1],node=owner._get(token);devices.push(node.socket);assert.equal(node.listener,false);assert.equal(node.socket.flags(),0xd2);assert.equal(node.connection.sender,0xffffffff);assert.equal(node.input.length,96);assert.equal(node.write.length,96);assert.equal(c.pendingCount,2);
    assert.equal(client.send(packet()),5);const result=await until(async()=>{const frame=await owner.receiveOne(token);return frame.kind==='packet'&&frame;});assert.deepEqual(result.bytes,packet());assert.equal(events.includes('receiver'),true);owner.installTerminationReceiver();node.connection.flags=(node.connection.flags|0x80000000)>>>0;await owner.terminate(token);assert.equal(c.pending[1],0);assert.equal(c.pendingCount,1);assert.equal(node.destroyed,true);assert.equal(node.retired,true);assert.equal(node.connection.flags>>>0,node.connection.flags);assert.equal(owner.tokenFor(node.connection),0);assert.equal(owner.callbacksActive(),false);
});
