// 실제 C++ 관측에 같은 장부/분배 경계를 실행하고 전체 보고를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {PacketExecutionLedger,PacketExecutionMark} from '../src/network/packet-execution-ledger.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';
import {PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
// CPP 보고와 같은 작은 계수만 숫자로 비교한다. 제품 장부 자체는 UINT64 BigInt를 유지한다.
function report(ledger) { const state=ledger.read(),types=(values)=>Array.from(values,(count,type)=>({type,count:Number(count)})).filter((entry)=>entry.count>0&&entry.type>0);return{version:1,capacity:128,typeCount:138,...state,dropped:Number(state.dropped),invalid:Number(state.invalid),guestCreateEntered:Number(state.guestCreateEntered),guestRegisterEntered:Number(state.guestRegisterEntered),guestStartEntered:Number(state.guestStartEntered),unboundDispatched:Number(state.unboundDispatched),unboundByType:types(state.unboundByType),nodes:state.nodes.map((node)=>({...node,nativeConnect:Number(node.nativeConnect),connectPacketStored:Number(node.connectPacketStored),queued:Number(node.queued),dispatched:Number(node.dispatched),queuedByType:types(node.queuedByType),dispatchedByType:types(node.dispatchedByType)}))}; }
// 실제 효과를 호출하는 다섯 장치는 검사 입력이며 장부는 이들을 조회하지 않는다.
function hooks(execution) { return{now:()=>1,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{},execution}; }

test('CPP9관측: 최초 세대/선택 타입·주소/최초 거부/잘못된 입력/용량과 실제 즉시·직접 진입이 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/packet-execution-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/packet-execution-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=new Map(bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((row)=>{const offset=row.indexOf('\t');return[row.slice(0,offset),JSON.parse(row.slice(offset+1))];}));assert.equal(rows.size,9);assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    const ledger=new PacketExecutionLedger(),check=(label,current=ledger)=>assert.deepEqual(report(current),rows.get(label),label);check('empty');
    const first=ledger.open(7,'game',true,true);ledger.open(7,'meta',false,false);check('open');ledger.record(first,'nativeConnect');ledger.record(first,'connectPacketStored');ledger.record(first,'queued',0x27,0x0049cb50);ledger.record(first,'dispatched',0x63,0x0049d000);ledger.record(first,'dispatched',0,0x1234);ledger.record(first,'closed');check('record');
    ledger.reject(first,'c'.repeat(70),'i'.repeat(70));ledger.reject(first,'second','second');ledger.ready(first);check('admission');ledger.open(0);ledger.open(8,'invalid');ledger.record(0,'closed');ledger.record(99,'closed');ledger.record(first,'unknown');ledger.unboundDispatch(0x27,0x0049cb50);ledger.unboundDispatch(138,0x5555);ledger.guestCreate();ledger.guestRegister();ledger.guestStart();check('invalid');
    const entries=new PacketExecutionLedger(),dispatch=new SocketPacketDispatch(hooks(entries)),connection=new PacketConnection({sender:2,execution:new PacketExecutionMark(entries,entries.open(7,'lobby',true,false))}),packet=Uint8Array.of(1,0x27,4,0);let calls=0;dispatch.registerCanonicalDirect(0x27,0x0049cb50,()=>{calls++;});dispatch.deliverReceiver(0x27,connection,packet);dispatch.invokeDirect(0x27,2,connection,packet);dispatch.invokeDirect(0x27,2,null,packet);assert.equal(calls,3);check('immediate',entries);
    dispatch.register(0x27,()=>{throw new Error('receiver fault');});assert.throws(()=>dispatch.deliverReceiver(0x27,connection,packet),/receiver fault/u);assert.equal(connection.depth,0);dispatch.register(0x27,null);dispatch.invokeDirect(0x27,2,null,packet);check('exception',entries);
    const capacity=new PacketExecutionLedger();for(let index=0;index<128;index++)capacity.open(index+1);check('capacity',capacity);capacity.open(200);capacity.record(0,'nativeConnect');check('overflow',capacity); // 포화가 이전 기록을 덮지 않는지 비교한다.
});

test('관측 사본 변경과 hooks 교체는 최초 Node 장부/세대를 덮지 않고 Canonical 직접 호출은 중복 기록하지 않는다',()=>{
    const first=new PacketExecutionLedger(),next=new PacketExecutionLedger(),generation=first.open(9),mark=new PacketExecutionMark(first,generation),connection=new PacketConnection({execution:mark}),dispatch=new SocketPacketDispatch(hooks(next));dispatch.registerCanonicalDirect(0x27,0x49cb50,()=>{throw new Error('본문 예외');});assert.throws(()=>dispatch.invokeDirect(0x27,2,connection,Uint8Array.of(1,0x27,4,0)),/본문/u);assert.equal(first.read().nodes[0].dispatched,1n);assert.equal(next.read().unboundDispatched,0n);const copy=first.read();copy.nodes[0].dispatched=999n;copy.nodes[0].dispatchedByType[0x27]=999n;assert.equal(first.read().nodes[0].dispatched,1n);assert.equal(first.read().nodes[0].dispatchedByType[0x27],1n);mark.reject('reason','mod');mark.ready();mark.record('closed');assert.equal(first.read().nodes[0].rejected,true);assert.equal(first.read().nodes[0].admissionReady,true);assert.equal(first.read().nodes[0].closed,true);
});

test('기록 중 재등록된 현재 수신기의 타입과 고정 주소를 실제 호출 직전에 한 번 선택한다',()=>{
    const ledger=new PacketExecutionLedger(),connection=new PacketConnection({execution:new PacketExecutionMark(ledger,ledger.open(1))}),effects=hooks(ledger),dispatch=new SocketPacketDispatch(effects),seen=[];dispatch.registerCanonicalDirect(0x27,0x1111,()=>{throw new Error('이전 F');});effects.record=()=>dispatch.registerCanonicalDirect(0x27,0x2222,(sender,node,bytes)=>{seen.push([sender,node===connection,bytes[1],node.depth]);bytes[1]=0x63;});dispatch.version(0x27,1,0);assert.equal(dispatch.dispatchFrame(connection,Uint8Array.of(1,0x27,4,0)),true);assert.deepEqual(seen,[[0,true,0x27,1]]);const state=ledger.read().nodes[0];assert.equal(state.dispatched,1n);assert.equal(state.dispatchedByType[0x27],1n);assert.equal(state.dispatchedByType[0x63],0n);assert.equal(state.lastDispatchedEntry,0x2222);
});
