// 원문 TCP의 실제 frame/부분 IO/상한과 Node 루프백의 원본 BYTE를 검사한다. 성공 패킷/게임 상태는 합성하지 않는다.
import test from 'node:test';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {TcpWireBuffer,retiredTcpFrame} from '../src/network/tcp-wire-buffer.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
// 실제 OS 소켓은 renderer 밖 검사 장치에서만 생성한다.
const require=createRequire(import.meta.url),{RootSocketDevice}=require('../main/root-socket-device.js');
// 원래 독립 부분 IO 사례에 비동기 응답 경계만 붙이고 BYTE/실패 값은 같은 입력이 결정한다.
function asyncScene() { const s=scene();s.io.receiveAsync=async output=>s.io.receive(output);s.io.sendAsync=async input=>s.io.send(input);return s; }

test('비동기 wire도 부분 헤더/본문·would-block과 송신 커서를 보존한다',async()=>{
    const s=asyncScene(),input=packet(),guard=()=>{};
    for(const part of [input.subarray(0,1),input.subarray(1,4),input.subarray(4,5)]){s.input.push(part);assert.equal(await s.wire.receiveAsync(guard),null);} // 실제 준비0까지 읽되 미완성 프레임을 전달하지 않는다.
    assert.equal(s.wire.inputBytes(),5);s.input.push(input.subarray(5));assert.deepEqual(await s.wire.receiveAsync(guard),input);assert.equal(s.wire.inputBytes(),0);
    assert.equal(s.wire.send(input,true),true);s.wire.finalize();s.plan.push(3,0);await s.wire.drainAsync(guard);assert.equal(s.wire.queuedBytes(),7);await s.wire.drainAsync(guard);
    assert.equal(s.wire.queuedBytes(),0);assert.deepEqual(Buffer.concat(s.written),Buffer.from([255,4,10,0,...input]));assert.deepEqual(s.failures,[]);
});

test('비동기 wire의 소유자 교체·중복/동기 혼용은 이전 응답을 새 입력/커서에 적용하지 않는다',async()=>{
    const s=asyncScene();let release,live=true;const gate=new Promise(resolve=>{release=resolve;}),guard=()=>{if(!live)throw new Error('바뀐 실제 owner');}; // 실제 await 전후 같은 소유자만 유효하다.
    s.input.push(packet());s.io.receiveAsync=async output=>{await gate;return s.io.receive(output);};const receiving=s.wire.receiveAsync(guard);
    assert.throws(()=>s.wire.receive(),/혼용/u);assert.throws(()=>s.wire.appendInput(Uint8Array.of(1)),/대기 중/u);await assert.rejects(s.wire.receiveAsync(guard),/중복/u);live=false;release();await assert.rejects(receiving,/바뀐 실제 owner/u);assert.equal(s.wire.inputBytes(),0);
    const tx=asyncScene();let finish;const pending=new Promise(resolve=>{finish=resolve;});tx.wire.send(packet(),true);tx.wire.finalize();tx.io.sendAsync=async bytes=>{await pending;return bytes.length;};live=true;const sending=tx.wire.drainAsync(guard);
    assert.throws(()=>tx.wire.drain(),/혼용/u);assert.throws(()=>tx.wire.resetOutput(),/대기 중/u);assert.throws(()=>tx.wire.send(packet()),/대기 중/u);assert.throws(()=>tx.wire.finalize(),/대기 중/u);await assert.rejects(tx.wire.drainAsync(guard),/중복/u);
    live=false;finish();await assert.rejects(sending,/바뀐 실제 owner/u);assert.equal(tx.wire.queuedBytes(),10);assert.deepEqual(tx.failures,[]);
});

test('실제 비동기 장치/동기 소유자 검사 누락과 잘못된 완료 길이는 효과 전에 거부한다',async()=>{
    const s=scene();await s.wire.drainAsync(()=>{});s.wire.appendInput(packet());assert.deepEqual(await s.wire.receiveAsync(()=>{}),packet());await assert.rejects(s.wire.receiveAsync(()=>{}),/비동기 수신 장치/u);s.wire.send(packet(),true);s.wire.finalize();await assert.rejects(s.wire.drainAsync(()=>{}),/비동기 송신 장치/u);assert.deepEqual(s.calls(),{reads:0,writes:0});
    const a=asyncScene();await assert.rejects(a.wire.receiveAsync(async()=>{}),/소유자 검사는 동기/u);assert.deepEqual(a.calls(),{reads:0,writes:0});a.io.receiveAsync=async()=>5;await assert.rejects(a.wire.receiveAsync(()=>{}),/반환 범위/u);assert.equal(a.wire.inputBytes(),0);
    a.wire.send(packet(),true);a.wire.finalize();a.io.sendAsync=async()=>11;await assert.rejects(a.wire.drainAsync(()=>{}),/반환 범위/u);assert.equal(a.wire.queuedBytes(),10);assert.deepEqual(a.failures,[]);
});

test('비동기 송신 실패 콜백의 새 작업은 이전 finally 뒤에도 같은 중복 관문을 유지한다',async()=>{
    let release,next,failed=0;const io={receive:()=>0,send:()=>0,lastError:()=>10054,sendAsync:async()=>-1},wire=new TcpWireBuffer({io,active:()=>true,ready:()=>true,failed:()=>{failed++;io.sendAsync=bytes=>new Promise(resolve=>{release=()=>resolve(bytes.length);});next=wire.drainAsync(()=>{});}}); // 실패 콜백에서 시작한 새 작업의 수명을 독립 검증한다.
    wire.send(packet(),true);wire.finalize();await wire.drainAsync(()=>{});assert.equal(failed,1);assert.throws(()=>wire.drain(),/혼용/u);await assert.rejects(wire.drainAsync(()=>{}),/중복/u);release();await next;assert.equal(wire.queuedBytes(),0);
});

test('같은 소유자의 입장 준비가 await 뒤 해제돼도 이미 읽고 쓴 양수 BYTE는 접두/커서에 남는다',async()=>{
    const s=asyncScene(),failures=[];let ready=true,first=true;const wire=new TcpWireBuffer({io:s.io,active:()=>true,ready:()=>ready,failed:code=>failures.push(code)}),input=packet();s.input.push(input);
    s.io.receiveAsync=async output=>{const count=s.io.receive(output);if(first){first=false;ready=false;}return count;};assert.equal(await wire.receiveAsync(()=>{}),null);assert.equal(wire.inputBytes(),4);ready=true;assert.deepEqual(await wire.receiveAsync(()=>{}),input);
    wire.send(input,true);wire.finalize();s.plan.push(3);s.io.sendAsync=async bytes=>{const count=s.io.send(bytes);ready=false;return count;};await wire.drainAsync(()=>{});assert.equal(wire.queuedBytes(),7);ready=true;await wire.drainAsync(()=>{});assert.equal(wire.queuedBytes(),0);
    assert.deepEqual(Buffer.concat(s.written),Buffer.from([255,4,10,0,...input]));assert.deepEqual(failures,[]);
});
// 기대 wire는 고정 헤더/원문 선언 길이로 독립 작성한다.
function packet(size=6,type=0x41,version=1) { const bytes=new Uint8Array(size);bytes.set([version,type,size&255,size>>>8]);for(let i=4;i<size;i++)bytes[i]=i&255;return bytes; }
// 명시 부분 입출력만 공급하며 실제 실패가 선택되면 같은 현재 생존 관문을 닫는다.
function scene() { let active=true,error=10035;const input=[],written=[],sent=[],failures=[],plan=[];let reads=0,writes=0;const io={receive:(out)=>{reads++;if(!input.length)return 0;const value=input.shift();if(typeof value==='number')return value;const size=Math.min(out.length,value.length);out.set(value.subarray(0,size));if(size<value.length)input.unshift(value.subarray(size));return size;},send:(bytes)=>{writes++;const size=plan.length?plan.shift():bytes.length;if(size>0)written.push(bytes.slice(0,size));return size;},lastError:()=>error},wire=new TcpWireBuffer({io,active:()=>active,ready:()=>true,failed:(code)=>{failures.push(code);active=false;},record:(bytes,size)=>sent.push(bytes.slice(0,size))});return{io,wire,input,written,sent,failures,plan,setError:(value)=>{error=value;},calls:()=>({reads,writes})}; }
// 실제 OS 도착 조건만 유한 시간 안에 기다린다.
async function until(read) { const end=performance.now()+10000;while(performance.now()<end){const value=read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('TCP 실제 바이트 대기 기한 초과'); }

// TCP 부분 헤더와 연속 프레임을 나눠 넣어 필요한 바이트만 소비하는지 확인한다.
test('TCP 부분 헤더/body와 연속 frame은 필요한 바이트만 소비하고 미도착은 상태를 보존한다',()=>{const s=scene(),a=packet(),b=packet(4,6);assert.deepEqual(s.calls(),{reads:0,writes:0});for(const bytes of [a.subarray(0,1),a.subarray(1,3),a.subarray(3,5)]){s.input.push(bytes);assert.equal(s.wire.receive(),null);}assert.equal(s.wire.inputBytes(),5);s.input.push(Uint8Array.from([...a.subarray(5),...b]));assert.deepEqual(s.wire.receive(),a);assert.equal(s.wire.inputBytes(),0);assert.deepEqual(s.wire.receive(),b);assert.equal(s.wire.receive(),null);assert.deepEqual(s.failures,[]);});

test('TCP 잘못된 선언 길이와 partial EOF는 원문 오류/현재 입력 접두를 보존한다',()=>{const s=scene();s.input.push(Uint8Array.of(1,0x41,3,0));assert.equal(s.wire.receive(),null);assert.deepEqual(s.failures,[10040]);assert.equal(s.wire.inputBytes(),4);const eof=scene();eof.input.push(Uint8Array.of(1,0x41));assert.equal(eof.wire.receive(),null);eof.setError(0);eof.input.push(-1);assert.equal(eof.wire.receive(),null);assert.deepEqual(eof.failures,[0]);assert.equal(eof.wire.inputBytes(),2);});

test('TCP 실제 partial send와 would-block 뒤 추가 frame은 미전달 순서/기록 한 번을 보존한다',()=>{const s=scene(),a=packet(7),b=packet(5,6);s.plan.push(3,0,0);assert.equal(s.wire.send(a),true);assert.equal(s.wire.queuedBytes(),4);assert.equal(s.wire.send(b),true);assert.equal(s.wire.queuedBytes(),9);s.wire.drain();assert.deepEqual(Buffer.concat(s.written),Buffer.concat([a,b]));assert.deepEqual(s.sent,[a,b]);assert.equal(s.wire.queuedBytes(),0);assert.deepEqual(s.failures,[]);});

test('TCP buffered 최대 WORD 프레임은 ff/4로 확정하고 다음 payload와 입력 버퍼 변경을 분리한다',()=>{const s=scene(),a=packet(65531),expected=a.slice(),b=packet(4,6);assert.equal(s.wire.send(a,true),true);a.fill(99);assert.equal(s.wire.queuedBytes(),65531);assert.equal(s.wire.send(b,true),true);assert.equal(s.wire.queuedBytes(),4);assert.deepEqual(Buffer.concat(s.written),Buffer.concat([Uint8Array.of(255,4,255,255),expected]));s.wire.finalize();assert.equal(s.wire.queuedBytes(),8);s.wire.drain();assert.deepEqual(Buffer.concat(s.written).subarray(65535),Buffer.from([255,4,8,0,...b]));assert.equal(s.sent.length,2);assert.deepEqual(s.failures,[]);});

test('TCP backlog100000과 너무 큰 buffered packet은 원문 WSAEMSGSIZE를 남기고 대기 바이트를 버리지 않는다',()=>{const s=scene();s.plan.push(0,0);assert.equal(s.wire.send(packet(50000)),true);assert.equal(s.wire.send(packet(50000)),true);assert.equal(s.wire.queuedBytes(),100000);assert.equal(s.wire.send(packet(4)),false);assert.deepEqual(s.failures,[10040]);assert.equal(s.wire.queuedBytes(),100000);const big=scene();assert.equal(big.wire.send(packet(65532),true),false);assert.deepEqual(big.failures,[10040]);assert.equal(big.wire.queuedBytes(),0);});

test('TCP 폐기 검증/직접 집합/중첩과 실제 잘못된 IO 반환은 성공 wire/기록으로 바뀌지 않는다',()=>{const s=scene();assert.equal(s.wire.send(packet(4,0x7f)),false);const batch=Uint8Array.of(255,4,8,0,1,0x80,4,0);assert.equal(s.wire.send(batch),false);assert.deepEqual(s.calls(),{reads:0,writes:0});assert.deepEqual(s.sent,[]);assert.throws(()=>retiredTcpFrame(Uint8Array.of(255,4,8,0,255,4,4,0)),/중첩/u);assert.throws(()=>retiredTcpFrame(Uint8Array.of(255,4,7,0,1,6,4)),/헤더/u);assert.throws(()=>s.wire.send(Uint8Array.of(255,4,4,0),true),/buffered/u);const broken=new TcpWireBuffer({io:{receive:()=>8,send:()=>-2,lastError:()=>0},active:()=>true,ready:()=>true,failed:()=>{throw new Error('범위 검증 전 실패 호출');}});assert.throws(()=>broken.receive(),/반환 범위/u);assert.throws(()=>broken.send(packet(4)),/반환 범위/u);});

test('실제 Node TCP 두 끝에서 분할/연속 frame과 ff 집합 송신의 전체 바이트가 같다',async()=>{const listener=new RootSocketDevice(),client=new RootSocketDevice();let accepted;try{assert.equal(await listener.listen(0),true);const local=listener.localAddress(),port=(local[2]<<8)|local[3];assert.equal(await client.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')),true);await until(()=>{const result=listener.accept();if(result.result===1){accepted=result.device;return true;}return false;});const failures=[],receiver=new TcpWireBuffer({io:accepted,active:()=>accepted.isOpen(),ready:()=>accepted.status()===1,failed:(code)=>failures.push(code)}),a=packet(11),b=packet(4,6);
    // 실제 OS에 앞 세 BYTE만 보내고 읽어 미완성 헤더의 후속 대기를 확인한다.
    assert.equal(client.send(a.subarray(0,3)),3);await until(()=>accepted.availableBytes()===3);assert.equal(receiver.receive(),null);assert.equal(receiver.inputBytes(),3);
    const rest=Uint8Array.from([...a.subarray(3),...b]);assert.equal(client.send(rest),rest.length);await until(()=>accepted.availableBytes()===rest.length);assert.deepEqual(receiver.receive(),a);assert.deepEqual(receiver.receive(),b);
    const sender=new TcpWireBuffer({io:accepted,active:()=>accepted.isOpen(),ready:()=>accepted.status()===1,failed:(code)=>failures.push(code)});assert.equal(sender.send(a,true),true);assert.equal(sender.send(b,true),true);sender.finalize();sender.drain();const expected=Buffer.from([255,4,19,0,...a,...b]);await until(()=>client.availableBytes()===expected.length);const output=new Uint8Array(expected.length);assert.equal(client.receive(output),expected.length);assert.deepEqual(Buffer.from(output),expected);assert.deepEqual(failures,[]);
}finally{client.close();accepted?.close();listener.close();await Promise.all([client.waitClosed(),accepted?.waitClosed(),listener.waitClosed()]);}});

// 접속/모드 합의 대기는 송신 복사와 별개이며 OS 오류/준비 성공을 합성하지 않는다.
test('TCP 미접속·입장 대기는 원문처럼 payload를 보관하고 준비 뒤에만 실제 IO를 실행한다',()=>{let ready=false;const written=[];let calls=0;const wire=new TcpWireBuffer({io:{receive:()=>{calls++;return 0;},send:(bytes)=>{calls++;written.push(bytes.slice());return bytes.length;},lastError:()=>0},active:()=>true,ready:()=>ready,failed:(code)=>{throw new Error('예상 밖 실패 '+code);}}),bytes=packet();assert.equal(wire.send(bytes),true);assert.equal(wire.receive(),null);assert.equal(calls,0);assert.equal(wire.queuedBytes(),bytes.length);ready=true;wire.drain();assert.equal(calls,1);assert.deepEqual(written,[bytes]);assert.equal(wire.queuedBytes(),0);});

// 같은 실제 CPP 보관 함수12관측의 전체 fixture SHA와 공개 API에서 재현 가능한 wire·오류를 대조한다.
test('CPP 실제 Compact/Finalize/RetiredFrame12관측과 partial·최대 집합·상한 오류가 같다',()=>{
    const raw=fs.readFileSync(new URL('./fixtures/tcp-wire-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/tcp-wire-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=raw.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));
    assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.sha256);assert.equal(rows.length,12);
    // 선택한 폐기/중첩/짧은 내부 frame은 실제 CPP와 반환·오류 분류가 각각 같다.
    for(const row of rows.filter((item)=>item[0]==='retired')){let result;try{result=retiredTcpFrame(new Uint8Array(Buffer.from(row[2],'hex')))?'1':'0';}catch(error){result=error instanceof RangeError?'range':'logic';}assert.equal(result,row[3],'CPP 폐기 '+row[1]);}
    const source=rows.filter((item)=>item[0]==='wire'),partial=scene();partial.plan.push(2,0);partial.wire.send(packet(5));partial.wire.send(packet(6),true);partial.wire.finalize();partial.wire.drain();assert.equal(Buffer.concat(partial.written).subarray(2).toString('hex'),source[0][2]);assert.equal(partial.wire.queuedBytes(),0);
    const maximum=scene();maximum.wire.send(packet(65531),true);maximum.wire.finalize();maximum.wire.drain();assert.equal(Buffer.concat(maximum.written).toString('hex'),source[1][2]);
    const oversized=scene();oversized.wire.send(packet(65532),true);assert.equal(oversized.failures[0],Number(source[2][5])); // CPP 직접 malformed 집합 관측과 공개 API의 조기 거부는 같은 오류만 대조한다.
    const backlog=scene();backlog.plan.push(4,0,0);backlog.wire.send(packet(50000));backlog.wire.send(packet(49999));backlog.wire.send(packet(4,6),true);backlog.wire.finalize();assert.equal(backlog.failures[0],Number(source[3][5]));assert.equal(backlog.wire.queuedBytes(),source[3][2].length/2+source[3][3].length/2);assert.equal(Buffer.concat(backlog.written).length,4);assert.equal(source[3][6],'1');
    const consumed=scene();consumed.wire.send(packet(4));consumed.wire.finalize();assert.equal(consumed.wire.queuedBytes(),source[4][2].length/2);assert.deepEqual(consumed.failures,[]);
});
