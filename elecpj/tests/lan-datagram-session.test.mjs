// 실제 MessageChannel과 OS UDP로 Client의 데이터그램 경계·주소·오류·문서 소유권을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';

// 같은 main 장치를 사용하며 소켓 성공이나 수신 바이트를 주입하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),dgram=require('node:dgram');
// 실제 Node 포트의 이벤트 인자만 Electron MessagePortMain 형식으로 맞춘다.
function mainPort(port) { const bindings=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;bindings.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{port.off(name,bindings.get(listener));bindings.delete(listener);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 실제 포트 요청의 완료만 반환하고 시험 종료에서 모든 OS 자원을 기다린다.
function scene(t) {
    const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),pending=new Map();let next=1;
    port2.on('message',(message)=>{const slot=pending.get(message.id);if(slot){pending.delete(message.id);clearTimeout(slot.timer);slot.resolve(message);}});port2.start();
    t.after(async()=>{port2.close();await session.dispose();for(const slot of pending.values()){clearTimeout(slot.timer);slot.reject(new Error('UDP 시험 반납'));}pending.clear();}); // 실제 미완료 요청의 대여만 반납한다.
    return{session,port:port2,call:(message)=>new Promise((resolve,reject)=>{const id=next++,timer=setTimeout(()=>{pending.delete(id);reject(new Error('실제 UDP 포트 응답 기한 초과'));},10000);pending.set(id,{resolve,reject,timer});port2.postMessage({id,...message});})};
}
// bind0에서 받은 실제 포트와 지정한 LAN 목적지의20BYTE만 작성한다.
function address(state,host=[127,0,0,1]) { const bytes=state.local.slice();bytes.set(host,4);return bytes; }
// 실제 OS 수신이 준비될 때까지만 폴링하고 미도착은 성공으로 만들지 않는다.
async function until(read) { const end=performance.now()+10000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('실제 UDP 수신 기한 초과'); } // 각 순회는 실제 응답 뒤 OS 콜백 기회를 준다.
// 실제 bind 완료의 opaque ID만 빌린다.
async function open(s,port=0) { const response=await s.call({op:'udpOpen',port});assert.equal(response.ok,true,response.error);return response.value; }
// 정확히 한 OS 데이터그램의 실제 수신 응답을 기다린다.
async function receive(s,socket,size=4096) { return until(async()=>{const reply=await s.call({op:'udpRead',socket,size});assert.equal(reply.ok,true);return reply.value.count!==0||reply.value.source?reply.value:null;}); }

test('실제 UDP 두 세션은 데이터그램 경계·보낸 주소·빈 패킷과 한글 회신을 보존한다',async(t)=>{
    const a=scene(t),b=scene(t),one=await open(a),two=await open(b),socket=two.socket;
    assert.equal(one.open,true);assert.equal(one.status,0);assert.deepEqual([...one.local.subarray(4,8)],[0,0,0,0]);
    const waiting=await b.call({op:'udpRead',socket,size:4096});assert.equal(waiting.value.count,0);assert.equal(waiting.value.source,null);
    const bytes=Uint8Array.of(255,1,7,0,0,128,255),target=address(two),first=a.call({op:'udpSendTo',socket:one.socket,bytes,address:target});bytes.fill(0);target.fill(0);assert.equal((await first).value.count,7);
    assert.equal((await a.call({op:'udpSendTo',socket:one.socket,bytes:new Uint8Array(),address:address(two)})).value.count,0);
    const packet=await receive(b,socket);assert.deepEqual([...packet.bytes],[255,1,7,0,0,128,255]);assert.deepEqual([...packet.source.subarray(4,8)],[127,0,0,1]);assert.deepEqual(packet.source.subarray(2,4),one.local.subarray(2,4));assert.deepEqual([...packet.source.subarray(8)],Array(12).fill(0));
    const empty=await receive(b,socket);assert.equal(empty.count,0);assert.equal(empty.source[0],2);assert.equal(empty.bytes.length,0);
    const response=new TextEncoder().encode('실제 응답');assert.equal((await b.call({op:'udpSendTo',socket,bytes:response,address:packet.source})).value.count,response.length);assert.deepEqual((await receive(a,one.socket)).bytes,response);
});

test('UDP 짧은 수신은10040으로 한 패킷만 버리고 후속 패킷과 실제 마지막 오류를 유지한다',async(t)=>{
    const s=scene(t),a=await open(s),b=await open(s);
    assert.equal((await s.call({op:'udpSendTo',socket:a.socket,bytes:Uint8Array.of(1,2,3),address:address(b)})).value.count,3);
    assert.equal((await s.call({op:'udpSendTo',socket:a.socket,bytes:Uint8Array.of(9),address:address(b)})).value.count,1);
    const short=await receive(s,b.socket,2);assert.equal(short.count,-1);assert.equal(short.error,10040);assert.deepEqual([...short.bytes],[1,2]);
    const next=await receive(s,b.socket,2);assert.equal(next.count,1);assert.equal(next.error,10040);assert.deepEqual([...next.bytes],[9]);
    const write=await s.call({op:'udpWrite',socket:a.socket,bytes:Uint8Array.of(1)});assert.equal(write.ok,true);assert.equal(write.value.count,-1);assert.equal(write.value.error,10057);
});

test('UDP 첫 bind부터SO_REUSEADDR를 사용하고 실제 충돌에서는 같은 옵션으로 재시도한 뒤 OS 오류를 공개한다',async(t)=>{
    const blocker=new RootSocketDevice();assert.equal(await blocker.openDatagram(0),true);t.after(async()=>{blocker.close();await blocker.waitClosed();});
    const s=scene(t),local=blocker.localAddress(),port=(local[2]<<8)|local[3],original=dgram.createSocket,options=[];
    dgram.createSocket=function(value,...rest){options.push(value.reuseAddr);return original.call(this,value,...rest);}; // 실제 OS 객체를 그대로 생성하며 옵션만 관측한다.
    try{const failed=await s.call({op:'udpOpen',port});assert.equal(failed.ok,false);assert.ok([10048,10013].includes(failed.code));assert.deepEqual(options,[true,true]);}
    finally{dgram.createSocket=original;}
    const retry=await open(s);assert.equal(retry.socket,1);assert.equal(retry.open,true);
});

test('UDP 실제 브로드캐스트 송신 완료와 공유 bind를 지원한다',async(t)=>{
    const a=scene(t),b=scene(t),one=await open(a),port=(one.local[2]<<8)|one.local[3],two=await open(b,port);
    assert.equal((two.local[2]<<8)|two.local[3],port);const sent=await a.call({op:'udpSendTo',socket:one.socket,bytes:Uint8Array.of(255,0x71,4,0),address:address(two,[255,255,255,255])});assert.equal(sent.ok,true);assert.equal(sent.value.count,4);
});

test('UDP 외부 주소·프로토콜·폭·여분 키·TCP 장치 오용을 OS 연산 전에 거부한다',async(t)=>{
    const s=scene(t),udp=await open(s),publicAddress=address(udp,[8,8,8,8]),protocol=address(udp);protocol[16]=0x10;
    const invalid=[{op:'udpOpen',port:-1},{op:'udpOpen',port:65536},{op:'udpOpen',port:0,path:'file'},{op:'udpRead',socket:udp.socket,size:4097},{op:'udpRead',socket:udp.socket,size:0},{op:'udpSendTo',socket:udp.socket,bytes:new Uint8Array(65536),address:address(udp)},{op:'udpSendTo',socket:udp.socket,bytes:new Uint8Array(1),address:publicAddress},{op:'udpSendTo',socket:udp.socket,bytes:new Uint8Array(1),address:protocol},{op:'udpSendTo',socket:udp.socket,bytes:new Uint8Array(1),address:new Uint8Array(19)},{op:'udpWrite',socket:udp.socket,bytes:Uint8Array.of(1),extra:true},{op:'read',socket:udp.socket,size:1},{op:'accept',socket:udp.socket}];
    for(const request of invalid){const reply=await s.call(request);assert.equal(reply.ok,false);assert.equal(Object.hasOwn(reply,'value'),false);} // 각 거부 뒤 같은 세션/UDP 자원은 계속 살아 있어야 한다.
    assert.equal((await s.call({op:'status',socket:udp.socket})).value.open,true);
    const listener=new RootSocketDevice();assert.equal(await listener.listen(0),true);t.after(async()=>{listener.close();await listener.waitClosed();});const target=listener.localAddress();target.set([127,0,0,1],4);target[16]=0x10;
    const tcp=await s.call({op:'connect',address:target});assert.equal(tcp.ok,true);assert.equal((await s.call({op:'udpRead',socket:tcp.value.socket,size:1})).ok,false);
});

test('문서 종료는 자기 UDP만 반납하고 같은 포트 재개방과 다른 문서의 왕복을 보존한다',async(t)=>{
    const a=scene(t),b=scene(t),one=await open(a),two=await open(b),port=(one.local[2]<<8)|one.local[3];a.port.close();await a.session.dispose();
    const probe=new RootSocketDevice();try{assert.equal(await probe.openDatagram(port),true);}finally{probe.close();await probe.waitClosed();}
    assert.equal((await b.call({op:'status',socket:two.socket})).value.open,true);assert.equal((await b.call({op:'udpSendTo',socket:two.socket,bytes:Uint8Array.of(7),address:address(two)})).value.count,1);assert.deepEqual([...(await receive(b,two.socket)).bytes],[7]);
    assert.equal((await b.call({op:'close',socket:two.socket})).ok,true);assert.equal((await b.call({op:'status',socket:two.socket})).ok,false);assert.equal(a.session.dispose(),a.session.dispose());
});

test('실제 UDP bind 준비 중 문서 종료는 같은 장치를 취소하고 최종 OS 닫힘을 기다린다',async(t)=>{
    const s=scene(t),original=RootSocketDevice.prototype.openDatagram;let enter;const entered=new Promise((resolve)=>{enter=resolve;});
    RootSocketDevice.prototype.openDatagram=function(...args){const promise=original.apply(this,args);enter({socket:this,promise});return promise;}; // 실제 시작 Promise를 관측하며 성공/실패를 바꾸지 않는다.
    try{s.port.postMessage({id:8000,op:'udpOpen',port:0});const actual=await entered;assert.equal(actual.socket.isOpen(),true);await s.session.dispose();assert.equal(await actual.promise,false);assert.equal(actual.socket.isOpen(),false);await actual.socket.waitClosed();}
    finally{RootSocketDevice.prototype.openDatagram=original;}
});
