// 실제 Node socket을 주입해 R 전송 owner의 생성/공개/실패/이전/반납을 검사한다. Receive/Send는 다루지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';

// 실제 main 소켓은 테스트 host에서만 주입하며 renderer/전역에는 공개하지 않는다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 실제 OS 이벤트가 다음 준비를 제공할 때까지만 유한 대기한다.
async function until(read) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 R owner 준비 기한 초과'); }
// 각 시험의 현재 표/시계/실제 OS 소유 목록을 함께 반납한다.
function scene(t,extra={}) {
    const connections=createRootConnectionState(),network=createRootNetworkState(),devices=[],events=[];let stamp=100;
    const hooks={now:()=>500,captureNow:()=>stamp++,record:(...args)=>events.push(['record',...args]),assertion:(...args)=>events.push(['assert',...args]),log:(...args)=>events.push(['log',...args]),...extra};
    const owner=new RootTransceiverTransport(connections,network,hooks,{createSocket:()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;}});
    // 종료 때 전송 owner와 만든 소켓을 모두 반납하고 닫힘을 기다리도록 예약한다.
    t.after(async()=>{owner.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});return{owner,connections,network,devices,events};
}
// 실제 wildcard 소켓의 선택 포트로만 루프백 목적지를 만든다.
function address(socket,options='c') { const local=socket.localAddress();return 'tcp,127.0.0.1:'+((local[2]<<8)|local[3])+','+options; }

test('R 전송 생성은 IO 없이 같은 실제 표를 보관하고 필요한 다섯 장치를 검사한다',async(t)=>{
    const{owner,devices}=scene(t);assert.equal(devices.length,0);assert.equal(owner.callbacksActive(),false);assert.equal(owner.activeCalls,0);assert.throws(()=>owner.connection(1),/token|토큰/u);assert.equal(owner.tokenFor({}),0);
    assert.throws(()=>new RootTransceiverTransport(createRootConnectionState(),createRootNetworkState(),{}),/장치 누락/u);owner.dispose();await assert.rejects(()=>owner.listen(0),/반납된/u);
});

test('실제 UDP/listener는 두 시각·ff 버퍼·일반 공개와 listener8/수락4096·최초 pending을 보존한다',async(t)=>{
    const{owner,connections:c}=scene(t);c.pending.fill(77);c.pendingCount=5;const udp=await owner.openDatagram(0),udpToken=c.transceivers[udp],node=owner._get(udpToken);assert.equal(udp,1);assert.equal(node.connection.received,100);assert.equal(node.connection.heartbeat,101);assert.equal(node.connection.sender,1);assert.equal(node.connection.flags,0x24);assert.ok(node.input.every((byte)=>byte===255));assert.equal(node.input.length,512);assert.equal(node.write.length,0);assert.equal(node.socket.flags(),0x62);
    const listener=await owner.listen(0),listenNode=owner._get(c.transceivers[listener]);assert.equal(listener,2);assert.equal(listenNode.listener,true);assert.equal(listenNode.input.length,8);assert.equal(listenNode.write.length,8);assert.equal(listenNode.acceptedCapacity,4096);assert.ok(c.pending.every((value)=>value===0));assert.equal(c.pendingCount,5);
    owner.setNoMainTimeout(udpToken,0x100000001);owner.setWriteLimit(udpToken,0xffffffff);assert.equal(owner.noMainTimeout(udpToken),1);assert.equal(owner.writeLimit(udpToken),-1);assert.equal(owner.connection(udpToken),node.connection);assert.equal(owner.tokenFor(node.connection),udpToken);
    owner.lifecycle().sender(udpToken,-1);assert.equal(node.connection.sender,0xffffffff);owner.dispose();assert.equal(c.transceivers[1],0);assert.equal(c.transceivers[2],0);assert.equal(c.pendingCount,5);assert.equal(owner.tokenFor(node.connection),0);
});

test('실제 TCP/이전 CCh는 같은 OS 소유권·두 peer 조회·4096과2번 종료 깊이를 보존한다',async(t)=>{
    const{owner,connections:c,devices}=scene(t),server=await owner.listen(0),listener=owner._get(c.transceivers[server]),client=await owner.connectStream(address(listener.socket),new RootAddressCodec());assert.equal(client,2);const clientNode=owner._get(c.transceivers[client]);assert.equal(clientNode.write.length,512);assert.equal(clientNode.connection.address[0],2);
    const accepted=await until(()=>{const current=listener.socket.accept();return current.result===1&&current.device;});devices.push(accepted);const first=owner.adoptTransferredStream(accepted),firstNode=owner._get(first);assert.equal(firstNode.socket.flags(),0x54);assert.equal(firstNode.input.length,4096);assert.equal(firstNode.write.length,4096);assert.deepEqual(firstNode.connection.address,firstNode.socket.peerAddress());
    const nativeToken=firstNode.socket.handle(),moved=owner.detachSocket(first);devices.push(moved);owner.close(first);assert.equal(moved.handle(),nativeToken);assert.equal(moved.isOpen(),true);assert.equal(owner.tokenFor(firstNode.connection),0);
    const second=owner.adoptTransferredStream(moved),secondNode=owner._get(second);assert.notEqual(second,first);c.transceivers[3]=second;owner.lifecycle().sender(second,3);owner.installTerminationReceiver();await owner.terminate(second);assert.equal(c.transceivers[3],0);assert.equal(secondNode.destroyed,true);assert.equal(secondNode.retired,true);assert.equal(secondNode.connection.depth,0);assert.equal(owner.tokenFor(secondNode.connection),0);assert.equal(owner.callbacksActive(),false);
});

test('실제 연결 실패는 선택 번호를 반환하되 토큰/별칭을 정리하며 다음 생성은 token을 재사용하지 않는다',async(t)=>{
    const{owner,connections:c,events}=scene(t),probe=new RootSocketDevice();assert.equal(await probe.listen(0),true);const destination=address(probe);probe.close();await probe.waitClosed();const id=await owner.connectStream(destination,new RootAddressCodec());assert.equal(id,1);assert.equal(c.transceivers[1],0);assert.throws(()=>owner.connection(1),/토큰/u);assert.match(events.find((entry)=>entry[0]==='log')[2],/Failed to connect:/u);
    assert.equal(await owner.openDatagram(0),1);assert.equal(c.transceivers[1],2);assert.equal(owner.activeCalls,0);
});

test('서버 생성은 wildcard/IPv4와 독립 token이며 실패/시각 예외에서 실제 socket을 반납한다',async(t)=>{
    let fail=true;const{owner,connections:c,devices}=scene(t,{captureNow:()=>{if(fail)throw new Error('clock IO');return 1;}});await assert.rejects(()=>owner.openDatagram(0),/clock IO/u);assert.equal(devices[0].isOpen(),false);assert.equal(c.transceivers[1],0);assert.equal(owner.activeCalls,0);fail=false;
    await assert.rejects(()=>owner.openDatagram(0,3),/최소 헤더/u);assert.equal(devices[1].isOpen(),false);const wildcard=new Uint8Array(20);wildcard[0]=2;wildcard[16]=0x22;const token=await owner.createServer(55,wildcard,512);assert.equal(token,1);assert.ok(c.transceivers.every((value)=>value===0));assert.equal(owner.connection(token).sender,55);
    wildcard[4]=127;await assert.rejects(()=>owner.createServer(1,wildcard,512),/wildcard/u);wildcard[4]=0;wildcard[0]=6;await assert.rejects(()=>owner.createServer(1,wildcard,512),/IPX/u);owner.dispose();assert.equal(devices.every((socket)=>!socket.isOpen()),true);
});

test('비동기 생성 재진입/활동 중 반납을 거부하고 실제 buffered 기본 소멸 대여를 복구한다',async(t)=>{
    const{owner,connections:c}=scene(t),opening=owner.listen(0);assert.equal(owner.callbacksActive(),true);await assert.rejects(()=>owner.openDatagram(0),/재진입/u);assert.throws(()=>owner.dispose(),/복귀 전/u);const id=await opening,token=c.transceivers[id],node=owner._get(token);node.connection.flags|=2;assert.doesNotThrow(()=>owner.close(token));assert.equal(node.destroyed,true);assert.equal(node.socket.isOpen(),false);assert.equal(owner.activeCalls,0);owner.dispose();await assert.rejects(()=>owner.listen(0),/반납된/u);
});
