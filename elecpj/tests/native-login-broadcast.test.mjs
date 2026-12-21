// CPP1528의 로그인/활동 방송 연결을 실제 Native owner/장기 방송 장치로 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {contentReplicationScene} from './content-replication-support.mjs';
import {GeneralBattleSessionLoginFront} from '../src/network/general-battle-session-login-front.js';
import {LocalMissionTransport} from '../../webpj/www/core/local-mission-transport.js';
import {bindInternalCampaignTransport} from '../../webpj/www/core/campaign-transport-services.js';
import {installClientPacketDefaults} from '../../webpj/www/core/client-campaign-transport.js';
import {installNativeConstructionPacketReceivers,bindNativeConstructionPacketReceiver} from '../src/network/native-construction-packet-receivers.js';
import {installNativeCarrierPacketReceivers,bindNativeCarrierPacketReceiver} from '../src/network/native-carrier-packet-receivers.js';
// 같은 실제 장기 방송을 실행하고 호출별 BYTE/동일성만 기록한다. 연결/성공 패킷은 만들지 않는다.
function observe(s){const calls=[],original=s.storage.broadcastAssetPacket.bind(s.storage);s.storage.broadcastAssetPacket=(packet)=>{calls.push(packet.slice());return original(packet);};return calls;}

test('Native Ready/Begin은 typed 송신 표 대신 실제 장기 Client 방송을 선택한다',(t)=>{
    const s=contentReplicationScene(t,true),calls=observe(s),front=new GeneralBattleSessionLoginFront(s.owner,{},s.session,{handle:'Broadcast'});t.after(()=>front.dispose());front.bindServer();
    s.owner.players[2*180+0x50]|=0x40;front.server.sendReady(0);front.timer.begin();
    assert.deepEqual(calls.map((packet)=>Array.from(packet)),[[1,0x6e,8,0,4,0,0,0],[1,0x6e,8,0,0,0,0,0x80]]);assert.equal(front.timer.state.begin,1);
});

test('Native 공개 Session heartbeat는 같은 현재 Login과 장기 Client 방송을 사용한다',async(t)=>{
    const s=contentReplicationScene(t,true,{prepare:false,localLogin:{configInt:(_key,fallback)=>fallback,initializeRenderer:()=>{},uiMode:()=>{},wallSeconds:()=>100,progress:()=>{},battlePalette:()=>{}}}),o=s.owner,calls=observe(s);
    const wire=new LocalMissionTransport(o.players,()=>o.core.processState.server,{now:()=>100,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{}},s.app._clientConnections),lease=wire.dispatch.registrations.bindSession(s.session),transport=bindInternalCampaignTransport(wire);transport.detachSession=()=>lease.detach();transport.callbacksActive=()=>wire.dispatch.registrations.connectionCallbackActive();
    // Native 공개 Session은 같은 실제 Client의 고정 F를 먼저 설치해야 한다. 더미 binder로 보호 검사를 우회하지 않는다.
    const client=s.app.platform.extensions.invoke('network.client',()=>{throw new Error('실제 Client 미연결');},s.app).client();installClientPacketDefaults(client,wire.dispatch);installNativeConstructionPacketReceivers(client,wire.dispatch);installNativeCarrierPacketReceivers(client,wire.dispatch);transport.bindConstructionPacketReceiver=(type)=>bindNativeConstructionPacketReceiver(wire.dispatch,type);transport.bindCarrierPacketReceiver=(type)=>bindNativeCarrierPacketReceiver(wire.dispatch,type);
    o.localStateGlobals.simulconnect().value=false;o.services.localLogin.transport=transport;t.after(()=>{lease.detach();wire.dispose();});await s.session.prepareLocalConnectionForState();s.session.sendConnectionHeartbeat(true);
    assert.deepEqual(calls.map((packet)=>Array.from(packet)),[[1,0x64,5,0,0]]);
});


test('Native 로그인 방송은 매 호출 mutable 사본을 만들어 장치 변경이 원래 바이트로 돌아오지 않는다',(t)=>{
    const s=contentReplicationScene(t,true),front=new GeneralBattleSessionLoginFront(s.owner,{},s.session,{handle:'Copy'}),seen=[],send=s.storage.broadcastAssetPacket.bind(s.storage);t.after(()=>front.dispose());front.bindServer();
    s.storage.broadcastAssetPacket=(packet)=>{seen.push(packet);packet[4]=0xa0+seen.length;return send(packet);}; // 실제 mutable 장치 경계의 명시 변경이며 원래 송신도 실행한다.
    const bytes=Uint8Array.of(1,0x6e,8,0,4,0,0,0),before=bytes.slice();front.server.hooks.broadcast(bytes);front.timer.hooks.broadcast(bytes);
    assert.deepEqual(bytes,before);assert.equal(seen.length,2);assert.notEqual(seen[0],bytes);assert.notEqual(seen[1],bytes);assert.notEqual(seen[0],seen[1]);assert.equal(seen[0][4],0xa1);assert.equal(seen[1][4],0xa2);
});

test('Native Begin 방송 장치의 예외는 원문 end0 접두 뒤 Begin1 전에 전달된다',(t)=>{
    const s=contentReplicationScene(t,true),front=new GeneralBattleSessionLoginFront(s.owner,{},s.session,{handle:'Prefix'});t.after(()=>front.dispose());front.timer.state.end=100;front.timer.state.begin=0;
    s.storage.broadcastAssetPacket=()=>{throw new Error('Native 방송 장치 실패');}; // 선택 장치의 실패 입력만 공급하고 타이머 상태는 원문이 계산한다.
    assert.throws(()=>front.timer.begin(),/Native 방송 장치 실패/u);assert.equal(front.timer.state.end,0);assert.equal(front.timer.state.begin,0);
});

test('반납된 Login 방송 callback은 장기 Source에 도달하기 전에 거절한다',(t)=>{
    const s=contentReplicationScene(t,true),calls=observe(s),front=new GeneralBattleSessionLoginFront(s.owner,{},s.session,{handle:'Retired'});front.bindServer();const send=front.server.hooks.broadcast;front.dispose();assert.throws(()=>send(Uint8Array.of(1,0x6e,8,0,0,0,0,0)),/반납한 Session Login/u);assert.deepEqual(calls,[]);
});
