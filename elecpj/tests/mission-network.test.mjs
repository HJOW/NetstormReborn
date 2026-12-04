// 실제 TCP/UDP 두 끝을 유지한 World hooks 인계와 네트워크 정체성/거부 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {LocalTcpTransport} from '../src/network/local-tcp-transport.js';
import {LocalUdpTransport} from '../src/network/local-udp-transport.js';
import {MissionNetwork,bindInheritedMissionNetwork,sharesMissionNetwork} from '../src/network/mission-network.js';
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';
import {PacketRegistrationTable} from '../../webpj/www/core/packet-registration-table.js';
// main의 같은 OS 구현만 사용하고 접속/수신 성공을 주입하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),TYPE=0x41;
// 실제 MessagePort 인자만 Electron event.data 형식으로 맞춘다.
function mainPort(port) { const map=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;map.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{port.off(name,map.get(listener));map.delete(listener);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// World별 실제 기록 효과와 독립 시각을 만든다. 성공 flag/현재 노드는 쓰지 않는다.
function hooks(events,label,time) { return{now:()=>++time.value,record:(node,bytes,size)=>events.push([label,'record',node.sender,[...bytes.subarray(0,size)]]),sent:(node,bytes,size)=>events.push([label,'sent',node.sender,[...bytes.subarray(0,size)]]),terminate:(node)=>events.push([label,'terminate',node.sender]),close:(node)=>events.push([label,'close',node.sender]),release:(node)=>events.push([label,'release',node.sender])}; }
// 같은 Client 문서/Player9/두 표를 실제 TCP/UDP가 함께 빌리게 한다.
function scene(t) {
    const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),registry=new RawConnectionRegistry(),table=new PacketRegistrationTable(),events=[],time={value:100},players=new Uint8Array(1620),server={value:false},initial=hooks(events,'first',time),tcp=new LocalTcpTransport(players,server,initial,channel,registry,table),udp=new LocalUdpTransport(players,server,initial,channel,registry,table);
    t.after(async()=>{try{await tcp.dispose();await udp.dispose();}finally{channel.dispose();await session.dispose();}});tcp.dispatch.version(TYPE,1,0);tcp.dispatch.requireLength(TYPE,0xffff);return{tcp,udp,registry,table,events,time,channel,initial};
}
// 실제 OS 장치도 최종 close까지 반납한다.
function socket(t) { const device=new RootSocketDevice();t.after(async()=>{device.close();await device.waitClosed();});return device; }
// 실제 bind 포트의 숫자 loopback 주소를 작성한다.
function destination(local,tcp=false) { const address=local.slice();address.set([127,0,0,1],4);address[16]=tcp?0x10:0;return address; }
// 실제 OS/MessagePort 완료만 기한까지 관측한다.
async function until(read) { const end=performance.now()+10000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('인계한 실제 TCP/UDP 진행 기한 초과'); } // 각 순회는 OS 콜백 기회를 준다.

test('실제 TCP9/UDP12와 같은 등록표/주소/token은 두 World 인계 뒤에도 재접속 없이 수신한다',async(t)=>{
    const peers=[];t.after(async()=>{for(const device of peers)device.close();await Promise.all(peers.map((device)=>device.waitClosed()));}); // listener 종료를 기다리기 전에 반환한 실제 자식을 먼저 닫는다.
    const s=scene(t),listener=socket(t),rawUdp=socket(t),received=[];assert.equal(await listener.listen(0),true);assert.equal(await rawUdp.openDatagram(0),true);const endpoint=destination(listener.localAddress(),true);assert.equal(await s.tcp.connect(endpoint,0,9),true);const rawTcp=await until(()=>{const result=listener.accept();return result.result===1?result.device:null;});peers.push(rawTcp);assert.equal(await s.udp.open(0),true);s.tcp.dispatch.register(TYPE,(sender,node,bytes)=>received.push({sender,node,bytes:[...bytes]}));
    const tcp=s.tcp.connection(9),udp=s.udp.connection(12),tokens=s.registry.cleanup().transceivers.slice(),tcpAddress=tcp.address.slice(),udpAddress=s.udp.boundAddress(),lifetime={name:'actual-meta-callback-owner'},composite={name:'same-coordinator'},source=new MissionNetwork({tcp:s.tcp,udp:s.udp,lifetime,composite}),copy=new MissionNetwork(source);assert.equal(copy.tcp,s.tcp);assert.equal(copy.lifetime,lifetime);
    for(const label of ['next','reentered']){ // 같은 실제 노드에 새 World의 효과만 인계하고 실제 OS 송신으로 확인한다.
        const nextTime={value:1000},nextHooks=hooks(s.events,label,nextTime);assert.equal(bindInheritedMissionNetwork(copy,'LanClient',s.registry,s.table,nextHooks),copy);assert.equal(sharesMissionNetwork(source,copy,s.registry,s.table,composite),true);assert.equal(s.tcp.connection(9),tcp);assert.equal(s.udp.connection(12),udp);assert.deepEqual(s.registry.cleanup().transceivers,tokens);assert.deepEqual(tcp.address,tcpAddress);assert.deepEqual(s.udp.boundAddress(),udpAddress);
        const before=received.length,frame=Uint8Array.of(1,TYPE,5,0,label==='next'?77:88);assert.equal(rawTcp.send(frame),5);assert.equal(await rawUdp.sendTo(frame,destination(udpAddress)),5);await until(()=>{s.tcp.poll();s.udp.poll();return received.length===before+2;});const records=s.events.filter((event)=>event[0]===label&&event[1]==='record');assert.equal(records.length,2);assert.deepEqual(records.map((event)=>event[2]).sort((a,b)=>a-b),[9,12]);assert.ok(received.slice(before).every((entry)=>entry.node===(entry.sender===9?tcp:udp)&&entry.bytes[4]===frame[4]));
    }
    assert.equal(s.registry.bindings.size,2);assert.equal(s.tcp.isOpen(9),true);assert.equal(s.udp.isOpen(12),true);
});

test('부분 인계·역할·다른 Registry/등록표·전체 owner 부재는 실제 현재 칸을 바꾸기 전에 거부한다',async(t)=>{
    const s=scene(t),other=scene(t),lifetime={},network=new MissionNetwork({tcp:s.tcp,udp:s.udp,lifetime});assert.equal(await s.udp.open(0),true);const node=s.udp.connection(),token=s.registry.cleanup().transceivers[12];
    const invalid=[[new MissionNetwork({tcp:s.tcp}),'LanClient',s.registry,s.table],[network,'InternalMission',s.registry,s.table],[network,'Editor',s.registry,s.table],[network,'LanHost',other.registry,s.table],[network,'LanClient',s.registry,other.table],[new MissionNetwork({tcp:s.tcp,udp:s.udp}),'LanClient',s.registry,s.table],[new MissionNetwork({tcp:s.tcp,udp:other.udp,lifetime}),'LanClient',s.registry,s.table]];
    for(const args of invalid)assert.throws(()=>bindInheritedMissionNetwork(...args,s.initial),/불일치/u); // 오류는 연결/Player 성공 값이나 현재12를 쓰지 않는다.
    assert.equal(s.udp.connection(),node);assert.equal(s.registry.cleanup().transceivers[12],token);assert.equal(s.time.value,102);assert.deepEqual(s.events,[]);
});

test('같은 phase/주소가 있어도 실제 coordinator·TCP/UDP/전체 callback owner가 다르면 같은 network가 아니다',async(t)=>{
    const a=scene(t),b=scene(t),lifetime={},composite={},source=new MissionNetwork({tcp:a.tcp,udp:a.udp,lifetime,composite});assert.equal(sharesMissionNetwork(source,new MissionNetwork(source),a.registry,a.table,composite),true);
    assert.equal(sharesMissionNetwork(source,{tcp:a.tcp,udp:a.udp,lifetime},a.registry,a.table,composite),true); // CPP의 세 필드 brace 초기화처럼 생략한 coordinator/Editor는NULL이다.
    for(const change of [{tcp:b.tcp},{udp:b.udp},{lifetime:{}},{composite:{}},{editor:{}}])assert.equal(sharesMissionNetwork(source,new MissionNetwork({...source,...change}),a.registry,a.table,composite),false); // 숫자/이름 대신 실제 참조를 비교한다.
    assert.equal(sharesMissionNetwork(source,new MissionNetwork(),a.registry,a.table,composite),false);assert.equal(sharesMissionNetwork(source,new MissionNetwork(source),b.registry,a.table,composite),false);assert.equal(sharesMissionNetwork(source,new MissionNetwork(source),a.registry,b.table,composite),false);
});
