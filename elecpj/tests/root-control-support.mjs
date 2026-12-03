// Root 인사/진단 대조의 실제 현재 표·두 TCP·UDP/로그 장치를 준비한다.
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootControl} from '../src/root/root-control.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';

// OS 장치는 메인/검사 프로세스 전용이며 renderer에 Node API를 노출하지 않는다.
export const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// raw wire/로그 전체 BYTE를 보존한다.
export const controlHex=(bytes)=>Buffer.from(bytes).toString('hex');
// 실제 OS 준비값만 유한 기한으로 기다린다.
export async function controlUntil(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 Root OS 준비 기한 초과'); }
// 기본 생성은 인사/LAN이며 진단 검사는 실제 고정 factory/Clock을 명시한다.
export async function makeControlScene(t,{factory=(...args)=>new RootControl(...args),clock=null,devices:controlDevices={},extraHooks={}}={}) {
    const state=createRootConnectionState(),network=createRootNetworkState(),events=[],devices=[],peers=[],tokens=[],options={basePort:-2,broadcastPort:6799},addresses=new RootAddressCodec(),log=(level,text)=>events.push('log\t'+level+'\t'+controlHex(Buffer.from(text))),hooks={now:()=>0,captureNow:()=>0,record:(sending,node,bytes,length)=>{if(sending)events.push('wire\t'+node.sender+'\t'+controlHex(bytes.subarray(0,length)));},log,assertion:(expression,file,line)=>events.push('assert\t'+line+'\t'+controlHex(Buffer.from(expression))+'\t'+controlHex(Buffer.from(file))),exit:(code)=>events.push('exit\t'+code),...extraHooks},socketFactory=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},transport=new RootTransceiverTransport(state,network,hooks,{createSocket:socketFactory,select:RootSocketDevice.select}),control=factory(state,transport,options,addresses,clock,log,controlDevices);control.install();transport.installTerminationReceiver();const listener=socketFactory();assert.equal(await listener.listen(0),true);const address=listener.localAddress(),port=(address[2]<<8)|address[3];
    // 같은 실제 accepted TCP를 일반1/2로 게시하고 각 원문 buffered 상태를 설정한다.
    for(let id=1;id<=2;id++){const peer=socketFactory();peers.push(peer);assert.equal(await peer.connectStream(addresses.parse('tcp,127.0.0.1:'+port+',c')),true);const socket=await controlUntil(()=>{const result=listener.accept();if(result.result<0)throw new Error('실제 Root accept 실패');return result.result===1&&result.device;});devices.push(socket);const token=transport.adoptTransferredStream(socket);tokens.push(token);transport.connection(token).sender=id;await transport.setBuffered(token,true);state.transceivers[id]=token;}listener.close();t.after(async()=>{transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});return{state,network,events,devices,peers,tokens,options,addresses,hooks,transport,control,socketFactory};
}
// 모든 번호표와 현재 카운터의 원문 논리 DWORD 순서다. OS 핸들/padding은 넣지 않는다.
export function controlState(s) { const output=[];for(const array of [s.state.transceivers,s.state.pending,s.state.challenges])for(const value of array)output.push(value);output.push(s.state.pendingCount,s.state.pendingInitialized,s.state.modeFlags,Number(s.state.assertions),Number(s.state.exitRequested),s.state.udpBroadcastId,s.state.ipxBroadcastId,s.state.challengeStateCount);const bytes=Buffer.alloc(output.length*4);for(let index=0;index<output.length;index++)bytes.writeUInt32LE(output[index]>>>0,index*4);return controlHex(bytes); }
// TCP packet 경계 가정 없이 실제 EOF까지 전체 접두를 모은다.
export async function collectControlTcp(socket) { const chunks=[];await controlUntil(()=>{const buffer=new Uint8Array(8192),count=socket.receive(buffer);if(count<0)return true;if(count)chunks.push(buffer.slice(0,count));return false;});return Buffer.concat(chunks); }
