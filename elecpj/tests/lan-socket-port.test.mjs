// 실제 DOM MessagePort API/메인 Node TCP와 renderer용 동기 partial IO를 함께 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {TcpWireBuffer} from '../src/network/tcp-wire-buffer.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
// 실제 host는 고정 SocketSession이며 성공 응답/게임 패킷을 주입하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// Electron event.data와 Node 실제 MessagePort 이벤트의 형식만 맞춘다.
function mainPort(port) { const map=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;map.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{const wrapped=map.get(listener);if(wrapped){port.off(name,wrapped);map.delete(listener);}},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 실제 한 문서의 두 port와 host 소켓 전체의 최종 OS 반납을 함께 소유한다.
function scene(t) { const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),client=new LanSocketPort(port2);t.after(async()=>{client.dispose();await session.dispose();});return{session,client}; }
// 실제 OS bind0로 검사 포트만 선택하며 renderer에는 유효 WORD 포트를 준다.
async function choosePort() { const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const local=socket.localAddress(),port=(local[2]<<8)|local[3];socket.close();await socket.waitClosed();return port; }
// actual MessagePort/OS 완료 조건만 유한 시간까지 기다린다.
async function until(read) { const end=performance.now()+10000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 renderer LAN 전송 준비 기한 초과'); }
// 같은 두 문서의 실제 listener/client/accepted 끝을 만든다.
async function pair(t) { const a=scene(t),b=scene(t),port=await choosePort(),listener=await a.client.listen(port),client=await b.client.connect(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')),accepted=await until(()=>{const value=listener.accept();return value.result===1?value.device:null;});return{a,b,listener,client,accepted,port}; }

test('renderer TCP IO는 실제 host 완료 다음 호출에서만 양수 송신을 소비하고 부분 read/집합 BYTE가 같다',async(t)=>{const s=await pair(t),failures=[],sent=[],active=()=>s.client.isOpen(),ready=()=>s.client.status()===1,tx=new TcpWireBuffer({io:s.client,active,ready,failed:(code)=>failures.push(code),record:(bytes)=>sent.push(bytes.slice())}),rx=new TcpWireBuffer({io:s.accepted,active:()=>s.accepted.isOpen(),ready:()=>s.accepted.status()===1,failed:(code)=>failures.push(code)}),a=Uint8Array.of(1,0x41,7,0,0,128,255),b=Uint8Array.of(1,6,4,0);
    assert.equal(tx.send(a,true),true);assert.equal(tx.send(b,true),true);tx.finalize();tx.drain();assert.equal(tx.queuedBytes(),15);assert.equal(s.client.lastError(),10035);await until(()=>{tx.drain();return tx.queuedBytes()===0;});const frame=await until(()=>rx.receive());assert.deepEqual([...frame],[255,4,15,0,...a,...b]);assert.deepEqual(sent,[a,b]);assert.deepEqual(failures,[]);assert.equal(s.accepted.receive(new Uint8Array(3)),0);assert.equal(await s.client.pollStatus(),1);});

test('진행 중 송신에 다른 BYTE를 성공으로 소비하지 않고 실제 wire에는 원래 소유 복사만 전달한다',async(t)=>{const s=await pair(t),original=Uint8Array.of(1,65,6,0,7,8),wrong=original.slice();assert.equal(s.client.send(original),0);wrong[5]=9;assert.throws(()=>s.client.send(wrong),/BYTE가 바뀌/u);const count=await until(()=>s.client.send(original));assert.equal(count,original.length);const output=new Uint8Array(6),chunks=[];let size=0;await until(()=>{const count=s.accepted.receive(output);if(count>0){chunks.push(output.slice(0,count));size+=count;}return size===original.length;});assert.deepEqual(Buffer.concat(chunks),Buffer.from(original));assert.equal(s.accepted.receive(output),0);});

// listener를 닫아도 수락된 상대 연결은 유지되고 renderer 장치에 Node/OS 핸들이 노출되지 않는지 확인한다.
test('listener 논리 반납은 실제 accepted peer를 보존하고 renderer 장치에는 Node/OS handle이 없다',async(t)=>{const s=await pair(t);await s.listener.close();assert.equal(s.listener.isOpen(),false);assert.deepEqual(Object.keys(s.client),[]);for(const name of ['handle','socket','native','process','require','postMessage'])assert.equal(name in s.client,false);
    const bytes=Uint8Array.of(1,6,4,0);assert.equal(await until(()=>s.accepted.send(bytes)),4);const output=new Uint8Array(4);assert.equal(await until(()=>s.client.receive(output)),4);assert.deepEqual(output,bytes);await s.client.close();assert.equal(s.client.isOpen(),false);assert.equal(s.client.send(bytes),-1);assert.equal(s.client.lastError(),10038);});

test('문서 반납은 미완료 상태 요청을 거부하고 같은 실제 장치를 다음 IO에서 무효화한다',async(t)=>{const s=await pair(t),pending=s.client.pollStatus();s.b.client.dispose();await assert.rejects(pending,/종료/u);assert.throws(()=>s.client.receive(new Uint8Array(4)),/종료/u);assert.throws(()=>s.client.send(Uint8Array.of(1,6,4,0)),/종료/u);await s.b.session.dispose();});

test('renderer 요청도 host의 잘못된 포트/외부 IP 거부를 그대로 받고64 진행 요청 상한을 유지한다',async(t)=>{const s=scene(t);await assert.rejects(()=>s.client.listen(0),/포트/u);await assert.rejects(()=>s.client.connect(new RootAddressCodec().parse('tcp,8.8.8.8:1234,c')),/IPv4/u);const values=await Promise.allSettled(Array.from({length:65},()=>s.client.listen(0)));assert.equal(values.filter((value)=>value.status==='rejected').length,65);assert.equal(values.filter((value)=>value.status==='rejected'&&/진행 요청/u.test(value.reason.message)).length,1);});

test('같은 호출의 비동기 accept/read/write는 실제 OS 응답·부분 BYTE와 준비0·EOF를 보존한다',async(t)=>{
    const a=scene(t),b=scene(t),port=await choosePort(),listener=await a.client.listen(port);assert.deepEqual(await listener.acceptAsync(),{result:0});
    const client=await b.client.connect(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')),result=await listener.acceptAsync();assert.equal(result.result,1);const peer=result.device;
    assert.equal(await peer.receiveAsync(new Uint8Array(4)),0);const input=Uint8Array.of(1,65,6,0,7,8);assert.equal(await client.sendAsync(input),6);assert.equal(client.hasPendingWrite(),false);
    const first=new Uint8Array(3),last=new Uint8Array(3);assert.equal(await until(()=>peer.receiveAsync(first)),3);assert.equal(await peer.receiveAsync(last),3);assert.deepEqual([...first,...last],[...input]);
    assert.equal(await peer.receiveAsync(new Uint8Array(2)),0);await client.close();assert.equal(await until(async()=>{const count=await peer.receiveAsync(new Uint8Array(2));return count<0?count:0;}),-1);
});

test('실제 비동기 완료 대기 중 같은 작업의 중복과 동기 혼용은 바이트/수락을 소비하지 않고 거부한다',async(t)=>{
    const s=await pair(t),input=Uint8Array.of(1,6,4,0);assert.equal(s.client.send(input),0);const writing=s.client.sendAsync(input);
    assert.throws(()=>s.client.send(input),/혼용/u);await assert.rejects(s.client.sendAsync(input),/중복/u);assert.equal(await writing,4);
    const output=new Uint8Array(4),reading=s.accepted.receiveAsync(output);assert.throws(()=>s.accepted.receive(output),/혼용/u);await assert.rejects(s.accepted.receiveAsync(output),/중복/u);let received=await reading;/* Linux는 보낸 바이트가 곧바로 읽히지 않을 수 있어 도착할 때까지 다시 읽는다. */while(received===0){await new Promise((resolve)=>setImmediate(resolve));received=await s.accepted.receiveAsync(output);}assert.equal(received,4);assert.deepEqual(output,input);
    const accepting=s.listener.acceptAsync();assert.throws(()=>s.listener.accept(),/혼용/u);await assert.rejects(s.listener.acceptAsync(),/중복/u);assert.deepEqual(await accepting,{result:0});
    assert.equal(await s.accepted.receiveAsync(output),0); // 완료0 뒤 작업 관문도 반납돼 다음 요청이 가능하다.
});

test('비동기 대기 중 문서 반납은 실제 accept/read/write 요청을 모두 종료 오류로 거부한다',async(t)=>{
    const s=await pair(t),reading=s.accepted.receiveAsync(new Uint8Array(4)),writing=s.client.sendAsync(Uint8Array.of(1,6,4,0)),accepting=s.listener.acceptAsync();
    s.a.client.dispose();s.b.client.dispose();await Promise.all([assert.rejects(reading,/종료/u),assert.rejects(writing,/종료/u),assert.rejects(accepting,/종료/u)]);
});

test('listener 논리 종료 중 늦은 실제 수락은 새 장치를 반환하지 않고 상대 소켓까지 닫는다',async(t)=>{
    const a=scene(t),b=scene(t),port=await choosePort(),listener=await a.client.listen(port),client=await b.client.connect(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c'));
    const accepting=listener.acceptAsync(),closing=listener.close();assert.deepEqual(await accepting,{result:-1});await closing;assert.equal(await until(async()=>{const count=await client.receiveAsync(new Uint8Array(4));return count<0?count:0;}),-1); // 원격 종료는 실제 EOF로 확인하며 writable 상태를 종료로 오인하지 않는다.
});

test('비동기 송수신도 host 한도와 여러 TCP 부분 read를 거쳐 원래100007바이트를 한 번 전달한다',async(t)=>{
    const s=await pair(t),input=Uint8Array.from({length:100007},(_,index)=>index%251),output=new Uint8Array(100007);let sent=0,received=0; // 실제 양수 완료 길이만 잔량에서 뺀다.
    while(sent<input.length){const count=await s.client.sendAsync(input.subarray(sent));assert.ok(count>0&&count<=100000);sent+=count;} // 실제 두 write 이상으로 host 한도를 지킨다.
    await until(async()=>{const buffer=new Uint8Array(output.length-received),count=await s.accepted.receiveAsync(buffer);assert.ok(count>=0&&count<=65535);if(count){output.set(buffer.subarray(0,count),received);received+=count;}return received===output.length;});
    assert.deepEqual(output,input);assert.equal(await s.accepted.receiveAsync(new Uint8Array(1)),0);assert.equal(s.client.hasPendingWrite(),false);
});

test('실제 보호 TCP의 비동기 wire는 ff 집합 헤더/본문을 같은 응답 경계로 전달한다',async(t)=>{
    const s=await pair(t),failures=[],tx=new TcpWireBuffer({io:s.client,active:()=>s.client.isOpen(),ready:()=>s.client.status()===1,failed:code=>failures.push(code)}),rx=new TcpWireBuffer({io:s.accepted,active:()=>s.accepted.isOpen(),ready:()=>s.accepted.status()===1,failed:code=>failures.push(code)}),input=Uint8Array.of(1,65,6,0,7,8);
    tx.send(input,true);tx.finalize();await tx.drainAsync(()=>{});assert.equal(tx.queuedBytes(),0);const frame=await until(()=>rx.receiveAsync(()=>{}));assert.deepEqual(frame,Uint8Array.of(255,4,10,0,...input));assert.equal(await rx.receiveAsync(()=>{}),null);assert.deepEqual(failures,[]);
});
