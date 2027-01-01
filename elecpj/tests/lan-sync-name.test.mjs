// 동기 Player 이름 장치가 외부 DNS 없이 worker 결과와 실제 반납을 보존한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {EventEmitter} from 'node:events';
import {createRequire} from 'node:module';
import os from 'node:os';
import {RootAddressCodec} from '../src/root/address-codec.js';

// 제품 main의 동기 장치와 같은 로컬 인터페이스 선택이다.
const require=createRequire(import.meta.url),{LanSyncNameResolver}=require('../main/lan-sync-name.js'),{localInterfaces}=require('../main/lan-name-resolver.js'),{makeLocalNameHandler}=require('../main/local-name-ipc.js');
// 독립 검사에서 공유 슬롯과 종료 시점을 제어하는 worker 대역이다.
class FakeWorker extends EventEmitter{
 // 생성 때 결과를 게시할 수 있으며 종료는 실제 다음 이벤트로 알린다.
 constructor(buffer,status,bytes=[]){super();this.terminated=false;const state=new Int32Array(buffer);/* 지정된 네 주소 바이트만 기록한다. */for(let i=0;i<bytes.length;i++)Atomics.store(state,i+1,bytes[i]);if(status)Atomics.store(state,0,status);if(status)setImmediate(()=>this.emit('exit',0));}
 // 기한 만료가 요청한 실제 종료 완료를 반환한다.
 terminate(){this.terminated=true;return new Promise(resolve=>setImmediate(()=>{this.emit('exit',1);resolve(1);}));}
}

// 자기 이름과 외부 도메인은 네트워크 worker를 실행하지 않는다.
test('localhost와 허용하지 않은 외부 도메인은 worker를 만들지 않는다',async()=>{
 let created=0;const resolver=new LanSyncNameResolver({createWorker:()=>{created++;throw new Error('예상 밖 worker');}});
 assert.deepEqual([...resolver.resolve('localhost')],[127,0,0,1]);assert.equal(resolver.resolve('example.com'),null);assert.equal(created,0);await resolver.dispose();
});
// 같은 링크의 성공·미발견과 잘못된 응답 형식을 별도로 확인한다.
test('동기 worker는 실제 네 바이트 결과만 반환하고 실패를 구별한다',async()=>{
 let mode=1;const resolver=new LanSyncNameResolver({createWorker:(_name,buffer)=>new FakeWorker(buffer,mode,mode===1?[192,168,1,9]:[])});
 assert.deepEqual([...resolver.resolve('ally')],[192,168,1,9]);mode=2;assert.equal(resolver.resolve('missing'),null);mode=3;assert.throws(()=>resolver.resolve('broken'),/조회 실패/);await resolver.dispose();
});
// 실제 Player 주소 파서와 검증된 IPC도 같은 동기 링크 결과를 사용한다.
test('Player 주소 파서는 신뢰한 IPC의 다른 LAN 이름을 사용한다',async()=>{
 const resolver=new LanSyncNameResolver({createWorker:(_name,buffer)=>new FakeWorker(buffer,1,[192,168,1,9])}),handler=makeLocalNameHandler({resolve:name=>resolver.resolve(name),isTrustedSender:event=>event.trusted}),calls=[];
 const codec=new RootAddressCodec({resolveLocalName:name=>{const event={trusted:true};calls.push(name);handler(event,name);assert.equal(event.returnValue.ok,true);return event.returnValue.value;}});
 const address=codec.parse('tcp,ally:6800,c');assert.deepEqual([...address.subarray(0,8)],[2,0,26,144,192,168,1,9]);assert.deepEqual(calls,['ally']);await resolver.drain();await resolver.dispose();
});
// worker가 공인 주소나 BYTE 밖 값을 게시해도 렌더러에 넘기지 않는다.
test('동기 worker의 공인 주소와 잘못된 폭은 거부한다',async()=>{
 let bytes=[8,8,8,8];const resolver=new LanSyncNameResolver({createWorker:(_name,buffer)=>new FakeWorker(buffer,1,bytes)});
 assert.throws(()=>resolver.resolve('ally'),/주소 범위/);bytes=[192,168,1,256];assert.throws(()=>resolver.resolve('ally'),/주소 범위/);await resolver.dispose();
});
// 완료하지 못한 worker는 시간 초과 뒤 종료 요청하고 실제 종료를 기다린다.
test('동기 worker의 제한 시간과 반납은 실제 종료를 기다린다',async()=>{
 let worker;const resolver=new LanSyncNameResolver({timeout:10,createWorker:(_name,buffer)=>(worker=new FakeWorker(buffer,0))});
 assert.equal(resolver.resolve('pending'),null);assert.equal(worker.terminated,true);await resolver.dispose();assert.throws(()=>resolver.resolve('ally'),/반납한/);
});
// 실제 고정 worker는 로컬 인터페이스에서 자기 .local 이름을 조회하고 종료한다.
test('실제 worker가 현재 PC의 local 이름을 해석한다',async()=>{
 const expected=localInterfaces(os.networkInterfaces()),resolver=new LanSyncNameResolver();
 // 맥의 호스트 이름은 이미 .local로 끝나므로 접미사를 한 번만 붙인다. (2027-01-02 E3096, EL-MAC-02)
 const result=resolver.resolve(os.hostname().replace(/\.local$/iu,'')+'.local');if(expected.length)assert.deepEqual([...result],[...expected[0].ip]);else assert.equal(result,null);await resolver.dispose();
});
