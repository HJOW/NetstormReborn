// CPP의 실제8행과 Native 설치/대여·현재 Runtime 선택·관찰기 부분 효과를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
import { SocketPacketDispatch } from '../src/network/socket-packet-dispatch.js';
import { NATIVE_CONSTRUCTION_RECEIVERS, installNativeConstructionPacketReceivers, bindNativeConstructionPacketReceiver } from '../src/network/native-construction-packet-receivers.js';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';

// OS/소켓 작업 없이 실제 등록 표를 사용한다. 고정 F의 외부 Runtime 효과만 각 검사에서 선택한다.
function table() { const unused = () => assert.fail('선택하지 않은 실제 장치'); return new SocketPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused }); }
// 공개 CPP 표를 직접 읽어 현재 원문의 진입값·길이·observer 종류를 기대값으로 사용한다.
function cppRows() {
    const text = fs.readFileSync(new URL('../../cpppj/src/client/NativeConstructionPacketReceivers.cpp', import.meta.url), 'utf8');
    return [...text.matchAll(/\{(0x[\da-f]+),(0x[\da-f]+)U,(0x[\da-f]+|\d+),ObserverKind::(\w+)\}/gu)].map(row => [Number(row[1]), Number(row[2]), Number(row[3]), row[4].toLowerCase()]);
}

test('CPP 건설8행과 실제 장기 표의 metadata/F 대여는 같고 다른 슬롯을 보존한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true }); t.after(() => s.finish()); const dispatch = table(), client = s.network.client();
    assert.deepEqual(NATIVE_CONSTRUCTION_RECEIVERS, cppRows()); assert.equal(cppRows().length, 8);
    dispatch.registerCanonicalDirect(0x70, 123, () => {}); const unrelated = dispatch.snapshotReceiver(0x70); installNativeConstructionPacketReceivers(client, dispatch);
    for (const [type, entry, length, observer] of cppRows()) { // 원문8개의 실제 슬롯/F를 각각 검증하고 같은 F 대여를 확인한다.
        const row = dispatch.registration(type), fixed = dispatch.snapshotReceiver(type); assert.deepEqual([fixed.nativeEntry,row.version,row.mismatch,row.length,Boolean(row.observer),Boolean(row.packetObserver)], [entry,1,0,length,observer==='empty',observer==='construction']); bindNativeConstructionPacketReceiver(dispatch,type); assert.equal(dispatch.snapshotReceiver(type),fixed);
    }
    assert.equal(dispatch.snapshotReceiver(0x70), unrelated); assert.equal(s.app._campaignWorld, null);
});

test('실제 NoWorld Client의8F는 packet/연결 읽기 전에 같은 현재 Session 오류로 복귀한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true }); t.after(() => s.finish()); const dispatch = table(), client = s.network.client(); installNativeConstructionPacketReceivers(client,dispatch);
    let message; try { client.gameplayGlobals().requireSession(); } catch(error) { message=error.message; } assert.ok(message);
    for(const [type] of cppRows()) assert.throws(()=>dispatch.snapshotReceiver(type).invoke(7,null,new Uint8Array()),{message}); // NULL/빈 입력보다 현재 Runtime 관문이 먼저다.
});

test('저장 F는 이전 Session/현재 표/packet 종류를 재선택하지 않고 현재 Runtime을 복귀까지 보유한다', () => {
    const dispatch=table(), calls=[], failure=new Error('실제 건설 본문 실패'); let current, fail=false; // 외부 현재 Runtime/실패만 검사 입력이며 선택/해제는 제품 F가 수행한다.
    const session=name=>({receiveFixedConstructionPacket:(...args)=>{calls.push([name,...args]);if(fail)throw failure;}}), first=session('first'), second=session('second'); current=first;
    const game={requireSession:()=>current,pinCurrentRuntime:value=>{assert.equal(value,current);calls.push(['pin',value]);return createRuntimePin(value,()=>calls.push(['release',value]));}}, client={gameplayGlobals:()=>game,surfaceStorage:()=>({usesNativeTransmissionDevices:()=>true})};
    installNativeConstructionPacketReceivers(client,dispatch); const fixed=dispatch.snapshotReceiver(0x3f), input=Uint8Array.of(1,0x58,4,0);
    dispatch.registerCanonicalDirect(0x3f,99,()=>assert.fail('현재 표 재분배'));current=second; fixed.invoke(123,null,input);
    assert.deepEqual(calls[1],['second',0x004441b0,123,input]);assert.equal(calls[2][0],'release'); assert.equal(calls[2][1],second);
    fail=true;assert.throws(()=>fixed.invoke(124,null,input),value=>value===failure);assert.equal(calls.at(-1)[0],'release');assert.equal(calls.at(-1)[1],second);
});

test('건설 observer는 실제 송신만 최종화하고 진단 실패의 앞선 BYTE/오류를 보존한다', () => {
    const dispatch=table(), trace=[], failure=new Error('실제 건설 진단 실패'); let fail=false;
    const client={gameplayGlobals:()=>({}),surfaceStorage:()=>({usesNativeTransmissionDevices:()=>true,assertDisplay:(...args)=>{trace.push(args);if(fail)throw failure;}})};installNativeConstructionPacketReceivers(client,dispatch);
    const observer=dispatch.registration(0x3f).packetObserver, bytes=new Uint8Array(64);bytes.fill(0xa5);bytes[26]=2;const before=bytes.slice();observer(bytes,false);assert.deepEqual(bytes,before);observer(bytes,true);const expected=before.slice();expected[2]=31;expected[3]=0;assert.deepEqual(bytes,expected);
    bytes[26]=255;fail=true;const partial=bytes.slice();assert.throws(()=>observer(bytes,true),value=>value===failure);assert.deepEqual(bytes,partial);assert.deepEqual(trace[0],['sidCount != (unsigned char)-1','\\Ns\\O\\_p_packets.cpp',0x7c9]);
});

test('Native 장치 거절은 표를 쓰지 않으며 대여는 잘못된 F/metadata/observer·미지 종류를 거부한다', () => {
    const dispatch=table(), bad={gameplayGlobals:()=>({}),surfaceStorage:()=>({usesNativeTransmissionDevices:()=>false})};assert.throws(()=>installNativeConstructionPacketReceivers(bad,dispatch),/실제 Client 소유자/);assert.equal(dispatch.snapshotReceiver(0x3f),null);
    const client={gameplayGlobals:()=>({}),surfaceStorage:()=>({usesNativeTransmissionDevices:()=>true})};
    for(const mutate of [row=>{row.version=2;},row=>{row.mismatch=1;},row=>{row.length=25;},row=>{row.packetObserver=null;}]){installNativeConstructionPacketReceivers(client,dispatch);mutate(dispatch.registration(0x3f));assert.throws(()=>bindNativeConstructionPacketReceiver(dispatch,0x3f),/불일치/);} // 각 metadata 관문을 독립 검사한다.
    installNativeConstructionPacketReceivers(client,dispatch);dispatch.registerCanonicalDirect(0x3f,0x00444af0,()=>{});assert.throws(()=>bindNativeConstructionPacketReceiver(dispatch,0x3f),/불일치/);assert.throws(()=>bindNativeConstructionPacketReceiver(dispatch,0x10),/알 수 없는/);
});
