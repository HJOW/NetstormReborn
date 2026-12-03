// 실제 Node TCP 루프백만 사용해 R 장치의 준비/수신/송신/반납을 검사한다. 게임/원격 주소/DNS는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { RootAddressCodec } from '../src/root/address-codec.js';

// main 전용 장치를 Node 검사에서 직접 사용하며 렌더러에는 전달하지 않는다.
const { RootSocketDevice } = createRequire(import.meta.url)('../main/root-socket-device.js');
// 주소 작성은 실제 R20BYTE 코덱을 사용한다. 이름 해석 장치는 필요 없다.
const codec=new RootAddressCodec();
// 실제 OS 이벤트를 기다리되 무한 대기를 만들지 않는다.
const delay=(ms)=>new Promise((resolve)=>setTimeout(resolve,ms));
// 장치의 현재 관측만 반복하며 상태/준비 플래그를 쓰지 않는다.
async function until(read, label, timeout=10000) {
    const end=performance.now()+timeout;
    // 현재 OS 대기/준비만 검사하며 게임 프레임을 진행하지 않는다.
    while(performance.now()<end){const value=read();if(value)return value;await delay(5);}
    throw new Error('실제 TCP 대기 기한 초과:'+label);
}
// 각 시험이 소유한 논리 핸들을 먼저 모두 닫은 뒤 실제 OS 종료를 기다린다.
function devices(t) {
    const owned=[];t.after(async()=>{for(const device of owned)device.close();await Promise.all(owned.map((device)=>device.waitClosed()));}); // listener와 독립 자식은 함께 닫은 뒤에만 완료를 기다린다.
    // 실제 수락 자식도 첫 cleanup이 기다리기 전에 같은 소유 목록에 넣는다.
    const make=()=>{const device=new RootSocketDevice();owned.push(device);return device;};make.own=(device)=>{owned.push(device);return device;};return make;
}
// 반환한 실제 자식도 같은 시험의 명시 소유자로 등록한다.
async function pair(t, nonblocking=false) {
    const make=devices(t),server=make(),client=make();assert.equal(await server.listen(0),true);const address=server.localAddress(),port=(address[2]<<8)|address[3];assert.ok(port>0);assert.deepEqual([...address.subarray(4,8)],[0,0,0,0]);
    const destination=codec.parse('tcp,127.0.0.1:'+port+','+(nonblocking?'cbn':'cn'));assert.equal(await client.connectStream(destination),true);
    const accepted=make.own(await until(()=>{const result=server.accept();assert.ok(result.result>=0);return result.result===1&&result.device;},'accept'));
    await until(()=>client.status()===1,'connected');return{server,client,accepted,port,address};
}
// TCP는 packet 경계가 없으므로 실제 받은 여러 조각을 필요한 BYTE 수까지만 모은다.
async function receive(device,size) {
    const output=new Uint8Array(size);let used=0;
    await until(()=>{const count=device.receive(output.subarray(used));if(count<0)throw new Error('실제 TCP 수신 실패:'+device.lastError());used+=count;return used===size;},'receive '+size,15000);return output;
}

test('TCP 생성/범위/LAN 검사는 OS 연결 성공을 만들지 않고 실패 접두를 보존한다',async(t)=>{
    const make=devices(t),device=make();assert.equal(device.isOpen(),false);assert.equal(device.handle(),0);assert.equal(device.flags(),0);assert.equal(device.lastError(),0);assert.equal(device.accept().result,-1);assert.equal(device.lastError(),10022);
    await assert.rejects(()=>device.listen(65536),/WORD 범위/u);assert.equal(device.isOpen(),false);
    const external=make();assert.equal(await external.connectStream(codec.parse('tcp,8.8.8.8:6799,c')),false);assert.equal(external.lastError(),10013);assert.equal(external.isOpen(),false);assert.equal(external.flags()&0x2000,0);
    await assert.rejects(()=>make().connectStream(codec.parse('tcp,127.0.0.1:1')),/client TCP/u);assert.equal(device.send(new Uint8Array(1)),-1);assert.equal(device.lastError(),10038);
});

test('CPP 목적지0포트 관측처럼 낮은WORD 절삭 뒤 즉시 실패하고 뒤 peer 조회의10038을 보존한다',async(t)=>{
    const make=devices(t);
    // 실제 CPP 직접 관측은 c/cb 각각 flags20/21·error10049이며 열린 OS 핸들은 없다.
    for(const mode of ['c','cb']){const socket=make();assert.equal(await socket.connectStream(codec.parse('tcp,127.0.0.1:65536,'+mode)),false);assert.equal(socket.isOpen(),false);assert.equal(socket.flags(),mode==='c'?20:21);assert.equal(socket.lastError(),10049);const address=socket.queryPeerAddress();assert.equal(address[0]|address[1]<<8,0);assert.equal(socket.lastError(),10038);assert.equal(socket.flags(),mode==='c'?20:21);}
});

test('실제 TCP 양방향 BYTE/소유 복사·수신 tail·peer/OS 포트를 보존한다',async(t)=>{
    const{server,client,accepted,port}=await pair(t);assert.equal(server.flags(),0xd2);assert.equal(accepted.flags(),server.flags());assert.equal(accepted.isOpen(),true);assert.equal(client.flags()&0x40,0x40);assert.notEqual(client.handle(),accepted.handle());
    const peer=client.queryPeerAddress();assert.deepEqual([...peer.subarray(4,8)],[127,0,0,1]);assert.equal((peer[2]<<8)|peer[3],port);const local=client.localAddress(),remote=accepted.peerAddress();assert.deepEqual(remote.subarray(0,16),local.subarray(0,16));
    const blank=new Uint8Array(9).fill(0xa5);assert.equal(accepted.receive(blank),0);assert.deepEqual([...blank],Array(9).fill(0xa5));assert.equal(server.accept().result,0);
    const input=Uint8Array.from({length:512},(_,index)=>index%251),expected=input.slice();assert.equal(client.send(input),512);input.fill(0);assert.deepEqual(await receive(accepted,512),expected);
    const reply=new TextEncoder().encode('루프백 응답');assert.equal(accepted.send(reply),reply.length);assert.deepEqual(await receive(client,reply.length),reply);
});

test('실제 b 접속은 시작/준비를 구별하고 거부된 blocking/nonblocking TCP 오류를 드러낸다',async(t)=>{
    const make=devices(t),server=make(),client=make();assert.equal(await server.listen(0),true);const bound=server.localAddress(),port=(bound[2]<<8)|bound[3];
    assert.equal(await client.connectStream(codec.parse('tcp,127.0.0.1:'+port+',cb')),true);assert.equal(client.status(),0);await until(()=>client.status()===1,'nonblocking connect');const child=await until(()=>{const result=server.accept();return result.result===1&&result.device;},'nonblocking accept');child.close();await child.waitClosed();client.close();server.close();await Promise.all([client.waitClosed(),server.waitClosed()]);
    const blocking=make();assert.equal(await blocking.connectStream(codec.parse('tcp,127.0.0.1:'+port+',c')),false);assert.equal(blocking.lastError(),10061);assert.equal(blocking.isOpen(),false);assert.equal(blocking.flags()&0x2000,0);
    const nonblocking=make();assert.equal(await nonblocking.connectStream(codec.parse('tcp,127.0.0.1:'+port+',cb')),true);await until(()=>nonblocking.status()===-1,'nonblocking refusal');assert.equal(nonblocking.lastError(),10061);assert.equal(nonblocking.flags()&0x2000,0x2000);
});

test('실제 listener 닫힘은 반환한 자식을 기다리지 않고 그 자식의 양방향 연결을 유지한다',async(t)=>{
    const{server,client,accepted}=await pair(t);server.close();assert.equal(server.isOpen(),false);assert.equal(server.flags()&0x40,0);assert.equal(accepted.isOpen(),true);
    assert.equal(client.send(Uint8Array.of(1,2,3)),3);assert.deepEqual(await receive(accepted,3),Uint8Array.of(1,2,3));assert.equal(accepted.send(Uint8Array.of(4,5)),2);assert.deepEqual(await receive(client,2),Uint8Array.of(4,5));
    accepted.close();client.close();await Promise.all([accepted.waitClosed(),client.waitClosed(),server.waitClosed()]);assert.equal(accepted.handle(),0);
});

test('실제 write backpressure는 이미 받아 둔 BYTE를 재송신하지 않고 drain 뒤 이어 보낸다',async(t)=>{
    const{client,accepted}=await pair(t),chunks=[];let blocked=false,total=0;
    // 상대 선행 큐를 읽지 않은 채 OS/Node가 실제 backpressure를 보일 때까지만 제한된 데이터를 보낸다.
    for(let index=0;index<32;index++){const bytes=new Uint8Array(256*1024).fill(index+1),count=client.send(bytes);if(!count){blocked=true;break;}assert.equal(count,bytes.length);chunks.push(bytes.slice());total+=count;bytes.fill(0);}
    assert.equal(blocked,true);assert.equal(client.lastError(),10035);const expected=new Uint8Array(total);let at=0;
    // 실제로 수락한 조각만 기대 BYTE에 넣어0 반환의 중복 송신을 검출한다.
    for(const chunk of chunks){expected.set(chunk,at);at+=chunk.length;}
    assert.deepEqual(await receive(accepted,total),expected);await until(()=>client.status()===1,'drain');assert.equal(client.send(Uint8Array.of(99)),1);assert.deepEqual(await receive(accepted,1),Uint8Array.of(99));assert.equal(client.lastError(),10035);
});

test('실제 닫기 전 accepted write를 끝내고 EOF/바인드 실패·재시도에서 원문 오류 수명을 유지한다',async(t)=>{
    const{client,accepted}=await pair(t),data=new Uint8Array(1024*1024).fill(77);assert.equal(client.send(data),data.length);client.close();assert.deepEqual(await receive(accepted,data.length),data);await until(()=>accepted.receive(new Uint8Array(1))===-1,'EOF');assert.equal(accepted.flags()&0x2000,0x2000);
    const make=devices(t),first=make(),second=make();assert.equal(await first.listen(0),true);const address=first.localAddress(),port=(address[2]<<8)|address[3];assert.equal(await second.listen(port),false);assert.equal(second.lastError(),10048);assert.equal(second.isOpen(),false);assert.equal(second.flags()&0x2000,0x2000);assert.equal(await second.listen(0),true);assert.equal(second.lastError(),10048);assert.equal(second.flags(),0xd2);
});

test('실제 listen/connect 시작 취소의 늦은 OS event는 재사용한 장치를 다시 닫거나 성공 처리하지 않는다',async(t)=>{
    const make=devices(t),device=make(),first=device.listen(0);device.close();const oldClosed=device.waitClosed(),second=device.listen(0);assert.equal(await first,false);assert.equal(await second,true);await oldClosed;const handle=device.handle();await delay(10);assert.equal(device.handle(),handle);assert.equal(device.flags(),0xd2);
    const address=device.localAddress(),port=(address[2]<<8)|address[3],client=make(),dial=client.connectStream(codec.parse('tcp,127.0.0.1:'+port+',c'));client.close();const dialingClosed=client.waitClosed(),reused=client.listen(0);assert.equal(await dial,false);assert.equal(await reused,true);await dialingClosed;await delay(10);assert.equal(client.isOpen(),true);assert.equal(client.flags(),0xd2);
});

test('실제 상대가 읽지 않는 큰 송신 직후에도 자기 OS 닫힘을 무한히 기다리지 않는다',async(t)=>{
    const{client}=await pair(t),pending=new Uint8Array(16*1024*1024).fill(33);
    // 상대 수신을 진행하지 않고 큰 실제 write를 넣는다. 커널/Node 큐의 분배는 OS마다 다르므로 최종 자원 반납 기한을 검사한다.
    assert.equal(client.send(pending),pending.length);await delay(50);client.close();let deadline;
    try{await Promise.race([client.waitClosed(),new Promise((resolve,reject)=>{deadline=setTimeout(()=>reject(new Error('읽지 않는 상대의 TCP 반납 기한 초과')),10000);})]);}finally{clearTimeout(deadline);}
    assert.equal(client.isOpen(),false);assert.equal(client.handle(),0);
});
