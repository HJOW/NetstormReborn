// 실제 앱/일반 Fort·HTML 큐·보호 MessagePort/OS TCP의 대기실 표시와 시작/반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {createRequire} from 'node:module';
import fs from 'node:fs';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {chooseLobbyPort,untilLobby} from './lan-battle-lobby-support.mjs';
import {ModManager} from '../../webpj/www/modding/mod-manager.js';
import {ModStore} from '../../webpj/www/modding/mod-store.js';
import {readModPackage} from '../../webpj/www/modding/mod-package.js';
import {freezeNetstormModLanSnapshot} from '../src/network/netstorm-mod-lan-snapshot.js';
import {freezeModLanSnapshot} from '../src/network/mod-lan-snapshot.js';
import {NetstormLanBattleRequest} from '../src/network/netstorm-lan-battle-request.js';
import {InputCode} from '../../webpj/www/core/input-queue.js'; // 원시 포인터와 프로그램 Connect 명령을 구분한다.
// 제품 main의 실제 TCP 세션과 공통 구문 검증기만 빌린다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{parse}=require('../../webpj/node_modules/acorn');
// Electron의 data 외형만 맞추며 실제 OS의 포트/완료는 제품 세션이 결정한다.
function mainPort(port){const listeners=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;listeners.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>port.off(name,listeners.get(listener)),start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()};}
// 실제 검증 관리자를 사용하고 선택하지 않은 guest 실행은 즉시 검사 실패로 남긴다.
function manager(t){const values=new Map(),store=new ModStore({storage:{getItem:(key)=>values.get(key)??null,setItem:(key,value)=>values.set(key,value),removeItem:(key)=>values.delete(key)},validatePackage:(text)=>readModPackage(text,{parse})}),owner=new ModManager({store,host:{dispose:()=>{}},source:{},createWorker:()=>assert.fail('LAN 고정 중 guest 실행')});t.after(()=>owner.dispose());return owner;}
// 같은 실제 Connect0/State6/이름 입력을 거치며 Player/World 성공 플래그를 쓰지 않는다.
function scene(t,id=12345,name='Host'){
    let finish; t.after(()=>finish?.());
    const s=multiplayerFortScene(t),app=s.app,sessions=[];let opens=0;
    app._mods=manager(t);s.host.lan.open=async(token)=>{opens++;const {port1,port2}=new MessageChannel();sessions.push(new LanSocketSession(mainPort(port1)));for(const listener of s.listeners.get('message')??[])listener({source:app._view(),origin:app._view().location.origin,data:{type:'netstorm:lan-port',token},ports:[port2]});}; // 원래 보호 인계 callback의 같은 실제 포트다.
    app._gameData.set('registeredSubId',id);app._gameData.set('lastMultiplayerFort','LobbyFort');app._runScriptCommand({name:'Connect',argument:'0'});frame(app);s.poll();acceptPlayerName(app,name);frame(app);
    finish=async()=>{await s.finish();await Promise.all(sessions.map((session)=>session.dispose()));};
    return{...s,finish,sessions,installPoll:s.poll,opens:()=>opens,ui:()=>s.network.lanLobby(),poll:async()=>{app._gameClock.captureFrame();await s.network.pollState();await s.network.pumpState();}};
}
// 같은 플랫폼의 일반 입력 프레임과 HTML callback/Connect 큐를 사용한다.
function frame(app){return app.platform.extensions.invoke('input.frame',()=>assert.fail('실제 입력 프레임 필요'),app);}
// 주어진 값의 Connect 명령을 대기실 창에 보내고 입력 프레임을 한 번 처리한다.
function choose(s,value){s.app._mainMenu.dialog.onCommand({name:'Connect',argument:String(value)});s.app._runCampaignInputFrame();}
// 현재 실제 Native 단추의 좌표/원시 포인터 큐를 사용하고 기한 조회도 같은 입력 부모에 맡긴다.
function pressNative(s,label,value){
    const app=s.app,root=app._clientGump,node=root.node(root.lifetimeState().currentDialog),dialog=app._mainMenu.dialog,point=app._mainMenu.controlPoint(label);
    assert.equal(node.vtable,0x515e7c);assert.deepEqual(dialog.requested,{width:440,height:0});assert.ok(point);
    assert.ok(node.controls.slice(0,node.controlCount).some(row=>row.command===0x020000c4&&row.parameter===value));
    Object.assign(app._input.pointer,{x:point.x,y:point.y,inside:true,buttons:0});dialog.pointerDown(point.x,point.y);dialog.pointerUp(point.x,point.y);
    assert.equal(app._clientInputQueue.peek().code&0x03ffffff,InputCode.leftButton);app._runCampaignInputFrame();
}
// Connect1 선택도 실제 parser/큐를 거쳐 열며 Node에서 이벤트를 직접 대기실로 보내지 않는다.
function open(s){s.app._runScriptCommand({name:'Connect',argument:'1'});s.app._runCampaignInputFrame();}
// 다음 실제 OS 콜백과 같은 Poll로 정상 명단/실패 화면을 기다린다.
async function shown(s,read=()=>Boolean(s.app._mainMenu.dialog)){return untilLobby(async()=>{await s.poll();return read();});}

// 같은 실제 보호 listener의 응답만 지연하고 접속/수신/성공 값은 원래 OS가 결정한다.
async function gateLobbyAccept(s){
    const channel=await s.network.ensureChannel(),listen=channel.listenClient.bind(channel);let release,entered=false;const gate=new Promise(resolve=>{release=resolve;});
    channel.listenClient=async(...args)=>{const device=await listen(...args),accept=device.acceptAsync.bind(device);device.acceptAsync=async()=>{entered=true;await gate;return accept();};return device;};
    return{release:()=>release(),entered:()=>entered};
}

test('slot4의 실제 IO는 같은 캡처를 유지하고 Client 종료/Raw 복귀 대기는 같은 순회를 기다린다',async(t)=>{
    const s=scene(t),app=s.app,gate=await gateLobbyAccept(s);app._gameData.setInt('lanLobbyPort',await chooseLobbyPort());open(s);choose(s,2);await s.ui().pendingInput();app._gameClock.captureFrame();const before={...app._gameClock.time()},pending=s.network.pumpState();await untilLobby(gate.entered);
    assert.ok(s.ui().pendingPoll()?.then);assert.throws(()=>s.network.assertCanDispose(),/실제 프레임 순회/u);const closing=s.network.waitForCallbacks();let finished=false;closing.then(()=>{finished=true;});await Promise.resolve();assert.equal(finished,false);
    gate.release();assert.equal(await pending,false);await closing;assert.equal(finished,true);assert.deepEqual({...app._gameClock.time()},before);assert.equal(s.ui().pendingPoll(),null);s.network.assertCanDispose();
});

test('slot4 실제 IO 중 명시 취소는 늦은 결과를 창/next7에 게시하지 않고 완료 뒤 종료할 수 있다',async(t)=>{
    const s=scene(t),app=s.app,gate=await gateLobbyAccept(s);app._gameData.setInt('lanLobbyPort',await chooseLobbyPort());open(s);choose(s,2);await s.ui().pendingInput();app._gameClock.captureFrame();const pending=s.network.pumpState();await untilLobby(gate.entered);
    s.network.closeLobby();assert.equal(s.ui().current(),null);gate.release();assert.equal(await pending,false);assert.equal(s.ui().battleRequest(),null);assert.equal(app._clientLocal.state().next[0],0);assert.equal(app._mainMenu.dialog,null);await s.finish();
});

test('slot4의 실제 IO 완료 전 다음 캡처 진행은 취소 성공으로 숨기지 않고 거부한다',async(t)=>{
    const s=scene(t),app=s.app,gate=await gateLobbyAccept(s);app._gameData.setInt('lanLobbyPort',await chooseLobbyPort());open(s);choose(s,2);await s.ui().pendingInput();app._gameClock.captureFrame();const pending=s.network.pumpState(),rejected=assert.rejects(pending,/다음 캡처 진행/u);await untilLobby(gate.entered);
    app._gameClock.captureFrame();gate.release();await rejected;assert.equal(s.ui().battleRequest(),null);assert.equal(s.ui().pendingPoll(),null);assert.equal(app._clientLocal.state().next[0],0);s.network.closeLobby();
});

test('대기실 UI의 반복 최종 종료는 같은 실제 IO/OS 반납 Promise를 반환한다',async(t)=>{
    const s=scene(t),app=s.app,gate=await gateLobbyAccept(s);app._gameData.setInt('lanLobbyPort',await chooseLobbyPort());open(s);choose(s,2);await s.ui().pendingInput();app._gameClock.captureFrame();const pending=s.network.pumpState();await untilLobby(gate.entered);
    const ui=s.ui(),closing=ui.dispose();assert.equal(ui.dispose(),closing);gate.release();assert.equal(await pending,false);await closing;assert.equal(ui.pendingPoll(),null);assert.equal(app._mainMenu.dialog,null);await s.finish();
});

test('대기실은 실제 State slot2에서 진행하지 않고 패킷 slot4에서 다음 Tick의 요청만 예약한다',async(t)=>{
    const s=scene(t),port=await chooseLobbyPort();s.app._gameData.setInt('lanLobbyPort',port);open(s);choose(s,2);await s.ui().pendingInput();
    const lobby=s.ui().current(),poll=lobby.pollIoAsync.bind(lobby),current=s.app._clientLocal.state().current[0];let calls=0; // 같은 실제 TCP Poll의 호출 위치만 관측하며 수신·성공 결과는 원래 본체가 결정한다.
    lobby.pollIoAsync=(...args)=>{calls++;return poll(...args);};s.app._gameClock.captureFrame();
    assert.equal(s.network.pollState(),false);assert.equal(calls,0);assert.equal(s.app._clientLocal.state().next[0],0);
    assert.equal(await s.network.pumpState(),false);assert.equal(calls,1);assert.equal(s.app._clientLocal.state().next[0],0);
    pressNative(s,'Start Battle',5);await s.ui().pendingInput();s.network.pollState();assert.equal(calls,1);assert.equal(s.app._clientLocal.state().next[0],0);
    await untilLobby(async()=>{await s.network.pumpState();return Boolean(s.ui().battleRequest());});
    assert.equal(s.app._clientLocal.state().next[0],7);assert.equal(s.app._clientLocal.state().current[0],current);assert.equal(s.app._clientLocal.state().phase[0],6); // 같은 slot4는 실제 다음 상태를 확정하지 않는다.
});

test('실제 두 Client의 Host/Join 명단은 같은 HTML을 유지하며 ACK/drain 뒤 next7과 소유 Zone을 한 번 인계한다',async(t)=>{
    const a=scene(t,12345,'Host'),b=scene(t,56789,'Peer'),port=await chooseLobbyPort();
    for(const s of [a,b]){s.app._gameData.setInt('lanLobbyPort',port);s.app._gameData.set('lanServerAddress','127.0.0.1');open(s);} // 같은 제어 포트와 실제 다른 광고 게임 포트를 명시한다.
    a.app._clientGameplay.gameServerPort().value=6801;b.app._clientGameplay.gameServerPort().value=6802;
    const aw=a.app._campaignWorld,bw=b.app._campaignWorld,players=a.app._clientPlayers.records().slice();choose(a,2);
    const pending=a.app.platform.extensions.invoke('input.pending',()=>assert.fail('실제 LAN 입력 대기 미연결'),a.app); // 실제 MOD·보호 포트·Host 입력의 같은 완료를 빌린다.
    assert.equal(pending,a.ui().pendingInput());assert.ok(pending?.then);await pending;assert.equal(a.app.platform.extensions.invoke('input.pending',()=>assert.fail('실제 LAN 입력 대기 미연결'),a.app),null);
    await shown(a);assert.deepEqual(a.app._mainMenu.dialog.buttons.map((button)=>button.command.argument),['5','6']);choose(b,3);
    await untilLobby(async()=>{await a.poll();await b.poll();return a.ui().current()?.participants().length===2&&b.ui().current()?.participants().length===2;});
    const dialog=a.app._mainMenu.dialog;await a.poll();assert.equal(a.app._mainMenu.dialog,dialog);assert.match(dialog.content.styleText,/2\. Peer 127\.0\.0\.1:6802/u);assert.match(b.app._mainMenu.dialog.content.styleText,/Waiting for host/u);
    pressNative(a,'Start Battle',5);assert.match(a.app._mainMenu.dialog.content.styleText,/Waiting for all players/u);assert.deepEqual(a.app._mainMenu.dialog.buttons.map((button)=>button.command.argument),['6']);assert.equal(a.ui().battleRequest(),null);await untilLobby(async()=>{await a.poll();await b.poll();return a.ui().battleRequest()&&b.ui().battleRequest();});
    const request=a.ui().battleRequest(),peer=b.ui().battleRequest(),local=a.app._clientLocal,state=local.state();assert.equal(state.next[0],7);assert.equal(state.next[31],6801);assert.ok(request.zoneToken);assert.equal(state.next[32],request.zoneToken);assert.equal(local.zonePending().value,1);assert.equal(local.zonePackets().acquire(request.zoneToken),request.zone);assert.equal(request.zone.length,157);assert.equal(peer.host,false);assert.equal(peer.gamePort,6801);assert.equal(peer.zone.length,0);assert.equal(b.app._clientLocal.zonePending().value,0);assert.equal(request.mods.config.packages.length,0);assert.equal(a.app._mainMenu.dialog,null);assert.equal(a.app._campaignWorld,aw);assert.equal(b.app._campaignWorld,bw);assert.deepEqual(a.app._clientPlayers.records(),players);
    await a.poll();await b.poll();assert.equal(a.ui().battleRequest(),request);assert.equal(local.zonePackets().size,1);assert.equal(a.opens(),1);assert.equal(b.opens(),1);
    await a.finish();await b.finish();assert.equal(local.zonePackets().size,0);assert.equal(state.next[0],0);
    const retry=scene(t,13579,'Retry');retry.app._gameData.setInt('lanLobbyPort',port);open(retry);choose(retry,2);await shown(retry);assert.ok(retry.ui().current());
});

test('대기실 취소/재호스트는 자기 창·소켓만 닫고 같은 Client 채널을 재사용한다',async(t)=>{
    const s=scene(t),app=s.app,port=await chooseLobbyPort();app._gameData.setInt('lanLobbyPort',port);open(s);choose(s,2);await shown(s);const first=app._mainMenu.dialog;pressNative(s,'Cancel',6);assert.equal(first.closed,true);assert.equal(app._mainMenu.dialog,null);assert.equal(s.ui().current(),null);assert.equal(app._clientLocal.state().next[0],0);
    open(s);choose(s,2);await shown(s);assert.ok(s.ui().current());assert.equal(s.opens(),1);app._openTell('Credits');const foreign=app._mainMenu.dialog;s.network.closeLobby();assert.equal(foreign.closed,false);assert.equal(app._mainMenu.dialog,foreign);
});

test('실제 bind 실패는 Back을 표시하며 같은 선택/포트의 후속 재시도를 성공으로 꾸미지 않는다',async(t)=>{
    // 두 장면에 같은 대기실 포트를 설정해 뒤에 여는 쪽의 bind가 실패하게 한다.
    const a=scene(t),b=scene(t,78901,'Second'),port=await chooseLobbyPort();for(const s of [a,b])s.app._gameData.setInt('lanLobbyPort',port);
    open(a);choose(a,2);await shown(a);open(b);choose(b,2);await shown(b);assert.equal(b.ui().current(),null);assert.deepEqual(b.app._mainMenu.dialog.buttons.map((button)=>button.command.argument),['1']);assert.match(b.app._mainMenu.dialog.content.styleText,/LAN/u);assert.equal(b.app._clientLocal.state().next[0],0);pressNative(b,'Back',1);assert.deepEqual(b.app._mainMenu.dialog.buttons.map((button)=>button.command.argument),['2','3','4','7','9','6']);await a.finish();choose(b,2);await shown(b);assert.ok(b.ui().current());
});

test('새 Fort 설치는 현재 대기실 창/소켓을 먼저 닫고 같은 포트로 다음 host를 열 수 있다',async(t)=>{
    const s=scene(t),app=s.app,port=await chooseLobbyPort();app._gameData.setInt('lanLobbyPort',port);open(s);choose(s,2);await shown(s);const dialog=app._mainMenu.dialog;app.platform.extensions.invoke('multiplayer.requestFort',()=>assert.fail('실제 Fort 요청 필요'),app,'NextLobby');s.installPoll();assert.equal(dialog.closed,true);assert.equal(s.ui().current(),null);acceptPlayerName(app,'NextHost');frame(app);open(s);choose(s,2);await shown(s);assert.ok(s.ui().current());assert.equal(s.opens(),1);
});

test('보호 채널 준비 중 최종 종료는 늦게 전달된 포트와 대기실을 끝까지 반납한다',async(t)=>{
    const s=scene(t);let release;const gate=new Promise((resolve)=>{release=resolve;}),deliver=s.host.lan.open;s.host.lan.open=async(token)=>{await gate;return deliver(token);};open(s);choose(s,2);await untilLobby(()=>s.app._view().location&&s.listeners.get('message')?.size);const closing=s.finish();release();await closing;assert.equal(s.app._mainMenu.dialog,null);assert.equal(s.app._campaignWorld,null);assert.equal(s.sessions.length,1); // 종료 결과는 실제 OS/세션 finish가 확인한다.
});

test('준비 중 취소 뒤 즉시 다시 Host를 선택하면 이전 준비가 새 화면/소켓을 덮어쓰지 않는다',async(t)=>{
    const s=scene(t),app=s.app,port=await chooseLobbyPort();let release;const gate=new Promise((resolve)=>{release=resolve;}),deliver=s.host.lan.open;s.host.lan.open=async(token)=>{await gate;return deliver(token);};app._gameData.setInt('lanLobbyPort',port);open(s);choose(s,2);await untilLobby(()=>s.listeners.get('message')?.size);s.network.closeLobby();open(s);choose(s,2);release();await shown(s);assert.ok(s.ui().current());assert.equal(s.ui().current().participants().length,1);assert.equal(s.opens(),1);assert.deepEqual(app._mainMenu.dialog.buttons.map((button)=>button.command.argument),['5','6']);
});

test('실제 상대 이탈은 현재 대기실 명단/화면을 갱신하고 join 실패는 Cancel만 남긴다',async(t)=>{
    const a=scene(t),b=scene(t,89012,'Leaver'),port=await chooseLobbyPort();for(const s of [a,b]){s.app._gameData.setInt('lanLobbyPort',port);s.app._gameData.set('lanServerAddress','127.0.0.1');open(s);} // 동일 제어 포트에서만 실제 두 끝을 연결한다.
    choose(a,2);await shown(a);choose(b,3);await untilLobby(async()=>{await a.poll();await b.poll();return a.ui().current()?.participants().length===2&&b.ui().current()?.participants().length===2;});await b.finish();await shown(a,()=>a.ui().current().participants().length===1);assert.doesNotMatch(a.app._mainMenu.dialog.content.styleText,/Leaver/u);await a.finish();
    const c=scene(t,90123,'NoHost');c.app._gameData.setInt('lanLobbyPort',port);c.app._gameData.set('lanServerAddress','127.0.0.1');open(c);choose(c,3);await shown(c,()=>c.ui().current()?.failed());assert.deepEqual(c.app._mainMenu.dialog.buttons.map((button)=>button.command.argument),['6']);assert.equal(c.app._clientLocal.state().next[0],0);
});

test('LAN 시작 예약 취소는 덮어쓴 다른 next7/Zone을 보존하고 자기 할당만 반납한다',async(t)=>{
    const s=scene(t),local=s.app._clientLocal,owner=new NetstormLanBattleRequest(local),other=local.zonePackets().adopt(new Uint8Array([9]));
    const request=owner.reserve({host:true,zone:new Uint8Array([1,2]),serverAddress:new Uint8Array(20),gamePort:6799},new Uint8Array([65,0]));assert.notEqual(request.zoneToken,other);local.state().next[32]=other;owner.cancel();assert.equal(local.state().next[0],7);assert.equal(local.state().next[32],other);assert.deepEqual(local.zonePackets().acquire(other),new Uint8Array([9]));assert.throws(()=>local.zonePackets().acquire(request.zoneToken));local.zonePackets().release(other);local.state().next[0]=0;
});

test('실제 MOD 관리 저장소의 활성 정규화 사본/신뢰 원문은 CPP 구성과 같고 이후 설정과 독립이다',async(t)=>{
    const owner=manager(t),app={options:{fixedFrameMs:0},_mods:owner},vectors=JSON.parse(fs.readFileSync(new URL('../../shared/modding/lan-v1/conformance/config-vectors.json',import.meta.url),'utf8')),trusted={api:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js',import.meta.url),'utf8'),math:fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js',import.meta.url),'utf8')};
    await owner.load();const text=vectors.cases[1].normalizedPackages[0],pkg=JSON.parse(text);await owner.store.install(text);await owner.store.setEnabled(pkg.manifest.id,true);const snapshot=await freezeNetstormModLanSnapshot(app,()=>trusted),expected=freezeModLanSnapshot([{succeeded:true,normalized:text,package:pkg}],trusted);assert.deepEqual(snapshot,expected);await owner.store.setEnabled(pkg.manifest.id,false);assert.equal(snapshot.packages.length,1);const empty=await freezeNetstormModLanSnapshot(app,()=>assert.fail('빈 구성의 신뢰 자료 조회'));assert.equal(empty.packages.length,0);assert.equal(await freezeNetstormModLanSnapshot({options:{fixedFrameMs:25}}),null);
    owner.store.dispose();await assert.rejects(freezeNetstormModLanSnapshot(app),/수명|읽기/u);
});

test('제품 빌드는 LAN 구성에 고정된 CPP 신뢰 원문을 넣고 별도 Node/파일 API를 요구하지 않는다',()=>{
    const config=require('../webpack.config.js')({},{}),plugin=config.plugins.find((value)=>Object.hasOwn(value.definitions??{},'NETSTORM_LAN_TRUSTED_SOURCES')),sources=JSON.parse(plugin.definitions.NETSTORM_LAN_TRUSTED_SOURCES);
    assert.equal(sources.api,fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-api.js',import.meta.url),'utf8'));assert.equal(sources.math,fs.readFileSync(new URL('../../cpppj/assets/modding/v0/mod-math.js',import.meta.url),'utf8'));
});
