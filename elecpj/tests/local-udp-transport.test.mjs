// 실제 MessagePort/UDP의 현재12·수명/observer·CPP 독립 관측을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {hostname} from 'node:os';
import {LocalUdpTransport} from '../src/network/local-udp-transport.js';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {PacketDelayGlobals} from '../src/network/raw-packet-delay.js';
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';
// 같은 실제 Node OS 장치를 사용하며 게임 성공/응답을 주입하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),TYPE=0x41;
// 실제 Node MessagePort의 인자만 Electron 형식으로 맞춘다.
function mainPort(port) { const map=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;map.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{port.off(name,map.get(listener));map.delete(listener);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 모든 실제 소유자를 같은 문서/OS 수명에서 반납한다.
function scene(t,registry=null) {
    const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),events=[],time={value:100},players=new Uint8Array(1620),server={value:false};let owner;
    const hooks={now:()=>++time.value,record:(node,bytes,size)=>events.push('record:'+hex(bytes.subarray(0,size))+';'),sent:(node,bytes,size)=>events.push('sent:'+hex(bytes.subarray(0,Math.min(size,8)))+':'+size+';'),terminate:()=>events.push('terminate;'),close:(node)=>events.push('close:'+node.depth+':'+node.flags+';'),release:(node)=>events.push('release:'+node.depth+':'+node.flags+';')};
    owner=new LocalUdpTransport(players,server,hooks,channel,registry);t.after(async()=>{try{await owner.dispose();}finally{channel.dispose();await session.dispose();}});owner.dispatch.requireLength(TYPE,0xffff);owner.dispatch.version(TYPE,1,0);return{owner,channel,session,events,time,players,server,hooks};
}
// 원문 바이트를 고정 hex로 쓰며 문자열 인코딩을 적용하지 않는다.
function hex(bytes) { return Buffer.from(bytes).toString('hex'); }
// 실제 송신자의 포트만 정규화하고 IPv4/프로토콜은 보존한다.
function sourceAddress(node) { const bytes=node.address.slice();bytes[2]=bytes[3]=0;return hex(bytes); }
// 실제 현재 connection/표/효과만 CPP와 같은 한 행으로 만든다.
function snapshot(name,s) { const node=s.owner.connection();return['udp',name,node?[node.flags,node.sender,node.received,node.heartbeat,node.depth,sourceAddress(node)].join(','):'-',s.owner.registry.cleanup().transceivers[12]?'1':'0',String(s.time.value),String(s.owner.lastError()),s.events.join('')||'-']; }
// 실제 OS 완료만 기한까지 관측한다.
async function until(read) { const end=performance.now()+10000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('UDP owner 실제 진행 기한 초과'); } // 매 순회에서 OS/MessagePort 콜백 기회를 준다.
// 실제 raw UDP 송신자의 OS 자원도 최종 반납까지 기다린다.
async function sender(t) { const device=new RootSocketDevice();assert.equal(await device.openDatagram(0),true);t.after(async()=>{device.close();await device.waitClosed();});return device; }
// 현재 owner의 실제 wildcard 포트로 가는 loopback만 작성한다.
function destination(owner) { const address=owner.boundAddress();address.set([127,0,0,1],4);return address; }

test('CPP 실제 UDP13관측의 현재12/시계·observer·수신/실패 주소·직접/큰 broadcast·반납 순서가 같다',async(t)=>{
    const fixture=new URL('fixtures/udp-owner-cpp-20261204.tsv',import.meta.url),bytes=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'))),rows=bytes.toString().trimEnd().split('\n').map((line)=>line.split('\t'));
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(createHash('sha256').update(fs.readFileSync(new URL('../tools/udp-owner-probe.cpp',import.meta.url))).digest('hex'),metadata.inputs['elecpj/tools/udp-owner-probe.cpp']);assert.equal(rows.length,13);
    for(const recorded of rows){ // 모든 CPP 새 owner에 같은 독립 실제 문서/OS 입력을 사용한다.
        // 맥 커널은 한 프레임(1,472바이트)을 넘는 브로드캐스트를 EMSGSIZE로 거부한다. 그래서 4097바이트는 CPP의 너무 큰 송신(65535)과 같은 실패·반납이어야 한다. (2027-01-02 E3096, EL-MAC-02)
        const refused=process.platform==='darwin'&&recorded[1]==='broadcast-large',expected=refused?rows.find((row)=>row[1]==='broadcast-oversize').map((value,index)=>index===1?recorded[1]:value.replace('sent:0141ffff63000000:65535','sent:0141011063000000:4097')):recorded;
        const mode=expected[1],s=scene(t),owner=s.owner;owner.dispatch.observePacket(TYPE,(bytes,sending)=>{s.events.push('observer:'+sending+';');if(bytes.length>4)bytes[4]=99;});owner.dispatch.register(TYPE,(sender,node,bytes)=>s.events.push('receive:'+sender+':'+node.depth+':'+hex(bytes)+';'));owner.dispatch.register(2,(sender,node,bytes)=>{s.events.push('failure:'+node.depth+':'+node.flags+':'+sourceAddress(node)+':'+hex(bytes)+';');owner.close();});
        if(mode!=='ctor')assert.equal(await owner.open(0),true);let packet=Uint8Array.of(1,TYPE,7,0,9,8,7);
        if(['valid','short','bad','limit','oversize','retired'].includes(mode)){
            if(mode==='short')packet=Uint8Array.of(0xaa,0xbb);if(mode==='bad')packet=Uint8Array.of(0x83,TYPE,6,0,42);if(mode==='limit'||mode==='oversize'){packet=new Uint8Array(mode==='limit'?4096:4097);packet.set([0xa5,TYPE,0,16]);}if(mode==='retired')packet=Uint8Array.of(1,0x7f,4,0);const raw=await sender(t);assert.equal(await raw.sendTo(packet,destination(owner)),packet.length);await until(()=>{const count=owner.poll();return count||!owner.connection();});
        }else if(mode==='send')assert.equal(await owner.sendMutable(packet),false);
        else if(mode==='held'){const node=owner.connection();node.depth=1;owner.close();s.events.push('held:'+node.flags+':'+node.depth+';');node.depth=0;owner.beginPoll();owner.endPoll();}
        else if(mode.startsWith('broadcast')){if(mode!=='broadcast'){packet=new Uint8Array(mode==='broadcast-large'?4097:65535);packet.set([1,TYPE,packet.length&255,packet.length>>>8]);}const target=owner.boundAddress(),result=await owner.broadcast(packet,(target[2]<<8)|target[3]);s.events.push('result:'+Number(result)+';');}
        assert.deepEqual(snapshot(mode,s),expected,'실제 CPP UDP '+mode);await owner.dispose();
    }
});

test('UDP readonly 송신은 observer1을 건너뛰고2번 수신기 없는 실제 실패는 현재12를 강제로 닫지 않는다',async(t)=>{
    const s=scene(t);assert.equal(await s.owner.open(0),true);let observers=0;s.owner.dispatch.observePacket(TYPE,()=>{observers++;});assert.equal(await s.owner.send(Uint8Array.of(1,TYPE,4,0)),false);assert.equal(s.owner.lastError(),10057);assert.equal(s.owner.isOpen(),true);assert.equal(observers,0);assert.equal(s.owner.connection().flags,36);assert.deepEqual(s.events,['sent:01410400:4;']);
});

test('UDP 단일 observer는 같은 공유 등록표를 사용하고 callback close 뒤 수신/중첩 Poll을 실행하지 않는다',async(t)=>{
    const s=scene(t),raw=await sender(t);assert.equal(await s.owner.open(0),true);const node=s.owner.connection();let receives=0;s.owner.dispatch.register(TYPE,()=>{receives++;});s.owner.dispatch.observePacket(TYPE,(bytes,sending)=>{assert.equal(sending,0);assert.throws(()=>s.owner.poll(),/중첩/u);s.owner.close();});assert.equal(await raw.sendTo(Uint8Array.of(1,TYPE,5,0,7),destination(s.owner)),5);await until(()=>{s.owner.poll();return !s.owner.connection();});assert.equal(receives,0);assert.equal(s.owner.ownsConnection(node),false);assert.equal(s.owner.registry.bindings.size,0);
});

test('UDP 집합은 외곽 observer를 건너뛰고 내부의 기록→observer→수신과 heartbeat 시각을 보존한다',async(t)=>{
    const s=scene(t),raw=await sender(t),received=[],observers=[];assert.equal(await s.owner.open(0),true);s.owner.dispatch.observePacket(4,()=>{throw new Error('집합 외곽 observer 호출 금지');});s.owner.dispatch.observePacket(TYPE,(bytes,direction)=>{observers.push([TYPE,direction]);bytes[4]=99;});s.owner.dispatch.observePacket(6,(bytes,direction)=>observers.push([6,direction]));s.owner.dispatch.register(TYPE,(sender,node,bytes)=>received.push([sender,node.depth,[...bytes]]));s.owner.dispatch.register(6,(sender,node,bytes)=>received.push([sender,node.depth,[...bytes]]));
    const batch=Uint8Array.of(255,4,13,0,1,TYPE,5,0,7,1,6,4,0);assert.equal(await raw.sendTo(batch,destination(s.owner)),13);await until(()=>{s.owner.poll();return received.length===2;});assert.deepEqual(observers,[[TYPE,0],[6,0]]);assert.deepEqual(received,[[12,1,[1,TYPE,5,0,99]],[12,1,[1,6,4,0]]]);assert.deepEqual(s.events,['record:0141050007;','record:01060400;']);assert.equal(s.owner.connection().received,103);assert.equal(s.owner.connection().heartbeat,104);
});

test('UDP 송신 observer가 현재12를 닫으면 OS 송신/방향1 기록을 하지 않고 같은 노드를 반납한다',async(t)=>{
    const s=scene(t);assert.equal(await s.owner.open(0),true);const packet=Uint8Array.of(1,TYPE,5,0,7);s.owner.dispatch.observePacket(TYPE,(bytes,direction)=>{assert.equal(direction,1);bytes[4]=99;s.owner.close();});assert.equal(await s.owner.broadcast(packet,6799),false);assert.equal(packet[4],99);assert.equal(s.owner.connection(),null);assert.deepEqual(s.events,['close:0:100;','release:0:100;']);
});

test('UDP 새 bind 실패는 현재12만0으로 공개하고 이전 세대 물리/표를 최종 반납까지 유지한다',async(t)=>{
    const s=scene(t),blocker=await sender(t);assert.equal(await s.owner.open(0),true);const node=s.owner.connection(),token=s.owner.registry.cleanup().transceivers[12],address=blocker.localAddress();assert.throws(()=>s.owner.open(65536),/WORD/u);assert.equal(s.owner.connection(),node);assert.equal(await s.owner.open((address[2]<<8)|address[3]),false);assert.ok([10048,10013].includes(s.owner.lastError()));assert.equal(s.owner.connection(),null);assert.equal(s.owner.registry.owns(token),true);assert.equal(s.owner.ownsConnection(node),true);assert.equal(s.time.value,102);assert.deepEqual(s.events,[]);await s.owner.dispose();assert.equal(s.owner.registry.owns(token),false);
});

test('UDP World hook 인계/지연 FIFO는 저장 receiver와 송신자 주소를 유지하고 배송 뒤 현재 주소를 복원한다',async(t)=>{
    const s=scene(t),raw=await sender(t),next=await sender(t),globals=new PacketDelayGlobals();let wall=0,calls=0;globals.wall=()=>wall;globals.random=()=>0;s.owner.rebindHooks({...s.hooks,delay:globals});assert.equal(await s.owner.open(0),true);const node=s.owner.connection();s.owner.dispatch.registerCanonicalDirect(TYPE,0x49cb50,(sender,connection,packet)=>{assert.equal(sender,12);assert.equal(connection,node);assert.equal(connection.depth,1);assert.deepEqual(connection.address.subarray(2,4),raw.localAddress().subarray(2,4));assert.equal(packet[4],7);calls++;});
    assert.equal(await raw.sendTo(Uint8Array.of(1,TYPE,5,0,7),destination(s.owner)),5);await until(()=>{s.owner.poll();return node.delayQueue?.pending()===1;});const queue=node.delayQueue;s.owner.rebindHooks(s.hooks);s.owner.dispatch.registerCanonicalDirect(TYPE,0x49d000,()=>{throw new Error('새 수신기 재선택 금지');});assert.equal(await next.sendTo(Uint8Array.of(1,0x7f,4,0),destination(s.owner)),4);await until(()=>{s.owner.poll();return node.address[2]===next.localAddress()[2]&&node.address[3]===next.localAddress()[3];});const current=node.address.slice();wall=1;s.owner.poll();assert.equal(calls,1);assert.equal(node.delayQueue,queue);assert.deepEqual(node.address,current);
});

test('UDP Open 교체/폐기는 같은 Registry의 다른 세대 binding을 남기고 준비 중 취소는 공개하지 않는다',async(t)=>{
    const registry=new RawConnectionRegistry(),a=scene(t,registry),b=scene(t,registry);assert.equal(await a.owner.open(0),true);const old=a.owner.connection(),token=registry.cleanup().transceivers[12];assert.equal(await b.owner.open(0),true);assert.equal(registry.bindings.size,2);assert.equal(a.owner.connection(),null);assert.equal(a.owner.ownsConnection(old),true);await b.owner.dispose();assert.equal(registry.owns(token),true);assert.equal(registry.bindings.size,1);await a.owner.dispose();assert.equal(registry.bindings.size,0);
    const cancelled=scene(t),opening=cancelled.owner.open(0),closing=cancelled.owner.dispose();assert.equal(await opening,false);await closing;assert.equal(cancelled.owner.connection(),null);assert.equal(cancelled.owner.registry.bindings.size,0);assert.equal(cancelled.time.value,100);
});

test('UDP LocalAddress는 실제 자기 hostname의 첫IPv4와 같은 보호 resolver를 사용한다',async(t)=>{
    const s=scene(t),resolved=await s.channel.resolveName(hostname()),address=await s.owner.localAddress();assert.equal(address.length,20);if(resolved.address){assert.equal(address[0],2);assert.deepEqual(address.subarray(4,8),resolved.address);}else{assert.equal(address[0],0);assert.equal(s.owner.lastError(),resolved.error);}assert.deepEqual([...address.subarray(8)],Array(12).fill(0));
});
