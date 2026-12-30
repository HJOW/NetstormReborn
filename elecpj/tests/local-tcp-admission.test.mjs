// 실제 MessageChannel/Node TCP 두 끝에서 Native 진입 전 입장 합의와 최초 복제/수명 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {LocalTcpTransport} from '../src/network/local-tcp-transport.js';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {PacketExecutionLedger} from '../src/network/packet-execution-ledger.js';
import {decodeModLanConfig,encodeModLanConfig,modLanSha256} from '../src/network/mod-lan-config.js';
// 호스트는 기존 실제 Node 장치이며 임의 접속/합의 성공 응답을 주입하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),vectors=JSON.parse(fs.readFileSync(new URL('../../shared/modding/lan-v1/conformance/config-vectors.json',import.meta.url),'utf8'));
// Electron의 event.data 모양만 실제 Node MessageChannel 위에 맞춘다.
function mainPort(port) { const listeners=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;listeners.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{const wrapped=listeners.get(listener);if(wrapped){port.off(name,wrapped);listeners.delete(listener);}},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 검사 전용 포트를 실제 OS에서 확보하고 즉시 반납한다.
async function choosePort() { const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const bytes=socket.localAddress(),port=bytes[2]<<8|bytes[3];socket.close();await socket.waitClosed();return port; }
// 실제 IO 조건을 유한 기한까지 기다린다.
async function until(read) { const end=performance.now()+15000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 TCP 입장 진행 기한 초과'); }
// C++ 관측과 같은8BYTE 초기63h다.
function initial() { return Uint8Array.of(1,0x63,8,0,77,0,0,0); }
// 독립 벡터의 유효 활성/빈 구성이다.
function offer(empty=false) { return{config:decodeModLanConfig(Buffer.from(vectors.cases[empty?0:1].wireHex,'hex')),battleId:42,seed:12345}; }
// 실제 decoder도 허용하는 정상 digest의 불일치 입력을 만든다.
function other(kind) { if(kind===0)return offer(true);const value=offer(),wire=Buffer.from(encodeModLanConfig(value.config)),target=kind===1?Buffer.from(value.config.packages[0].version):Buffer.from(kind===2?value.config.packages[0].sha256:value.config.runtimeSha256,'hex'),at=wire.subarray(0,wire.length-32).indexOf(target);assert.ok(at>=0);if(kind===1)wire[at]=50;else wire.fill(0x11,at,at+32);Buffer.from(modLanSha256(wire.subarray(0,wire.length-32)),'hex').copy(wire,wire.length-32);value.config=decodeModLanConfig(wire);return value; }
// 실제 owner/표/문서/단조 시계와 callback 효과를 같은 종료 수명으로 보유한다.
function endpoint(t,server) {
    const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),ledger=new PacketExecutionLedger(),state={server,ms:0,ready:true,connects:0,received:0,closed:0,released:0,terminated:0,accepted:0,rejected:0,seed:0,offers:0,nested:0,probe:false,closeOnAccept:false,onRejected:null,trace:[]},hooks={execution:ledger,now:()=>100,record:(node,bytes)=>state.trace.push('record:'+bytes[1]),terminate:(node)=>{state.terminated++;node.flags|=0x40;},close:(node)=>{assert.equal(node.depth,0);state.closed++;},release:()=>{state.released++;}},owner=new LocalTcpTransport(new Uint8Array(1620),server,hooks,channel);
    owner.dispatch.register(1,(sender)=>{state.connects++;state.trace.push('native1');owner.registry.sendConnectPacket(sender|0);});owner.dispatch.version(0x63,1,0);owner.dispatch.register(0x63,(sender,node,bytes)=>{assert.deepEqual([...bytes],[...initial()]);state.received++;state.trace.push('native63');});
    // 정책 callback의 같은 Node 직접 수신이 재진입 Native1을 만들지 못하는지 관측한다.
    const probe=()=>{const before=state.connects,node=owner.connection(server?-1:9);assert.ok(node);state.nested++;owner.registry.receiveDirect(owner.registry.tokenFor(node));assert.equal(state.connects,before);};
    // offer의 준비 상태와 정책 closure는 World hooks 인계 뒤에도 현재 장기 자료를 읽는다.
    const policy=(value,rules={})=>owner.setModAdmission({offer:()=>{state.offers++;if(state.probe)probe();return state.ready?value:null;},rules,milliseconds:()=>state.ms,accepted:(incoming,accepted)=>{state.accepted++;state.seed=accepted.seed;state.trace.push('admitted');if(state.probe)probe();if(state.closeOnAccept)owner.close(incoming?-1:9);},rejected:(incoming,code)=>{state.rejected++;state.trace.push(code);state.onRejected?.();}});
    t.after(async()=>{await owner.dispose();channel.dispose();await session.dispose();});return{owner,state,hooks,policy,ledger,channel,session};
}
// 실제 접속/정책을 준비하되 아직 Poll/Native를 실행하지 않는다.
async function connect(t,{clientOffer=offer(),serverOffer=offer(),clientRules={},serverRules={},clientPolicy=true,serverPolicy=true,prepare=()=>{}}={}) { const server=endpoint(t,true),client=endpoint(t,false);prepare(client,server);if(serverPolicy)server.policy(serverOffer,serverRules);if(clientPolicy)client.policy(clientOffer,clientRules);const port=await choosePort();await server.owner.listen(port);assert.equal(await client.owner.connect('127.0.0.1',port,9,initial()),true);return{client,server,port}; }
// 양쪽 실제 Poll/Flush만 프레임 사이에 진행한다.
function cycle(pair) { pair.server.owner.poll();pair.client.owner.poll();pair.server.owner.flush();pair.client.owner.flush(); }
// 같은 실제 두 끝의 IO 응답과 Raw Run을 각 순회 안에서 기다린다.
async function cycleIo(pair) { await pair.server.owner.pollIoAsync(()=>0,()=>{});await pair.client.owner.pollIoAsync(()=>0,()=>{});await pair.server.owner.flushIoAsync(()=>{});await pair.client.owner.flushIoAsync(()=>{}); }

test('실제 IO Poll의 MOD 합의는 Native1/초기63h 전에 끝나고 callback 직접 재진입도 한 번만 분배한다',async(t)=>{
    const peer=offer();peer.seed=0;const pair=await connect(t,{clientOffer:peer,prepare:(client,server)=>{client.state.probe=server.state.probe=true;}}),{client,server}=pair;
    // 서버가 첫 패킷을 받을 때까지 IO를 돌린 뒤 양쪽의 수락, 연결, 콜백 순서를 확인한다.
    await until(async()=>{await cycleIo(pair);return server.state.received===1;});for(const side of [client,server]){assert.equal(side.state.accepted,1);assert.equal(side.state.connects,1);assert.equal(side.state.rejected,0);assert.ok(side.state.nested>=2);assert.equal(side.ledger.read().nodes[0].nativeConnect,1n);assert.ok(side.state.trace.indexOf('admitted')<side.state.trace.indexOf('native1'));}
    assert.equal(server.state.received,1);assert.equal(client.state.seed,12345);await cycleIo(pair);assert.equal(server.state.received,1);
});

test('실제 IO Poll의 다른 MOD 구성은 합의/Native1/초기 복제를 성공으로 만들지 않는다',async(t)=>{
    const pair=await connect(t,{clientOffer:other(2),clientRules:{sendEmptyProfile:true}});await until(async()=>{await cycleIo(pair);return pair.client.state.rejected&&pair.server.state.rejected;});
    // 양쪽이 연결도 수신도 없이 닫히고 반납되며 거부로 기록됐는지 확인한다.
    for(const side of [pair.client,pair.server]){assert.equal(side.state.connects,0);assert.equal(side.state.received,0);assert.equal(side.state.closed,1);assert.equal(side.state.released,1);assert.equal(side.ledger.read().nodes[0].nativeConnect,0n);assert.equal(side.ledger.read().nodes[0].rejected,true);}
});

test('실제 IO Poll은 한 바이트씩 완료되는 MOD 제어도 한 노드당8회까지만 시도한다',async(t)=>{
    let operations=0;const pair=await connect(t,{prepare:client=>{const connect=client.channel.beginConnect.bind(client.channel);client.channel.beginConnect=async(...args)=>{const device=await connect(...args),send=device.sendAsync.bind(device),receive=device.receiveAsync.bind(device);device.sendAsync=async bytes=>{operations++;return send(bytes.subarray(0,1));};device.receiveAsync=async bytes=>{operations++;return receive(bytes.subarray(0,1));};return device;};}});
    await until(()=>pair.client.owner.status(9)===1);await pair.client.owner.pollIoAsync(()=>0,()=>{});assert.equal(operations,8);assert.equal(pair.client.state.connects,0);assert.equal(pair.client.state.accepted,0);assert.equal(pair.client.state.received,0);assert.equal(pair.client.ledger.read().nodes[0].nativeConnect,0n);
});

test('실제 IO Poll의 accepted 취소는 Native1/최초 복제 진입 전에 자기 노드만 닫는다',async(t)=>{
    const pair=await connect(t,{prepare:client=>{client.state.closeOnAccept=true;}});await until(async()=>{await cycleIo(pair);return pair.client.state.closed===1;});
    assert.equal(pair.client.state.accepted,1);assert.equal(pair.client.state.connects,0);assert.equal(pair.client.state.received,0);assert.equal(pair.client.state.released,1);assert.equal(pair.client.owner.registry.cleanup().buffers[9],0);assert.equal(pair.client.ledger.read().nodes[0].nativeConnect,0n);
});

test('실제 IO Poll의 offer 대기와 정확한 입장 제한은 Native 진입 없이 자기 최초 복제를 반납한다',async(t)=>{
    const pair=await connect(t,{prepare:client=>{client.state.ready=false;}});await cycleIo(pair);assert.equal(pair.client.state.connects,0);assert.equal(pair.client.state.accepted,0);assert.ok(pair.client.owner.registry.cleanup().buffers[9]);
    pair.client.state.ms=15000;await pair.client.owner.pollIoAsync(()=>null,()=>{});assert.equal(pair.client.state.connects,0);assert.equal(pair.client.state.rejected,1);assert.equal(pair.client.owner.lastModAdmissionError(),'modAdmissionTimeout');assert.equal(pair.client.owner.registry.cleanup().buffers[9],0);assert.equal(pair.client.state.closed,1);
});

test('실제 TCP 합의가 Native1/초기63h보다 먼저 완료되고 첫 seed/장부가 같은 세대로 유지된다',async(t)=>{
    const peer=offer();peer.seed=0;const pair=await connect(t,{clientOffer:peer}),{client,server}=pair;assert.equal(client.state.connects,0);assert.equal(client.owner.modAdmissionReady(9),false);assert.equal(client.owner.admissionStatus(9),0);assert.equal(client.owner.send(9,initial()),false);assert.ok(client.owner.registry.cleanup().buffers[9]);await until(()=>{cycle(pair);return server.state.received===1;});assert.equal(client.state.connects,1);assert.equal(server.state.connects,1);assert.equal(client.state.accepted,1);assert.equal(server.state.accepted,1);assert.equal(client.state.seed,12345);assert.equal(client.owner.modAdmissionReady(9),true);assert.equal(client.owner.admissionStatus(9),1);assert.equal(client.owner.registry.cleanup().buffers[9],0);assert.equal(client.state.trace[0],'admitted');assert.equal(server.state.trace[0],'admitted');const node=client.ledger.read().nodes[0];assert.equal(node.admissionRequired,true);assert.equal(node.admissionReady,true);assert.equal(node.nativeConnect,1n);assert.equal(node.connectPacketStored,1n);assert.equal(node.rejected,false);
});

test('실제 네 구성 불일치는 Native1/63h/Native2 없이 거부·복제 반납·장부 보존한다',async(t)=>{
    for(let kind=0;kind<4;kind++){const pair=await connect(t,{clientOffer:other(kind),clientRules:{sendEmptyProfile:true}}),{client,server}=pair;await until(()=>{cycle(pair);return client.state.rejected&&server.state.rejected;});for(const side of [client,server]){assert.equal(side.state.connects,0);assert.equal(side.state.received,0);assert.equal(side.state.terminated,0);assert.equal(side.state.closed,1);assert.equal(side.state.released,1);const node=side.ledger.read().nodes[0];assert.equal(node.nativeConnect,0n);assert.equal(node.dispatched,0n);assert.equal(node.closed,true);assert.equal(node.rejected,true);assert.ok(side.owner.lastModAdmissionError().startsWith(['modListMismatch','modVersionMismatch','modContentMismatch','modRuntimeMismatch'][kind]));}assert.equal(client.owner.registry.cleanup().buffers[9],0);assert.equal(client.owner.connection(9),null);} // 실제 각 구성의 다른 정상 digest를 선언한다.
});

test('정책 없는 기존 상대와 빈 incoming 구성은 원본2BYTE를 되돌려 같은63h를 수신한다',async(t)=>{
    for(const serverPolicy of [true,false]){const pair=await connect(t,{serverOffer:offer(true),clientPolicy:false,serverPolicy});await until(()=>{cycle(pair);return pair.server.state.received===1;});assert.equal(pair.server.state.connects,1);assert.equal(pair.client.state.connects,1);assert.equal(pair.server.state.accepted,Number(serverPolicy));assert.equal(pair.client.state.accepted,0);} // 기존 두 끝과 확장 빈 서버를 모두 실제 TCP로 확인한다.
});

test('실제 OS 준비와 별개인 offer 대기/정확한 timeout은 Native 진입 전 자기 초기 복제만 반납한다',async(t)=>{
    const pair=await connect(t,{prepare:(client)=>{client.state.ready=false;}}),{client}=pair;await until(()=>{cycle(pair);return client.owner.status(9)===1&&client.state.offers>0;});assert.equal(client.owner.admissionStatus(9),0);assert.equal(client.state.connects,0);client.state.ms=14999;cycle(pair);assert.equal(client.state.rejected,0);client.state.ms=15000;client.owner.poll();assert.equal(client.state.rejected,1);assert.equal(client.state.closed,1);assert.equal(client.state.released,1);assert.equal(client.state.connects,0);assert.equal(client.owner.lastModAdmissionError(),'modAdmissionTimeout');assert.equal(client.owner.lastError(),10060);assert.equal(client.owner.registry.cleanup().buffers[9],0);
});

test('hooks 인계는 고정 정책을 유지하며 accepted에서 close하면 Native1/초기 복제 송신을 막는다',async(t)=>{
    const pair=await connect(t,{prepare:(client)=>{client.state.ready=false;}}),{client}=pair;cycle(pair);client.owner.rebindHooks(client.hooks);client.state.ready=true;client.state.closeOnAccept=true;await until(()=>{cycle(pair);return client.state.accepted===1;});assert.equal(client.state.connects,0);assert.equal(client.state.closed,1);assert.equal(client.state.released,1);assert.equal(client.owner.registry.cleanup().buffers[9],0);assert.equal(client.owner.modAdmissionReady(9),false);
});

test('offer/accepted의 같은 Node 직접 수신은 정책 재귀와 조기 Native1을 만들지 않는다',async(t)=>{
    const pair=await connect(t,{prepare:(client)=>{client.state.probe=true;}});await until(()=>{cycle(pair);return pair.server.state.received===1;});assert.equal(pair.client.state.offers,1);assert.equal(pair.client.state.nested,2);assert.equal(pair.client.state.connects,1);assert.equal(pair.client.state.trace[0],'admitted');
});

test('거부 callback이 같은 칸에 새 초기 복제를 만들면 옛 Node의 close는 새 세대를 보존한다',async(t)=>{
    let fresh=0;const pair=await connect(t,{clientOffer:other(2),prepare:(client)=>{client.state.onRejected=()=>{assert.equal(client.owner.registry.cleanup().buffers[9],0);client.owner.registry.storeConnectPacket(9,initial(),client.owner.dispatch);fresh=client.owner.registry.cleanup().buffers[9];};}});await until(()=>{cycle(pair);return pair.client.state.rejected&&pair.server.state.rejected;});assert.ok(fresh);assert.equal(pair.client.owner.registry.cleanup().buffers[9],fresh);assert.equal(pair.client.state.connects,0);pair.client.owner.registry.discardConnectPacket(9,fresh);
});

test('Node 공개 전 실제 clock 실패는 자기 OS 접속을 닫고 장부/현재 칸 성공을 만들지 않는다',async(t)=>{
    const server=endpoint(t,true),client=endpoint(t,false),port=await choosePort();server.policy(offer());client.owner.setModAdmission({offer:()=>offer(),milliseconds:()=>{throw new Error('clock fault');}});await server.owner.listen(port);await assert.rejects(()=>client.owner.connect('127.0.0.1',port,9,initial()),/clock fault/u);assert.equal(client.owner.connection(9),null);assert.equal(client.ledger.read().count,0);await until(()=>{server.owner.poll();return server.state.rejected===1;});assert.equal(server.state.connects,0);assert.equal(server.state.closed,1);assert.equal(server.state.released,1);await client.owner.dispose();
});

test('CPP 실제 TCP10관측의 Native 차단/최초 복제/수락·거부/장부/인계/재진입이 같다',async(t)=>{
    const bytes=fs.readFileSync(new URL('./fixtures/local-tcp-admission-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/local-tcp-admission-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,10);assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    // CPP가 관측한 TCP 입장 10가지 모드를 하나씩 재현해 결과를 대조한다.
    for(let mode=0;mode<10;mode++){
        let fresh=0;const pair=await connect(t,{serverOffer:offer(mode===8),clientPolicy:mode!==8,clientOffer:mode>=1&&mode<=4?other(mode-1):mode===9?other(2):offer(),clientRules:{verifyBattle:true,sendEmptyProfile:mode>=1&&mode<=4},prepare:(client)=>{if(mode===5||mode===6)client.state.ready=false;if(mode===7)client.state.probe=true;if(mode===9)client.state.onRejected=()=>{assert.equal(client.owner.registry.cleanup().buffers[9],0);client.owner.registry.storeConnectPacket(9,initial(),client.owner.dispatch);fresh=client.owner.registry.cleanup().buffers[9];};}}),{client,server}=pair;
        if((mode>=1&&mode<=4)||mode===9)await until(()=>{cycle(pair);return client.state.rejected&&server.state.rejected;});
        else if(mode===5){await until(()=>{cycle(pair);return client.owner.status(9)===1&&client.state.offers>0;});client.state.ms=15000;client.owner.poll();}
        else if(mode===6){cycle(pair);client.owner.rebindHooks(client.hooks);client.state.ready=true;client.state.closeOnAccept=true;await until(()=>{cycle(pair);return client.state.accepted===1;});}
        else await until(()=>{cycle(pair);return server.state.received===1;});
        const state=client.state,node=client.ledger.read().nodes[0],counts=[state.connects,state.received,state.closed,state.released,state.terminated,state.accepted,state.rejected,state.seed,state.nested].join(','),owned=[Number(Boolean(client.owner.registry.cleanup().buffers[9])),Number(Boolean(client.owner.connection(9)))].join(','),execution=[Number(node.admissionRequired),Number(node.admissionReady),Number(node.rejected),Number(node.closed),node.nativeConnect,node.connectPacketStored,node.queued,node.dispatched].join(',');assert.deepEqual(['tcp',String(mode),counts,owned,client.owner.lastModAdmissionError(),execution],rows[mode],'실제 CPP TCP '+mode);if(fresh)client.owner.registry.discardConnectPacket(9,fresh);
    } // 각 Native 독립 owner에 대응하는 실제 새 문서/TCP 두 끝만 생성한다.
});
