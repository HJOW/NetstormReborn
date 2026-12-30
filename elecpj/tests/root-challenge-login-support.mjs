// CCh 로그인 CPP 대조에 실제 저장소/전송/소켓과 명시 OS 입력만 공급한다.
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {createRootOptions} from '../src/root/configuration.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_PARTICIPANT_OPERATIONS} from '../src/root/challenge-participants.js';
import {ROOT_CHALLENGE_LOGIN_OPERATIONS} from '../src/root/challenge-login.js';
import {readRootField as read,putRootField as put,putRootText,rootChallengePacket} from '../src/root/challenge-detail.js';

// Node 소켓은 검사/메인만 로드하며 렌더러 API에 노출하지 않는다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// BYTE/UTF-8 로그를 CPP와 같은 TSV hex로 직렬화한다.
export const loginHex=(bytes)=>Buffer.from(bytes).toString('hex');
// 실제 OS accept 준비만 유한 기한에 기다린다.
async function until(readValue) { const end=performance.now()+10000;while(performance.now()<end){const value=readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 로그인 TCP 준비 시간 초과'); }
// 실제 현재 표/옵션/함수 표와 독립 accepted TCP stream을 구성한다.
export async function makeLoginScene(t,mode=0,participantClock=()=>0) {
    const state=createRootConnectionState(),events=[],devices=[],peers=[],existing=[],options=createRootOptions(),messages={},log=(level,text)=>events.push('log\t'+level+'\t'+loginHex(Buffer.from(text))),transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>0,captureNow:()=>0,record:(sending,node,bytes,length)=>{if(sending)events.push('wire\t'+node.sender+'\t'+loginHex(bytes.subarray(0,length)));},log,assertion:(expression,file,line)=>events.push('assert\t'+line+'\t'+loginHex(Buffer.from(expression)))},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255));let incoming;
    const hooks={claimSocket:(token)=>{events.push('claim\t'+token);const socket=incoming;incoming=null;return socket;},createSocket:()=>new RootSocketDevice(),blockedSubscriber:(subscriber)=>{events.push('blocked\t'+subscriber);if(mode===21)throw new Error('selected blocked failure');return mode===5;},markedSubscriber:(subscriber)=>{events.push('marked\t'+subscriber);return true;},banAndSave:(subscriber)=>events.push('ban\t'+subscriber),blockedAddress:(address)=>{events.push('blockedAddress\t'+loginHex(Buffer.from(address)));return mode===6;},addressText:(address,flag)=>{events.push('address\t'+read(address,0,2)+'\t'+read(address,4)+'\t'+Number(flag));return'tcp,127.0.0.1:6799';},parseAddress:(text)=>{events.push('parse\t'+loginHex(Buffer.from(text??'<NULL>')));if(mode===18)throw new RangeError('selected parse failure');const address=new Uint8Array(20);put(address,4,0x0100007f);return address;},relayRoot:(zone,bytes)=>{events.push('relay\t'+zone+'\t'+loginHex(bytes));if(mode===22)throw new Error('selected relay failure');},guildName:(subscriber)=>{events.push('guild\t'+subscriber);return null;},log,participantClock,allocate:()=>{throw new Error('선택 전 실제 allocator 입력 필요');}},runtime=new RootChallengeRuntime(state,transport,store,options,messages,{game:0},null,hooks,{...ROOT_CHALLENGE_SEND_OPERATIONS,...ROOT_CHALLENGE_PARTICIPANT_OPERATIONS,...ROOT_CHALLENGE_LOGIN_OPERATIONS}),challenge=store.create();put(store.bytes(challenge),0,1);put(store.bytes(challenge),4,3);put(store.bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=6;runtime.installPacketObservers();
    // 종료 때 자원 반납을 예약하고 실제 listener를 열어 수신 포트를 구한다.
    t.after(async()=>{store.dispose();transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});const listener=new RootSocketDevice();devices.push(listener);assert.equal(await listener.listen(0),true);const local=listener.localAddress(),port=(local[2]<<8)|local[3];
    // 실제 연결/accept 결과만 이전하며 논리 token은 전송 owner가 정한다.
    const connect=async()=>{const peer=new RootSocketDevice();devices.push(peer);peers.push(peer);assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')),true);const socket=await until(()=>{const result=listener.accept();if(result.result<0)throw new Error('실제 로그인 accept 실패');return result.result===1&&result.device;});devices.push(socket);return socket;};
    if(mode>=15&&mode<=18){const token=transport.adoptTransferredStream(await connect());existing.push(token);transport.connection(token).sender=258;transport.setBuffered(token,true);put(store.bytes(challenge),0x2ad8+2*4,token);const player=runtime.player(challenge,2);put(player,0,2);put(player,4,77);putRootText(player,0x26,'Other');put(player,0x64,1);}incoming=await connect();listener.close();
    return{state,events,devices,peers,existing,options,messages,transport,store,runtime,challenge,hooks};
}
// CPP와 같은 packet 생성/원문 입력 사례를 준비한다. 제품 Login은 이 물리를 그대로 수정한다.
export function prepareLoginRequest(scene,mode=0) {
    const {runtime,challenge,store,options,messages}=scene,input=rootChallengePacket(0x1c,96,96);put(input,4,10,2);put(input,6,71,2);put(input,8,78,2);put(input,10,3,1);put(input,11,0x11223344);put(input,19,1,1);input.fill(0,20,36);put(input,36,5,1);put(input,37,0);put(input,41,91);put(input,45,5,1);putRootText(input,46,'Alpha');
    // mode 번호에 따라 저장소, 요청 패킷, 옵션을 바꿔 로그인 거부와 경계 사례를 만든다.
    if(mode===1)put(store.bytes(challenge),0x2b78,1);if(mode===2)put(input,45,0,1);if(mode===3)put(input,45,23,1);if(mode===4){put(runtime.player(challenge,4),0x64,1);put(runtime.player(challenge,4),4,0x11223344);}if([7,8,12].includes(mode)){put(input,4,6,2);put(input,6,mode===8?1:0,2);options.killLowVersions=Number(mode!==12);}if(mode===9)for(let id=1;id<40;id++){put(runtime.player(challenge,id),0x64,1);put(runtime.player(challenge,id),4,id);}
    // mode 14·16·17 등에서 전투 기록이나 IP 치환 옵션을 더 채워 해당 로그인 분기를 만든다.
    if(mode===10){input.set([1,47,58,64,91,95,96,122,123,255,0],46);put(input,45,11,1);}if(mode===11)put(input,30,141,1);if(mode===13)options.mod='MOD\0ignored';if(mode===14)for(const id of [0,2]){const battle=runtime.battle(challenge,id);put(battle,0,1);put(battle,4,id);putRootText(battle,0xe1,'Ready');}if(mode===16||mode===17){options.useIPReplace=1;options.ipFind='find';if(mode===16)options.ipReplace='tcp,10.0.0.1:6799';}if(mode===19||mode===23){messages.news=mode===19?'Current news':'';messages.newsChecksum=0x12345678;}if(mode===20)put(input,37,0x1f00);return input;
}
// 관측 뒤 실제 현재 소켓만 닫고 snapshot 참가자 물리를 변경하지 않는다.
export async function closeLoginPeers(scene) { const tokens=new Set(scene.existing);for(let id=1;id<40;id++){const token=read(scene.store.bytes(scene.challenge),0x2ad8+id*4);if(token)tokens.add(token);}for(const token of tokens)await scene.transport.close(token); }
// 각 TCP peer의 EOF까지 실제 수신 접두를 모은다.
export async function receiveLoginPeer(socket) { const chunks=[];await until(()=>{const bytes=new Uint8Array(4096),count=socket.receive(bytes);if(count<0)return true;if(count)chunks.push(bytes.slice(0,count));return false;});return Buffer.concat(chunks); }
