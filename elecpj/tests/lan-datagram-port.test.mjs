// 실제 MessagePort/OS UDP의 완료를 renderer 폴링 장치로 받아 데이터그램·주소·오류 물리를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
// main의 같은 OS 세션을 사용하고 완료/수신 결과를 주입하지 않는다.
const{LanSocketSession}=createRequire(import.meta.url)('../main/lan-socket-session.js');
// 실제 Node 포트의 이벤트 인자만 Electron 형식으로 맞춘다.
function mainPort(port) { const bindings=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;bindings.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{port.off(name,bindings.get(listener));bindings.delete(listener);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 같은 문서의 모든 장치를 반납한 뒤 실제 OS close까지 기다린다.
function scene(t) { const{port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2);t.after(async()=>{channel.dispose();await session.dispose();});return{session,channel}; }
// 현재 실제 bind 포트로 가는 숫자 loopback 주소만 만든다.
function address(socket) { const bytes=socket.localAddress();bytes.set([127,0,0,1],4);return bytes; }
// 실제 OS/MessagePort 완료만 기한까지 관측한다.
async function until(read) { const end=performance.now()+10000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('UDP renderer 실제 완료 기한 초과'); } // 매 순회에서 비동기 OS 전달 기회를 준다.

test('renderer UDP는 실제 완료 뒤에만 한 데이터그램을 읽고 송신자 주소/후속 경계를 보존한다',async(t)=>{
    const a=scene(t),b=scene(t),one=await a.channel.openDatagram(0),two=await b.channel.openDatagram(0),output=new Uint8Array(20).fill(99),source=new Uint8Array(20).fill(77);
    assert.equal(one.status(),0);assert.equal(one.isOpen(),true);assert.equal(one.handle,undefined);assert.equal(one.socket,undefined);assert.equal(two.receiveDatagram(output,source),0);assert.deepEqual([...output],Array(20).fill(99));assert.deepEqual([...source],Array(20).fill(77));
    const bytes=Uint8Array.of(255,65,7,0,0,128,255),target=address(two),sent=one.sendTo(bytes,target);bytes.fill(0);target.fill(0);assert.equal(await sent,7);
    assert.equal(await one.sendTo(Uint8Array.of(5,6),address(two)),2);assert.equal(await until(()=>two.receiveDatagram(output,source)),7);assert.deepEqual([...output],[255,65,7,0,0,128,255,...Array(13).fill(99)]);assert.deepEqual([...source.subarray(4,8)],[127,0,0,1]);assert.deepEqual(source.subarray(2,4),one.localAddress().subarray(2,4));
    assert.equal(await until(()=>two.receiveDatagram(output,source)),2);assert.deepEqual([...output.subarray(0,7)],[5,6,7,0,0,128,255]);assert.equal(await two.sendTo(Uint8Array.of(9),source),1);assert.equal(await until(()=>one.receiveDatagram(output,source)),1);assert.equal(output[0],9);
});

test('renderer UDP 빈 패킷의0은 실제 source를 갱신하고 미도착0은 버퍼와 주소를 보존한다',async(t)=>{
    const s=scene(t),a=await s.channel.openDatagram(0),b=await s.channel.openDatagram(0),output=new Uint8Array(8).fill(9),source=new Uint8Array(20).fill(77);
    assert.equal(await a.sendTo(new Uint8Array(),address(b)),0);await until(()=>{assert.equal(b.receiveDatagram(output,source),0);return source[0]===2;});assert.deepEqual([...output],Array(8).fill(9));const saved=source.slice();assert.equal(b.receiveDatagram(output,source),0);assert.deepEqual(source,saved);
});

test('renderer UDP 짧은 실제 수신의10040은 덮인 접두를 보존하고 후속 패킷을 합치지 않는다',async(t)=>{
    const s=scene(t),a=await s.channel.openDatagram(0),b=await s.channel.openDatagram(0),output=new Uint8Array(2).fill(99),source=new Uint8Array(20).fill(77);
    assert.equal(await a.sendTo(Uint8Array.of(1,2,3),address(b)),3);assert.equal(await a.sendTo(Uint8Array.of(8),address(b)),1);assert.equal(await until(()=>b.receiveDatagram(output,source)),-1);assert.equal(b.lastError(),10040);assert.deepEqual([...output],[1,2]);assert.equal(source[0],2);assert.deepEqual([...source.subarray(4,8)],[127,0,0,1]);
    assert.equal(await until(()=>b.receiveDatagram(output,source)),1);assert.deepEqual([...output],[8,2]);assert.equal(b.lastError(),10040);assert.equal(source[0],2);assert.equal(await a.send(Uint8Array.of(1)),-1);assert.equal(a.lastError(),10057);
});

test('renderer UDP 물리4096BYTE는 한 번에 보존하며 다음 작은 데이터그램과 합치지 않는다',async(t)=>{
    const s=scene(t),a=await s.channel.openDatagram(0),b=await s.channel.openDatagram(0),source=new Uint8Array(20),output=new Uint8Array(4096),input=Uint8Array.from({length:4096},(_,index)=>index&255);
    assert.equal(await a.sendTo(input,address(b)),4096);assert.equal(await a.sendTo(Uint8Array.of(7),address(b)),1);assert.equal(await until(()=>b.receiveDatagram(output,source)),4096);assert.deepEqual(output,input);
    assert.equal(await until(()=>b.receiveDatagram(output,source)),1);assert.equal(output[0],7);assert.deepEqual(output.subarray(1),input.subarray(1));
});

test('renderer UDP 범위/외부 주소 거부와 개별 close는 다른 문서의 실제 소켓을 유지한다',async(t)=>{
    const a=scene(t),b=scene(t),one=await a.channel.openDatagram(0),two=await b.channel.openDatagram(0),outside=address(two);outside.set([8,8,8,8],4);
    await assert.rejects(()=>one.sendTo(new Uint8Array(65536),address(two)),/물리/u);await assert.rejects(()=>one.sendTo(Uint8Array.of(1),outside),/LAN/u);assert.throws(()=>two.receiveDatagram(new Uint8Array(4097),new Uint8Array(20)),/범위/u);
    const first=one.close();assert.equal(one.close(),first);await first;assert.equal(one.isOpen(),false);assert.equal(await one.send(Uint8Array.of(1)),-1);assert.equal(one.lastError(),10038);assert.equal(two.isOpen(),true);assert.equal(await two.sendTo(Uint8Array.of(7),address(two)),1);assert.equal(await until(()=>two.receiveDatagram(new Uint8Array(4),new Uint8Array(20))),1);
});

test('host 문서 반납은 renderer의 미완료 read를 성공 처리하지 않고 같은 장치를 무효화한다',async(t)=>{
    const s=scene(t),socket=await s.channel.openDatagram(0),source=new Uint8Array(20),output=new Uint8Array(4).fill(9);assert.equal(socket.receiveDatagram(output,source),0);await s.session.dispose();await until(()=>!socket.isOpen());assert.throws(()=>socket.receiveDatagram(output,source),/종료/u);assert.throws(()=>socket.lastError(),/종료/u);assert.deepEqual([...output],Array(4).fill(9));
});
