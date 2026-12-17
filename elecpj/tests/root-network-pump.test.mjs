// R 통신 순회의 현재 슬롯/시간 감김/64칸/부분 실패와 실제 UDP 장치 연결을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { createRootConnectionState, createRootNetworkState } from '../src/root/connection-state.js';
import { RootNetworkSocketSet, pumpRootNetwork } from '../src/root/network-pump.js';
import { RootAddressCodec } from '../src/root/address-codec.js';

// 명시 장치 계약의 관측 배열과 실제 최초 전역을 만든다. 각 시험이 선택한 callback만 덮는다.
function scene() {
    const connections=createRootConnectionState(),state=createRootNetworkState(),trace=[];
    const hooks={clock:()=>{trace.push(['clock']);return 100;},lastReceived:()=>100,noMainTimeout:()=>0,socketFlags:()=>0,socket:(token)=>token,socketStatus:()=>1,
        describe:(token)=>'addr'+token,log:(...args)=>trace.push(['log',...args]),assertion:(...args)=>trace.push(['assert',...args]),
        terminate:(token)=>trace.push(['end',token]),closePending:(id)=>trace.push(['pending-close',id]),challengeConnection:()=>0,
        select:(highest,sets,wait)=>{trace.push(['select',highest,sets,wait]);return -1;},receive:(...args)=>trace.push(['recv',...args]),flush:(token)=>trace.push(['flush',token]),
        receiveChallenge:(token)=>trace.push(['chal-recv',token]),sendChallenge:(token)=>trace.push(['chal-send',token]),auxiliaryActive:()=>false,
        auxiliaryPoll:()=>trace.push(['aux-poll']),exit:(code)=>{throw new Error('exit:'+code);}};
    return{connections,state,trace,hooks};
}

test('Root 통신 집합은 같은64칸 접두에 중복을 추가하고 가득 찬 경우 추가만 생략한다',()=>{
    const set=new RootNetworkSocketSet();assert.equal(set.count,0);assert.ok(set.sockets.every((value)=>value===0));
    // 중복도 같은 원문 배열의 물리 상한까지 넣는다.
    for(let index=0;index<70;index++)set.add(3);
    assert.equal(set.count,64);assert.deepEqual(set.sockets,Array(64).fill(3));
});

test('select 오류 뒤에도 대기1부터·Challenge·일반·보조 순회와 callback 뒤 현재 슬롯을 사용한다',async()=>{
    const{connections:c,state,trace,hooks}=scene();c.pending[0]=10;c.pending[1]=11;c.challenges[1]=20;c.transceivers[0]=30;c.transceivers[1]=31;
    hooks.socketFlags=(token)=>token===30?0x80:0;hooks.socketStatus=()=>0;hooks.challengeConnection=(token,index)=>token===20&&index===0?40:0;
    let auxiliaryCalls=0,activeCalls=0;
    hooks.auxiliaryActive=()=>++activeCalls<=2;hooks.auxiliarySets=(sets)=>{auxiliaryCalls++;sets.read.add(50);return 50;};
    hooks.receive=(token,flag)=>{trace.push(['recv',token,flag]);if(token===30)c.transceivers[0]=0;if(token===31)c.transceivers[1]=32;};
    hooks.receiveChallenge=(token)=>{trace.push(['chal-recv',token]);c.challenges[1]=21;};
    const result=await pumpRootNetwork(c,state,7,hooks),selected=trace.find((entry)=>entry[0]==='select');assert.equal(auxiliaryCalls,2);assert.equal(selected[1],51);assert.equal(selected[3],7);
    const sets=selected[2];assert.deepEqual(sets.read.sockets.slice(0,sets.read.count),[30,31,10,11,40,50,50]);assert.deepEqual(sets.write.sockets.slice(0,sets.write.count),[31]);assert.deepEqual(sets.error.sockets.slice(0,sets.error.count),[30,31,10,11]);
    assert.deepEqual(trace.slice(trace.indexOf(selected)+1),[['recv',11,1],['chal-recv',20],['chal-send',21],['recv',30,1],['recv',31,1],['flush',32],['aux-poll']]);
    assert.deepEqual(result,{selected:-1,sockets:5,challengeParticipants:1});assert.equal(state.previousChallengeParticipants,1);assert.equal(trace.filter((entry)=>entry[0]==='clock').length,1);
});

test('timeout은 한 시각의 signed DWORD 차이·현재 옵션·listener/no-timeout 예외와 음수 대기ID를 보존한다',async()=>{
    const{connections:c,state,trace,hooks}=scene();state.mainTimeout=5;state.pendingTimeout=5;state.challengeTimeout=5;
    c.transceivers.set([1,2,3,4,5]);c.pending[0]=6;c.pending[1]=7;c.challenges[0]=8;
    hooks.clock=()=>{trace.push(['clock']);return 0x100000003;};
    hooks.lastReceived=(token)=>{if(token===5){state.mainTimeout=20;return 0xfffffff5;}return token===1?0xfffffffd:token===4?0x80000003:0xfffffff0;};
    hooks.noMainTimeout=(token)=>token===2?1:0;hooks.socketFlags=(token)=>token===3?0x80:0;
    hooks.challengeConnection=(token,index)=>index===0?9:0;
    const result=await pumpRootNetwork(c,state,0,hooks),selected=trace.find((entry)=>entry[0]==='select');
    assert.deepEqual(trace.filter((entry)=>entry[0]==='end'),[['end',1],['end',9]]);assert.deepEqual(trace.filter((entry)=>entry[0]==='pending-close'),[['pending-close',0],['pending-close',-1]]);
    assert.deepEqual(trace.filter((entry)=>entry[0]==='log'),[['log',9,'Main transceiver timeout addr1\n'],['log',9,'Pending transceiver timeout addr6\n'],['log',9,'Pending transceiver timeout addr7\n'],['log',9,'Chal transciever timeout addr9\n']]);
    assert.deepEqual(selected[2].read.sockets.slice(0,selected[2].read.count),[2,3,4,5]);assert.equal(result.sockets,4);assert.equal(result.challengeParticipants,1);
    assert.equal(state.previousChallengeParticipants,1);assert.equal(trace.filter((entry)=>entry[0]==='clock').length,1);
});

test('64개 이후에도 분기별 원문 진단과 전체 소켓 수를 보존하며 집합만64칸으로 한정한다',async()=>{
    const{connections:c,state,trace,hooks}=scene();
    // 일반64개를 채운 뒤 대기/Challenge의 추가는 생략해도 개수와 진단은 계속한다.
    for(let index=0;index<64;index++)c.transceivers[index]=index+1;
    c.pending[0]=65;c.challenges[0]=66;hooks.challengeConnection=(token,index)=>index===0?67:0;
    const result=await pumpRootNetwork(c,state,0,hooks),sets=trace.find((entry)=>entry[0]==='select')[2];assert.equal(result.sockets,66);assert.equal(sets.read.count,64);assert.equal(sets.error.count,64);assert.equal(sets.write.count,0);
    assert.deepEqual(trace.filter((entry)=>entry[0]==='assert').map((entry)=>entry.slice(1)),[1545,1563,1600].map((line)=>['count < FD_SETSIZE','c:\\ns\\r\\r.cpp',line]));
});

test('최고 핸들 비교와 +1은 signed64/안전정수/감김을 유지하고 보조의 조건부 두번째 호출도 보존한다',async()=>{
    const{connections:c,state,trace,hooks}=scene();c.transceivers[1]=1;c.pending[1]=2;hooks.socket=(token)=>token===1?0xffffffffffffffffn:0x20000000000000n;
    let calls=0;hooks.auxiliaryActive=()=>true;hooks.auxiliarySets=()=>{calls++;return 4;};await pumpRootNetwork(c,state,0,hooks);assert.equal(calls,1);assert.equal(trace.find((entry)=>entry[0]==='select')[1],0x20000000000001n);
    const changed=scene();changed.connections.transceivers[1]=1;let queried=0;changed.hooks.socket=()=>++queried===4?Number.MAX_SAFE_INTEGER:10;await pumpRootNetwork(changed.connections,changed.state,0,changed.hooks);assert.equal(changed.trace.find((entry)=>entry[0]==='select')[1],BigInt(Number.MAX_SAFE_INTEGER)+1n);
    const invalid=scene();invalid.connections.pending[0]=1;invalid.hooks.socket=()=>Number.MAX_SAFE_INTEGER+1;await assert.rejects(()=>pumpRootNetwork(invalid.connections,invalid.state,0,invalid.hooks),/unsigned64/u);
});

test('LAN 유휴 stamp는 첫 빈 순회에서만 기록하고 timeout 전 참가자는 참가자 수에서 빼지 않는다',async()=>{
    const{connections:c,state,hooks}=scene();c.localLaunch=1;state.emptyExitTimeout=10;await pumpRootNetwork(c,state,0,hooks);assert.equal(state.emptySince,100);assert.equal(state.previousChallengeParticipants,0);
    hooks.clock=()=>110;await pumpRootNetwork(c,state,0,hooks);assert.equal(state.emptySince,100);hooks.clock=()=>111;await assert.rejects(()=>pumpRootNetwork(c,state,0,hooks),/exit:1/u);
    hooks.exit=()=>{};await assert.rejects(()=>pumpRootNetwork(c,state,0,hooks),/exit가 복귀/u);
    c.challenges[0]=3;hooks.challengeConnection=(token,index)=>index===0?4:0;state.challengeTimeout=1;hooks.lastReceived=()=>0;await pumpRootNetwork(c,state,0,hooks);assert.equal(state.previousChallengeParticipants,1);assert.equal(state.emptySince,100);
});

test('선택 장치 실패는 앞선 효과만 남기며 미선택 장치는 요구하지 않는다',async()=>{
    const{connections:c,state,hooks,trace}=scene();hooks.clock=undefined;await assert.rejects(()=>pumpRootNetwork(c,state,0,hooks),/미연결/u);assert.equal(trace.length,0);
    hooks.clock=()=>0;c.transceivers[1]=1;hooks.receive=()=>{trace.push(['recv-failed']);throw new Error('read IO');};await assert.rejects(()=>pumpRootNetwork(c,state,0,hooks),/read IO/u);assert.equal(trace.at(-1)[0],'recv-failed');assert.equal(trace.some((entry)=>entry[0]==='flush'),false);
    const empty=scene();empty.hooks.lastReceived=undefined;empty.hooks.socket=undefined;empty.hooks.auxiliarySets=undefined;assert.deepEqual(await pumpRootNetwork(empty.connections,empty.state,0,empty.hooks),{selected:-1,sockets:0,challengeParticipants:0});
});

test('NetworkPump가 같은 실제 UDP 소켓의 Select·수신·flush를 await해 BYTE를 전달한다',async(t)=>{
    const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js'),server=new RootSocketDevice(),client=new RootSocketDevice();
    t.after(async()=>{server.close();client.close();await Promise.all([server.waitClosed(),client.waitClosed()]);});assert.equal(await server.openDatagram(0),true);assert.equal(await client.openDatagram(0),true);
    const address=server.localAddress(),port=(address[2]<<8)|address[3],destination=new RootAddressCodec().parse('udp,127.0.0.1:'+port),payload=new TextEncoder().encode('현재 통신');assert.equal(await client.sendTo(payload,destination),payload.length);
    const{connections:c,state,hooks,trace}=scene();c.transceivers[1]=1;hooks.socket=()=>server.handle();hooks.socketFlags=()=>server.flags();hooks.socketStatus=()=>server.status();hooks.select=RootSocketDevice.select;
    const output=new Uint8Array(32),source=new Uint8Array(20);let received=0;hooks.receive=()=>{received=server.receiveDatagram(output,source);trace.push(['recv',received]);};
    const deadline=performance.now()+10000;let result;
    // UDP의 원문 status0/write 집합 때문에 처음에는 수신 전 쓰기 준비만 나올 수 있다. 다음 실제 event loop 기회를 준다.
    while(!received&&performance.now()<deadline){result=await pumpRootNetwork(c,state,1,hooks);if(!received)await new Promise((resolve)=>setTimeout(resolve,5));}
    assert.equal(received,payload.length);assert.deepEqual(output.subarray(0,received),payload);assert.equal(source[0],2);assert.equal(result.sockets,1);assert.deepEqual(trace.at(-1),['flush',1]);
});

test('쓰기 준비가 안 된 수신 연결 진단은 같은 슬롯에서 10초에 한 번만 남기고 대기 집합은 매번 채운다', async () => {
    const { connections, state, trace, hooks } = scene();
    // 같은 log 함수를 쓰는 소유자의 반복 순회를 흉내 낸다(순회마다 hooks 객체는 새로 만든다).
    const log = (...args) => trace.push(['log', ...args]);
    connections.transceivers[1] = 11;
    const make = () => ({ ...hooks, log, socketStatus: () => 0 });
    const before = trace.length;
    await pumpRootNetwork(connections, state, 0, make());
    await pumpRootNetwork(connections, state, 0, make());
    const logs = trace.slice(before).filter(row => row[0] === 'log' && /unconnected incoming transceiver on 1/u.test(String(row[2])));
    assert.equal(logs.length, 1);
    const selects = trace.slice(before).filter(row => row[0] === 'select');
    assert.equal(selects.length, 2);
    assert.ok(selects.every(row => row[2].write.count === 1));
});
