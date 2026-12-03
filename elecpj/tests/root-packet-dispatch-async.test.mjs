// Root 비동기 입구가 실제 등록 핀/깊이와 원문 단일·집합 순서를 await 끝까지 유지하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RawPacketDispatch,PacketConnection} from '../../webpj/www/core/raw-packet-dispatch.js';
import {deliverRootPacketReceiver,dispatchRootSinglePacket,dispatchRootPacketFrame,invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';

// await 경계를 시험이 명시적으로 열고 닫는다. 임의 sleep으로 성공을 추정하지 않는다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }
// 같은 실제 등록표와 현재 Connection을 사용하고 IO 대신 호출 순서만 관측한다.
function scene() {
    const events=[],connection=new PacketConnection({sender:42}),hooks={now:()=>{events.push('now');return 7;},record:(connection,packet,length)=>events.push(['record',packet[1],length]),terminate:()=>events.push('terminate'),close:()=>events.push('close'),release:()=>events.push('release')},dispatch=new RawPacketDispatch(hooks);
    dispatch.requireLength(0x21,0xffff);dispatch.version(0x21,1,0);return{events,connection,hooks,dispatch};
}
// 선언된 본문과 별개인 실제5BYTE 패킷이다. 길이 계산은 검사 대상 helper가 수행한다.
const packet=()=>Uint8Array.of(1,0x21,5,0,9);
// 같은 현재 입력들을 하나의 실제 집합에 넣는다.
function batch(...packets) { const size=4+packets.reduce((sum,current)=>sum+current.length,0),bytes=new Uint8Array(size);bytes.set([0,4,size&255,size>>>8]);let offset=4;for(const current of packets){bytes.set(current,offset);offset+=current.length;}return bytes; }

test('단일 비동기 receiver가 끝날 때까지 같은 등록 핀/깊이를 보유하고 최종 close/release를 미룬다',async()=>{
    const{events,connection,dispatch}=scene(),hold=deferred(),entered=deferred(),lease=dispatch.registrations.bindSession({});
    dispatch.register(0x21,async()=>{events.push('start');connection.flags|=0x40;entered.resolve();await hold.promise;events.push('end');});const pending=dispatchRootSinglePacket(dispatch,connection,packet());await entered.promise;assert.equal(connection.depth,1);assert.deepEqual(events,['now',['record',0x21,5],'start']);
    lease.detach();assert.throws(()=>dispatch.registrations.bindSession({}),/콜백 복귀 전/u);hold.resolve();assert.equal(await pending,false);assert.equal(connection.depth,0);assert.deepEqual(events,['now',['record',0x21,5],'start','end','close','release']);const next=dispatch.registrations.bindSession({});next.detach();
});

test('기록 뒤 현재 receiver 교체와 실패 후 깊이/등록 반납을 보존한다',async()=>{
    const{events,connection,hooks,dispatch}=scene();dispatch.register(0x21,()=>events.push('old'));hooks.record=async()=>{events.push('record');await Promise.resolve();dispatch.register(0x21,()=>events.push('new'));};assert.equal(await dispatchRootSinglePacket(dispatch,connection,packet()),true);assert.deepEqual(events,['now','record','new']);
    const lease=dispatch.registrations.bindSession({});dispatch.register(0x21,async()=>{await Promise.resolve();throw new Error('receiver IO');});await assert.rejects(()=>deliverRootPacketReceiver(dispatch,0x21,connection,packet()),/receiver IO/u);assert.equal(connection.depth,0);lease.detach();const next=dispatch.registrations.bindSession({});next.detach();
});

test('집합은 각 타입을 기록하고 observer/현재 receiver 순서·버전 검사 전 시각·최종 cleanup을 보존한다',async()=>{
    const{events,connection,dispatch}=scene();dispatch.requireLength(6,4);dispatch.version(6,1,0);dispatch.observePacket(6,()=>events.push('observer6'));dispatch.observePacket(0x21,()=>events.push('observer21'));dispatch.register(6,async()=>{events.push('receiver6');await Promise.resolve();connection.flags|=0x40;});dispatch.register(0x21,()=>events.push('receiver21'));
    assert.equal(await dispatchRootPacketFrame(dispatch,connection,batch(Uint8Array.of(1,6,4,0),packet())),false);assert.deepEqual(events,['now',['record',6,4],'observer6','receiver6','now',['record',0x21,5],'observer21','receiver21','close','release']);
    const single=scene();single.dispatch.register(0x21,()=>single.events.push('receiver'));single.dispatch.version(0x21,1,2);const low=packet();low[0]=0;assert.equal(await dispatchRootSinglePacket(single.dispatch,single.connection,low),true);assert.deepEqual(single.events,[]);assert.equal(await dispatchRootPacketFrame(single.dispatch,single.connection,batch(low)),true);assert.deepEqual(single.events,['now']);assert.equal(single.connection.received,7);
});

test('실제 terminate await·손상 집합·폐기/닫힘 관문·중첩 거부는 정상 통신으로 바뀌지 않는다',async()=>{
    const{events,connection,hooks,dispatch}=scene(),hold=deferred(),entered=deferred();hooks.terminate=async()=>{events.push('term-start');entered.resolve();await hold.promise;events.push('term-end');};const pending=dispatchRootPacketFrame(dispatch,connection,Uint8Array.of(0,4,6,0,0,0));await entered.promise;assert.deepEqual(events,['term-start']);hold.resolve();assert.equal(await pending,false);assert.deepEqual(events,['term-start','term-end']);events.length=0;
    assert.equal(await dispatchRootPacketFrame(dispatch,connection,Uint8Array.of(0,0x7f,0,0)),true);assert.deepEqual(events,[]);connection.flags=0x40;assert.equal(await dispatchRootPacketFrame(dispatch,connection,packet()),false);assert.equal(await dispatchRootPacketFrame(dispatch,connection,Uint8Array.of(0,0x80,0,0)),false);connection.flags=0;
    await assert.rejects(()=>dispatchRootPacketFrame(dispatch,connection,batch(Uint8Array.of(0,4,4,0))),/중첩/u);assert.deepEqual(events,[]);
});

test('직접 async 호출은 NULL 허용/핀만 유지하고 검증/시각/깊이/기록을 앞당기지 않는다',async()=>{
    const{events,connection,dispatch}=scene(),hold=deferred(),entered=deferred();dispatch.registerDirect(0x21,async(sender,current,bytes)=>{assert.equal(sender,-1);assert.equal(current,null);assert.equal(bytes.length,0);events.push('direct-start');entered.resolve();await hold.promise;events.push('direct-end');});const pending=invokeRootPacketDirect(dispatch,0x21,-1,null,new Uint8Array());await entered.promise;assert.equal(connection.depth,0);assert.deepEqual(events,['direct-start']);hold.resolve();await pending;assert.deepEqual(events,['direct-start','direct-end']);dispatch.register(0x21,()=>{});await assert.rejects(()=>invokeRootPacketDirect(dispatch,0x21,0,null,packet()),/NULL 연결/u);await assert.rejects(()=>invokeRootPacketDirect(dispatch,0,0,connection,packet()),/타입 범위/u);
});
