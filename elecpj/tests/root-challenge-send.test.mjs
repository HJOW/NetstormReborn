// 실제 CCh/raw 등록표의 공유 packet 전체 필드·미작성 입력·현재 subscriber와 실제 TCP 메시지 wire를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS as operations} from '../src/root/challenge-send.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {readRootField as read,putRootField as put,putRootText} from '../src/root/challenge-detail.js';
import {RootAddressCodec} from '../src/root/address-codec.js';

// 마지막 시험만 main 실제 OS socket을 사용한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 현재 실제 store/등록표·명시 allocator 입력을 공유한다. 전송은 앞 시험에서 실제 Send 경계 계약만 관측한다.
function scene(t,devices={}) {
    const state=createRootConnectionState(),transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},assertion:()=>{},log:()=>{}},devices),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),events=[],hooks={allocate:(length)=>Uint8Array.from({length},(_,at)=>(at*37+11)&255),guildName:()=>null,relayRoot:async(zone,packet)=>events.push(['root',zone,packet.slice()])},runtime=new RootChallengeRuntime(state,transport,store,{}, {},{game:0},null,hooks,operations),challenge=store.create();state.challenges[1]=challenge;put(store.bytes(challenge),0,1);t.after(()=>{store.dispose();transport.dispose();});return{state,transport,store,runtime,challenge,events,hooks};
}
// 실제 OS 준비/누적 수신만 유한하게 조회한다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 CCh packet TCP 준비 기한 초과'); }
// TCP의 실제 BYTE를 필요한 길이까지 모으며 패킷 경계가 있는 것처럼 가정하지 않는다.
async function receive(socket,length) { const bytes=new Uint8Array(length);let used=0;await until(()=>{const count=socket.receive(bytes.subarray(used));if(count<0)throw new Error('CCh TCP receive 오류');used+=count;return used===length;});return bytes; }

test('20h/22h 공유 packet은 지정 폭/이름 종단·현재 flags와 미작성 BYTE를 보존한다',(t)=>{
    const{runtime,challenge}=scene(t),player=runtime.player(challenge,1),scratch=runtime.sharedPacket();player.set(Uint8Array.from({length:188},(_,at)=>at));put(player,0,0x123);put(player,4,0x12345678);putRootText(player,0x26,Uint8Array.of(255,128));scratch.fill(0xa5);const packet=runtime.invoke('playerPacket',challenge,1,true);assert.equal(packet,scratch);assert.equal(packet[4],0x23);assert.equal(read(packet,5),0x12345678);assert.deepEqual([...packet.subarray(9,14)],[180,181,178,179,172]);assert.deepEqual([...packet.subarray(14,19)],[0,0,0,0,3]);assert.deepEqual(packet.subarray(19,25),player.subarray(0x4e,0x54));assert.deepEqual(packet.subarray(25,35),player.subarray(0x54,0x5e));assert.equal(read(packet,35),(read(player,0x64)|0x40)>>>0);assert.deepEqual(packet.subarray(39,47),player.subarray(0x9c,0xa4));assert.deepEqual([...packet.subarray(47,56)],[164,168,96,97,98,99,255,128,0]);assert.equal(packet[56],165);
    const changed=runtime.invoke('playerChange',challenge,1);assert.equal(changed,scratch);assert.equal(changed[4],0x23);assert.deepEqual([...changed.subarray(5,7)],[100,101]);assert.deepEqual(changed.subarray(7,15),player.subarray(0x9c,0xa4));assert.deepEqual([...changed.subarray(15,17)],[164,168]);player.fill(65,0x26,0x26+40);player[0x26+40]=0;scratch[18]=77;assert.throws(()=>runtime.invoke('playerPacket',challenge,1,false),/40BYTE/u);assert.equal(scratch[18],77);assert.equal(scratch[4],0x23);
});

test('23h 기존 표시는 공유 BYTE5에 OR하고71h 설명은 실제 현재 첫NUL/후행 보존을 쓴다',(t)=>{
    const{runtime,challenge}=scene(t),battle=runtime.battle(challenge,2),scratch=runtime.sharedPacket();battle.set(Uint8Array.from({length:344},(_,at)=>at));putRootText(battle,0xe1,'설명');scratch.fill(0xa5);const packet=runtime.invoke('battlePacket',challenge,2,true);assert.equal(packet[5],0xa7);assert.equal(packet[4],4);assert.deepEqual(packet.subarray(6,12),battle.subarray(8,14));assert.deepEqual(packet.subarray(12,20),battle.subarray(0x10,0x18));assert.equal(packet[20],165);runtime.invoke('battlePacket',challenge,2,false);assert.equal(packet[5],0);runtime.invoke('battlePacket',challenge,2,true);assert.equal(packet[5],2);const description=runtime.invoke('battleDescription',challenge,2);assert.equal(description,scratch);assert.equal(description[4],4);assert.equal(read(description,5),0);assert.equal(description[9],7);assert.deepEqual([...description.subarray(10,17)],[...new TextEncoder().encode('설명'),0]);
});

test('1dh/17h와 주소/41h는 현재 subscriber·wire10.71·전체 지정 필드와 await 완료를 보존한다',async(t)=>{
    const{runtime,transport,challenge,events,store}=scene(t),player=runtime.player(challenge,1);put(player,4,0x12345678);transport.send=async(token,packet)=>{await Promise.resolve();events.push(['wire',token,packet.slice()]);};await runtime.invoke('loginReply',99,1,0x12345678);assert.deepEqual([...events[0][2]],[1,0x1d,13,0,10,0,71,0,0x78,0x56,0x34,0x12,1]);await runtime.invoke('notifyRoot',challenge,1,true,19);assert.deepEqual([...events[1][2]],[1,0x17,14,0,1,1,0,0,0,0x78,0x56,0x34,0x12,19]);
    put(store.bytes(challenge),0x2adc,88);await runtime.invoke('message',challenge,1,'a\0ignored',Uint8Array.of(7,8),true);const message=events.at(-1)[2];assert.deepEqual([...message],[3,0x41,4,0,255,129,0,0,0,0,2,0,2,0,1,7,8,97,0,0x78,0x56,0x34,0x12]);await runtime.invoke('addressPacket',challenge,1,'tcp,x\0ignored',1);const address=events.at(-1)[2];assert.deepEqual([...address.subarray(0,16)],[1,0x7b,4,0,1,0x78,0x56,0x34,0x12,6,116,99,112,44,120,0]);assert.ok(address.subarray(16).every((byte)=>byte===255));
});

test('명령 페이지 객체/길드98BYTE의 실제 미작성 입력을 보존하고 주소 진단/초과 쓰기와 hook 실패를 전달한다',async(t)=>{
    const{runtime,transport,store,challenge,hooks}=scene(t),packets=[],assertions=[];put(store.bytes(challenge),0x2adc,88);put(runtime.player(challenge,1),0x64,1);put(runtime.player(challenge,1),4,42);transport.send=async(token,packet)=>packets.push(packet.slice());await runtime.invoke('sendCommandPage',challenge,1,'x');assert.deepEqual([...packets[0].subarray(15,23)],[0,48,85,122,0,0,0,0]);assert.equal(packets[0][5],129);hooks.guildName=()=>null;await runtime.invoke('sendGuildName',challenge,42,1);assert.equal(packets.length,1);hooks.guildName=()=>'';await runtime.invoke('sendGuildName',challenge,42,1);assert.equal(packets[1].length,98);assert.deepEqual([...packets[1].subarray(0,9)],[1,0x88,98,0,42,0,0,0,0]);assert.equal(packets[1][9],(9*37+11)&255);
    runtime._transport._hooks.assertion=(expression,file,line)=>assertions.push([expression,file,line]);await runtime.invoke('addressPacket',challenge,1,'a'.repeat(39),0xffffffff);assert.deepEqual(assertions,[['zcpa->addrLen < 40','c:\\ns\\o\\ch.cpp',2865]]);await assert.rejects(()=>runtime.invoke('addressPacket',challenge,1,'a'.repeat(41),1),/물리/u);hooks.allocate=undefined;await assert.rejects(()=>runtime.invoke('sendCommandPage',challenge,1,'x'),/미연결/u);
});

test('실제 CCh token TCP에서13BYTE 로그인 응답과41h observer 최종 길이/메시지 전체 wire를 전송한다',async(t)=>{
    // 시험용 소켓 장치를 만들고 종료 때 저장소, 전송, 소켓을 모두 반납하도록 예약한다.
    const devices=[],make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},s=scene(t,{createSocket:make}),server=make(),peer=make();t.after(async()=>{s.store.dispose();s.transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});assert.equal(await server.listen(0),true);const local=server.localAddress();assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c')),true);const accepted=await until(()=>{const value=server.accept();return value.result===1&&value.device;});devices.push(accepted);const token=s.transport.adoptTransferredStream(accepted);put(s.store.bytes(s.challenge),0x2adc,token);put(s.runtime.player(s.challenge,1),4,42);put(s.runtime.player(s.challenge,1),0x64,1);s.runtime.installPacketObservers();await s.runtime.invoke('loginReply',token,1,42);assert.deepEqual([...await receive(peer,13)],[1,0x1d,13,0,10,0,71,0,42,0,0,0,1]);await s.runtime.invoke('message',s.challenge,1,'x',Uint8Array.of(0),false);assert.deepEqual([...await receive(peer,22)],[3,0x41,22,0,255,1,0,0,0,0,1,0,2,0,1,0,120,0,42,0,0,0]);
});
