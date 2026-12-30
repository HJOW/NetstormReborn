// CPP 공개 API 관측의 명시 입력/행만 같은 실제 JS TCP 대기실에 재생한다.
import fs from 'node:fs';
import assert from 'node:assert/strict';
import {freezeModLanSnapshot} from '../src/network/mod-lan-snapshot.js';
import {encodeModLanConfig} from '../src/network/mod-lan-config.js';
import {lobbyScene,chooseLobbyPort,untilLobby,cycleLobby} from './lan-battle-lobby-support.mjs';
// 실제 신뢰 원문은 입장 hash에만 쓰며 모드/guest를 실행하지 않는다.
const trusted={api:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js',import.meta.url),'utf8'),math:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js',import.meta.url),'utf8')};
const hex=(bytes)=>Buffer.from(bytes).toString('hex'); // 전체 BYTE를 생략/마스크하지 않는다.
// 실제 고정 장부의 uint64를 CPP와 같은 십진수 문자열로 기록한다.
function executionSnapshot(value){return{...value,nodes:value.nodes.map((node)=>({...node,generation:String(node.generation),nativeConnect:String(node.nativeConnect),connectPacketStored:String(node.connectPacketStored),queued:String(node.queued),dispatched:String(node.dispatched),queuedByType:Array.from(node.queuedByType,String),dispatchedByType:Array.from(node.dispatchedByType,String)})),dropped:String(value.dropped),invalid:String(value.invalid),guestCreateEntered:String(value.guestCreateEntered),guestRegisterEntered:String(value.guestRegisterEntered),guestStartEntered:String(value.guestStartEntered),unboundDispatched:String(value.unboundDispatched),unboundByType:Array.from(value.unboundByType,String)};}
// 같은 현재 명단/요청/Player/실제 장부만 읽는다. 알려진 CPP 출력으로 제품 입력을 대신하지 않는다.
function stateSnapshot(actor){const owner=actor.owner,b=actor.battle;return{host:owner.isHost(),starting:owner.starting(),failed:owner.failed(),error:owner.error(),participants:owner.participants(),players:hex(actor.players),battle:b?{host:b.host,zone:hex(b.zone),serverAddress:hex(b.serverAddress),gamePort:b.gamePort,battleId:b.battleId,config:b.mods?hex(encodeModLanConfig(b.mods.config)):'',routes:b.routes.entries()}:null,againNull:owner.takeBattle()===null,execution:executionSnapshot(actor.execution.read())};}
// CPP가 실제 공급한 정규화 원문을 그대로 새 불변 입장 구성에 넣는다.
function inputMods(profile){if(profile===null)return null;return freezeModLanSnapshot(profile.map((normalized)=>({succeeded:true,normalized,package:JSON.parse(normalized)})),trusted);}
// 한 명시 사례를 실제 새 포트에 재생하며 OS가 배정한 제어 포트만 입력 대응으로 바꾼다.
export async function replayLobbyCase(t,input,rows){
    const actors=input.actors.map((params)=>({...lobbyScene(t,{mods:inputMods(params.mods)}),params,battle:null})),port=await chooseLobbyPort(),host=actors[0];
    await host.owner.host(host.params.subscriber,host.params.name,port,host.params.gamePort,input.zone);
    const join=async(actor)=>actor.owner.join(actor.params.subscriber,actor.params.name,'127.0.0.1',port,actor.params.gamePort); // 실제 Client 접속/광고 입력이다.
    const snapshot=(phase)=>{const expected=rows.filter((row)=>row.phase===phase);assert.ok(expected.length,input.id+':'+phase);for(const row of expected){const wanted=structuredClone(row.state);if(wanted.battle&&!wanted.battle.host){const address=Buffer.from(wanted.battle.serverAddress,'hex');assert.equal((address[2]<<8)|address[3],input.port);address[2]=port>>>8;address[3]=port&255;wanted.battle.serverAddress=hex(address);}assert.deepEqual(stateSnapshot(actors[row.subject]),wanted,input.id+':'+phase+':'+row.subject);}}; // heap/게임/장부 마스크 없이 명시한 실제 listen 포트2BYTE만 입력에 맞춘다.
    const battles=async(selected)=>untilLobby(()=>{cycleLobby(...selected);for(const actor of selected)actor.battle??=actor.owner.takeBattle();return selected.every((actor)=>actor.battle);}); // 실제 ACK/drain 뒤 한 번만 읽는다.
    if(input.id==='solo'||input.id==='closed-ready'){snapshot('host');host.owner.start();snapshot('start');host.owner.poll();if(input.id==='closed-ready')host.owner.close();host.battle=host.owner.takeBattle();snapshot('battle');return;}
    if(input.id==='eight'){for(let index=1;index<actors.length;index++){const actor=actors[index];await join(actor);await untilLobby(()=>{cycleLobby(...actors);return host.owner.participants().length===index+1&&actor.owner.participants().length===index+1;});}await untilLobby(()=>{cycleLobby(...actors);return actors.every((actor)=>actor.owner.participants().length===8);});snapshot('roster');host.owner.start();snapshot('start');await battles(actors);snapshot('battle');for(const actor of actors)actor.owner.close();snapshot('closed');return;} // 실제 각 가입과 마지막 전체 명단을 확인한다.
    // pair- 사례는 두 참가자의 입장·시작·전투 인계·종료를 재생한다.
    if(input.id.startsWith('pair-')){await join(actors[1]);await untilLobby(()=>{cycleLobby(...actors);return actors.every((actor)=>actor.owner.participants().length===2);});snapshot('roster');host.owner.start();snapshot('start');await battles(actors);snapshot('battle');for(const actor of actors)actor.owner.close();snapshot('closed');return;}
    if(['duplicate','mod-version','mod-list'].includes(input.id)){const bad=actors[1],good=actors[2];await join(bad);await untilLobby(()=>{cycleLobby(host,bad);return bad.owner.failed()&&(input.id==='duplicate'||host.owner.error());});bad.owner.close();await untilLobby(()=>{host.owner.poll();return host.execution.read().nodes[0]?.closed;});snapshot('rejected-closed');await join(good);await untilLobby(()=>{cycleLobby(host,good);return host.owner.participants().length===2&&good.owner.participants().length===2;});snapshot('matched');host.owner.start();await battles([host,good]);snapshot('battle');return;}
    if(['leave-wait','leave-start','start-timeout'].includes(input.id)){const peer=actors[1];await join(peer);await untilLobby(()=>{cycleLobby(...actors);return actors.every((actor)=>actor.owner.participants().length===2);});if(input.id!=='leave-wait')host.owner.start();if(input.id==='start-timeout'){host.clock.value=20;host.owner.poll();}else{peer.owner.close();await untilLobby(()=>{host.owner.poll();return input.id==='leave-wait'?host.owner.participants().length===1:host.owner.failed();});}snapshot('finished');return;}
    throw new Error('CPP LAN 사례 재생기 미등록:'+input.id);
}
