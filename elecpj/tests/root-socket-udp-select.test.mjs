// R의 실제 UDP/Select/동일 핸들 이전을 루프백으로 검사한다. 게임 창·외부 서버·DNS는 사용하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { RootAddressCodec } from '../src/root/address-codec.js';

// 메인 전용 장치와 실제20BYTE 주소 작성기다. native 객체는 검사에도 공개하지 않는다.
const { RootSocketDevice }=createRequire(import.meta.url)('../main/root-socket-device.js');
const codec=new RootAddressCodec();
// 실제 OS 콜백이 준비될 기회를 주며 무한 대기를 만들지 않는다.
const delay=(ms)=>new Promise((resolve)=>setTimeout(resolve,ms));
// 현재 장치의 관측만 반복하고 소켓 상태를 직접 쓰지 않는다.
async function until(read) {
    const end=performance.now()+10000;
    // 현재 준비/수신만 읽어 실제 OS 완료를 기다린다.
    while(performance.now()<end){const value=read();if(value)return value;await delay(5);}
    throw new Error('R 실제 소켓 준비 기한 초과');
}
// 반환한 자식/이전 owner도 모두 먼저 닫고 실제 반납을 함께 기다린다.
function owner(t) {
    // 종료 때 모든 소켓을 닫고 반납 완료를 기다리도록 예약한다.
    const all=[];t.after(async()=>{for(const device of all)device.close();await Promise.all(all.map((device)=>device.waitClosed()));});
    return(device=new RootSocketDevice())=>{all.push(device);return device;};
}
// 실제 ephemeral wildcard 포트의 루프백 목적지만 작성한다.
function destination(device, protocol='udp', options='') { const address=device.localAddress();return codec.parse(protocol+',127.0.0.1:'+((address[2]<<8)|address[3])+options); }
// 원문의64칸 배열·현재 접두와 tail 표식을 만든다. 중복도 그대로 보존한다.
function sets(read=[],write=[],error=[]) {
    return Object.fromEntries(Object.entries({read,write,error}).map(([name,tokens])=>[name,{sockets:[...tokens,...Array(64-tokens.length).fill(991)],count:tokens.length}]));
}
// 실제 TCP 수락/연결 완료만 기다린다.
async function pair(t) {
    const own=owner(t),server=own(),client=own();assert.equal(await server.listen(0),true);assert.equal(await client.connectStream(destination(server,'tcp',',c')),true);
    const child=own(await until(()=>{const result=server.accept();return result.result===1&&result.device;}));return{own,server,client,child};
}

test('UDP wildcard/broadcast 장치의 실제 양방향 데이터그램 경계·주소·소유 복사를 보존한다',async(t)=>{
    const own=owner(t),a=own(),b=own();assert.equal(await a.openDatagram(0),true);assert.equal(await b.openDatagram(0),true);assert.equal(a.flags(),0x62);assert.equal(a.status(),0);
    assert.deepEqual([...a.localAddress().subarray(4,8)],[0,0,0,0]);const source=new Uint8Array(20).fill(77),output=new Uint8Array(16).fill(99);
    assert.equal(b.receiveDatagram(output,source),0);assert.deepEqual([...source],Array(20).fill(77));
    const input=Uint8Array.of(1,2,3),target=destination(b),sent=a.sendTo(input,target);input.fill(0);target.fill(0);assert.equal(await sent,3);
    assert.equal(await a.sendTo(Uint8Array.of(4,5),destination(b)),2);await until(()=>b.receiveDatagram(output,source));assert.deepEqual([...output],[1,2,3,...Array(13).fill(99)]);
    assert.deepEqual([...source.subarray(4,8)],[127,0,0,1]);assert.deepEqual(source.subarray(2,4),a.localAddress().subarray(2,4));assert.deepEqual([...source.subarray(8)],Array(12).fill(0));
    await until(()=>b.receiveDatagram(output,source));assert.deepEqual([...output.subarray(0,3)],[4,5,3]);assert.equal(b.receiveDatagram(output,source),0);
    assert.equal(await b.sendTo(new TextEncoder().encode('응답'),destination(a)),6);const reply=new Uint8Array(8);assert.equal(await until(()=>a.receiveDatagram(reply,source)),6);assert.equal(new TextDecoder().decode(reply.subarray(0,6)),'응답');
});

test('UDP 빈 데이터그램·짧은 출력 오류는 한 패킷만 소비하고 뒤 패킷/이전 오류를 보존한다',async(t)=>{
    const own=owner(t),a=own(),b=own();assert.equal(await a.openDatagram(0),true);assert.equal(await b.openDatagram(0),true);
    assert.equal(await a.sendTo(new Uint8Array(),destination(b)),0);const ready=sets([b.handle()]);assert.equal(await RootSocketDevice.select(0,ready,2),1);const source=new Uint8Array(20).fill(55);assert.equal(b.receiveDatagram(new Uint8Array(),source),0);assert.equal(source[0],2);
    assert.equal(await a.sendTo(Uint8Array.of(1,2,3,4),destination(b)),4);assert.equal(await a.sendTo(Uint8Array.of(7),destination(b)),1);const short=new Uint8Array(2);assert.equal(await until(()=>b.receiveDatagram(short,source)),-1);assert.equal(b.lastError(),10040);assert.equal(b.flags()&0x2000,0x2000);assert.deepEqual([...short],[1,2]);assert.deepEqual([...source],Array(20).fill(0));
    assert.equal(await until(()=>b.receiveDatagram(short,source)),1);assert.equal(short[0],7);assert.equal(b.lastError(),10040);assert.equal(source[0],2);
});

test('UDP는 외부 IPv4/비IPv4 송신을 거부하고 비UDP 관문·무효 소켓 오류를 구별한다',async(t)=>{
    const own=owner(t),udp=own();assert.equal(await udp.openDatagram(0),true);assert.equal(await udp.sendTo(Uint8Array.of(1),codec.parse('udp,8.8.8.8:6799')),-1);assert.equal(udp.lastError(),10013);
    const invalid=destination(udp);invalid[0]=0;assert.equal(await udp.sendTo(Uint8Array.of(1),invalid),-1);assert.equal(udp.send(Uint8Array.of(1)),-1);assert.equal(udp.lastError(),10039);
    udp.close();assert.equal(await udp.sendTo(Uint8Array.of(1),codec.parse('udp,127.0.0.1:1')),-1);assert.equal(udp.lastError(),10038);
    const tcp=own();assert.equal(tcp.receiveDatagram(null,null),0);assert.equal(await tcp.sendTo(null,null),0);await assert.rejects(()=>tcp.openDatagram(65536),/WORD 범위/u);
});

test('실제 UDP bind 충돌·시작 취소 후에도 새 세대의 포트/핸들을 보존한다',async(t)=>{
    const own=owner(t),a=own(),b=own();assert.equal(await a.openDatagram(0),true);const address=a.localAddress(),port=(address[2]<<8)|address[3];assert.equal(await b.openDatagram(port),false);assert.ok([10048,10013].includes(b.lastError()));assert.equal(b.isOpen(),false);const bindError=b.lastError();
    assert.equal(await b.openDatagram(0),true);assert.equal(b.lastError(),bindError);assert.equal(b.flags(),0x62);b.close();await b.waitClosed();
    const cancelled=b.openDatagram(0);b.close();const old=b.waitClosed(),next=b.openDatagram(0);assert.equal(await cancelled,false);assert.equal(await next,true);await old;const handle=b.handle();await delay(10);assert.equal(b.handle(),handle);assert.equal(b.flags(),0x62);
});

test('Select는 실제 데이터그램 도착을 기다리고 중복/세 집합/사용하지 않는 tail을 유지한다',async(t)=>{
    const own=owner(t),a=own(),b=own();assert.equal(await a.openDatagram(0),true);assert.equal(await b.openDatagram(0),true);const empty=sets([b.handle()]);assert.equal(await RootSocketDevice.select(0,empty,0),0);assert.equal(empty.read.count,0);assert.equal(empty.read.sockets[0],b.handle());
    const current=sets([b.handle(),b.handle()],[a.handle()],[a.handle()]);assert.equal(await RootSocketDevice.select(0,current,0),1);assert.equal(current.read.count,0);assert.equal(current.write.count,1);assert.equal(current.error.count,0);
    const arriving=sets([b.handle(),b.handle()]),pending=RootSocketDevice.select(0,arriving,2);await delay(25);assert.equal(await a.sendTo(Uint8Array.of(8),destination(b)),1);assert.equal(await pending,2);assert.equal(arriving.read.count,2);assert.equal(arriving.read.sockets[2],991);
    const source=new Uint8Array(20);assert.equal(b.receiveDatagram(new Uint8Array(1),source),1);const timeout=sets([b.handle()]),start=performance.now();assert.equal(await RootSocketDevice.select(0,timeout,1),0);assert.ok(performance.now()-start>=900);
});

test('Select는 무효/닫힌 핸들·빈 집합·음수 대기·64칸 초과를 성공으로 바꾸지 않는다',async(t)=>{
    const own=owner(t),device=own();assert.equal(await device.openDatagram(0),true);const bad=sets([123456789]);assert.equal(await RootSocketDevice.select(0,bad,0),-1);assert.equal(bad.read.count,1);assert.equal(await RootSocketDevice.select(0,sets(),0),-1);
    const negative=sets([device.handle()]);assert.equal(await RootSocketDevice.select(0,negative,-1),-1);assert.equal(negative.read.count,1);
    const overflow=sets();overflow.read.count=65;await assert.rejects(()=>RootSocketDevice.select(0,overflow,0),/64/u);
    const waiting=sets([device.handle()]),pending=RootSocketDevice.select(0,waiting,10);device.close();assert.equal(await pending,-1);assert.equal(waiting.read.count,1);
});

test('동일 TCP 핸들 이전은 선행/후행 BYTE·현재 peer·독립 닫기와 CCh flags를 보존한다',async(t)=>{
    const {own,server,client,child}=await pair(t);assert.equal(client.send(Uint8Array.of(10,11)),2);const selected=sets([child.handle()]);assert.equal(await RootSocketDevice.select(0,selected,2),1);const token=child.handle(),flags=child.flags(),peer=child.peerAddress(),moved=own(child.detach());
    assert.equal(moved.handle(),token);assert.equal(child.handle(),0);assert.equal(child.flags(),flags);assert.deepEqual(moved.peerAddress(),peer);child.close();server.close();
    moved.prepareTransferredStream();assert.equal(moved.flags(),0x444);assert.equal(moved.lastError(),0);assert.deepEqual([...moved.peerAddress()],Array(20).fill(0));moved.finishTransferredStream();assert.equal(moved.flags(),0x54);assert.deepEqual(moved.queryPeerAddress().subarray(0,16),client.localAddress().subarray(0,16));
    const bytes=new Uint8Array(2);assert.equal(moved.receive(bytes),2);assert.deepEqual([...bytes],[10,11]);assert.equal(moved.send(Uint8Array.of(22)),1);assert.equal(await until(()=>client.receive(bytes)),1);assert.equal(bytes[0],22);
    const eof=sets([moved.handle()]);client.close();assert.equal(await RootSocketDevice.select(0,eof,2),1);assert.equal(moved.receive(bytes),-1);
});

test('UDP도 같은 토큰/현재 대기를 이전하고 빈 이전·Native close의500ms 관문을 보존한다',async(t)=>{
    const own=owner(t),a=own(),b=own();assert.equal(await a.openDatagram(0),true);assert.equal(await b.openDatagram(0),true);const address=destination(b),token=b.handle(),current=sets([token]),pending=RootSocketDevice.select(0,current,2),moved=own(b.detach());b.close();
    assert.equal(moved.handle(),token);assert.equal(await a.sendTo(Uint8Array.of(33),address),1);assert.equal(await pending,1);const bytes=new Uint8Array(1);assert.equal(moved.receiveDatagram(bytes,new Uint8Array(20)),1);assert.equal(bytes[0],33);
    await moved.closeNative();assert.equal(moved.handle(),0);assert.equal(moved.flags()&0x40,0);await moved.waitClosed();const blank=own(moved.detach());assert.equal(blank.handle(),0);blank.finishTransferredStream();assert.equal(blank.lastError(),10038);assert.deepEqual([...blank.peerAddress()],Array(20).fill(0));
    const {child}=await pair(t);child.prepareTransferredStream();const started=performance.now(),closing=child.closeNative();assert.notEqual(child.handle(),0);await closing;assert.ok(performance.now()-started>=450);assert.equal(child.handle(),0);
});

test('실제 비동기 연결 실패는 Select 오류 집합으로 드러나며 이전 장치도 오류를 관측한다',async(t)=>{
    const own=owner(t),server=own(),client=own();assert.equal(await server.listen(0),true);const address=destination(server,'tcp',',cb');server.close();await server.waitClosed();assert.equal(await client.connectStream(address),true);
    const error=sets([],[],[client.handle()]);assert.equal(await RootSocketDevice.select(0,error,2),1);assert.equal(client.lastError(),0);const moved=own(client.detach());assert.equal(moved.status(),-1);assert.equal(moved.lastError(),10061);await moved.closeNative();assert.equal(moved.lastError(),10061);
});
