// 전투 시작 CPP 대조의 실제 CCh/함수 표·OS 경계 입력을 공통으로 구성한다.
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootRandom} from '../src/root/random.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_PARTICIPANT_OPERATIONS} from '../src/root/challenge-participants.js';
import {ROOT_CHALLENGE_PERIODIC_OPERATIONS} from '../src/root/challenge-periodic.js';
import {ROOT_CHALLENGE_CONTROL_OPERATIONS} from '../src/root/challenge-battle-control.js';
import {ROOT_CHALLENGE_MOVE_OPERATIONS} from '../src/root/challenge-move.js';
import {ROOT_CHALLENGE_READY_OPERATIONS} from '../src/root/challenge-ready.js';
import {ROOT_CHALLENGE_LAUNCH_OPERATIONS} from '../src/root/challenge-battle-launch.js';
import {readRootField as read,putRootField as put,putRootText,rootChallengePacket} from '../src/root/challenge-detail.js';

// 실제 main 소켓은 명시 TCP 대조에서만 사용한다. renderer에는 Node API를 노출하지 않는다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 원문 BYTE/UTF-8 문자열을 CPP 출력과 같은 hex로 직렬화한다.
export const launchHex=(bytes)=>Buffer.from(bytes).toString('hex');
// 로컬 시간/주소·기록 장치만 명시하며 operations 인자로 추가 실제 본문을 생성 때 연결한다.
export function makeLaunchScene(t,operations={}) {
    const state=createRootConnectionState(),events=[],devices=[],clock={game:100},random=new RootRandom();let runtime;
    // 실제 출력 순서를 CPP 문자열 행과 같은 형태로 기록한다.
    const log=(level,text)=>events.push('log\t'+level+'\t'+launchHex(Buffer.from(text)));
    const hooks={now:()=>0,captureNow:()=>0,record:(sending,node,bytes,length)=>{if(sending)events.push('wire\t'+node.sender+'\t'+launchHex(bytes.subarray(0,length)));},log,assertion:(expression,file,line)=>events.push('assert\t'+line+'\t'+launchHex(Buffer.from(expression))),endParticipant:(challenge,participant)=>runtime.endParticipant(challenge,participant)},transport=new RootTransceiverTransport(state,createRootNetworkState(),hooks,{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),challengeHooks={log,addressText:(address,mode)=>{events.push('address\t'+read(address,0,2)+'\t'+read(address,4)+'\t'+Number(mode));return read(address,4)===0x0100000a?'tcp,10.0.0.1:6799':'tcp,127.0.0.1:6799';},localAddress:(address)=>{events.push('local\t'+read(address,4));put(address,4,0x0100000a);},relayRoot:(zone,bytes)=>events.push('relay\t'+zone+'\t'+launchHex(bytes)),allocate:()=>{throw new Error('선택 전 allocator 호출 금지');}};
    runtime=new RootChallengeRuntime(state,transport,store,{}, {},clock,random,challengeHooks,{...ROOT_CHALLENGE_SEND_OPERATIONS,...ROOT_CHALLENGE_PARTICIPANT_OPERATIONS,...ROOT_CHALLENGE_PERIODIC_OPERATIONS,...ROOT_CHALLENGE_CONTROL_OPERATIONS,...ROOT_CHALLENGE_MOVE_OPERATIONS,...ROOT_CHALLENGE_READY_OPERATIONS,...ROOT_CHALLENGE_LAUNCH_OPERATIONS,...operations});const challenge=store.create();put(store.bytes(challenge),0,1);put(store.bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.installPacketObservers();transport.installTerminationReceiver();const battle=runtime.battle(challenge,1);put(battle,0,1);put(battle,4,1);battle.set([1,2,3,4,5,6],8);put(battle,0x10,0x43000000);put(battle,0x14,0x43000000);put(battle,0x18,0xffffffff);put(battle,0x1c,256);
    // CPP와 같은 비연속 자리0/3·긴32BYTE/UTF-8 이름·버전 입력이다.
    for(let member=1;member<=2;member++){const player=runtime.player(challenge,member);put(player,0,member);put(player,4,member===1?0xfffffffe:43);putRootText(player,0x26,member===1?'ABCDEFGHIJKLMNOPQRSTUVWXYZ123456':'한글');put(player,0x64,member===1?0x17:3);put(player,0xa4,1);put(player,0xa8,member===1?0:3);put(player,0xb0,10,2);put(player,0xb2,71,2);put(player,0xb4,78,2);put(battle,0x20+(member===1?0:3)*4,member);}
    // 종료 때 저장소, 전송, 소켓을 반납하도록 예약하고 장면 구성 요소를 돌려준다.
    t.after(async()=>{store.dispose();transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});return{state,events,devices,clock,random,hooks,transport,store,runtime,challengeHooks,challenge,battle};
}
// 실제12BYTE 준비 요청을 작성한다. 원문 packet 생성자와 같은 입력이다.
export function launchReadyRequest(subscriber,flags) { const input=rootChallengePacket(0x1f,12,12);put(input,4,subscriber);put(input,8,flags);return input; }
// 임의 시간 경과 대신 실제 OS가 준비한 반환만 유한하게 조회한다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 전투 시작 TCP 준비 기한 초과'); }
// 같은 실제 accepted 소켓만 CCh1/2로 이전해 CPP와 같은 buffered 상태를 만든다.
export async function attachLaunchTcp(scene) {
    const listener=new RootSocketDevice();scene.devices.push(listener);assert.equal(await listener.listen(0),true);const local=listener.localAddress(),port=(local[2]<<8)|local[3],peers=[];
    // 각 peer의 native 소유권은 독립이며 실제 준비 후에만 CCh token을 공개한다.
    for(let member=1;member<=2;member++){const peer=new RootSocketDevice();scene.devices.push(peer);assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')),true);const socket=await until(()=>{const result=listener.accept();if(result.result<0)throw new Error('실제 전투 시작 accept 실패');return result.result===1&&result.device;});scene.devices.push(socket);const token=scene.transport.adoptTransferredStream(socket);scene.transport.lifecycle().sender(token,256+member);put(scene.store.bytes(scene.challenge),0x2ad8+member*4,token);scene.transport.setBuffered(token,true);peers.push(peer);}
    listener.close();return peers;
}
// TCP에는 패킷 경계가 없으므로 실제 EOF까지 모든 수신 접두를 모은다.
export async function collectLaunchTcp(socket) { const chunks=[];await until(()=>{const buffer=new Uint8Array(4096),count=socket.receive(buffer);if(count<0)return true;if(count)chunks.push(buffer.slice(0,count));return false;});return Buffer.concat(chunks); }
// 실패/현재값 검사에서는 OS 반환만 명시하고 실제 CCh 종료/참가자 본문은 그대로 사용한다.
export function attachLaunchContract(scene) {
    const calls=[],nodes=new Map();
    // 두 현재 주소와 복합 참가자 번호만 입력한다.
    for(let participant=1;participant<=2;participant++){const address=new Uint8Array(20);put(address,0,2,2);put(address,4,0x0100007f);const token=participant*11;nodes.set(token,{address,participant,closed:false});put(scene.store.bytes(scene.challenge),0x2ad8+participant*4,token);}
    scene.transport.connection=(token)=>{const node=nodes.get(token);if(!node)throw new RangeError('실제 계약 연결 token 범위');return node;};scene.transport.socketFlags=()=>0x54;scene.transport.send=async(token,packet)=>{calls.push(['send',token,packet[1],packet.slice()]);};scene.transport.flush=async(token)=>{calls.push(['flush',token]);};scene.transport.close=(token)=>{calls.push(['close',token]);scene.transport.connection(token).closed=true;};scene.transport.terminate=async(token)=>{calls.push(['terminate',token]);await scene.runtime.endParticipant(scene.challenge,scene.transport.connection(token).participant);};return{calls,nodes};
}
