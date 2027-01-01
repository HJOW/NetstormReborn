// 실제 Node MessagePort/OS 두 끝에서 TCP 현재 노드/Registry·observer·수명 순서를 검사한다.
import test from 'node:test';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {TcpWireBuffer} from '../src/network/tcp-wire-buffer.js';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {LocalTcpTransport} from '../src/network/local-tcp-transport.js';
import {PacketDelayGlobals} from '../src/network/raw-packet-delay.js';
import {PacketExecutionLedger} from '../src/network/packet-execution-ledger.js';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {EditorLocalTransport} from '../../webpj/www/editor/editor-local-transport.js';
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';
// 호스트 TCP는 같은 실제 Node OS 구현이며 게임 성공/ACK를 주입하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),TYPE=0x41;
// Electron event.data 형식만 실제 Node MessageChannel 위에 맞춘다.
function mainPort(port) { const map=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;map.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{const wrapped=map.get(listener);if(wrapped){port.off(name,wrapped);map.delete(listener);}},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 다음 실제 bind에 사용할 포트를 OS에서 고른다.
async function choosePort() { const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const bytes=socket.localAddress(),port=(bytes[2]<<8)|bytes[3];socket.close();await socket.waitClosed();return port; }
// 실제 OS/메시지 조건만 유한 기한까지 기다린다.
async function until(read) { const end=performance.now()+15000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('TCP owner 실제 진행 기한 초과'); }
// 현재 Node를 바꾸지 않는 실제 상위 기록 효과다. 시계는 두 ctor 조회/각 분배 시점만 세는 독립 입력이다.
function hooksFor(events,label,time={value:0}) { return{now:()=>++time.value,record:(node,bytes,size)=>events.push([label,'record',node.sender|0,[...bytes.subarray(0,size)]]),sent:(node,bytes,size)=>events.push([label,'sent',node.sender|0,[...bytes.subarray(0,size)]]),terminate:(node)=>events.push([label,'terminate',node.sender|0]),close:(node)=>events.push([label,'close',node.sender|0]),release:(node)=>events.push([label,'release',node.sender|0])}; }
// 독립적인 실제 문서 포트/동일 Player와 Node owner를 최종 close 순서까지 함께 보유한다.
function scene(t,server=false,registry=null,execution=null) { const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),players=new Uint8Array(1620),events=[],time={value:0},hooks={...hooksFor(events,'first',time),execution},owner=new LocalTcpTransport(players,{value:server},hooks,channel,registry);t.after(async()=>{await owner.dispose();channel.dispose();await session.dispose();});owner.dispatch.requireLength(TYPE,0xffff);owner.dispatch.version(TYPE,1,0);return{owner,players,events,time,hooks,channel,session}; }
// 현재 pending만 실제 accept까지 기다리고 같은 물리로 owner1에 재배치한다.
async function pair(t) { const a=scene(t,true),b=scene(t,false),port=await choosePort();await a.owner.listen(port);assert.equal(await b.owner.connect('127.0.0.1',port),true);const before=b.owner.connection(9);assert.equal(before.flags,0x26);await until(()=>{a.owner.poll();b.owner.poll();return a.owner.hasConnection(-1);});const pending=a.owner.connection(-1);assert.equal(pending.flags,4);assert.equal(pending.sender,0xffffffff);a.owner.assignConnection(-1,1);assert.equal(a.owner.connection(1),pending);a.players[180+0x50]=1;return{a,b,port,before,pending}; }
// 같은 두 owner의 실제 Poll/Flush를 프레임 사이 진행한다.
function cycle(s) { s.a.owner.poll();s.b.owner.poll();s.a.owner.flush();s.b.owner.flush(); }

test('실제 IO Poll은 같은 호출에서 소켓을 수락하고 한 번 Native1 뒤 원래 BYTE를 분배한다',async(t)=>{
    const ledger=new PacketExecutionLedger(),a=scene(t,true,null,ledger),b=scene(t,false,null,ledger),port=await choosePort(),received=[];await a.owner.listen(port);await b.owner.connect('127.0.0.1',port);
    await a.owner.pollIoAsync(()=>0,()=>{});assert.ok(a.owner.hasConnection(-1));const node=a.owner.connection(-1);assert.equal(a.time.value,3);assert.equal(node.flags,4);a.owner.assignConnection(-1,1);a.players[180+0x50]=1;
    await b.owner.pollIoAsync(()=>0,()=>{});assert.equal(b.time.value,3);assert.equal(b.owner.connection(9).flags,6);a.owner.dispatch.register(TYPE,(sender,current,bytes)=>received.push([sender,current===node,[...bytes]]));
    const bytes=Uint8Array.of(1,TYPE,7,0,4,128,255);assert.equal(b.owner.send(9,bytes),true);await b.owner.flushIoAsync(()=>{});await until(async()=>{await a.owner.pollIoAsync(()=>0,()=>{});return received.length===1;});
    assert.deepEqual(received,[[1,true,[...bytes]]]);assert.equal(b.owner.queuedBytes(),0);assert.ok(ledger.read().nodes.every(entry=>entry.nativeConnect===1n));await a.owner.pollIoAsync(()=>0,()=>{});assert.equal(received.length,1);
});

test('실제 accept 대기 중 Poll/반납은 거부하고 바뀐 소유자의 늦은 수락은 게시하지 않는다',async(t)=>{
    const a=scene(t,true),b=scene(t),listen=a.channel.listenClient.bind(a.channel);let release,live=true;const gate=new Promise(resolve=>{release=resolve;}),guard=()=>{if(!live)throw new Error('교체한 실제 TCP owner');};
    a.channel.listenClient=async(...args)=>{const device=await listen(...args),accept=device.acceptAsync.bind(device);device.acceptAsync=async()=>{await gate;return accept();};return device;};
    const port=await choosePort();await a.owner.listen(port);await b.owner.connect('127.0.0.1',port);const pending=a.owner.pollIoAsync(()=>0,guard);
    assert.throws(()=>a.owner.poll(),/중첩/u);assert.throws(()=>a.owner.dispose(),/반납 금지/u);await assert.rejects(a.owner.flushIoAsync(guard),/중첩/u);live=false;release();await assert.rejects(pending,/교체한 실제 TCP owner/u);
    assert.equal(a.owner.registry.cleanup().pendingCount.value,0);assert.equal(a.time.value,0);await until(async()=>{await b.owner.pollIoAsync(()=>0,()=>{});return b.owner.connection(9)===null;});
});

test('실제 수신 완료 대기 중 명시한 Node 닫기는 응답을 분배하지 않고 한 번만 반납한다',async(t)=>{
    const a=scene(t,true),b=scene(t),listen=a.channel.listenClient.bind(a.channel);let release,entered=false;const gate=new Promise(resolve=>{release=resolve;});
    a.channel.listenClient=async(...args)=>{const device=await listen(...args),accept=device.acceptAsync.bind(device);device.acceptAsync=async()=>{const result=await accept();if(result.result===1){const receive=result.device.receiveAsync.bind(result.device);result.device.receiveAsync=async output=>{entered=true;await gate;return receive(output);};}return result;};return device;};
    const port=await choosePort();await a.owner.listen(port);await b.owner.connect('127.0.0.1',port);const pending=a.owner.pollIoAsync(()=>0,()=>{});await until(()=>entered);a.owner.close(-1);release();assert.equal(await pending,0);assert.equal(a.owner.hasConnection(-1),false);
    assert.equal(a.events.filter(row=>row[1]==='close').length,1);assert.equal(a.events.filter(row=>row[1]==='release').length,1);assert.equal(a.events.filter(row=>row[1]==='terminate').length,0);
});

test('실제 IO Poll의 비동기 소유자 검사/상태 조회 누락은 소켓 효과 전에 거부한다',async(t)=>{
    const s=scene(t);await assert.rejects(s.owner.pollIoAsync(null,()=>{}),/상태 조회/u);await assert.rejects(s.owner.pollIoAsync(()=>0,async()=>{}),/검사는 동기/u);await assert.rejects(s.owner.flushIoAsync(async()=>{}),/검사는 동기/u);assert.equal(s.time.value,0);assert.equal(s.owner.registry.cleanup().pendingCount.value,0);
});

test('실제 IO Poll의 지연 FIFO는 보류 Raw Run과 같은 주소/depth를 유지한 뒤 다음 F로 진행한다',async(t)=>{
    const s=await pair(t),globals=new PacketDelayGlobals(),seen=[];let wall=0,pending=null,release;const task=new Promise(resolve=>{release=resolve;});globals.wall=()=>wall;globals.random=()=>0;s.a.owner.rebindHooks({...s.a.hooks,delay:globals});
    s.a.owner.dispatch.registerCanonicalDirect(TYPE,0x49cb50,(_sender,node,bytes)=>{seen.push(bytes[4]);assert.equal(node,s.pending);assert.equal(node.depth,1);if(bytes[4]===1)pending=task;});
    for(const value of [1,2])s.b.owner.send(9,Uint8Array.of(1,TYPE,5,0,value)); // 실제 두 프레임을 같은 장치로 전달하고 원래 F 큐가 게시한다.
    await s.b.owner.flushIoAsync(()=>{});await until(async()=>{await s.a.owner.pollIoAsync(()=>pending,()=>{});return s.pending.delayQueue?.pending()===2;});assert.deepEqual(seen,[]);wall=1;
    const pumping=s.a.owner.pollIoAsync(()=>pending,()=>{});await until(()=>seen.length===1);assert.equal(s.pending.depth,1);assert.equal(s.pending.delayQueue.pending(),2);assert.throws(()=>s.a.owner.dispose(),/반납 금지/u);
    pending=null;release();await pumping;assert.deepEqual(seen,[1,2]);assert.equal(s.pending.depth,0);assert.equal(s.pending.delayQueue.pending(),0);
});

test('TCP owner 생성/실제 접속·pending 재배치는 Player 성공 값을 쓰지 않고 같은 물리/token을 유지한다',async(t)=>{const fresh=scene(t);assert.equal(fresh.time.value,0);assert.equal(fresh.owner.registry.cleanup().pendingCount.value,0);assert.equal(fresh.owner.isListening(),false);const s=await pair(t);assert.equal(s.b.owner.connection(9),s.before);assert.equal(s.before.flags,6);assert.equal(s.a.owner.registry.cleanup().pendingCount.value,0);assert.equal(s.a.owner.connection(-1),null);assert.equal(s.pending.flags,6);assert.equal(s.pending.sender,1);assert.equal(s.pending.address[0],2);assert.equal(s.pending.address[16],16);assert.ok(s.a.owner.ownsConnection(s.pending));assert.equal(s.a.owner.ownsConnection(s.before),false);assert.ok(s.b.players.every((value)=>value===0));assert.equal(s.a.owner.listeningPort(),s.port);});

test('TCP 실제 Byte 왕복은 현재 observer/기록/수신기를 같은 Registry/Node로 한 번 실행한다',async(t)=>{const s=await pair(t),received=[];s.b.owner.dispatch.observePacket(TYPE,(bytes,sending)=>{s.b.events.push(['observer',sending]);if(sending)bytes[4]=0xaa;});s.a.owner.dispatch.observePacket(TYPE,(bytes,sending)=>{s.a.events.push(['observer',sending]);});s.a.owner.dispatch.register(TYPE,(sender,node,bytes)=>received.push({sender,same:node===s.pending,bytes:[...bytes]}));const packet=Uint8Array.of(1,TYPE,7,0,0,128,255);assert.equal(s.b.owner.sendMutable(9,packet),true);assert.equal(packet[4],0xaa);await until(()=>{cycle(s);return received.length===1;});assert.deepEqual(received,[{sender:1,same:true,bytes:[1,TYPE,7,0,170,128,255]}]);assert.equal(s.b.events.filter((row)=>row[1]==='sent'&&row[3]?.[1]===TYPE).length,1);assert.equal(s.a.events.filter((row)=>row[0]==='observer'&&row[1]===0).length,1);assert.equal(s.b.owner.queuedBytes(),0);const reply=[];s.b.owner.dispatch.register(TYPE,(sender,node,bytes)=>reply.push([sender,node===s.before,[...bytes]]));assert.equal(s.a.owner.send(1,Uint8Array.of(1,TYPE,5,0,9)),true);await until(()=>{cycle(s);return reply.length===1;});assert.deepEqual(reply,[[9,true,[1,TYPE,5,0,9]]]);});

test('TCP Player gate/폐기 검증은 observer 전에 실행하고 observer가 닫으면 송신을 기록하지 않는다',async(t)=>{const s=await pair(t);let observers=0;s.a.owner.dispatch.observePacket(TYPE,()=>{observers++;});s.a.players[180+0x50]=0;assert.equal(s.a.owner.sendMutable(1,Uint8Array.of(1,TYPE,4,0)),false);assert.equal(observers,0);s.b.owner.dispatch.observePacket(TYPE,(bytes,sending)=>{if(sending)s.b.owner.close(9);});assert.equal(s.b.owner.sendMutable(9,Uint8Array.of(1,TYPE,4,0)),false);assert.equal(s.b.owner.connection(9),null);assert.equal(s.b.events.filter((row)=>row[1]==='sent'&&row[3]?.[1]===TYPE).length,0);assert.equal(s.b.events.filter((row)=>row[1]==='close').length,1);assert.equal(s.b.events.filter((row)=>row[1]==='release').length,1);assert.equal(s.a.owner.sendMutable(1,Uint8Array.of(1,0x7f,4,0)),false);assert.equal(observers,0);});

test('TCP 수신 중 close/Poll 재진입은 현재 depth가 끝난 뒤만 반납하고 hooks 인계는 같은 Node를 보존한다',async(t)=>{const s=await pair(t),newEvents=[],nextHooks=hooksFor(newEvents,'next');s.a.owner.rebindHooks(nextHooks);let observedDepth=0;s.a.owner.dispatch.register(TYPE,(sender,node)=>{observedDepth=node.depth;assert.ok(observedDepth>0);assert.throws(()=>s.a.owner.poll(),/중첩/u);s.a.owner.close(sender);assert.equal(s.a.owner.connection(sender),node);assert.ok(node.flags&0x40);});s.b.owner.send(9,Uint8Array.of(1,TYPE,4,0));await until(()=>{cycle(s);return s.a.owner.connection(1)===null;});assert.ok(observedDepth>0);assert.equal(newEvents.filter((row)=>row[1]==='close').length,1);assert.equal(newEvents.filter((row)=>row[1]==='release').length,1);assert.equal(s.a.events.filter((row)=>row[1]==='close').length,0);assert.equal(s.a.owner.ownsConnection(s.pending),false);});

test('TCP 기존 다른 backend의 준비 비영은 주소/포트/초기 packet 검사보다 먼저 재사용된다',async(t)=>{const registry=new RawConnectionRegistry(),s=scene(t,false,registry),editor=new EditorLocalTransport(s.players,false,s.hooks,registry);editor.open(6778);try{const connection=editor.connection(9);assert.ok(connection);assert.equal(await s.owner.connect({not:'address'},-1,9,{not:'packet'}),true);assert.equal(registry.node(registry.cleanup().transceivers[9]),connection);assert.equal(s.owner.connection(9),null);assert.equal(s.time.value,4);}finally{editor.closeOwnedConnections();editor.dispose();}});

test('TCP 실제 bind/접속 실패는 OS code를 보존하고 잘못된 포트·정책 장치를 거부한다',async(t)=>{const a=scene(t,true),b=scene(t,false),port=await choosePort();await a.owner.listen(port);await assert.rejects(()=>b.owner.listen(port),(error)=>Number.isInteger(error.code));assert.equal(b.owner.lastError(),10048);const unused=await choosePort();assert.equal(await b.owner.connect('127.0.0.1',unused),false);assert.ok(b.owner.lastError()>0);assert.equal(b.owner.connection(9),null);await assert.rejects(()=>b.owner.connect(Uint8Array.from([2,0,1,1,127,0,0,1,0,0,0,0,0,0,0,0,16,0,0,0]),65536),/WORD/u);assert.throws(()=>b.owner.setModAdmission({}),/offer/u);b.owner.setModAdmission({offer:()=>null});assert.equal(b.owner.isListening(),false);});

// C++ actual owner의9 public 스냅샷과2 buffered 상태 관측을 고정 SHA/동일 입력으로 대조한다.
test('실제 CPP11관측의 새 노드/현재 표/재배치·borrow/close/overflow/rebind와 송신 초기화가 같다',async(t)=>{
    const raw=fs.readFileSync(new URL('./fixtures/tcp-owner-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/tcp-owner-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=raw.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,11);assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.sha256);
    // 실제 opaque token/OS port 숫자는 CPP와 같다고 세지 않고 현재 슬롯/원래 객체/나머지20BYTE를 비교한다.
    const presence=(values)=>Array.from(values,(value)=>value?'1':'0').join(',')+',';
    const snapshot=(name,scene,id,original,effects)=>{const owner=scene.owner,node=owner.connection(id),table=owner.registry.cleanup();let packed='-';if(node){const address=node.address.slice();address[2]=address[3]=0;packed=[node.flags,node.sender,node.received,node.heartbeat,node.depth,Buffer.from(address).toString('hex'),Number(node===original)].join(',');}return['node',name,node?'1':'0',packed,presence(table.transceivers),presence(table.pending),presence(table.buffers),String(table.pendingCount.value),String(scene.time.value),String(owner.lastError()),effects.join('')||'-'];};
    // 같은 실제 현재 hook의 호출 순서/borrowed depth/닫힌 논리 소켓만 수집한다.
    const capture=(scene,effects,label)=>({now:()=>++scene.time.value,record:()=>{},sent:()=>{},...Object.fromEntries(['terminate','close','release'].map((kind)=>[kind,(node)=>effects.push(label+':'+kind+':'+(node.sender|0)+':'+node.depth+':'+node.flags+':'+Number(scene.owner.isOpen(node.sender|0))+';')]))});
    for(const mode of ['client','pending','assign','native','released','close','overflow','rebind']){ // 각 CPP 새 owner에 대응하는 실제 새 TCP/문서만 생성한다.
        const clientMode=['client','close','overflow','rebind'].includes(mode),target=scene(t,!clientMode),other=scene(t,clientMode),port=await choosePort(),effects=[];target.time.value=100;target.owner.rebindHooks(capture(target,effects,'first'));let id;
        if(clientMode){await other.owner.listen(port);assert.equal(await target.owner.connect('127.0.0.1',port),true);id=9;}
        else{await target.owner.listen(port);assert.equal(await other.owner.connect('127.0.0.1',port),true);await until(()=>{target.owner.beginPoll();try{target.owner.acceptPending();}finally{target.owner.endPoll();}return target.owner.hasConnection(-1);});id=-1;}
        const original=target.owner.connection(id);assert.ok(original);
        if(mode==='assign'){target.owner.assignConnection(-1,1);id=1;}
        if(mode==='native'){target.owner.assignConnectionNative(-1,1,()=>{throw new Error('예상 밖 실제 Native 진단');});id=1;}
        if(mode==='released'){original.depth=1;target.owner.close(-1);assert.deepEqual(snapshot('held',target,-1,original,effects),rows.find((row)=>row[0]==='node'&&row[1]==='held'));original.depth=0;target.owner.beginPoll();target.owner.endPoll();}
        if(mode==='close')target.owner.close(9);
        if(mode==='overflow'){const packet=new Uint8Array(65532);packet.set([1,TYPE,252,255]);assert.equal(target.owner.send(9,packet),false);}
        if(mode==='rebind'){target.time.value=200;target.owner.rebindHooks(capture(target,effects,'next'));target.owner.close(9);}
        assert.deepEqual(snapshot(mode,target,id,original,effects),rows.find((row)=>row[0]==='node'&&row[1]===mode),'실제 CPP '+mode);
    }
    for(const row of rows.filter((value)=>value[0]==='buffer')){ // CPP가 직접 배치한 partial/입력3BYTE와 같은 helper 입력을 실제 복사 경계로 만든다.
        const accepted=[],plan=[2,0],prefix=Uint8Array.of(1,TYPE,6);let read=false;const io={receive:(output)=>{if(read)return 0;read=true;output.set(prefix);return prefix.length;},send:(input)=>{const count=plan.length?plan.shift():input.length;if(count)accepted.push(input.slice(0,count));return count;},lastError:()=>10035},wire=new TcpWireBuffer({io,active:()=>true,ready:()=>true,failed:(code)=>{throw new Error('예상 밖 buffered 실패 '+code);}});
        wire.send(Uint8Array.of(1,TYPE,6,0,7,8));wire.send(Uint8Array.of(1,6,4,0),true);assert.equal(wire.receive(),null);if(row[1]==='aggregate')wire.clearAggregate();else wire.resetOutput();assert.equal(wire.inputBytes(),row[2].length/2);assert.equal(wire.queuedBytes(),row[3].length/2-Number(row[4])+row[5].length/2);wire.drain();assert.deepEqual(Buffer.concat(accepted).subarray(2),Buffer.from(row[3],'hex').subarray(Number(row[4])));assert.equal(wire.inputBytes(),3);
    }
});

// 실제 두 소켓의 처음 공개/초기 보관/수신/닫힘 경계만 동일 장부에 기록한다.
test('TCP 실제 접속/초기 패킷과 Native1·수신·종료 뒤 세대 기록이 유지된다',async(t)=>{
    const ledger=new PacketExecutionLedger(),next=new PacketExecutionLedger(),a=scene(t,true,null,ledger),b=scene(t,false,null,ledger),port=await choosePort();await a.owner.listen(port);assert.equal(await b.owner.connect('127.0.0.1',port,9,Uint8Array.of(1,6,4,0)),true);let snapshot=ledger.read();assert.equal(snapshot.count,1);assert.equal(snapshot.nodes[0].connectPacketStored,1n);assert.equal(snapshot.nodes[0].nativeConnect,0n);assert.equal(snapshot.nodes[0].dispatched,0n);
    await until(()=>{a.owner.poll();b.owner.poll();return a.owner.hasConnection(-1);});a.owner.assignConnection(-1,1);a.players[180+0x50]=1;const connection=a.owner.connection(1),generation=connection.execution.generation;let calls=0;a.owner.dispatch.registerCanonicalDirect(TYPE,0x49cb50,()=>{calls++;});a.owner.rebindHooks({...hooksFor(a.events,'next',a.time),execution:next});assert.equal(b.owner.send(9,Uint8Array.of(1,TYPE,4,0)),true);await until(()=>{a.owner.poll();b.owner.poll();b.owner.flush();return calls===1;});snapshot=ledger.read();const node=snapshot.nodes[generation-1];assert.equal(snapshot.count,2);assert.equal(node.nativeConnect,1n);assert.equal(node.dispatchedByType[TYPE],1n);assert.equal(node.lastDispatchedEntry,0x49cb50);assert.equal(node.incoming,true);assert.equal(next.read().count,0);assert.equal(next.read().unboundDispatched,0n);a.owner.close(1);b.owner.close(9);snapshot=ledger.read();assert.ok(snapshot.nodes.every((entry)=>entry.closed));assert.ok(snapshot.nodes.every((entry)=>entry.nativeConnect===1n));assert.equal(snapshot.nodes[generation-1].dispatchedByType[TYPE],1n);
});

// 실제 frame은 observer0 뒤 FIFO에 게시되고 wall의 엄격 경계 뒤에만 같은 F에 도달한다.
test('TCP 실제 지연 수신은 hook 인계/현재 등록 교체 뒤에도 설치 큐와 저장 F를 유지한다',async(t)=>{
    const s=await pair(t),globals=new PacketDelayGlobals();let wall=0,draws=0,calls=0;globals.wall=()=>wall;globals.random=()=>{draws++;return 0;};s.a.owner.rebindHooks({...s.a.hooks,delay:globals});s.a.owner.dispatch.registerCanonicalDirect(TYPE,0x49cb50,(sender,node,bytes)=>{assert.equal(sender,1);assert.equal(node,s.pending);assert.equal(node.depth,1);assert.equal(bytes[4],77);calls++;});assert.equal(s.b.owner.send(9,Uint8Array.of(1,TYPE,5,0,77)),true);await until(()=>{cycle(s);return s.pending.delayQueue?.pending()===1;});const queue=s.pending.delayQueue;assert.equal(calls,0);assert.equal(draws,2);s.a.owner.dispatch.registerCanonicalDirect(TYPE,0x49d000,()=>{throw new Error('새 F를 다시 선택하면 안 됨');});s.a.owner.rebindHooks(s.a.hooks);s.a.owner.poll();assert.equal(calls,0);assert.equal(s.pending.delayQueue,queue);wall=1;s.a.owner.poll();assert.equal(calls,1);assert.equal(queue.pending(),0);assert.equal(s.pending.depth,0);
});

// 지연된 실제2번 수신기가 닫기 전까지 Fail은 terminate/close/free를 앞당기지 않는다.
test('TCP 실제 EOF의 Native2는 지연 F가 처리한 뒤만 같은 Node를 반납한다',async(t)=>{
    const s=await pair(t),globals=new PacketDelayGlobals();let wall=0,calls=0;globals.wall=()=>wall;globals.random=()=>0;s.a.owner.rebindHooks({...s.a.hooks,delay:globals});s.a.owner.dispatch.registerCanonicalDirect(2,0x49d000,(sender,node)=>{assert.equal(node,s.pending);assert.equal(node.depth,1);calls++;s.a.owner.close(sender);assert.equal(s.a.owner.connection(1),node);});s.a.owner.poll();s.b.owner.close(9);await until(()=>{s.a.owner.poll();return s.pending.delayQueue.pending()===1;});assert.equal(calls,0);assert.equal(s.a.owner.connection(1),s.pending);assert.ok(s.pending.flags&0x10);assert.equal(s.a.events.filter((event)=>['close','release','terminate'].includes(event[1])).length,0);wall=1;s.a.owner.poll();assert.equal(calls,1);assert.equal(s.a.owner.connection(1),null);assert.equal(s.a.events.filter((event)=>event[1]==='terminate').length,0);assert.equal(s.a.events.filter((event)=>event[1]==='close').length,1);assert.equal(s.a.events.filter((event)=>event[1]==='release').length,1);assert.equal(s.pending.delayQueue,null);
});

test('TCP 실제 hostname/peer 접두 조회는 OS 첫 IPv4로 접속하고 원래 BYTE를 왕복한다',async(t)=>{
    const a=scene(t,true),b=scene(t,false),port=await choosePort(),seen=[];await a.owner.listen(port);const unused=await choosePort(); // 실제 listener를 점유한 뒤 다른 포트를 골라 두 반납 포트의 재사용을 배제한다.
    assert.notEqual(unused,port);assert.equal(await b.owner.connect('127.0.0.1',unused),false,'미접속 포트 '+unused+', listener '+port);assert.ok(b.owner.lastError()>0);assert.equal(await b.owner.connectPeerText('tcp,localhost:ignored,cn\0tail',port),true);assert.equal(b.owner.lastError(),0);assert.deepEqual([...b.owner.address(9).subarray(4,8)],[127,0,0,1]);await until(()=>{a.owner.poll();b.owner.poll();return a.owner.hasConnection(-1);});a.owner.assignConnection(-1,1);a.players[180+0x50]=1;a.owner.dispatch.register(TYPE,(sender,node,bytes)=>seen.push([...bytes]));const bytes=Uint8Array.of(1,TYPE,7,0,0,128,255);assert.equal(b.owner.send(9,bytes),true);await until(()=>{a.owner.poll();b.owner.poll();b.owner.flush();return seen.length===1;});assert.deepEqual(seen,[[...bytes]]);
});

test('TCP 이름/NUL/UTF-8 BYTE 실패와 엄격한 숫자/포트 관문은 원문 순서와 기존 표를 보존한다',async(t)=>{
    const s=scene(t);await assert.rejects(()=>s.owner.connect('127.1',6777),/네 필드/u);assert.equal(await s.owner.connect('local\0host',6777),false);assert.equal(s.owner.lastError(),10022);assert.equal(await s.owner.connect('가'.repeat(27),6777),false);assert.equal(s.owner.lastError(),10022);await assert.rejects(()=>s.owner.connect('8.8.8.8',6777),/LAN/u);assert.equal(s.owner.lastError(),10022);await assert.rejects(()=>s.owner.connect('localhost',0,9,{invalid:'packet'}),/WORD/u);assert.equal(s.owner.lastError(),0);assert.equal(s.owner.connection(9),null);assert.equal(s.owner.registry.cleanup().buffers[9],0);assert.equal(s.time.value,0);assert.ok(s.players.every((byte)=>byte===0));
});

test('실제 Client 개별 bind/backlog31과 Root 기본4를 구별하고 listener 종료 뒤 peer를 보존한다',async(t)=>{
    const net=require('node:net'),nativeListen=net.Server.prototype.listen,observed=[];net.Server.prototype.listen=function(...args){const options=args[0];if(options&&typeof options==='object')observed.push({host:options.host,backlog:options.backlog});return Reflect.apply(nativeListen,this,args);};t.after(()=>{net.Server.prototype.listen=nativeListen;}); // 실제 OS listen을 그대로 실행하고 전달 인자만 관측한다.
    const a=scene(t,true),b=scene(t,false),port=await choosePort(),seen=[];await a.owner.listen(port,'127.000.0.1');assert.ok(observed.some((entry)=>entry.host==='0.0.0.0'&&entry.backlog===4));assert.deepEqual(observed.at(-1),{host:'127.0.0.1',backlog:31});const before=observed.length;await a.owner.listen(0,'invalid');assert.equal(observed.length,before);assert.equal(a.owner.listeningPort(),port);assert.equal(await b.owner.connect('127.0.0.1',port),true);await until(()=>{a.owner.poll();b.owner.poll();return a.owner.hasConnection(-1);});a.owner.assignConnection(-1,1);a.players[180+0x50]=1;a.owner.dispatch.register(TYPE,(sender,node,bytes)=>seen.push([...bytes]));a.owner.stopListening();assert.equal(a.owner.isListening(),false);assert.equal(a.owner.listeningPort(),0);assert.ok(a.owner.connection(1));assert.equal(b.owner.send(9,Uint8Array.of(1,TYPE,5,0,77)),true);await until(()=>{a.owner.poll();b.owner.poll();b.owner.flush();return seen.length===1;});assert.deepEqual(seen,[[1,TYPE,5,0,77]]);
});

test('CPP 실제 Listen9관측의 bind/기존 listener 재사용/오류/StopListening 뒤 peer 수명이 같다',async(t)=>{
    const bytes=fs.readFileSync(new URL('./fixtures/tcp-listen-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/tcp-listen-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,9);assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    for(let mode=0;mode<9;mode++){const a=scene(t,true),b=scene(t,false),port=await choosePort();let threw=false,reused=false,pending=false,peerOpen=false;try{switch(mode){case 0:await a.owner.listen(port);break;case 1:await a.owner.listen(port,'127.0.0.1');await a.owner.listen(0,'invalid');reused=a.owner.listeningPort()===port;break;case 2:await a.owner.listen(port,'127.000.0.1');break;case 3:await a.owner.listen(port,'8.8.8.8');break;case 4:await a.owner.listen(port,'127.1');break;case 5:await a.owner.listen(0,'127.0.0.1');break;case 6:await a.owner.listen(port,'10.254.253.252');break;case 7:await b.owner.listen(port,'127.0.0.1');await a.owner.listen(port,'127.0.0.1');break;case 8:await a.owner.listen(port,'127.0.0.1');assert.equal(await b.owner.connect('127.0.0.1',port),true);await until(()=>{a.owner.poll();b.owner.poll();return a.owner.hasConnection(-1);});a.owner.stopListening();pending=a.owner.hasConnection(-1);peerOpen=b.owner.isOpen(9);break;}}catch(error){if(mode===0||mode===1||mode===2||mode===8)throw error;threw=true;}const values=[Number(threw),Number(a.owner.isListening()),Number(Boolean(a.owner.listeningPort())),a.owner.lastError(),Number(reused),Number(pending),Number(peerOpen)];assert.deepEqual(['listen',String(mode),values.join(',')],rows[mode],'실제 CPP Listen '+mode);} // 실제 OS port 숫자만 정규화하고 public 상태/오류를 모두 비교한다.
});

// 실제 쓰기가 끝나기 전에 모아 보내기로 바꿔도 이미 보낸 바이트가 사라지지 않는지 본다. 메타의 방장이 다른 PC의 참가자를 받을 때 드러났다. (2026-12-28 E3043)
test('보내는 중에 모아 보내기로 바꿔도 이미 넘긴 바이트는 모두 도착한다',async(t)=>{
    const s=await pair(t),received=[],bytes=new Uint8Array(1200).fill(0x5a);bytes.set([1,TYPE,bytes.length&255,bytes.length>>>8]);s.b.owner.dispatch.register(TYPE,(_sender,_node,packet)=>received.push([...packet]));
    const registry=s.a.owner.registry,token=registry.cleanup().transceivers[1];s.a.owner.send(1,bytes);s.a.owner.flush(); // 완료 응답은 메시지로 오므로 이 자리에서는 항상 쓰기가 진행 중이다.
    registry.setBufferedNative(token);assert.ok(s.a.owner.connection(1).flags&2);
    const next=Uint8Array.of(1,TYPE,9,0,1,2,3,4,5);s.a.owner.send(1,next); // 앞 쓰기의 완료 수를 다음 묶음이 자기 것으로 세면 이 바이트가 잘린다.
    await until(()=>{cycle(s);return received.length===2;});assert.deepEqual(received,[[...bytes],[...next]]);
});
