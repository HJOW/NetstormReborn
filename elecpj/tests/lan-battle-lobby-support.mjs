// LAN 대기실 검사는 실제 Node OS TCP와 main/preload MessagePort 장치만 사용한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {freezeModLanSnapshot} from '../src/network/mod-lan-snapshot.js';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {LanBattleLobby} from '../src/network/lan-battle-lobby.js';
import {LocalTcpTransport} from '../src/network/local-tcp-transport.js';
import {PacketExecutionLedger} from '../src/network/packet-execution-ledger.js';
// 같은 실제 호스트 구현이며 브라우저 쪽에 Node API를 노출하지 않는다.
const {LanSocketSession}=createRequire(import.meta.url)('../main/lan-socket-session.js'),{RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// Electron의 event.data 형식만 Node MessageChannel에서 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;listeners.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{const wrapped=listeners.get(listener);if(wrapped){port.off(name,wrapped);listeners.delete(listener);}},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()};}
// 다음 실제 bind에 쓸 포트를 OS에서 고르고 자기 임시 listener만 반납한다.
export async function chooseLobbyPort(){const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const bytes=socket.localAddress(),port=(bytes[2]<<8)|bytes[3];socket.close();await socket.waitClosed();return port;}
// 실제 OS/MessagePort 조건을 유한 watchdog까지 기다린다. 게임 시간/성공 비트는 진행시키지 않는다.
export async function untilLobby(read){const end=performance.now()+15000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('LAN 실제 제어 진행 기한 초과');}
// 명시 Player1620BYTE와 실제 채널을 강하게 보유하고 TCP를 먼저 반납한다.
export function lobbyScene(t,{mods=null,clock={value:0},players=new Uint8Array(1620)}={}){const {port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),execution=new PacketExecutionLedger(),lifetime={players},owner=new LanBattleLobby(players,lifetime,()=>clock.value,channel,mods,execution);t.after(async()=>{await owner.dispose();channel.dispose();await session.dispose();});return{owner,session,channel,players,execution,clock,lifetime};}
// 잘못된/미가입 상대도 게임 Player flags 없이 실제 원문 TCP 프레임으로만 보낸다.
export function rawLobbyPeer(t,server=false){const {port1,port2}=new MessageChannel(),session=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),players=new Uint8Array(1620),hooks={now:()=>0,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{}},owner=new LocalTcpTransport(players,server,hooks,channel);owner.dispatch.requireLength(0x87,0xffff);owner.dispatch.version(0x87,1,0);t.after(async()=>{await owner.dispose();channel.dispose();await session.dispose();});return{owner,session,channel,players};}
// 두 현재 owner의 실제 제어만 한 차례 진행한다.
export function cycleLobby(...scenes){for(const scene of scenes)scene.owner.poll();}
// 같은 유효한 두 Fort ID/이름과 다른 게임 광고 포트로 실제 두 끝의 명단을 기다린다.
export async function joinedLobbyPair(t,{mods=null,zoneId=0x11223344}={}){const a=lobbyScene(t,{mods}),b=lobbyScene(t,{mods}),port=await chooseLobbyPort();await a.owner.host(1234,'Host',port,6801,zoneId);await b.owner.join(5678,'Peer','127.0.0.1',port,6802);await untilLobby(()=>{cycleLobby(a,b);return a.owner.participants().length===2&&b.owner.participants().length===2;});return{a,b,port};}

// 기존 공통 정규화/검증 벡터와 실제 신뢰 API/수학 원문으로 고정한 입장 구성이다. guest entry는 실행하지 않는다.
export function knownLobbyMods(version=null){const vectors=JSON.parse(fs.readFileSync(new URL('../../shared/modding/lan-v1/conformance/config-vectors.json',import.meta.url),'utf8')),trusted={api:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js',import.meta.url),'utf8'),math:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js',import.meta.url),'utf8')},packages=vectors.cases[1].normalizedPackages.map((normalized)=>{const value=JSON.parse(normalized);if(version!==null){value.manifest.version=version;normalized=JSON.stringify(value);}return{succeeded:true,normalized,package:value};});return freezeModLanSnapshot(packages,trusted);}
