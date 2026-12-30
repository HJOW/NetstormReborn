// 외부 DNS 없이 같은 링크의 실제 DNS 패킷·소켓 호출 경계를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {EventEmitter} from 'node:events';
import {createRequire} from 'node:module';
// 이름 해석 모듈에서 가져온 조회 함수, 질의·응답 패킷 함수, 로컬 인터페이스 함수이다.
const {resolveLanIpv4Name,question,answer,query,localInterfaces}=createRequire(import.meta.url)('../main/lan-name-resolver.js');
// 로컬 인터페이스와 그 사설 서브넷이다.
const inventory={fake:[{family:'IPv4',internal:false,address:'192.168.1.5',netmask:'255.255.255.0'}]},iface=localInterfaces(inventory)[0];
// 정당한 단일 질문에 압축된 A 레코드를 붙인 실제 wire 응답이다.
function reply(name,id,ip=[192,168,1,8],flags=0x8000){const packet=question(name,id);packet.writeUInt16BE(flags,2);packet.writeUInt16BE(1,6);const rr=Buffer.alloc(16);rr.writeUInt16BE(0xc00c,0);rr.writeUInt16BE(1,2);rr.writeUInt16BE(1,4);rr.writeUInt32BE(30,6);rr.writeUInt16BE(4,10);Buffer.from(ip).copy(rr,12);return Buffer.concat([packet,rr]);}
// 이름·출처·ID·레코드와 압축 경계를 실제 wire 바이트로 확인한다.
test('로컬 DNS 응답은 같은 질문·ID·링크의 정상 A만 선택한다',()=>{
 const packet=reply('ally',123),remote={address:'192.168.1.8',port:5355};assert.deepEqual([...answer(packet,remote,5355,123,'ally',iface)],[192,168,1,8]);
 /* 이름·범위·절단된 응답을 각각 거부한다. */for(const bad of [reply('other',123),reply('ally',124),reply('ally',123,[8,8,8,8]),reply('ally',123,[192,168,2,8]),reply('ally',123,[192,168,1,8],0x8200),packet.subarray(0,packet.length-1)])assert.equal(answer(bad,remote,5355,123,'ally',iface),null);
 assert.deepEqual([...answer(reply('ally.local',123,[192,168,1,8],0x8400),{address:'192.168.1.8',port:5353},5353,123,'ally.local',iface)],[192,168,1,8]);
 assert.equal(answer(packet,{address:'192.168.2.9',port:5355},5355,123,'ally',iface),null);assert.equal(answer(packet,{address:'192.168.1.8',port:53},5355,123,'ally',iface),null);
 const cycle=Buffer.from(packet);cycle[12]=0xc0;cycle[13]=12;assert.equal(answer(cycle,remote,5355,123,'ally',iface),null);
});
// 실제 Socket의 메서드 호출·보낸 패킷을 관측하고 지정 링크에서 응답한다.
class FakeSocket extends EventEmitter{
 // 각 모의 소켓의 호출 기록을 빌린다.
 constructor(log){super();this.log=log;}
 // 실제 bind의 완료를 다음 마이크로 작업에 전달한다.
 bind(port,ip,callback){this.log.push(['bind',port,ip]);queueMicrotask(callback);}
 // 요청한 멀티캐스트 TTL을 기록한다.
 setMulticastTTL(value){this.log.push(['ttl',value]);}
 // 요청한 송신 인터페이스를 기록한다.
 setMulticastInterface(value){this.log.push(['interface',value]);}
 // 보낸 질문과 같은 정상 응답을 실제 wire로 전달한다.
 send(packet,port,target,callback){this.log.push(['send',port,target]);const id=packet.readUInt16BE(0),name=port===5355?'ally':'ally.local';queueMicrotask(()=>{callback(null);this.emit('message',reply(name,id),{address:'192.168.1.8',port});});}
 // 소켓 반납을 기록한다.
 close(callback){this.log.push(['close']);queueMicrotask(callback);}
}
test('두 검색은 TTL 1과 고정 링크 멀티캐스트만 사용하고 소켓을 반납한다',async()=>{
 /* 두 링크 프로토콜의 송수신과 반납을 각각 검사한다. */for(const [name,protocol,port,target] of [['ally','llmnr',5355,'224.0.0.252'],['ally.local','mdns',5353,'224.0.0.251']]){const log=[],result=await query(iface,name,protocol,{makeSocket:()=>new FakeSocket(log),random:()=>123,timeout:200});assert.deepEqual([...result],[192,168,1,8]);assert.deepEqual(log,[['bind',0,'192.168.1.5'],['ttl',1],['interface','192.168.1.5'],['send',port,target],['close']]);}
});
test('숫자·자기 이름은 OS DNS 없이 처리하고 외부 도메인은 검색하지 않는다',async()=>{
 const calls=[],devices={interfaces:()=>inventory,hostname:()=> 'MyPC',query:async(...args)=>{calls.push(args);return null;}};
 assert.deepEqual(await resolveLanIpv4Name('8.8.8.8',devices),{address:null,error:10013});assert.deepEqual([...((await resolveLanIpv4Name('localhost',devices)).address)],[127,0,0,1]);assert.deepEqual([...((await resolveLanIpv4Name('MYPC.local',devices)).address)],[192,168,1,5]);
 /* 외부 도메인과 유효하지 않은 주소는 로컬 멀티캐스트에도 넘기지 않는다. */for(const name of ['example.com','dns.google','8.8.8.999','ally.local.evil'])assert.deepEqual(await resolveLanIpv4Name(name,devices),{address:null,error:11001});assert.equal(calls.length,0);
 assert.deepEqual(await resolveLanIpv4Name('ally',devices),{address:null,error:11001});assert.deepEqual(calls.map(c=>[c[1],c[2]]),[['ally','llmnr'],['ally.local','mdns']]);
});
// 한글 PC 이름은 UTF-8 레이블 바이트와 같은 링크 응답을 보존한다.
test('한글 호스트 이름은 정규화된 UTF-8 질문과 응답을 사용한다',()=>{const packet=reply('동료.local',222);assert.deepEqual([...answer(packet,{address:'192.168.1.8',port:5353},5353,222,'동료.local',iface)],[192,168,1,8]);});
// 실제 답이 없거나 소켓이 실패하면 정상 주소를 합성하지 않고 반드시 반납한다.
test('링크 조회의 시간 초과와 소켓 실패는 실패로 반환하고 소켓을 닫는다',async()=>{
 /* 제한 시간과 소켓 실패를 각각 검사한다. */for(const fail of [false,true]){const log=[];class SilentSocket extends FakeSocket{/* 응답하지 않거나 송신 오류를 반환한다. */send(_packet,port,target,callback){this.log.push(['send',port,target]);if(fail)queueMicrotask(()=>callback(new Error('전송 실패')));}}
  assert.equal(await query(iface,'ally','llmnr',{makeSocket:()=>new SilentSocket(log),random:()=>321,timeout:10}),null);assert.deepEqual(log.at(-1),['close']);}
});
// 실행 중 조회를 취소하면 실제 소켓 닫기 완료를 기다린다.
test('조회 취소는 소켓 닫기 완료 뒤에만 결과를 반환한다',async()=>{
 const log=[],controller=new AbortController();let closeDone,settled=false;
 // 소켓 닫기 완료를 시험이 늦출 수 있게 FakeSocket을 확장한 대역 소켓이다.
 class DelayedSocket extends FakeSocket{
  // 수신 없이 bind와 송신만 진행한다.
  send(_packet,port,target,callback){this.log.push(['send',port,target]);queueMicrotask(()=>callback(null));}
  // 실제 닫힘 완료를 시험이 명시한 시점에만 통지한다.
  close(callback){this.log.push(['close']);closeDone=callback;}
 }
 const pending=query(iface,'ally','llmnr',{makeSocket:()=>new DelayedSocket(log),random:()=>321,timeout:500,signal:controller.signal});pending.then(()=>{settled=true;});await new Promise(resolve=>setImmediate(resolve));controller.abort();assert.deepEqual(log.at(-1),['close']);await Promise.resolve();assert.equal(settled,false);closeDone();assert.equal(await pending,null);assert.equal(settled,true);
});
// loopback의 실제 UDP 소켓도 취소 뒤 OS 닫힘을 완료한다.
test('실제 loopback UDP 조회를 취소하면 닫힘 사건 뒤 반환한다',async()=>{
 const dgram=await import('node:dgram'),controller=new AbortController(),local={text:'127.0.0.1',ip:Uint8Array.of(127,0,0,1),mask:Uint8Array.of(255,0,0,0)};let closed=false,notify;
 const sent=new Promise(resolve=>{notify=resolve;}),pending=query(local,'closed-test','llmnr',{signal:controller.signal,timeout:500,makeSocket:()=>{const socket=dgram.createSocket('udp4');socket.on('close',()=>{closed=true;});socket.setMulticastInterface=()=>{};socket.send=(_packet,_port,_target,callback)=>{notify();callback(null);};return socket;}});await sent;assert.equal(closed,false);controller.abort();assert.equal(await pending,null);assert.equal(closed,true);
});
// 소켓 공장 재진입 중 취소도 놓치지 않고 bind 전에 닫는다.
test('소켓 생성 중 취소도 bind 전에 반납한다',async()=>{
 const controller=new AbortController(),log=[];const result=await query(iface,'ally','llmnr',{signal:controller.signal,makeSocket:()=>{const socket=new FakeSocket(log);controller.abort();return socket;}});assert.equal(result,null);assert.deepEqual(log,[['close']]);
});
// 실제 bind 직후 취소해도 소켓 닫힘을 기다리고 새로운 송신을 시작하지 않는다.
test('실제 UDP bind 직후 취소도 닫힘을 기다린다',async()=>{
 const dgram=await import('node:dgram'),controller=new AbortController(),local={text:'127.0.0.1',ip:Uint8Array.of(127,0,0,1),mask:Uint8Array.of(255,0,0,0)};let closed=false;
 const pending=query(local,'closed-test','llmnr',{signal:controller.signal,timeout:500,makeSocket:()=>{const socket=dgram.createSocket('udp4');socket.on('close',()=>{closed=true;});return socket;}});controller.abort();assert.equal(await pending,null);assert.equal(closed,true);
});
// 미리 취소한 요청은 실제 소켓을 생성하지 않는다.
test('이미 취소된 이름 조회는 소켓을 열지 않는다',async()=>{
 const controller=new AbortController();controller.abort();let opened=false;assert.equal(await query(iface,'ally','llmnr',{signal:controller.signal,makeSocket:()=>{opened=true;return new FakeSocket([]);}}),null);assert.equal(opened,false);
});
// 취소 뒤 도착한 유효 응답도 이미 선택된 실패 결과를 바꾸지 않는다.
test('반납 중 늦은 응답은 취소를 되돌리지 않는다',async()=>{
 const controller=new AbortController(),log=[];let socket,closeDone;
 // 송신 결과만 알리고 응답은 시험이 나중에 넣도록 FakeSocket을 확장한 대역 소켓이다.
 class LateSocket extends FakeSocket{
  // 송신 결과만 알리고 응답은 시험에서 나중에 전달한다.
  send(_packet,_port,_target,callback){queueMicrotask(()=>callback(null));}
  // 닫힘 완료를 시험이 직접 해제한다.
  close(callback){closeDone=callback;}
 }
 const pending=query(iface,'ally','llmnr',{signal:controller.signal,random:()=>123,makeSocket:()=>{socket=new LateSocket(log);return socket;}});await new Promise(resolve=>setImmediate(resolve));controller.abort();socket.emit('message',reply('ally',123),{address:'192.168.1.8',port:5355});closeDone();assert.equal(await pending,null);
});
