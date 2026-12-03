// 실제 CCh 종료 본문과 같은 전송/등록 수명의 비동기 완료·실패·flush 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS as send} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_PARTICIPANT_OPERATIONS as participants} from '../src/root/challenge-participants.js';
import {readRootField as read,putRootField as put,putRootText,rootChallengePacket} from '../src/root/challenge-detail.js';
import {closeRootPending,closeAllRootPending,receiveRootConnectionEnded} from '../src/root/connection-lifecycle.js';
import {pumpRootNetwork} from '../src/root/network-pump.js';

// 시간 경과/수면 대신 실제 선택된 비동기 장치를 시험이 직접 완료한다.
function deferred() { let resolve,reject;const promise=new Promise((done,fail)=>{resolve=done;reject=fail;});return{promise,resolve,reject}; }
// OS만 대체하고 실제 RootTransport/Node/등록표·CCh/종료 부모는 그대로 사용한다.
class Socket {
    // native 닫힘/송신 관측 상태다.
    closed=false;writes=[];
    // 실제 이전 API의 앞/뒤 Native 처리는 이 장치 계약에서 효과가 없다.
    prepareTransferredStream() {}
    // 같은 native 소켓의 이전 완료 경계다.
    finishTransferredStream() {}
    // IPv4 연결형 SocketDevice의 실제 플래그를 제공한다.
    flags() { return 0x54; }
    // 두 별도 peer 조회에 같은 실제20BYTE 자료를 제공한다.
    queryPeerAddress() { const bytes=new Uint8Array(20);bytes[0]=2;return bytes; }
    // OS 재조회 없는 현재 peer 사본이다.
    peerAddress() { return this.queryPeerAddress(); }
    // socket이 수락한 실제 송신 접두를 기록한다.
    send(bytes) { this.writes.push(bytes.slice());return bytes.length; }
    // native 자원만 반납한다.
    close() { this.closed=true; }
}

// 같은 실제 CCh의 Root17h 전송 장치만 지연시키고 유효 참가자1/연결을 준비한다.
function scene(t) {
    const state=createRootConnectionState(),events=[],hold=deferred(),entered=deferred(),hooks={now:()=>1,captureNow:()=>1,record:()=>{},assertion:(...args)=>events.push(['assert',...args]),log:(...args)=>events.push(['log',...args])},transport=new RootTransceiverTransport(state,createRootNetworkState(),hooks,{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),runtime=new RootChallengeRuntime(state,transport,store,{}, {},{game:0},null,{log:(...args)=>events.push(['log',...args]),relayRoot:async(zone,packet)=>{events.push(['relay',zone,packet[1]]);entered.resolve();await hold.promise;}},{...send,...participants}),challenge=store.create(),socket=new Socket(),token=transport.adoptTransferredStream(socket),node=transport._get(token);state.challenges[1]=challenge;state.challengeStateCount=2;put(store.bytes(challenge),0,1);put(store.bytes(challenge),0x2adc,token);const player=runtime.player(challenge,1);put(player,0,1);put(player,4,42);put(player,0x64,1);putRootText(player,0x26,'Alice');transport.lifecycle().sender(token,257);hooks.endParticipant=(current,participant)=>runtime.endParticipant(current,participant);const lease=transport.packetHandlers().registrations.bindSession({});transport.installTerminationReceiver();runtime.installPacketObservers();t.after(()=>{lease.detach();store.dispose();transport.dispose();});return{state,events,hold,entered,hooks,transport,store,runtime,challenge,socket,token,node,player,lease};
}

test('실제 CCh 종료는 Root17h 완료까지 핀/깊이/owner와 현재 참가자·연결을 보유한다',async(t)=>{
    const s=scene(t),pending=s.transport.terminate(s.token);await s.entered.promise;assert.equal(s.node.connection.depth,1);assert.ok(s.lease.calls>0);assert.equal(s.transport.callbacksActive(),true);assert.equal(s.socket.closed,false);assert.equal(read(s.player,0x64),1);assert.equal(read(s.store.bytes(s.challenge),0x2adc),s.token);assert.throws(()=>s.transport.dispose(),/callback|대여/u);assert.throws(()=>s.store.dispose(),/callback/u);await s.transport.terminate(s.token);assert.equal(s.events.filter((event)=>event[0]==='relay').length,1);
    s.hold.resolve();await pending;assert.equal(s.node.connection.depth,0);assert.equal(s.lease.calls,0);assert.equal(s.transport.callbacksActive(),false);assert.equal(s.socket.closed,true);assert.equal(s.node.destroyed,true);assert.equal(s.node.retired,true);assert.equal(s.node.input.length,0);assert.equal(s.node.write.length,0);assert.ok(s.player.every((byte)=>byte===0));assert.equal(read(s.store.bytes(s.challenge),0x2adc),0);assert.equal(s.transport.tokenFor(s.node.connection),0);
});

test('종료 Root 통지의 실패는 호출자에게 전파되고 참가자 삭제/연결 닫기 성공을 만들지 않는다',async(t)=>{
    const s=scene(t),pending=s.transport.terminate(s.token),failed=assert.rejects(pending,/relay IO/u);await s.entered.promise;s.hold.reject(new Error('relay IO'));await failed;assert.equal(s.node.connection.depth,0);assert.equal(s.lease.calls,0);assert.equal(s.transport.callbacksActive(),false);assert.equal(s.socket.closed,false);assert.equal(s.node.retired,false);assert.equal(read(s.player,0x64),1);assert.equal(read(s.store.bytes(s.challenge),0x2adc),s.token);assert.equal(s.events.some((event)=>event[2]?.startsWith?.('Logout')),false);
});

test('집합 flush의 writeLimit 종료도 같은 참가자 정리를 기다리고 buffered 해제 후속을 앞당기지 않는다',async(t)=>{
    const s=scene(t);s.transport.setBuffered(s.token,true);const packet=rootChallengePacket(0x21,6,6);put(packet,4,1,1);put(packet,5,1,1);await s.transport.send(s.token,packet);s.transport.setWriteLimit(s.token,1);const pending=s.transport.setBuffered(s.token,false);await s.entered.promise;assert.equal(s.node.connection.flags&2,2);assert.equal(s.socket.closed,false);assert.equal(read(s.store.bytes(s.challenge),0x2adc),s.token);assert.equal(s.transport.callbacksActive(),true);s.hold.resolve();await pending;assert.equal(s.node.destroyed,true);assert.equal(s.socket.closed,true);assert.equal(s.transport.callbacksActive(),false);assert.equal(read(s.store.bytes(s.challenge),0x2adc),0);
});

test('대기/일반 종료는 비동기 close 뒤 현재 칸·개수를 쓰고 실패 뒤 후속 칸을 지우지 않는다',async()=>{
    const state=createRootConnectionState(),hold=deferred(),events=[];state.pending[1]=11;state.pending[2]=22;state.pendingCount=3;const hooks={assertion:()=>{},close:(token)=>{events.push(token);if(token===11)return hold.promise;}};const pending=closeAllRootPending(state,hooks);assert.equal(state.pending[1],11);assert.deepEqual(events,[11]);state.pending[2]=33;hold.resolve();await pending;assert.deepEqual(events,[11,33]);assert.equal(state.pending[1],0);assert.equal(state.pending[2],0);assert.equal(state.pendingCount,3);
    state.pending[1]=44;const second=deferred();hooks.close=()=>second.promise;const closing=closeRootPending(state,-1,hooks);assert.equal(state.pendingCount,3);second.resolve();await closing;assert.equal(state.pendingCount,2);state.transceivers[1]=55;hooks.close=async()=>{throw new Error('close IO');};await assert.rejects(receiveRootConnectionEnded(state,1,hooks),/close IO/u);assert.equal(state.transceivers[1],55);
});

test('CCh flush/destroy/shutdown은 같은 현재 슬롯을 순차로 읽고 소유권을 마지막에 반납한다',async()=>{
    const state=createRootConnectionState(),hold=deferred(),events=[],transport={callbacksActive:()=>false,lifecycle:()=>({assertion:()=>{}}),flush:(token)=>{events.push(['flush',token]);if(token===11)return hold.promise;},close:(token)=>{events.push(['close',token]);if(token===11)return hold.promise;}},store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),challenge=store.create(),bytes=store.bytes(challenge);state.challenges[1]=challenge;put(bytes,0x2ad8,11);put(bytes,0x2adc,22);const flushing=store.flush(challenge);assert.deepEqual(events,[['flush',11]]);put(bytes,0x2adc,33);hold.resolve();await flushing;assert.deepEqual(events,[['flush',11],['flush',33]]);
    const closing=deferred();transport.close=(token)=>{events.push(['close',token]);if(token===11)return closing.promise;};const pending=store.shutdown();assert.equal(state.challenges[1],challenge);assert.equal(read(bytes,0x2ad8),11);assert.equal(store.bytes(challenge),bytes);put(bytes,0x2adc,44);closing.resolve();await pending;assert.deepEqual(events.slice(2),[['close',11],['close',44]]);assert.equal(read(bytes,0x2ad8),0);assert.equal(state.challenges[1],0);assert.throws(()=>store.bytes(challenge),/생존 CCh/u);store.dispose();
});

test('일반/대기/CCh timeout은 비동기 종료 뒤 현재 다음 슬롯을 읽고 실패 뒤 select를 실행하지 않는다',async()=>{
    // 서로 다른 세 원문 timeout 분기를 독립 현재 표로 검사한다.
    for(const kind of ['main','pending','challenge']){
        const connections=createRootConnectionState(),network=createRootNetworkState(),hold=deferred(),entered=deferred(),events=[],members=new Uint32Array(40);network.mainTimeout=1;network.pendingTimeout=1;network.challengeTimeout=1;
        if(kind==='main'){connections.transceivers[1]=11;connections.transceivers[2]=22;}else if(kind==='pending'){connections.pending[1]=11;connections.pending[2]=22;}else{connections.challenges[1]=77;members[1]=11;members[2]=22;}
        // timeout 완료 시 원문 다음 조회 대상만 현재33번으로 바꾼다.
        const finish=async()=>{events.push('ending');entered.resolve();await hold.promise;if(kind==='main'){connections.transceivers[1]=0;connections.transceivers[2]=33;}else if(kind==='pending'){connections.pending[1]=0;connections.pending[2]=33;}else{members[1]=0;members[2]=33;}events.push('ended');};
        const hooks={clock:()=>10,lastReceived:(token)=>token===11?0:10,noMainTimeout:()=>false,socketFlags:()=>0,socketStatus:()=>1,describe:()=>'',log:()=>{},assertion:()=>{},terminate:finish,closePending:finish,socket:(token)=>{events.push(['socket',token]);return 1;},challengeConnection:(token,participant)=>members[participant],auxiliaryActive:()=>false,select:async()=>{events.push('select');return 0;},receive:()=>{},flush:()=>{},receiveChallenge:()=>{},sendChallenge:()=>{}},pending=pumpRootNetwork(connections,network,0,hooks);await entered.promise;assert.deepEqual(events,['ending']);hold.resolve();await pending;assert.equal(events[1],'ended');assert.ok(events.some((event)=>Array.isArray(event)&&event[1]===33));assert.equal(events.some((event)=>Array.isArray(event)&&event[1]===22),false);assert.equal(events.at(-1),'select');
    }
    const connections=createRootConnectionState(),network=createRootNetworkState();connections.transceivers[1]=11;network.mainTimeout=1;let selected=false;await assert.rejects(pumpRootNetwork(connections,network,0,{clock:()=>10,lastReceived:()=>0,noMainTimeout:()=>false,socketFlags:()=>0,describe:()=>'',log:()=>{},terminate:async()=>{throw new Error('timeout cleanup IO');},select:()=>{selected=true;}}),/timeout cleanup IO/u);assert.equal(selected,false);
});
