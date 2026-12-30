// 실제 R CCh view/등록표의 존 추천·친구 순서와 음수 응답 guard·실제 TCP 응답/EOF를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootDirectory,RootChallengeDirectoryView} from '../src/root/root-directory.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {rootChallengePacket,readRootField as read,putRootField as put} from '../src/root/challenge-detail.js';

// 실제 main OS socket을 마지막 루프백 시험에서만 사용한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 실제 CCh의188BYTE 참가자에 활성/구독자/레벨만 지정한다.
function player(bytes,index,subscriber,level,active=1) { const at=0xd78+index*188;put(bytes,at+4,subscriber);put(bytes,at+0x5e,level,1);put(bytes,at+0x64,active); }
// 같은 장기 표/실제 등록표와 명시 CCh 입력이다. Server owner/전체 CCh 생성 증거로 세지 않는다.
function scene(t) {
    const state=createRootConnectionState(),globals={groupByLevel:0,maxPlayers:0,rootServersChecksum:0x12345678},events=[],records=new Map([[11,new Uint8Array(0x2b80)],[22,new Uint8Array(0x2b80)],[33,new Uint8Array(0x2b80)]]),transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},assertion:(...args)=>events.push(['assert',...args]),exit:(code)=>events.push(['exit',code]),log:()=>{}},{}),directory=new RootDirectory(state,transport,globals,(token)=>{const bytes=records.get(token);if(!bytes)throw new RangeError('현재 CCh');return bytes;});state.challengeStateCount=4;state.challenges[1]=11;state.challenges[2]=22;state.challenges[3]=33;state.transceivers[1]=77;transport.send=async(token,packet)=>{transport.packetHandlers().registration(packet[1]).notifyObserver(packet,1);events.push(['send',token,packet.slice()]);};directory.install();t.after(()=>transport.dispose());return{state,globals,events,records,transport,directory};
}
// 실제16h 요청의 signed 친구 수·원문 레벨/체크섬 필드를 작성한다.
function request(friends=[],level=1) { const bytes=rootChallengePacket(0x16,14+friends.length*4,14+friends.length*4);put(bytes,5,friends.length,1);put(bytes,6,0);put(bytes,10,level);friends.forEach((subscriber,index)=>put(bytes,14+index*4,subscriber));return bytes; }
// 실제 소켓 준비/수신 상태만 유한 시간 동안 조회한다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 Root 목록 TCP 준비 기한 초과'); }

test('실제 CCh view는0번 제외 활성 수/평균·비활성 포함 친구·40칸 token을 구별한다',()=>{
    assert.throws(()=>new RootChallengeDirectoryView(new Uint8Array(0x2b7f)),/2b80BYTE/u);const bytes=new Uint8Array(0x2b80),view=new RootChallengeDirectoryView(bytes);player(bytes,0,17,99);player(bytes,1,42,10);player(bytes,2,43,21);player(bytes,3,44,200,0);put(bytes,0x2ad8+39*4,0xffffffff);assert.equal(view.count(),2);assert.deepEqual(view.statistics(),[2,15]);assert.equal(view.containsSubscriber(17),true);assert.equal(view.containsSubscriber(44),true);assert.equal(view.containsSubscriber(99),false);assert.equal(view.transceiver(39),0xffffffff);assert.throws(()=>view.transceiver(40),/40칸/u);
});

test('0Fh 응답은 현재 추천/3BYTE 존·중복 친구의 존 우선 순서·ff 미작성 BYTE를 보존한다',async(t)=>{
    const{directory,events,records,globals,transport}=scene(t);player(records.get(11),1,42,10);player(records.get(11),2,43,21);player(records.get(22),1,42,40);await directory.receive(1,request([42,42]));const packet=events.at(-1)[2];assert.equal(events.at(-1)[1],77);assert.deepEqual([...packet.subarray(0,20)],[1,15,49,0,10,0,71,0,0,1,3,4,0,0,0,0,0x78,0x56,0x34,0x12]);assert.deepEqual([...packet.subarray(20,29)],[1,2,15,2,1,40,3,0,0]);assert.deepEqual([...packet.subarray(29,49)],[1,42,0,0,0,1,42,0,0,0,2,42,0,0,0,2,42,0,0,0]);assert.ok(packet.subarray(49).every((byte)=>byte===255));assert.equal(transport.packetHandlers().registration(0x16).length,0xffff);
    globals.groupByLevel=1;await directory.receive(1,request([],43));assert.equal(events.at(-1)[2][9],2);globals.maxPlayers=1;await directory.receive(1,request([],43));assert.equal(events.at(-1)[2][9],3);await directory.receive(1,request([],0xffffffff));assert.ok(events.at(-1)[2][9]>=1);
});

test('친구는 최대16·signed BYTE 수를 적용하고 종료/물리/빈 존 진단 앞선 효과를 유지한다',async(t)=>{
    const{directory,state,events,records}=scene(t);player(records.get(11),0,42,0,0);await directory.receive(1,request(Array(20).fill(42)));assert.equal(events.at(-1)[2][11],16);assert.equal(read(events.at(-1)[2],2,2),109);const signed=request();signed[5]=255;await directory.receive(1,signed);assert.equal(events.at(-1)[2][11],0);await assert.rejects(()=>directory.receive(1,new Uint8Array(13)),/14BYTE/u);state.exitRequested=1;await assert.rejects(()=>directory.receive(1,null),/_exit/u);assert.deepEqual(events.at(-1),['exit',0]);state.exitRequested=0;state.challenges.fill(0);await assert.rejects(()=>directory.receive(1,request()),/NULL/u);assert.deepEqual(events.slice(-2).map((entry)=>entry[3]),[969,970]);
});

test('음수 Reply는 송신 await/실패 뒤 같은 connection의 현재 sender로 pending을 닫고 복합 번호를 현재 CCh에서 읽는다',async(t)=>{
    const{directory,transport,state,events,records}=scene(t),connection={sender:0xffffffff};state.pending[1]=11;state.pending[2]=22;state.pendingCount=3;transport.connection=()=>connection;transport.lifecycle=()=>({close:(token)=>events.push(['close',token])});transport.send=async(token)=>{assert.equal(token,11);await Promise.resolve();connection.sender=0xfffffffe;throw new Error('send IO');};await assert.rejects(()=>directory.reply(-1,request()),/send IO/u);assert.equal(state.pending[1],11);assert.equal(state.pending[2],0);assert.equal(state.pendingCount,2);assert.deepEqual(events.at(-1),['close',22]);put(records.get(22),0x2ad8+3*4,123);transport.send=async(token)=>events.push(['composite',token]);await directory.reply(0x203,request());assert.deepEqual(events.at(-1),['composite',123]);await assert.rejects(()=>directory.reply(0x228,request()),/40칸/u);const before=events.length;await directory.reply(0,request());assert.equal(events.length,before);
});

test('실제 pending TCP의16h 요청은 같은 등록/0Fh observer로23BYTE 응답 후 pending/OS를 닫는다',async(t)=>{
    // 실제 pending TCP 연결의 16h 요청에 23바이트 응답을 보낸 뒤 연결을 닫는지 확인한다.
    const devices=[],make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},state=createRootConnectionState(),transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},assertion:()=>{throw new Error('unexpected assert');},log:()=>{}},{createSocket:make}),bytes=new Uint8Array(0x2b80),directory=new RootDirectory(state,transport,{groupByLevel:0,maxPlayers:0,rootServersChecksum:1234},()=>bytes);state.challengeStateCount=2;state.challenges[1]=11;player(bytes,1,42,10);directory.install();t.after(async()=>{transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});const id=await transport.listen(0),listener=state.transceivers[id],local=transport._get(listener).socket.localAddress(),peer=make();assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c')),true);await until(async()=>{await transport.receiveOne(listener);return state.pending[1];});const pending=state.pending[1],node=transport._get(pending);devices.push(node.socket);assert.equal(peer.send(request()),14);await until(async()=>{await transport.receiveOne(pending);return state.pending[1]===0;});assert.equal(state.pendingCount,1);assert.equal(node.destroyed,true);const output=new Uint8Array(23);let used=0;await until(()=>{const count=peer.receive(output.subarray(used));if(count<0)throw new Error('응답 전 EOF');used+=count;return used===23;});assert.deepEqual([...output],[1,15,23,0,10,0,71,0,0,1,1,0,0,0,0,0,210,4,0,0,1,1,10]);await until(()=>peer.receive(new Uint8Array(1))===-1);assert.equal(transport.callbacksActive(),false);
});
