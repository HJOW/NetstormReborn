// 같은 실제 표의 초기화/등록 순서·NULL/빈 함수·수신 부모 실패와 원문104표를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootTransceiverCallGuard} from '../src/root/transceiver-internals.js';
import {initializeRootPackets} from '../src/root/packet-registration.js';

// 실제 수신 부모의 Install 계약만 선택한다. 이 시험을17개 실제 Root receiver 구현으로 세지 않는다.
function scene(t) {
    const order=[],receivers=new Map(),transport=new RootTransceiverTransport(createRootConnectionState(),createRootNetworkState(),{now:()=>0,captureNow:()=>0,record:()=>{},assertion:()=>{throw new Error('unexpected assert');},log:()=>{}},{createSocket:()=>{throw new Error('초기화에서 socket 생성 금지');}}),dispatch=transport.packetHandlers();
    // 각 실제 등록 슬롯의 수신 함수 정체성과 모듈 호출 순서를 관측한다.
    const module=(name,type,method='install')=>({[method](){order.push(name);assert.equal(transport.callbacksActive(),true);const receive=()=>{};receivers.set(type,receive);dispatch.register(type,receive);if(name==='control'){dispatch.version(0x89,7,1);dispatch.register(0x89,receive);}}});
    const modules=[module('control',0x83),module('directory',0x16),module('login',0x0b),module('routing',0x17),module('challenges',0x1b,'installPacketObservers')],termination=transport.installTerminationReceiver.bind(transport);transport.installTerminationReceiver=()=>{order.push('termination');termination();};t.after(()=>transport.dispose());return{transport,dispatch,modules,receivers,order};
}

test('현재 CPP104표의102등록·9NULL·93함수·버전/순서와 길이/entry 정체성이 같다',async(t)=>{
    const{transport,dispatch,modules,receivers,order}=scene(t),source=fs.readFileSync(new URL('../../cpppj/src/root/PacketRegistration.cpp',import.meta.url),'utf8'),entries=[...source.matchAll(/\{0x([0-9a-f]+),(true|false)\}/gu)].map((match)=>({type:parseInt(match[1],16),observer:match[2]==='true'}));assert.equal(entries.length,104);
    dispatch.requireLength(0x83,9);dispatch.register(0x7f,()=>{});dispatch.observePacket(0x80,()=>{});dispatch.version(0x80,9,255);const identities=Array.from({length:138},(_,type)=>dispatch.registrations.entry(type)),lengths=identities.map((entry)=>entry.length),versions=[],version=dispatch.version.bind(dispatch);dispatch.version=(...args)=>{versions.push(args);version(...args);};
    await initializeRootPackets(transport,...modules);assert.deepEqual(order,['control','directory','login','routing','challenges','termination']);const actual=entries.filter((entry)=>entry.type!==0x7f&&entry.type!==0x80);assert.equal(actual.length,102);assert.deepEqual(versions.slice(1),actual.map((entry)=>[entry.type,1,0]));let nullCount=0,functionCount=0;
    // 기대 표는 별도 CPP 원천에서 읽고 실제 같은 슬롯의 전체 등록 형태를 확인한다.
    for(const entry of actual){const registered=dispatch.registration(entry.type);assert.equal(registered.version,1);assert.equal(registered.mismatch,0);assert.equal(registered.observer,null);if(entry.observer){assert.equal(typeof registered.packetObserver,'function');functionCount++;}else{assert.equal(registered.packetObserver,null);nullCount++;}}
    assert.equal(nullCount,9);assert.equal(functionCount,93);assert.equal(dispatch.registration(0x83).receive,receivers.get(0x83));assert.equal(dispatch.registration(0x83).version,0);assert.equal(dispatch.registration(0x83).packetObserver,null);assert.equal(dispatch.registration(0x89).version,7);assert.equal(dispatch.registration(0x89).mismatch,1);
    // 초기화는 실제 entry 주소와 길이를 바꾸지 않으며 폐기 검증 수신/observer/버전은0이다.
    for(let type=0;type<138;type++){assert.equal(dispatch.registrations.entry(type),identities[type]);assert.equal(dispatch.registrations.entry(type).length,lengths[type]);}
    // 종류 0x7f와 0x80의 등록은 수신 함수, 관찰기, 버전이 모두 비어 있는지 확인한다.
    for(const type of [0x7f,0x80]){const entry=dispatch.registration(type);assert.equal(entry.receive,null);assert.equal(entry.packetObserver,null);assert.equal(entry.version,0);assert.equal(entry.mismatch,0);}
    assert.equal(typeof dispatch.registration(2).receive,'function');assert.equal(transport.callbacksActive(),false);
});

test('등록된 함수는 현재 lifecycle 진단과 E1641 필드 몸체를 사용하고 NULL/빈 관찰기를 구별한다',async(t)=>{
    const{transport,dispatch,modules}=scene(t);await initializeRootPackets(transport,...modules);const packet=new Uint8Array(12).fill(255),trace=[];transport._hooks.assertion=(expression,file,line)=>{trace.push([expression,file,line]);packet.set([2,0,0,0],8);};dispatch.registration(0x0b).notifyObserver(packet,1);assert.deepEqual(trace,[['extraDataLen != (int)-1','c:\\ns\\o\\_p_packets.cpp',885]]);assert.equal(packet[2],14);assert.equal(packet[3],0);assert.doesNotThrow(()=>dispatch.registration(0x0b).notifyObserver(null,0));assert.doesNotThrow(()=>dispatch.registration(0x10).notifyObserver(null,1));assert.doesNotThrow(()=>dispatch.registration(0x37).notifyObserver(null,1));assert.equal(dispatch.registration(0x10).packetObserver!==null,true);assert.equal(dispatch.registration(0x37).packetObserver,null);
});

test('활동/Session 대여 중 초기화는 앞선 표를 보존하며 정상/실패 모두 자기 guard만 반납한다',async(t)=>{
    const{transport,dispatch,modules,order}=scene(t),old=()=>{};dispatch.register(0x0b,old);const outer=new RootTransceiverCallGuard(transport);try{await assert.rejects(()=>initializeRootPackets(transport,...modules),/콜백 안/u);assert.equal(dispatch.registration(0x0b).receive,old);assert.deepEqual(order,[]);assert.equal(transport.activeCalls,1);}finally{outer.release();}
    const lease=dispatch.registrations.bindSession({});await assert.rejects(()=>initializeRootPackets(transport,...modules),/Session 대여/u);assert.equal(transport.activeCalls,0);assert.equal(dispatch.registration(0x0b).receive,old);lease.detach();await initializeRootPackets(transport,...modules);assert.equal(transport.callbacksActive(),false);
});

test('수신 부모 실패/누락은 앞선 Reset/설치만 남기고 다음 등록을 성공 처리하지 않는다',async(t)=>{
    const{transport,dispatch,modules,order}=scene(t),selected=()=>{};dispatch.register(0x0c,()=>{});modules[0].install=()=>{order.push('control');dispatch.register(0x0b,selected);dispatch.version(0x0b,7,1);};modules[1].install=()=>{order.push('directory');throw new Error('directory IO');};await assert.rejects(()=>initializeRootPackets(transport,...modules),/directory IO/u);assert.deepEqual(order,['control','directory']);assert.equal(dispatch.registration(0x0b).receive,selected);assert.equal(dispatch.registration(0x0b).version,7);assert.equal(dispatch.registration(0x0c).receive,null);assert.equal(transport.callbacksActive(),false);
    await assert.rejects(()=>initializeRootPackets(transport,{},...modules.slice(1)),/수신 부모 미연결:control/u);assert.equal(dispatch.registration(0x0b).receive,null);assert.equal(transport.callbacksActive(),false);
});
