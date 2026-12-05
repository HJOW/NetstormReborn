// 같은 전체 Session 공장/공통 Begin과 실제 비동기 완료가 State7 후반보다 먼저 끝나는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import {generalBattleBeginInput,generalBattleBeginScene} from './general-battle-login-begin-support.mjs';
import {createGeneralBattleSessionLogin} from '../src/network/general-battle-session-login-front.js';
import {beginGeneralBattleLogin,beginGeneralBattleLoginAsync} from '../src/network/general-battle-login-begin.js';
import {RawLocalMissionState} from '../../webpj/www/core/raw-local-mission-state.js';
import {bindCompositeCampaignTransport} from '../../webpj/www/core/campaign-transport-services.js';
import {ElectronCompositeMissionTransport} from '../src/network/composite-mission-transport.js';
import {LanSocketPort} from '../src/network/lan-socket-port.js';

// 제품 main과 같은 실제 Node 소켓/MessagePort 구현을 쓴다. 게임/별도 창은 실행하지 않는다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// Node의 message 인수만 Electron MessageEvent 형식에 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?(data)=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>{port.off(name,listeners.get(callback));listeners.delete(callback);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()};}
// 한 시험의 실제 문서 채널과 임시 OS 소켓만 소유한다.
function osScope(){const{port1,port2}=new MessageChannel(),host=new LanSocketSession(mainPort(port1)),channel=new LanSocketPort(port2),sockets=[];return{channel,socket:()=>{const socket=new RootSocketDevice();sockets.push(socket);return socket;},dispose:async()=>{for(const socket of sockets)socket.close();await Promise.all(sockets.map((socket)=>socket.waitClosed()));channel.dispose();await host.dispose();}};} // 닫는 순서도 실제 하위 완료를 기다린다.
// 실제 listen(0) 결과의 포트를 읽고 예약을 반납한다. 번호/성공 값을 합성하지 않는다.
async function freePort(scope){const socket=scope.socket();assert.equal(await socket.listen(0),true);const address=socket.localAddress(),port=(address[2]<<8)|address[3];socket.close();await socket.waitClosed();return port;}
// 현재 숫자 loopback과 원문 TCP 주소 형식만 만든다. DNS/외부 서버를 사용하지 않는다.
function loopback(port){return Uint8Array.of(2,0,port>>>8,port&255,127,0,0,1,0,0,0,0,0,0,0,0,0x14,0,0,0);}

// 명시 장치의 완료/실패를 시험이 제어한다. 완료 전에 성공 값이나 상태를 만들지 않는다.
function deferred(){let resolve,reject;const promise=new Promise((yes,no)=>{resolve=yes;reject=no;});return{promise,resolve,reject};}
// 실제 미선택 장면의 기존 등록 대여를 반납한 뒤 같은 전체 Session에 새 일반 공장만 결선한다.
function scene(input=generalBattleBeginInput(0),change=()=>{}){
    const s=generalBattleBeginScene(input),dispatch=s.front.transport.dispatch;s.front.dispose();const lease=dispatch.registrations.bindSession(s.session),transport={...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()},effects={...s.effects,transport};let front;
    change({s,transport,effects});s.owner.services.localLogin=effects;s.owner.services.worldInstall.createLogin=(owner,devices,session)=>{front=createGeneralBattleSessionLogin(owner,devices,session,s.request);return front;};
    return{...s,effects,transport,get selected(){return front;},dispose:()=>{s.session.dispose();lease.detach();s.dispose();}}; // 새 Login을 먼저 반납하고 원래 장면의 실제 파일/장기 물리를 정리한다.
}

test('일반 공장은 같은 Session/현재 장치로 공통 연결 앞단을 설치하며 미션 요청을 요구하지 않는다',async()=>{
    const s=scene();try{assert.equal(s.owner.services.missionFortRequest,undefined);const started=s.session.prepareLocalConnectionForState();assert.equal(typeof started.then,'function');await started;assert.equal(s.owner.login,s.selected);assert.equal(s.owner.services.ai.localTransport(),false);s.context.local.simulconnect().value=true;assert.equal(s.owner.services.ai.localTransport(),true);assert.equal(typeof s.owner.connectionAssign,'function');assert.equal(typeof s.owner.connectionAlliance,'function');assert.equal(typeof s.owner.services.carrierRequest,'function');assert.equal(s.request.consumed,true);assert.equal(s.owner.playerState.playerKnown,0);assert.equal(s.session.loaded,true);assert.equal(s.session.hasCursorRuntimeForState(),true);assert.equal(s.session.localConnectionReady(),false);assert.throws(()=>s.session.prepareLocalConnectionForState(),/새 수명/);assert.throws(()=>s.selected.begin(true),/반복/);}finally{s.dispose();}
});

test('listener와 Zone 마지막 Serve의 실제 Promise가 끝날 때까지 token/Renderer·즉시8은 진행하지 않는다',async()=>{
    const listen=deferred(),serve=deferred(),calls=[],input={...generalBattleBeginInput(2),simul:true},s=scene(input,({transport})=>{transport.listen=(port)=>{calls.push(['listen',port]);return listen.promise;};transport.serve=(port)=>{calls.push(['serve',port]);return serve.promise;};});
    try{const starting=s.session.prepareLocalConnectionForState(),b=s.context.local.state();assert.deepEqual(calls,[['listen',6801]]);assert.equal(s.request.consumed,false);assert.equal(s.context.local.zonePackets().size,1);assert.equal(s.owner.core.processState.server,false);assert.equal(b.immediate[0],0);listen.resolve();await Promise.resolve();assert.deepEqual(calls,[['listen',6801],['serve',6801]]);assert.equal(s.owner.core.processState.server,true);assert.equal(s.request.consumed,false);assert.equal(s.context.local.zonePackets().size,1);assert.equal(s.selected.transport.dispatch.registration(5).receive,null);assert.equal(s.events.includes('renderer'),false);serve.resolve();await starting;assert.equal(s.context.local.zonePackets().size,0);assert.equal(s.request.zoneToken,0);assert.equal(s.request.consumed,true);assert.equal(s.owner.playerState.playerKnown,0);assert.equal(b.immediate[0],8);assert.equal(b.current[0],7);assert.equal(b.phase[0],0);}finally{s.dispose();}
});

test('실제 외부 비동기 부모는 Login 완료 뒤에만7을 확정하고 즉시8을 처리한다',async()=>{
    const opening=deferred(),s=scene({...generalBattleBeginInput(0),simul:true},({transport})=>{transport.listen=()=>opening.promise;});
    try{const local=s.context.local,b=local.state(),calls=[];b.current[0]=0;b.next[0]=7;b.next[31]=6801;b.phase[0]=6;
        const globals={player:s.owner.playerState,missionPost:false,get savedGame(){return local.savedGame().value;},get connectEnd(){return local.connectEnd().value;},set connectEnd(value){local.connectEnd().value=value;}}; // 같은 장기 Client 기한/역할만 빌린다.
        const parent=new RawLocalMissionState(b,globals,{logState:(value)=>calls.push(value),wallSeconds:()=>100.25,progress:()=>{},connectServer:()=>calls.push('connect')});
        const task=parent.pollStartingAsync(()=>s.session.prepareLocalConnectionForState(),()=>{void s.session.loaded;});assert.equal(b.phase[0],6);assert.equal(b.current[0],7);assert.throws(()=>parent.poll(),/비동기/);opening.resolve();await task;assert.equal(b.phase[0],8);assert.equal(b.old[0],7);assert.equal(b.next[0],9);assert.deepEqual(calls,[7,8,'connect']);assert.equal(s.owner.playerState.playerKnown,0);
    }finally{s.dispose();}
});

test('OS 실패와 기다리는 동안의 Session 반납은 Zone 소유권/기존 상태를 완료로 바꾸지 않는다',async()=>{
    for(const retire of [false,true]){ // 실제 대여 반납과 장치 실패가 각각 다른 원인으로 거부되는지 확인한다.
        const opening=deferred(),s=scene({...generalBattleBeginInput(2),simul:true},({transport})=>{transport.listen=()=>opening.promise;});try{const task=s.session.prepareLocalConnectionForState();if(retire){s.session.dispose();opening.resolve();await assert.rejects(task,/소유자 변경|반납/);}else{opening.reject(new Error('실제 OS bind 실패'));await assert.rejects(task,/OS bind 실패/);}assert.equal(s.request.consumed,false);assert.equal(s.context.local.zonePackets().size,1);assert.equal(s.context.local.state().immediate[0],0);assert.equal(s.events.includes('renderer'),false);}finally{s.dispose();}
    }
});

test('동기 몸체·비동기 owner 검사/시계의 미완료 값을 성공으로 사용하지 않는다',async()=>{
    const s=generalBattleBeginScene({...generalBattleBeginInput(0),simul:true}),opening=deferred();try{s.front.transport.listen=()=>opening.promise;assert.throws(()=>beginGeneralBattleLogin(s.front,s.owner,s.effects,s.request,true),/비동기 장치/);opening.resolve();assert.equal(s.request.consumed,false);await assert.rejects(beginGeneralBattleLoginAsync(s.front,s.owner,s.effects,s.request,true,async()=>{}),/동기 함수/);assert.equal(s.request.consumed,false);s.context.local.simulconnect().value=false;await assert.rejects(beginGeneralBattleLoginAsync(s.front,s.owner,{...s.effects,wallSeconds:async()=>100},s.request,true,()=>{}),/시계는 동기/);assert.equal(s.context.local.activityEnd().value,0);assert.equal(s.context.local.state().immediate[0],0);}finally{s.dispose();}
});

test('명시 부모의 실제 다섯 물리 중 하나가 OS 대기 중 바뀌면 새 블록에 쓰지 않는다',async()=>{
    for(const name of ['old','phase','immediate','current','next']){ // 실제 Client의 읽기 전용 묶음 대신 같은 물리를 빌린 명시 부모 컨테이너의 교체 경계를 검사한다.
        const s=generalBattleBeginScene({...generalBattleBeginInput(0),simul:true}),opening=deferred(),originalLocal=s.context.local,state={...originalLocal.state()},local={state:()=>state,simulconnect:()=>originalLocal.simulconnect(),activityEnd:()=>originalLocal.activityEnd(),savedGame:()=>originalLocal.savedGame(),zonePackets:()=>originalLocal.zonePackets()},owner={...s.owner,localStateGlobals:local};
        try{s.front.transport.listen=()=>opening.promise;const task=beginGeneralBattleLoginAsync(s.front,owner,s.effects,s.request,true,()=>{void s.session.loaded;}),original=state[name],replacement=original.slice();state[name]=replacement;opening.resolve();await assert.rejects(task,/물리 블록 교체/);assert.deepEqual(replacement,original);assert.equal(s.request.consumed,false);assert.equal(s.events.includes('renderer'),false);}finally{s.dispose();}
    }
});

test('공통 Begin이 빌린 현재 장치 묶음은 Zone과 후반이 같은 값으로 재조회한다',async()=>{
    const opening=deferred(),ports=[],s=scene({...generalBattleBeginInput(2),simul:true},({transport})=>{transport.listen=(port)=>{ports.push(port);return opening.promise;};transport.serve=(port)=>ports.push(port);});try{const task=s.session.prepareLocalConnectionForState(),actual=s.selected.prepareBegin().effects;s.effects.configInt=()=>{throw new Error('지역 원본은 값형 사본');};actual.configInt=(key,fallback)=>key==='gameServerPort'?7777:fallback;opening.resolve();await task;assert.deepEqual(ports,[6801,7777]);assert.equal(s.request.consumed,true);}finally{s.dispose();}
});

test('실제 Composite/MessagePort/TCP listener와 Serve 완료를 기다린 뒤에만 소유 Zone을 반납한다',async()=>{
    const scope=osScope(),port=await freePort(scope);let composite,s;
    try{s=scene({...generalBattleBeginInput(2),simul:true},({s:current,effects})=>{const hooks={now:()=>42,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{}};composite=new ElectronCompositeMissionTransport('LanHost',current.owner.players,()=>current.owner.core.processState.server,hooks,current.context.connections,current.session,scope.channel);effects.transport=bindCompositeCampaignTransport(composite,current.session);effects.configInt=(key,fallback)=>key==='gameServerPort'?port:fallback;});
        const task=s.session.prepareLocalConnectionForState();assert.equal(s.request.consumed,false);assert.equal(s.context.local.zonePackets().size,1);await task;assert.equal(s.request.consumed,true);assert.equal(s.context.local.zonePackets().size,0);assert.equal(s.context.local.state().current[0],7);assert.equal(s.context.local.state().immediate[0],8);assert.equal(s.session.localConnectionReady(),false);
        const peer=scope.socket();assert.equal(await peer.connectStream(loopback(port)),true);peer.close();await peer.waitClosed();s.session.dispose();await composite.dispose();const reused=scope.socket();assert.equal(await reused.listen(port),true);reused.close();await reused.waitClosed();
    }finally{s?.dispose();await composite?.dispose();await scope.dispose();}
});

test('이미 점유된 실제 TCP 포트의 listener/Serve 실패는 선택 위치의 접두와 Zone 소유권을 남긴다',async()=>{
    for(const simul of [true,false]){ // listener 전 실패와 Zone 설치 뒤 Serve 실패의 서로 다른 접두다.
        const scope=osScope(),blocker=scope.socket();assert.equal(await blocker.listen(0),true);const address=blocker.localAddress(),port=(address[2]<<8)|address[3];let composite,s;
        try{s=scene({...generalBattleBeginInput(2),simul},({s:current,effects})=>{const hooks={now:()=>42,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{}};composite=new ElectronCompositeMissionTransport('LanHost',current.owner.players,()=>current.owner.core.processState.server,hooks,current.context.connections,current.session,scope.channel);effects.transport=bindCompositeCampaignTransport(composite,current.session);effects.configInt=(key,fallback)=>key==='gameServerPort'?port:fallback;});await assert.rejects(s.session.prepareLocalConnectionForState(),Error);assert.equal(s.request.consumed,false);assert.equal(s.context.local.zonePackets().size,1);assert.equal(s.owner.core.processState.server,!simul);assert.equal(s.events.includes('renderer'),false);assert.equal(s.context.local.state().immediate[0],0);}
        finally{s?.dispose();await composite?.dispose();await scope.dispose();}
    }
});
