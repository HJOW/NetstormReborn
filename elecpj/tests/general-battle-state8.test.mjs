// 실제 Session/MessagePort/TCP 접속 완료와 State7→8 공통 확정/반납 경계를 검사한다. 게임 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {generalBattleBeginScene,generalBattleBeginInput} from './general-battle-login-begin-support.mjs';
import {ElectronCompositeMissionTransport} from '../src/network/composite-mission-transport.js';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {runCampaignMissionStartingAsync} from '../../webpj/www/core/campaign-client-services.js';
// 제품과 같은 실제 main 소켓/세션 구현을 사용한다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// Node의 message 인수만 실제 Electron MessageEvent 모양에 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?(data)=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>{port.off(name,listeners.get(callback));listeners.delete(callback);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()};}
// 실제 임시 listener와 보호 MessagePort의 종료 완료까지 같은 시험이 보유한다.
async function scope(){const{port1,port2}=new MessageChannel(),host=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),listener=new RootSocketDevice();assert.equal(await listener.listen(0),true);const address=listener.localAddress(),port=(address[2]<<8)|address[3];return{host,channel,port,dispose:async()=>{listener.close();await listener.waitClosed();channel.dispose();await host.dispose();}};}
// 동일 실제 Client에 새 일반 Front/복합 전송을 공개 API로 대여하며 Source나 접속 성공을 합성하지 않는다.
function scene(channel,port){
    const s=generalBattleBeginScene(generalBattleBeginInput(0)),c=s.context;s.front.dispose();s.effects.transport.detachSession();s.owner.services.localLogin={...s.effects,transport:undefined};
    const unused=()=>assert.fail('선택하지 않은 전송 효과'),wire=new ElectronCompositeMissionTransport('LanClient',s.owner.players,()=>s.owner.core.processState.server,{now:()=>42,record:unused,terminate:unused,close:()=>{},release:()=>{}},c.connections,c,channel);s.session.bindConnectionTransport(wire,s.session);
    const state=c.local.state();state.next.set(state.current);state.next[0]=7;state.next[31]=port;const bytes=new Uint8Array(state.next.buffer,state.next.byteOffset,state.next.byteLength);bytes.set(Uint8Array.of(2,0,port>>>8,port&255,127,0,0,1,0,0,0,0,0,0,0,0,16,0,0,0),0x54);
    const client={edition:()=> 'patch1078',surfaceStorage:()=>c.storage,localStateGlobals:()=>c.local,gameplayGlobals:()=>c.gameplay,htmlWindowGlobals:()=>c.html,time:()=>({game:0,wall:100.25}),wallSeconds:()=>100.25}; // 표시/기한의 명시 외부 시계 입력이며 게임 성공 상태를 제공하지 않는다.
    let entered;const entering=new Promise(resolve=>{entered=resolve;}); // 실제 State8 하위에 들어간 위치만 알리며 OS 완료를 대신하지 않는다.
    return{...s,wire,client,entering,start:(assertCurrent=()=>{void s.session.loaded;})=>runCampaignMissionStartingAsync(client,()=>s.session.prepareLocalConnectionForState(),(address,value)=>{const pending=s.session.connectLocalConnectionForState(address,value);entered();return pending;},assertCurrent,{progress:s.effects.progress}),dispose:async()=>{s.dispose();await wire.dispose();}};
}

test('실제 State7 Session/Front와 MessagePort/TCP8의 완료 뒤에만 phase8/next9를 확정한다',async()=>{
    const os=await scope();let s;try{
        s=scene(os.channel,os.port);const state=s.context.local.state(),players=s.owner.players.slice(),starting=s.start();void starting.catch(()=>{});await s.entering;
        assert.equal(state.phase[0],7);assert.equal(state.current[0],8);assert.equal(state.next[0],0);assert.equal(s.request.consumed,true);assert.equal(s.session.localConnectionReady(),false);assert.equal(s.wire.connection(9),null);
        await starting;assert.equal(state.old[0],7);assert.equal(state.phase[0],8);assert.equal(state.current[0],0);assert.equal(state.next[0],9);assert.equal(s.context.local.connectEnd().value,130.25);assert.equal(s.wire.status(9),1);assert.deepEqual(s.wire.address(9),new Uint8Array(state.phase.buffer,state.phase.byteOffset+0x54,20));assert.deepEqual(s.owner.players,players);assert.equal(s.owner.playerState.playerKnown,0);assert.equal(s.session.localConnectionReady(),false);
    }finally{await s?.dispose();await os.dispose();}
});

test('실제 보호 채널 실패는 State7의 준비 접두와 current8을 보존하고 next9를 쓰지 않는다',async()=>{
    const os=await scope();let s;try{
        s=scene(os.channel,os.port);os.channel.dispose();await assert.rejects(s.start(),/MessagePort.*종료/u);const state=s.context.local.state();assert.equal(state.phase[0],7);assert.equal(state.current[0],8);assert.equal(state.next[0],0);assert.equal(s.context.local.connectEnd().value,130.25);assert.equal(s.request.consumed,true);assert.equal(s.session.loaded,true);assert.equal(s.session.localConnectionReady(),false);
    }finally{await s?.dispose();await os.dispose();}
});

test('실제 TCP 준비 동안 Session을 반납하면 늦은 OS 완료는 공통 상태를 확정하지 않는다',async()=>{
    const os=await scope();let s;try{
        s=scene(os.channel,os.port);const task=s.start();await s.entering;s.session.dispose();await assert.rejects(task,/반납한 외곽 Session/u);const state=s.context.local.state();assert.equal(state.phase[0],7);assert.equal(state.current[0],8);assert.equal(state.next[0],0);assert.equal(s.context.storage.borrowed,false);assert.equal(s.context.gameplay.borrowed(),false);
    }finally{await s?.dispose();await os.dispose();}
});
