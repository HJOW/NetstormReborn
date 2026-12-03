// 같은 실제 등록표/라우터로 Root 안내의 전체BYTE·NULL 직접 호출·현재 CCh와 비동기 복귀를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RootRouting} from '../src/root/routing.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {rootChallengePacket,putRootField as put,readRootField as read} from '../src/root/challenge-detail.js';

// 실제 등록표/현재 CCh flag 물리와 라우터다. 임의 network 연결은 만들지 않는다.
function scene(t) {
    const state=createRootConnectionState(),events=[],records=new Map([[11,new Uint8Array(8)],[22,new Uint8Array(8)],[33,new Uint8Array(8)]]),transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>{throw new Error('직접 시각 금지');},captureNow:()=>1,record:()=>{throw new Error('직접 기록 금지');},assertion:(...args)=>events.push(['assert',...args]),log:()=>{}},{}),routing=new RootRouting(state,transport,{bytes:(token)=>{const bytes=records.get(token);if(!bytes)throw new RangeError('CCh token');return bytes;}},{},{});state.modeFlags=2;state.challengeStateCount=4;state.challenges[1]=11;state.challenges[2]=22;put(records.get(11),4,1);put(records.get(22),4,1);put(records.get(33),4,1);t.after(()=>transport.dispose());return{state,transport,routing,events,records};
}
// 직접 receiver의 await 수명을 실제 시험에서 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }

test('SendChallenge는 Root/현재 local·개수·descriptor 관문과 폐기 타입을 적용하고 무검증 NULL로 직접 호출한다',async(t)=>{
    const{state,transport,routing,events,records}=scene(t),dispatch=transport.packetHandlers(),packet=rootChallengePacket(0x21,5,5);dispatch.requireLength(0x21,99);dispatch.version(0x21,8,255);dispatch.registerDirect(0x21,(sender,connection,current)=>events.push(['receive',sender,connection,current]));await routing.sendChallenge(2,packet);assert.deepEqual(events,[['receive',512,null,packet]]);await routing.sendChallenge(0,packet);await routing.sendChallenge(4,packet);state.challenges[3]=33;put(records.get(33),4,0);await routing.sendChallenge(3,packet);assert.equal(events.length,1);
    state.modeFlags=0;await routing.sendChallenge(1,packet,7);assert.deepEqual(events.slice(1,3),[['assert','smModeFlags & smROOT','c:\\ns\\r\\r.cpp',321],['assert','fd == INVALID_SOCKET','c:\\ns\\r\\r.cpp',325]]);assert.equal(events.at(-1)[1],256);state.modeFlags=2;const before=events.length;await routing.sendChallenge(1,Uint8Array.of(0,0x7f));await routing.sendChallenge(1,Uint8Array.of(0,0x80));await routing.sendChallenge(1,Uint8Array.of(0,0));assert.equal(events.length,before);state.challengeStateCount=100;await assert.rejects(()=>routing.sendChallenge(51,packet),/표 물리/u);
});

test('일반/확장41h 전체BYTE는 ff 꼬리·선언4·첫NUL과 명시 길이 본문의 차이를 보존한다',async(t)=>{
    const{transport,routing}=scene(t),packets=[];transport.packetHandlers().registerDirect(0x41,(sender,connection,packet)=>{assert.equal(connection,null);packets.push([sender,packet.slice()]);});await routing.broadcastText('abc\0ignored');assert.equal(packets.length,2);assert.deepEqual([...packets[0][1]],[3,0x41,4,0,255,1,0,0,0,0,1,0,4,0,1,0,97,98,99,0,0,0,0,0]);assert.deepEqual(packets[1][1],packets[0][1]);assert.deepEqual(packets.map((entry)=>entry[0]),[256,512]);
    packets.length=0;await routing.broadcastBuffer(Uint8Array.of(65,0,66),true);assert.equal(packets[0][1][5],129);assert.equal(read(packets[0][1],12,2),3);assert.deepEqual([...packets[0][1].subarray(16)],[65,0,66,0,0,0,0]);packets.length=0;await routing.broadcastText('');assert.equal(packets[0][1].length,21);assert.equal(read(packets[0][1],12,2),1);assert.equal(packets[0][1][16],0);
    await assert.rejects(()=>routing.broadcastBuffer(new Uint8Array()),/WORD 본문/u);await assert.rejects(()=>routing.broadcastBuffer(new Uint8Array(65536)),/WORD 본문/u);packets.length=0;await routing.broadcastBuffer(new Uint8Array(65535));assert.equal(packets[0][1].length,65555);assert.equal(read(packets[0][1],12,2),65535);
});

test('41h/10h는 callback 뒤 현재51표와 같은 packet을 다시 사용하고 receiver 완료/실패를 기다린다',async(t)=>{
    const{state,transport,routing,records}=scene(t),entered=deferred(),hold=deferred(),calls=[];transport.packetHandlers().registerDirect(0x41,async(sender,connection,packet)=>{calls.push(sender);if(sender===256){assert.equal(connection,null);entered.resolve();await hold.promise;state.challenges[2]=0;state.challenges[3]=33;packet[4]=7;}else assert.equal(packet[4],7);});const pending=routing.broadcastText('x');await entered.promise;assert.deepEqual(calls,[256]);hold.resolve();await pending;assert.deepEqual(calls,[256,768]);
    calls.length=0;transport.packetHandlers().registerDirect(0x10,(sender,connection,packet)=>{assert.equal(connection,null);assert.deepEqual([...packet],[1,0x10,8,0,0x78,0x56,0x34,0x12]);calls.push(sender);});await routing.setLoginBlocked(0x12345678);assert.deepEqual(calls,[256,768]);put(records.get(33),4,0);transport.packetHandlers().registerDirect(0x41,()=>{throw new Error('broadcast IO');});await assert.rejects(()=>routing.broadcastText('x'),/broadcast IO/u);
});

test('Bind는 같은 hook 객체를 바꾸고 라우터/현재 등록을 재조회하며 완료 Promise를 반환한다',async(t)=>{
    const{routing,state,transport}=scene(t),hooks={other:7},received=[];routing.bind(hooks);assert.equal(hooks.other,7);state.modeFlags=6;transport.packetHandlers().registerDirect(0x21,async()=>{await Promise.resolve();received.push('relay');});await hooks.relayRoot(1,rootChallengePacket(0x21,5,5));transport.packetHandlers().registerDirect(0x41,async(sender,connection,packet)=>{await Promise.resolve();received.push([sender,packet[5]]);});await hooks.broadcastRoot(Uint8Array.of(65),true);assert.deepEqual(received,['relay',[256,129],[512,129]]);
});
