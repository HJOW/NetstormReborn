// 실제 Netstorm/편집 설치의 장기 물리와 보호 포트 프로토콜·OS TCP·Client 종료를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import path from 'node:path';
import fs from 'node:fs';
import {createRequire} from 'node:module';
import {MessageChannel} from 'node:worker_threads';
import {fileURLToPath} from 'node:url';
import {netstormEditorInstallScene} from './netstorm-editor-install-support.mjs';
import {createNetworkClientExtensions} from '../src/platform/network-client.js';
import {ClientLanConnectionGlobals} from '../src/network/client-lan-connection-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {createElectronPlatform} from '../src/platform/game-platform.js'; // 실제 종료/편집/네트워크 합성도 같은 앱에서 검사한다.
import {retireNetstormStateWorld} from '../../webpj/www/core/netstorm-state-world.js'; // 준비용 이전 World를 실제 반납 경계로 정리한다.
import {MemoryColorMapFiles} from '../../webpj/www/core/color-map-files.js'; // 표시 캐시는 기존 fixture와 동일한 실제 메모리 저장소를 사용한다.
import {AppState} from '../../webpj/www/netstorm.js'; // 실제 공유 프레임의 메인 메뉴/Guide 분기를 선택한다.
import {Settings} from '../../webpj/www/platform/settings.js'; // 음향 준비는 실제 기본 설정 owner를 읽는다.
import {prepareNativeFortState} from '../../webpj/www/editor/native-fort-state.js'; // 실제 일반 Fort 공통 준비로 World 없는 Client 물리를 만든다.
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js'; // 명시 검사 입력도 제품의 실제 섹션 순서를 쓴다.
import {InputCode} from '../../webpj/www/core/input-queue.js'; // 일반 입력의 실제 release 비트다.
// 실사용 main의 소켓/파일/worker를 같은 유계 검사 범위에서 빌린다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),{LocalRootService}=require('../main/local-root-service.js'),{ClientRootServerListFile}=require('../main/client-root-server-list.js'),{ClientPacketRecordFiles}=require('../main/client-packet-record.js');
// Node MessagePort 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port) { const listeners=new Map();return{on:(name,fn)=>{const wrapped=name==='message'?(data)=>fn({data}):fn;listeners.set(fn,wrapped);port.on(name,wrapped);},off:(name,fn)=>{port.off(name,listeners.get(fn));listeners.delete(fn);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 실제 시계 capture와 메시지/OS 콜백만 기한까지 진행한다.
async function until(read) { const end=performance.now()+15000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('자연 Client 실제 진행 기한 초과'); } // 각 순회에 실제 소켓/worker 콜백 기회를 준다.
// 실제 앱·기존 Fort 전체 설치·같은 파일/포트 장치를 준비하고 Player/Core 성공 비트는 직접 쓰지 않는다.
function scene(t,combined=false,{holdTcpEof=false}={}) {
    const eofReplies=[]; // 실제 main이 반환한 TCP EOF 응답만 시험이 해제할 때까지 보유한다.
    let records,list,deliver;const sessions=[],host={editorFiles:{root:()=>{throw new Error('실제 파일 장치 준비 전');}},savedState:{path:()=>{throw new Error('실제 저장 장치 준비 전');}},resetAll:()=>{throw new Error('선택하지 않은 초기화');},quit:()=>{throw new Error('선택하지 않은 창 종료');},display:{read:()=>({width:1280,height:720}),apply:()=>{throw new Error('선택하지 않은 화면 변경');}},storage:Object.fromEntries(['getItem','setItem','removeItem'].map((name)=>[name,()=>{throw new Error('선택하지 않은 저장 장치:'+name);}])),lan:{open:(token)=>deliver(token)},packetRecord:{open:(...args)=>records.open(...args),write:(...args)=>records.write(...args),close:(...args)=>records.close(...args)},rootServers:{load:()=>list.load(),save:(rows)=>list.save(rows)}},extensions=createNetworkClientExtensions(host),s=netstormEditorInstallScene(t,'TEST01',0,()=>{},{platform:combined?{...createElectronPlatform(host),createColorMapFiles:()=>new MemoryColorMapFiles()}:{kind:'electron',capabilities:{canQuit:true},extensions}}),{app}=s,view={crypto:globalThis.crypto,location:{origin:'netstorm-app://game'},listeners:new Set(),addEventListener:(_name,listener)=>view.listeners.add(listener),removeEventListener:(_name,listener)=>view.listeners.delete(listener)};app._root.ownerDocument.defaultView=view;records=new ClientPacketRecordFiles(s.metadataRoot);list=new ClientRootServerListFile(s.metadataRoot,fileURLToPath(new URL('../../originals/d',import.meta.url)));
    host.editorFiles=s.host.editorFiles;host.savedState=s.savedState; // 같은 fixture가 준비한 실제 보호 파일/저장 장치를 지연 소비자에 연결한다.
    deliver=async(token)=>{const {port1,port2}=new MessageChannel(),endpoint=mainPort(port1),send=endpoint.postMessage;endpoint.postMessage=(reply)=>{const result=reply.value;if(holdTcpEof&&reply.ok&&result?.count===-1&&result.error===0&&result.bytes instanceof Uint8Array&&result.bytes.length===0){eofReplies.push(()=>send(reply));return;}send(reply);};sessions.push(new LanSocketSession(endpoint));for(const listener of [...view.listeners])listener({source:view,origin:view.location.origin,data:{type:'netstorm:lan-port',token},ports:[port2]});}; // OS가 만든 EOF 응답의 전달만 늦추며 실제 소켓·패킷·접속 상태를 합성하지 않는다.
    const owner=app.platform.extensions.invoke('client.ready',()=>assert.fail('실제 Client ready 누락'),app),unsupported=()=>{throw new Error('이 검사에서 선택하지 않은 실제 메타 UI');},ui=Object.fromEntries(['progress','request','processState','tell','refreshInfo','recreateHud','battleState','chatReceive'].map((name)=>[name,unsupported]));
    // 지연한 실제 응답을 원래 순서로 해제하며 이후 EOF는 즉시 전달한다.
    const releaseTcpEof=()=>{holdTcpEof=false;for(const send of eofReplies.splice(0))send();};
    return{...s,host,owner,view,ui,pendingTcpEof:()=>eofReplies.length,releaseTcpEof,step:(runtime)=>{app._gameClock.captureFrame();runtime.pump();},finish:async()=>{releaseTcpEof();await owner.dispose();await Promise.all(sessions.map((session)=>session.dispose()));records.dispose();}};
}

// 서로 다른 실제 TCP/UDP 임시 포트를 예약·반납한 뒤 제품 worker를 시작한다.
async function runningRoot(s) {
    const tcp=new RootSocketDevice(),udp=new RootSocketDevice();
    assert.equal(await tcp.listen(0),true);const address=tcp.localAddress(),port=address[2]<<8|address[3];tcp.close();await tcp.waitClosed();
    assert.equal(await udp.openDatagram(0),true);const datagram=udp.localAddress(),broadcastPort=datagram[2]<<8|datagram[3];udp.close();await udp.waitClosed();
    const service=new LocalRootService({userRoot:s.metadataRoot,setupFile:fileURLToPath(new URL('../../webpj/www/data/d/setup.cfg',import.meta.url)),moduleDirectory:path.dirname(process.execPath),warning:(message)=>{throw new Error('실제 Root 경고:'+JSON.stringify(message));}});
    assert.equal((await service.start({port,broadcastPort})).phase,'running');return{service,port,broadcastPort};
}

// 준비용 World만 실제 반납하고 같은 Client의 slot2/4·진행 Gump·시계를 프레임에 사용한다. Canvas/rAF 출력만 관찰한다.
function prepareNetworkFrames(s,root) {
    const app=s.app,events=[];retireNetstormStateWorld(app);app._canvas={};app._render=()=>events.push('그리기');app._startFrameLoop=()=>{};
    const recount=app._clientSoundPlayer.recount.bind(app._clientSoundPlayer);app._clientSoundPlayer.recount=()=>{events.push('소리');return recount();};
    app._gameData.setInt('rootServerBroadcastPort',root.broadcastPort);s.owner.interpretOptions();
    const ui={...s.ui,progress:(text)=>{events.push(text);app._showMissionLoading(text,app._clientGump.mapView());},localServerExists:()=>root.service.status().phase==='running'};
    let stamp=0;return{events,ui,frame:()=>app._onFrame(stamp+=25)}; // 입력 시각만 제어하며 게임 시계/난수와 접속 성공은 제품이 결정한다.
}

test('자연 Client의 실제 앱 slot2/4는 검색34→35→Root66h→36/TCP11을 같은 Raw 확정으로 잇는다',async(t)=>{
    const s=scene(t,true),root=await runningRoot(s),frames=prepareNetworkFrames(s,root),app=s.app;
    try {
        const driver=await s.owner.activateState(frames.ui),runtime=await s.owner.ensureMeta(),state=app._clientLocal.state(),players=app._clientPlayers.records().slice(),core=app._clientCoreData.current,known=app._clientGameplay.player.playerKnown;
        assert.equal(await s.owner.activateState(frames.ui),driver);assert.throws(()=>runtime.pump(),/pumpAsync/u);
        // 잘못된 비동기 owner 검사는 현재 연결/난수에 접근하기 전에 TCP/UDP 양쪽에서 거부한다.
        const count=app._clientConnections.bindings.size,random=app._clientRandom.crt.state;
        await assert.rejects(runtime.sharedNetwork().tcp.pollAsync(()=>null,async()=>{}),/동기/u);await assert.rejects(runtime.sharedNetwork().udp.pollAsync(()=>null,async()=>{}),/동기/u);
        assert.equal(app._clientConnections.bindings.size,count);assert.equal(app._clientRandom.crt.state,random);
        state.next[0]=34;assert.equal(await frames.frame(),true);assert.equal(state.phase[0],35);assert.equal(state.old[0],34);
        await until(async()=>{assert.equal(await frames.frame(),true);return state.phase[0]===36;});
        assert.equal(state.old[0],35);assert.equal(state.next[0],26);assert.equal(state.current[0],0);assert.equal(runtime.sharedNetwork().udp.isOpen(),false);
        await until(()=>runtime.sharedNetwork().tcp.status(11)>0);
        assert.equal(runtime.sendRootLogin(11),true);
        await until(async()=>{app._gameClock.captureFrame();await runtime.pumpAsync();return app._clientLocal.metaRefresh().value>0;});
        assert.ok(fs.existsSync(path.join(s.metadataRoot,'Saves','!rootservers.dat')));
        assert.deepEqual(app._clientPlayers.records(),players);assert.equal(app._clientCoreData.current,core);assert.equal(app._clientGameplay.player.playerKnown,known);
        assert.ok(frames.events.includes('Local TCP/IP server found.'));assert.equal(driver.pending(),null);
        await s.owner.dispose();assert.equal(app._clientConnections.bindings.size,0);
    }finally{await s.finish();await root.service.stop();}
});

test('실제 수신 Run/Node 깊이를 보유한 동안 종료 준비는 Raw 복귀만 기다리고 앱 프레임과 순환 대기하지 않는다',async(t)=>{
    const s=scene(t,true),root=await runningRoot(s),frames=prepareNetworkFrames(s,root),app=s.app;let release;
    const gate=new Promise((resolve)=>{release=resolve;});
    try {
        await s.owner.activateState(frames.ui);const runtime=await s.owner.ensureMeta(),connect=runtime.connect.bind(runtime),state=app._clientLocal.state();
        // 실제 OS 접속 결과를 그대로 보유하고 완료 시점만 늦춰 수신/종료의 경쟁을 만든다.
        runtime.connect=async(...args)=>{const result=await connect(...args);await gate;return result;};
        state.next[0]=34;await frames.frame();let pending;
        await until(()=>{if(!pending){const frame=frames.frame();if(frame?.then){pending=frame;frame.then(()=>{pending=null;});}}return state.current[0]===36;});
        const incoming=[...app._clientConnections.bindings.values()].find((binding)=>binding.node.depth>0);assert.ok(incoming);assert.equal(state.phase[0],35);assert.equal(state.next[0],0);
        assert.throws(()=>s.owner.dispose(),/callback/u);app._hostQuitPending=true;
        const closing=app.platform.extensions.invoke('client.prepareQuit',()=>assert.fail('실제 종료 준비 없음'),app);let done=false;closing.then(()=>{done=true;});await new Promise(setImmediate);assert.equal(done,false);
        release();await closing;assert.equal(done,true);assert.equal(app._clientConnections.bindings.size,0);assert.equal(state.phase[0],36);
        // 실제 destroy의 마지막 취소 경계를 호출하되 fixture의 장기 화면 정리는 기존 after 훅에 맡긴다.
        app._cancelStateFrame();await pending;app._hostQuitPending=false;
    }finally{release();await s.finish();await root.service.stop();}
});

test('Raw 상태 대기 중 Client 최종 반납은 실제 OS/팔레트 완료를 기다리고 이전 상태를 확정하지 않는다',async(t)=>{
    const s=scene(t,true),root=await runningRoot(s),frames=prepareNetworkFrames(s,root),app=s.app;let release;
    const gate=new Promise((resolve)=>{release=resolve;});
    try {
        const driver=await s.owner.activateState(frames.ui),client=s.owner.client(),palette=client.changeFortPalette,state=app._clientLocal.state(),phase=state.phase.slice();let selected=false;
        // 실제 팔레트 적용 결과를 바꾸지 않고 완료 시점만 지연한다.
        client.changeFortPalette=()=>{const result=palette();selected=true;return gate.then(()=>result);};
        state.next[0]=34;app._gameClock.captureFrame();const polling=driver.poll().catch((error)=>error);
        await until(()=>selected);assert.equal(state.current[0],34);assert.deepEqual(state.phase,phase);
        const closing=s.owner.dispose();let done=false;closing.then(()=>{done=true;});await new Promise(setImmediate);assert.equal(done,false);
        release();assert.match((await polling).message,/반납/u);await closing;
        assert.equal(done,true);assert.deepEqual(state.phase,phase);assert.equal(state.current[0],34);assert.equal(state.immediate[0],0);assert.equal(app._clientConnections.bindings.size,0);
        assert.throws(()=>driver.pending(),/반납/u);
    }finally{release();await s.finish();await root.service.stop();}
});

test('자연 Client의 Player/Core/표·프레임/CRT/87BYTE는 복제 없이 유지되고 생성/조회가 IO·난수를 실행하지 않는다',async(t)=>{
    const s=scene(t),{app,owner}=s;try{const client=owner.client(),random=app._clientRandom.crt.state,frame=app._gameClock.time();assert.ok(app._clientConnections instanceof ClientLanConnectionGlobals);assert.ok(app._clientNsInfo instanceof ClientLanNsInfoGlobals);assert.equal(client.playerRecords(),app._clientPlayers);assert.equal(client.coreDataGlobals(),app._clientCoreData);assert.equal(client.gameplayGlobals(),app._clientGameplay);assert.equal(client.connectionGlobals(),app._clientConnections);assert.equal(client.localStateGlobals(),app._clientLocal);assert.equal(client.nsInfoGlobals(),app._clientNsInfo);assert.equal(client.packetDelays().wall(),frame.wall);assert.equal(app._clientRandom.crt.state,random);assert.equal(fs.existsSync(path.join(s.metadataRoot,'Diagnostics')),false);const first=owner.ensureMeta(s.ui);assert.equal(owner.ensureMeta(s.ui),first);const runtime=await first;assert.equal(await owner.ensureMeta(s.ui),runtime);assert.equal(runtime.options,app._clientGameplay.battleOptionsOwner());assert.equal(runtime.sharedNetwork().tcp.registry,app._clientConnections);assert.equal(app._clientRandom.crt.state,random);assert.equal(s.view.listeners.size,0);owner.packetRecord().requested=7;app._gameData.setInt('lag',2);owner.interpretOptions();assert.equal(owner.packetRecord().requested,0);assert.deepEqual(client.packetDelays().distribution,[0,0,0,0,1,-1]);}finally{await s.finish();}
});

test('실제 앱 Client는 같은 메타 TCP10으로 내장 Root 요청/수신·현재 FILE·Source 반납을 수행한다',async(t)=>{
    const s=scene(t),{app,owner}=s,service=new LocalRootService({userRoot:s.metadataRoot,setupFile:fileURLToPath(new URL('../../webpj/www/data/d/setup.cfg',import.meta.url)),moduleDirectory:path.dirname(process.execPath),warning:(message)=>{throw new Error("실제 Root 경고:"+JSON.stringify(message));}}),probe=new RootSocketDevice(),datagram=new RootSocketDevice();try{assert.equal(await probe.listen(0),true);const addr=probe.localAddress(),port=addr[2]<<8|addr[3];probe.close();await probe.waitClosed();assert.equal(await datagram.openDatagram(0),true);const udp=datagram.localAddress(),broadcastPort=udp[2]<<8|udp[3];datagram.close();await datagram.waitClosed();assert.equal((await service.start({port,broadcastPort})).phase,'running');const runtime=await owner.ensureMeta(s.ui),players=app._clientPlayers.records().slice(),known=app._clientGameplay.player.playerKnown,server=app._clientGameplay.server().value,core=app._clientCoreData.current;assert.ok(core instanceof Uint8Array);const client=owner.client(),clear=client.clearMetaZoneRecords;client.clearMetaZoneRecords=()=>{assert.throws(()=>owner.dispose(),/callback/u);clear();};owner.packetRecord().open('natural-client.packet');assert.equal(await runtime.connect('127.0.0.1',port,0),true);await until(()=>{s.step(runtime);return runtime.sharedNetwork().tcp.status(10)>0;});const node=runtime.sharedNetwork().tcp.connection(10);assert.equal(app._clientConnections.packetSources().resolve(node).device,runtime);assert.equal(runtime.sendRootLogin(10),true);await until(()=>{s.step(runtime);return app._clientLocal.metaRefresh().value>0;});assert.deepEqual(app._clientPlayers.records(),players);assert.equal(app._clientGameplay.player.playerKnown,known);assert.equal(app._clientGameplay.server().value,server);assert.equal(app._clientCoreData.current,core);await owner.dispose();assert.equal(app._clientConnections.bindings.size,0);assert.throws(()=>owner.client(),/반납/u);assert.throws(()=>client.localStateGlobals(),/반납/u);assert.ok(fs.readFileSync(path.join(s.metadataRoot,'Diagnostics','natural-client.packet')).length>21);assert.ok(fs.existsSync(path.join(s.metadataRoot,'Saves','!rootservers.dat')));}finally{probe.close();datagram.close();await s.finish();await service.stop();}
});

test('자연 Client 폐기는 진행 중 보호 포트 인계가 실제 완료·반납될 때까지 기다리며 새 Runtime을 공개하지 않는다',async(t)=>{
    const s=scene(t),original=s.host.lan.open;let release;const wait=new Promise((resolve)=>{release=resolve;});s.host.lan.open=async(token)=>{await wait;return original(token);};const pending=s.owner.ensureMeta(s.ui).catch((error)=>error),closing=s.owner.dispose();let done=false;closing.then(()=>{done=true;});await new Promise(setImmediate);assert.equal(done,false);release();assert.match((await pending).message,/포트 준비/u);await closing;assert.equal(s.app._clientConnections.bindings.size,0);assert.equal(s.app._clientConnections.executionLedger().read().count,0);assert.equal(s.view.listeners.size,0);assert.throws(()=>s.owner.ensureMeta(s.ui),/반납/u);await s.finish();
});

test('자연 Client의26은 실제 Chat/Core/언어/이름의1Ch를 보내고 worker의1Dh를 같은 subscriber/28 경계로 받는다',async(t)=>{
    const s=scene(t,true),root=await runningRoot(s),frames=prepareNetworkFrames(s,root),app=s.app,sent=[];
    try {
        const client=s.owner.client(),state=app._clientLocal.state(),record=s.owner.packetRecord(),write=record.write.bind(record),known=app._clientGameplay.player.playerKnown;
        record.write=(outgoing,node,packet,length)=>{if(outgoing&&packet[1]===0x1c)sent.push(packet.slice(0,length));return write(outgoing,node,packet,length);}; // 실제 송신 기록만 관찰하며 wire/observer를 바꾸지 않는다.
        app._clientSubscriber.handle().fill(0);app._clientSubscriber.handle().set(new TextEncoder().encode('E1734Local'));
        app._gameData.language='korean';app._clientNsInfo.passedDiags=0;
        const driver=await s.owner.activateState(frames.ui),runtime=await s.owner.ensureMeta(),chat=client.chatManagerGlobals().current().value;
        assert.equal(await runtime.connect('127.0.0.1',root.port,1),true);await until(()=>runtime.sharedNetwork().tcp.status(11)>0);
        state.next[0]=26;state.next[0x34/4]=0x1201;state.next[0x48/4]=0x12345678;state.next[0x4c/4]=0x9abc;
        app._gameClock.captureFrame();await driver.poll();assert.equal(state.phase[0],27);assert.equal(state.old[0],26);assert.equal(state.next[0],0);
        assert.notEqual(client.chatManagerGlobals().current().value,chat);assert.equal(client.currentLanguage(),7);
        assert.equal(sent.length,1);const packet=sent[0],view=new DataView(packet.buffer,packet.byteOffset,packet.byteLength);
        assert.deepEqual([...packet.subarray(0,11)],[1,28,57,0,10,0,78,0,78,0,7]);assert.equal(view.getUint32(11,true),0xffffffff);assert.equal(packet[19],1);assert.equal(view.getUint32(20,true),0x12345678);assert.equal(view.getUint16(24,true),0x9abc);
        assert.equal(view.getUint32(15,true),0);assert.equal(view.getUint32(37,true),0xa00);assert.equal(view.getUint32(41,true),0);assert.equal(packet[45],11);assert.equal(new TextDecoder().decode(packet.subarray(46)), 'E1734Local\0');
        assert.deepEqual(packet.subarray(26,36),client.coreDataGlobals().read(client.gameplayGlobals().player,0).subarray(0,10));
        // 아직 없는28 부모를 성공으로 대체하지 않는다. 실제 응답의 선행 쓰기와 이전27을 그대로 관측한다.
        await assert.rejects(until(async()=>{app._gameClock.captureFrame();await runtime.pumpAsync();return false;}),/현재 CS의 실제 할당 물리 미등록/u); // EL-9-56: 28은 실제 연결 본문이며 State19가 준비하는 CS가 없는 이 장면은 그 첫 CS 조회에서 멈춘다.
        assert.equal(state.current[0],28);assert.equal(state.phase[0],27);assert.equal(state.current[0x38/4],1);assert.notEqual(app._clientSubscriber.mySubscriber().value,0);
        assert.equal(driver.pending(),null);assert.equal(app._clientGameplay.player.playerKnown,known);
    }finally{await s.finish();await root.service.stop();}
});

test('실제 Root21→22→23/0Fh→24→25→26/1Ch→27은 같은 Client의 두 TCP와 현재 서버 행을 사용한다',async(t)=>{
    const s=scene(t,true,{holdTcpEof:true}),root=await runningRoot(s),frames=prepareNetworkFrames(s,root),app=s.app,phases=[];
    try {
        const driver=await s.owner.activateState(frames.ui),runtime=await s.owner.ensureMeta(),state=app._clientLocal.state();
        app._clientSubscriber.handle().fill(0);app._clientSubscriber.handle().set(new TextEncoder().encode('E1734Root'));
        app._clientNsInfo.loadServerNames(new TextEncoder().encode('127.0.0.1:'+root.port+';E1734Root;0\n'));
        state.next[0]=21;state.next[0x44/4]=0;
        await assert.rejects(until(async()=>{app._gameClock.captureFrame();await driver.poll();phases.push(state.phase[0]);await runtime.pumpAsync();return false;}),/현재 CS의 실제 할당 물리 미등록/u); // 28은 실제 연결 본문이며 State19가 준비하는 CS가 없는 이 장면은 그 첫 CS 조회에서 멈춘다. (EL-9-56)
        assert.ok(phases.includes(21));assert.ok(phases.includes(23));assert.ok(phases.includes(25));assert.ok(phases.includes(27));
        assert.equal(state.phase[0],27);assert.equal(state.old[0],26);assert.equal(state.current[0],28);assert.equal(state.current[0x38/4],1);
        const tcp=runtime.sharedNetwork().tcp,challenge=tcp.connection(11),current=state.current.slice();assert.equal(tcp.isOpen(11),true);
        // State28 본문은 이 시험의 범위 밖이므로 중단된 Challenge 응답을 재생하지 않고 Root의 실제 Poll만 진행한다.
        const pollRoot=()=>{app._gameClock.captureFrame();tcp.beginPoll();try{tcp.receiveOne(10);}finally{tcp.endPoll();}};
        // 로그인 완료와 TCP EOF 수신은 별개다. 실제 EOF를 보유한 상태에서도 Challenge까지 진입함을 확인한다.
        await until(()=>{pollRoot();return s.pendingTcpEof()>0;});
        assert.equal(tcp.isOpen(10),true);assert.equal(tcp.connection(11),challenge);
        s.releaseTcpEof();
        // EOF 전달 뒤 실제 네트워크 Poll로 Root 노드가 정리될 때까지 기다린다. 고정 지연이나 강제 close로 대신하지 않는다.
        await until(()=>{pollRoot();return !tcp.hasConnection(10);});
        assert.equal(tcp.isOpen(10),false);assert.equal(tcp.isOpen(11),true);assert.equal(tcp.connection(11),challenge);assert.deepEqual(state.current,current);
        assert.ok(fs.existsSync(path.join(s.metadataRoot,'Saves','!rootservers.dat')));assert.ok(frames.events.includes('Contacting Root Server.'));assert.ok(frames.events.includes('Contacting Challenge Server.'));
    }finally{await s.finish();await root.service.stop();}
});

test('실제 메타 실패20의 다음3은 일반 Fort/Native 메뉴로 인계되고 다음 프레임4까지 같은 상태를 확정한다',async(t)=>{
    const s=scene(t,true),root=await runningRoot(s),frames=prepareNetworkFrames(s,root),app=s.app;
    try {
        const driver=await s.owner.activateState(frames.ui),runtime=await s.owner.ensureMeta(),state=app._clientLocal.state(),cs=s.owner.client().challengeGlobals();
        assert.equal(cs,app._clientChallenge);assert.equal(cs.current,0);assert.equal(cs.geometry().initialized,0);assert.equal(cs.prepare(),true);const csBytes=cs.bytes(),geometry=cs.geometry();csBytes[100]=77; // CS 할당과 메타 표시 활성화는 별개다.
        const projection=cs.projection(),camera=projection.camera;cs.geometryMode=7;cs.zoneGlyphType=160;camera.height=1.1;projection.calibrated=17;
        const arrayToken=cs.allocateArray(8),array=cs.arrayBytes(arrayToken);array.fill(0xa5);array[7]=91;assert.equal(arrayToken,1);assert.notEqual(array.buffer,csBytes.buffer); // 같은 번호라도 CS와 가변 배열의 실제 할당은 독립이다.
        const imageHeader=new Uint8Array(20);cs.convertImage(imageHeader,{width:2,height:2,pixels:Uint8Array.of(0,7,7,0)},true);const shapeToken=new DataView(imageHeader.buffer).getUint32(4,true),shape=cs.arrayBytes(shapeToken);cs.islandAnimatorType=63;cs.cameraAnimatorType=64; // 실제 owner의 이미지/현재 TYPE만 준비하며 메타 장면을 합성하지 않는다.
        cs.participant(4)[0x64]=1;cs.participant(4).set(new TextEncoder().encode('Current CS\0'),0x26);const participantName=cs.participantNameBytes(4);assert.equal(cs.findParticipantBySubscriber(0),0);assert.equal(cs.freeBattleSlots(0),8); // 실제 장기 owner의 읽기 뷰/조회만 검사하며 참가자 입장 성공을 만들지 않는다.
        app._gameData.set('intro',1);app._gameData.set('WelcomeGiven',1);app._state=AppState.MAIN_MENU;
        assert.equal(await runtime.connect('127.0.0.1',root.port,1),true);await until(()=>runtime.sharedNetwork().tcp.status(11)>0);
        state.next[0]=20;await frames.frame();assert.equal(state.phase[0],20);assert.equal(state.next[0],3);assert.equal(driver.destination(),3);
        await frames.frame();assert.equal(state.phase[0],3);assert.equal(state.old[0],20);assert.equal(state.next[0],4);assert.equal(app._campaignWorld,null);
        assert.equal(app._surfaceStorage.ownerMode.fort,true);assert.equal(Number(app._surfaceStorage.ownerMode.challenge),0);assert.equal(app._clientGameplay.world.editor,0);assert.equal(app._clientGameplay.player.fortMode,true);
        assert.equal(app._clientGameplay.server().value,true);assert.equal(app._clientGameplay.boss().value,true);assert.equal(runtime.sharedNetwork().tcp.isOpen(11),false);
        assert.equal(app._clientFort.current(),'');assert.equal(app._clientFort.pending(),'');assert.equal(driver.active(),false);
        await frames.frame();assert.equal(state.phase[0],4);assert.equal(state.old[0],3);assert.equal(state.next[0],0);assert.equal(driver.destination(),0);
        assert.equal(s.owner.client().challengeGlobals(),cs);assert.equal(cs.bytes(),csBytes);assert.equal(cs.geometry(),geometry);assert.equal(csBytes[100],77); // 일반 State 정리가 장기 CS를 재생성/Reset하지 않는다.
        assert.equal(cs.projection(),projection);assert.equal(projection.camera,camera);assert.equal(camera.height,Math.fround(1.1));assert.equal(projection.calibrated,17);assert.equal(cs.geometryMode,7);assert.equal(cs.zoneGlyphType,160);assert.equal(cs.participantNameBytes(4).buffer,participantName.buffer);assert.equal(cs.participantNameBytes(4).byteOffset,participantName.byteOffset);
        assert.equal(cs.arrayBytes(arrayToken),array);assert.equal(array[7],91); // 메타 실패·일반 메뉴 준비가 장기 가변 배열을 일괄 반납하지 않는다.
        assert.equal(cs.arrayBytes(shapeToken),shape);assert.equal(cs.islandAnimatorType,63);assert.equal(cs.cameraAnimatorType,64); // 같은 이미지 물리와 Rig TYPE도 일반 메뉴에서 보존한다.
        assert.equal(app.platform.extensions.invoke('state.poll',()=>assert.fail('실제 Poll 누락'),app),false);
        await app.platform.extensions.invoke('client.dispose',()=>assert.fail('실제 Client 반납 누락'),app);
        assert.throws(()=>cs.bytes(),/반납/u);
        assert.throws(()=>cs.arrayBytes(arrayToken),/반납/u);
        assert.throws(()=>cs.arrayBytes(shapeToken),/반납/u);assert.throws(()=>cs.cameraAnimatorType,/반납/u);
    }finally{await s.finish();await root.service.stop();}
});

test('자연 Client의 FortDescend는 World 없는 일반 Fort에서 같은 Template/지도를 쓰고 실제 Gump Route 뒤 snapshot을 선택한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);assert.equal(app._campaignWorld,null);assert.equal(app._clientGameplay.world.editor,0);assert.equal(app._surfaceStorage.ownerMode.fort,true);
        const templates=app._clientTemplates,storage=app._surfaceStorage,game=app._clientGameplay,local=app._clientLocal,records=new Uint8Array(120);records.set([2,1,3,4,5,6]);
        const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('Territory')]=records;templates.install(1,{sections,territory:records},'descend-test.fort');game.player.templateOwner=1;game.player.battleOwner=1;
        const islands=storage.islands,view=new DataView(islands.buffer,islands.byteOffset,islands.byteLength);assert.equal(s.owner.client().surfaceStorage().islands.records,islands);view.setUint32(0,1,true);view.setUint32(8,1,true);view.setUint32(12,0,true);islands[16]=0;storage.chunks.at(0,0).island=0;
        const state=local.state(),names=['old','phase','immediate','current','next'],before=names.map((name)=>state[name].slice()),input=app._clientGump.input(),route=input.route.bind(input),events=[];
        input.route=(...args)=>{events.push(args);return route(...args);}; // 실제 Route를 그대로 실행하며 사건 인자만 관측한다.
        const result=s.owner.client().prepareFortDescend(0,(slot)=>{assert.equal(slot,1);assert.deepEqual(events,[[0x02000003,0,0,true]]);assert.equal(templates.territory(1).bytes[1],5);assert.equal(storage.chunks.at(0,0).record[1],5);});
        assert.deepEqual([...result],[2,5,3,4,5,6]);assert.equal(local.battleTerritory().value,0);assert.equal(app._campaignWorld,null);assert.deepEqual(names.map((name)=>state[name]),before);
        assert.throws(()=>s.owner.prepareFortDescend(0),/snapshot.*미연결/u);assert.equal(events.length,2);assert.equal(templates.territory(1).bytes[1],5); // 누락된 마지막 장치는 지도/쓰기 뒤에서만 실패한다.
        await s.finish();assert.throws(()=>s.owner.prepareFortDescend(0,()=>{}),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client의 LAN 옵션 공장은 World 없이 같은 HUD/모달/serial 입력과 현재 이름을 빌리고 최종 반납에서 닫힌다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);assert.equal(app._campaignWorld,null);const ui=s.owner.multiplayerWindow(),root=app._clientGump,local=app._clientLocal.state(),before=local.next.slice(),actions=[],remembered=[];let fort='CurrentFort';
        assert.equal(s.owner.multiplayerWindow(),ui);const context={editor:{now:()=>app._gameClock.wallSeconds()},translate:(text)=>app._resources.translate(text),fortName:()=>fort,playerName:()=> 'Local Host',serverName:()=> '127.0.0.1',rememberFort:(name)=>remembered.push(name),action:(action)=>actions.push(action),special:()=>false};
        const token=s.owner.client().menu().showMultiplayerOptions(context),node=root.node(token);assert.equal(node.vtable,0x00515c88);assert.equal(node.command,61);assert.equal(node.parent,root.createState().entries[0]);assert.equal(root.node(node.entry).parent,0);assert.equal(root.node(node.arrows[3]).flags&1,0);assert.equal(root.lifetimeState().dialogs[root.lifetimeState().dialogCount-1],token);
        fort='NextFort';s.owner.client().menu().refreshMultiplayerOptions(token);assert.deepEqual(remembered,['CurrentFort','NextFort']);
        root.input().route(0x0200002c,root.node(node.arrows[1]).serial,17,true);assert.deepEqual(actions,[1]);assert.equal(node.flags&0x10004,0);
        root.input().route(0x0200002c,root.node(node.cancel).serial,17,true);assert.deepEqual(actions,[1,5]);assert.notEqual(node.flags&0x10000,0);root.lifetime().cleanup();assert.equal(root.node(token),null);ui.refresh(token);assert.equal(app._campaignWorld,null);assert.deepEqual(local.next,before);
        await s.finish();assert.throws(()=>ui.show(context),/반납/u);assert.throws(()=>s.owner.multiplayerWindow(),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client의 저장 가상 공장은 World 없이 현재 Pool을 읽고 반납 뒤 새 대여를 거부한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const storage=app._surfaceStorage,body=s.owner.client().createFortSaveVirtual(),sid=storage.pool.allocate(),raw=storage.pool.allocated(sid);new DataView(raw.buffer,raw.byteOffset,4).setUint32(0,0x501dd0,true);raw[10]=70;raw[11]=0xa4;
        assert.equal(app._campaignWorld,null);assert.equal(body.hasLevel(sid),1);assert.equal(body.level(sid),5);raw[11]=0xc4;assert.equal(body.level(sid),6);assert.equal(app._campaignWorld,null);storage.pool.release(sid);
        await s.finish();assert.throws(()=>s.owner.createFortSaveVirtual(),/반납/u);assert.throws(()=>s.owner.client(),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client의 NoWorld State와 저장 stream은 같은 Template를 빌리고 현재 선택 뒤 원래 반환에 쓴다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=Uint8Array.of(1,2,3,4,5,6);templates.install(1,{sections},'native-state.fort');const client=s.owner.client(),before=app._clientLocal.state().next.slice(),state=client.getFortTemplateState(1);assert.equal(state.length,28);assert.deepEqual([...state.subarray(0,8)],[1,2,3,4,5,6,0,0]);assert.equal(templates.state(1).position,28);assert.equal(app._campaignWorld,null);
        const streams=client.createFortSnapshotStreams(),token=streams.remember(templates.selectSection(1,'State',true));streams.write(token,Uint8Array.of(9,8));streams.create(1,streams.manager(1),'Temp');streams.write(token,Uint8Array.of(7,6));assert.deepEqual([...templates.state(1).bytes.subarray(0,8)],[9,8,7,6,5,6,0,0]);assert.deepEqual(app._clientLocal.state().next,before);assert.equal(app._campaignWorld,null);
        await s.finish();assert.throws(()=>client.getFortTemplateState(1),/반납/u);assert.throws(()=>client.createFortSnapshotStreams(),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 저장 cursor는 World 없이 현재 finder TYPE·선행 next와 같은 공간 해시를 빌린다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const storage=app._surfaceStorage,pool=storage.pool,client=s.owner.client(),game=app._clientGameplay,before=app._clientLocal.state().next.slice(),parent=pool.allocate(),first=pool.allocate(),second=pool.allocate(),raw=(sid)=>pool.allocated(sid),put=(sid,at,value)=>new DataView(raw(sid).buffer,raw(sid).byteOffset+at,2).setUint16(0,value,true);put(parent,6,first);put(first,4,second);put(second,4,0);raw(first)[10]=6;raw(second)[10]=7;game.finder.containedType=6;
        const content=client.createFortContentCursor(parent);assert.equal(content.current(),first);put(first,4,0);game.finder.containedType=7;content.next();assert.equal(content.current(),second);content.next();assert.equal(content.current(),0);assert.equal(storage.containedType,6);
        raw(first)[10]=82;const point=new DataView(raw(first).buffer,raw(first).byteOffset,50);point.setFloat32(14,16,true);point.setFloat32(18,17,true);storage.hash.setCell(0,16,17,first);const space=client.createFortChunkCursor({left:16,top:17,right:16,bottom:17});assert.equal(space.current(),first);space.next();assert.equal(space.current(),0);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);storage.hash.setCell(0,16,17,0);
        for(const sid of [parent,first,second])pool.release(sid); // 검사에서 할당한 세 슬롯만 실제 Pool에 반납한다.
        await s.finish();assert.throws(()=>client.createFortContentCursor(parent),/반납/u);assert.throws(()=>client.createFortChunkCursor({}),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client의 TypeNames 저장은 World 없이 현재 전체 TYPE와 같은 State를 쓰고 반납 뒤 거부한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28);state[17]=1;sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},'client-names.fort');app._clientGameplay.player.templateOwner=1;const client=s.owner.client(),before=app._clientLocal.state().next.slice();client.saveFortTypeNames(1);const names=templates.template(1).sections[SECTION_NAMES.indexOf('TypeNames')];assert.equal(names.length,1+app._surfaceStorage.types.length*4);assert.equal(names[0],app._surfaceStorage.types.length&255);assert.deepEqual(templates.state(1).bytes,state);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);
        await s.finish();assert.throws(()=>client.saveFortTypeNames(1),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client Native Deck은 같은 Player 블록과 금지표를 빌리고 NoWorld에서 현재 설정으로 갱신한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),players=app._clientPlayers,storage=app._surfaceStorage,game=app._clientGameplay,restrictions=new Uint32Array(256),body=client.createFortProductionDeck(restrictions),token=body.get(1),bytes=body.bytes(token),before=app._clientLocal.state().next.slice();assert.equal(bytes,players.productionDeckMemory().bytes(token));bytes.fill(0x5a);const fields=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);fields.setUint32(0x14c,0,true);fields.setUint32(0x150,0,true);body.append(token,100);body.activate(token,100);assert.equal(body.count(token),1);assert.equal(bytes[2],2);restrictions[100]=1;assert.equal(body.allowed(100),false);assert.equal(body.get(1),token);
        assert.equal(storage.postPopState.currentFactories().readCount(),0);game.fullDeck().value=0;app._gameData.set('getTeleportTechFree',1);restrictions[game.gameAux().freeTechnologyType]=1;body.refresh(1);assert.equal(body.get(1),token);assert.equal(body.bytes(token),bytes);assert.equal(body.count(token),1);assert.equal(bytes[0],game.gameAux().freeTechnologyType);assert.equal(bytes[2],1);assert.equal(fields.getUint32(0x150,true),1);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);assert.throws(()=>client.createFortProductionDeck(new Uint32Array(255)),/256DWORD/u);
        await s.finish();assert.throws(()=>client.createFortProductionDeck(restrictions),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client Deck 저장은 현재 무료 기술과 같은 블록을 고정 stream에 쓰고 최종 반납 뒤 거부한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28).fill(0x5a);sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},'client-deck.fort');const restrictions=new Uint32Array(256),deck=client.createFortProductionDeck(restrictions),token=deck.get(1),bytes=deck.bytes(token),before=app._clientLocal.state().next.slice();new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(0x14c,0,true);app._clientGameplay.fullDeck().value=0;app._gameData.set('getTeleportTechFree',1);restrictions[app._clientGameplay.gameAux().freeTechnologyType]=1;
        client.saveFortDeck(1,restrictions);assert.deepEqual([...templates.template(1).sections[SECTION_NAMES.indexOf('Deck')]],[1,app._clientGameplay.gameAux().freeTechnologyType,1,1,255]);assert.equal(deck.get(1),token);assert.equal(deck.bytes(token),bytes);assert.equal(bytes[4],0);assert.deepEqual(templates.state(1).bytes,state);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);
        await s.finish();assert.throws(()=>client.saveFortDeck(1,restrictions),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 기술 저장은 NoWorld의 현재 Player SID와 같은 Pool/TYPE를 사용하고 State를 보존한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),game=app._clientGameplay,storage=app._surfaceStorage,pool=storage.pool,players=app._clientPlayers,templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28).fill(0x5a);sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},'client-technology.fort');assert.equal(game.player.playerKnown,1);const fields=new DataView(players.records().buffer),at=game.player.battleOwner*180+0x9c,previous=fields.getUint32(at,true),parent=pool.allocate(),first=pool.allocate(),raw=(sid)=>pool.allocated(sid),kind=storage.types.findIndex((type,index)=>index>0&&!(type.flags1&0x23000)&&!type.contentListFlags&&!type.containerListFlags),before=app._clientLocal.state().next.slice();assert.ok(kind>0&&kind<256);raw(parent)[10]=kind;raw(first)[10]=game.finder.containedType;raw(first)[20]=4;new DataView(raw(parent).buffer,raw(parent).byteOffset+6,2).setUint16(0,first,true);new DataView(raw(first).buffer,raw(first).byteOffset+18,2).setUint16(0,kind,true);new DataView(raw(first).buffer,raw(first).byteOffset+4,2).setUint16(0,0,true);fields.setUint32(at,parent,true);
        client.saveFortTechnology(1);assert.deepEqual([...templates.template(1).sections[SECTION_NAMES.indexOf('Technology')]],[1,kind,4]);assert.deepEqual(templates.state(1).bytes,state);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);fields.setUint32(at,previous,true);pool.release(first);pool.release(parent);
        await s.finish();assert.throws(()=>client.saveFortTechnology(1),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client Core 갱신은 NoWorld에서 같은 현재 포인터와 기술/다이스를 사용하고 난수를 소비하지 않는다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),game=app._clientGameplay,storage=app._surfaceStorage,pool=storage.pool,players=app._clientPlayers,current=app._clientCoreData.current,original=current.slice(),fields=new DataView(players.records().buffer),at=game.player.battleOwner*180+0x9c,previous=fields.getUint32(at,true),parent=pool.allocate(),first=pool.allocate(),dais=pool.allocate(),raw=(sid)=>pool.allocated(sid),kind=storage.types.findIndex((type,index)=>index>0&&type.techBitIndex>=0&&type.techBitIndex<32),before=app._clientLocal.state().next.slice(),random=app._clientRandom.game.state;assert.equal(game.player.playerKnown,1);assert.ok(kind>0&&kind<256);raw(parent)[10]=50;raw(first)[10]=game.finder.containedType;raw(first)[20]=4;new DataView(raw(parent).buffer,raw(parent).byteOffset+6,2).setUint16(0,first,true);new DataView(raw(first).buffer,raw(first).byteOffset+18,2).setUint16(0,kind,true);new DataView(raw(first).buffer,raw(first).byteOffset+4,2).setUint16(0,0,true);fields.setUint32(at,parent,true);raw(dais)[10]=game.gameAux().daisType;raw(dais)[34]=game.player.battleOwner;const daisFields=new DataView(raw(dais).buffer,raw(dais).byteOffset,50);daisFields.setUint32(0,0x507950,true);daisFields.setUint32(36,120,true);assert.equal(client.createFortSaveVirtual().level(dais),3);current[5]=0;new DataView(current.buffer,current.byteOffset+6,4).setUint32(0,0xffffffff,true);
        client.refreshFortCore();assert.equal(app._clientCoreData.current,current);assert.equal(new DataView(current.buffer,current.byteOffset+6,4).getUint32(0,true),(1<<storage.types[kind].techBitIndex)>>>0);assert.equal(current[5],2);assert.equal(app._clientRandom.game.state,random);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);current.set(original);fields.setUint32(at,previous,true);
        for(const sid of [first,parent,dais])pool.release(sid); // 검사에서 추가한 세 실제 슬롯만 반납한다.
        await s.finish();assert.throws(()=>client.refreshFortCore(),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client CoreData는 NoWorld의 실제 모드로 같은 Core·seed·난수를 고정 stream에 저장한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),game=app._clientGameplay,templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28).fill(0x5a);sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},'client-core-data.fort');assert.equal(game.world.missionPost,false);assert.equal(app._campaignWorld,null);const current=app._clientCoreData.current,random=app._clientRandom,beforeRandom=[random.game.state,random.crt.state,random.gameMode,random.fortCoreSeed],before=app._clientLocal.state().next.slice();
        client.saveFortCoreData(1);const saved=templates.template(1).sections[SECTION_NAMES.indexOf('CoreData')];assert.equal(saved.length,276);assert.deepEqual(saved.subarray(0,10),current);assert.deepEqual(templates.state(1).bytes,state);assert.equal(app._clientCoreData.current,current);assert.equal(random.fortCoreSeed>>>16,beforeRandom[3]>>>16);assert.notEqual(random.fortCoreSeed&65535,0);assert.equal(random.gameMode,beforeRandom[2]);assert.deepEqual([...saved.subarray(10,12)],[random.fortCoreSeed&255,(random.fortCoreSeed>>>8)&255]);assert.equal(game.world.missionPost,false);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);
        await s.finish();assert.throws(()=>client.saveFortCoreData(1),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 객체/지형 저장은 NoWorld의 같은 Pool/Hash·섬/청크와 공유 직렬화 전역을 쓴다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),storage=app._surfaceStorage,game=app._clientGameplay,pool=storage.pool,templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28).fill(0x5a),records=new Uint8Array(120);state[17]=1;records[1]=1;sections[SECTION_NAMES.indexOf('State')]=state;sections[SECTION_NAMES.indexOf('Territory')]=records;templates.install(1,{sections},'client-objects.fort');assert.equal(storage.ownerMode.fort,true);assert.equal(game.world.editor,0);assert.equal(app._campaignWorld,null);const kind=storage.types.findIndex((type,index)=>index>6&&index!==game.gameAux().terrainType&&index!==game.gameAux().daisType&&index!==storage.links.bridgeType&&!(type.flags1&0x20000000)&&!(type.flags2&0x4000)),object=pool.allocate(),terrain=pool.allocate(),raw=(sid)=>pool.allocated(sid),point=(sid,at,value)=>new DataView(raw(sid).buffer,raw(sid).byteOffset+at,4).setFloat32(0,value,true);assert.ok(kind>6&&kind<256);raw(object)[10]=kind;raw(object)[34]=game.player.battleOwner;new DataView(raw(object).buffer,raw(object).byteOffset,4).setUint32(0,0x501dd0,true);new DataView(raw(object).buffer,raw(object).byteOffset+4,2).setUint16(0,0,true);point(object,14,1);point(object,18,1);raw(terrain)[10]=game.gameAux().terrainType;new DataView(raw(terrain).buffer,raw(terrain).byteOffset,4).setUint32(0,0x5070c0,true);new DataView(raw(terrain).buffer,raw(terrain).byteOffset+4,2).setUint16(0,0,true);point(terrain,14,1);point(terrain,18,1);
        const islandBytes=storage.islands.slice(),chunk=storage.chunks.at(0,0),oldIsland=chunk.island,oldRecord=chunk.record.slice(),surfaceHead=storage.hash.cell(0,1,1),objectHead=storage.hash.cell(1,0,0),before=app._clientLocal.state().next.slice(),random=app._clientRandom.game.state,islandFields=new DataView(storage.islands.buffer);storage.hash.setCell(0,1,1,terrain);storage.hash.setCell(1,0,0,object);islandFields.setUint32(0,1,true);islandFields.setUint32(8,1,true);islandFields.setUint32(12,game.player.battleOwner,true);storage.islands[16]=0;storage.islands[17]=game.player.battleOwner;chunk.island=0;chunk.record.set([7,9,11,13,15,17]);
        client.saveFortObjects(1);assert.deepEqual([...templates.template(1).sections[SECTION_NAMES.indexOf('Terr00')].subarray(0,6)],[2,99,1,0,0x11,kind]);assert.equal(templates.serializationGlobals.version,2);assert.equal(templates.serializationGlobals.scope,2);client.saveFortTerritory(1);assert.deepEqual([...templates.template(1).sections[SECTION_NAMES.indexOf('Territory')].subarray(0,6)],[7,9,11,13,15,17]);assert.deepEqual(templates.state(1).bytes,state);assert.equal(app._clientRandom.game.state,random);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);
        storage.hash.setCell(0,1,1,surfaceHead);storage.hash.setCell(1,0,0,objectHead);storage.islands.set(islandBytes);chunk.island=oldIsland;chunk.record.set(oldRecord);pool.release(object);pool.release(terrain);await s.finish();assert.throws(()=>client.saveFortObjects(1),/반납/u);assert.throws(()=>client.saveFortTerritory(1),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 저장 후단은 NoWorld의 실제 Guide/Mission과 장기 Badges 및 단일 게임 난수를 쓴다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28).fill(0x5a);sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},'client-tail.fort');const badges=client.fortBadges(),records=badges.records(),original=records.slice(),fields=new DataView(records.buffer),type=fields.getUint32(0,true);assert.equal(badges,app._clientFortBadges);assert.ok(type<255);
        for(let index=0;index<28;index++)fields.setUint32(index*220+216,0,true); // 같은 실제 장부에 검사 수량만 입력한다.
        fields.setUint32(216,2,true);const random=app._clientRandom.game,previous=random.state;client.saveFortMoney(1);const money=templates.template(1).sections[SECTION_NAMES.indexOf('Money')];assert.equal(money.length,4);const value=new DataView(money.buffer,money.byteOffset,4).getFloat32(0,true);assert.ok(value>=333&&value<=1342);assert.notEqual(random.state,previous);client.saveFortBadges(1);assert.deepEqual([...templates.template(1).sections[SECTION_NAMES.indexOf('Badges')]],[1,type,2]);assert.equal(client.fortBadges(),badges);
        app._clientGuide.begin('Tutorial1');const runtime=app._clientGuide.current().runtime,hooks=client.createFortMissionSaveHooks(),before=app._clientLocal.state().next.slice(),beforeRandom=random.state;assert.equal(hooks.current(),runtime.saveToken);client.saveFortMission(1);const mission=templates.template(1).sections[SECTION_NAMES.indexOf('Mission')],name=Uint8Array.from(runtime.init.name,(letter)=>letter.charCodeAt(0)&255),view=new DataView(mission.buffer,mission.byteOffset,mission.byteLength);assert.equal(view.getUint16(0,true),name.length);assert.deepEqual(mission.subarray(2,2+name.length),name);assert.equal(view.getUint32(2+name.length,true),runtime.state.sequence>>>0);assert.equal(view.getUint32(6+name.length,true),runtime.state.flags>>>0);assert.equal(app._clientGuide.current().runtime,runtime);assert.equal(random.state,beforeRandom);assert.deepEqual(templates.state(1).bytes,state);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,before);
        app._clientGuide.close();assert.equal(hooks.current(),0);assert.throws(()=>hooks.field(runtime.saveToken,0x58),/수명/u);client.saveFortMission(1);assert.equal(templates.template(1).sections[SECTION_NAMES.indexOf('Mission')].length,0);records.set(original);await s.finish();assert.throws(()=>client.saveFortMoney(1),/반납/u);assert.throws(()=>client.saveFortMission(1),/반납/u);assert.throws(()=>client.saveFortBadges(1),/반납/u);assert.throws(()=>hooks.current(),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 통지는 NoWorld의 같은 Template를 보호 IPC 파일에 저장하고 현재 옵션과 숨김 정책을 따른다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),templates=app._clientTemplates,sections=SECTION_NAMES.map(()=>new Uint8Array()),state=new Uint8Array(28).fill(0x5a),label='자연 통지.fort',name=Buffer.from(label).toString('latin1');sections[SECTION_NAMES.indexOf('State')]=state;templates.install(1,{sections},name);s.files.work.prepare(label,Buffer.alloc(4096,0xcc));const random=app._clientRandom.game.state,next=app._clientLocal.state().next.slice(),savedPolicy=client.readOnlyForts(),options=app._clientGameplay.battleOptionsOwner(),owner=app._clientGameplay.player.battleOwner,hidden=options[0x3e+owner];
        app._gameData.setInt('readOnlyForts',0);s.owner.interpretOptions();client.notifyFortTemplate(1);const saved=Buffer.from(s.files.work.read(label));assert.equal(saved.length,4096);assert.equal(saved[0],0x46);assert.deepEqual([...saved.subarray(6,34)],[...state]);assert.deepEqual(saved.subarray(-16),Buffer.alloc(16,0xcc));assert.equal(templates.currentSection(1),'Terr19');
        app._gameData.setInt('readOnlyForts',1);assert.equal(client.readOnlyForts(),0);app.platform.extensions.invoke('client.optionsInterpreted',()=>assert.fail('현재 옵션 해석 미연결'),app);assert.equal(client.readOnlyForts(),1);templates.state(1).bytes[0]=77;client.notifyFortTemplate(1);assert.deepEqual(Buffer.from(s.files.work.read(label)),saved);assert.equal(templates.currentSection(1),'Terr19');
        app._gameData.setInt('readOnlyForts',0);s.owner.interpretOptions();options[0x3e+owner]=1;client.notifyFortTemplate(1);assert.deepEqual(Buffer.from(s.files.work.read(label)),saved);options[0x3e+owner]=hidden;client.notifyFortTemplate(1);assert.equal(s.files.work.read(label)[6],77);
        templates.install(2,{sections},Buffer.from(path.join(s.sourceRoot,'d','TEST01.fort')).toString('latin1'));client.notifyFortTemplate(2);assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot,'d','TEST01.fort')),s.original);assert.equal(s.files.work.read('d/TEST01.fort')[0],0x46);assert.equal(templates.currentSection(2),'Terr19');templates.install(3,{sections},Buffer.from(path.join(s.base,'outside.fort')).toString('latin1'));assert.throws(()=>client.notifyFortTemplate(3),/경로|보호|루트|밖/u);assert.equal(fs.existsSync(path.join(s.base,'outside.fort')),false);assert.equal(app._campaignWorld,null);assert.equal(app._clientRandom.game.state,random);assert.deepEqual(app._clientLocal.state().next,next);app._gameData.setInt('readOnlyForts',savedPolicy|0);s.owner.interpretOptions();await s.finish();assert.throws(()=>client.notifyFortTemplate(1),/반납/u);assert.throws(()=>client.readOnlyForts(),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 전체 Native Fort 저장은 NoWorld의 같은 금지표/장부/난수와 보호 파일 및 재진입을 연결한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),templates=app._clientTemplates,game=app._clientGameplay,slot=game.player.templateOwner>>>0,restrictions=app._clientGuide.restrictions(),badges=client.fortBadges(),makeSections=()=>{const values=SECTION_NAMES.map(()=>new Uint8Array());values[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);values[SECTION_NAMES.indexOf('State')][17]=1;values[SECTION_NAMES.indexOf('Territory')]=new Uint8Array(120);return values;},sections=makeSections(),state=new Uint8Array(28);assert.ok(slot<9);assert.equal(app._surfaceStorage.ownerMode.fort,true);state[17]=1;sections[SECTION_NAMES.indexOf('State')]=state;sections[SECTION_NAMES.indexOf('Territory')]=new Uint8Array(120);templates.install(slot,{sections},'natural-full.fort');app._gameData.setInt('readOnlyForts',0);s.owner.interpretOptions();const random=app._clientRandom.game,before=random.state,next=app._clientLocal.state().next.slice();client.saveFortSnapshot(slot);const first=s.files.work.read('natural-full.fort');assert.equal(first[0],0x46);assert.equal(templates.template(slot).sections[SECTION_NAMES.indexOf('Money')].length,4);assert.ok(templates.template(slot).sections[SECTION_NAMES.indexOf('TypeNames')].length>0);assert.equal(templates.template(slot).sections[SECTION_NAMES.indexOf('Territory')].length,120);assert.notEqual(random.state,before);const after=random.state;client.saveCurrentFort(true);assert.notEqual(random.state,after);assert.equal(templates.currentSection(slot),'Terr19');assert.equal(app._clientGuide.restrictions(),restrictions);assert.equal(client.fortBadges(),badges);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,next);
        templates.install(slot,{sections:makeSections()},'../outside.fort');const failedRandom=random.state;assert.throws(()=>client.saveCurrentFort(false),/경로|밖|루트/u);assert.notEqual(random.state,failedRandom);assert.equal(templates.template(slot).sections[SECTION_NAMES.indexOf('Money')].length,4);assert.equal(templates.currentSection(slot),'Terr19');assert.equal(fs.existsSync(path.join(path.dirname(s.workRoot),'outside.fort')),false);templates.install(slot,{sections:makeSections()},'natural-retry.fort');client.saveCurrentFort(false);assert.equal(s.files.work.read('natural-retry.fort')[0],0x46);assert.equal(app._campaignWorld,null);assert.deepEqual(app._clientLocal.state().next,next);await s.finish();assert.throws(()=>client.saveFortSnapshot(slot),/반납/u);assert.throws(()=>client.saveCurrentFort(true),/반납/u);
    }finally{await s.finish();}
});

// 일반 입력의 release/선행 저장/이름 거부/직접1bh도 같은 실제 App/Client와 파일을 사용한다.
test('자연 Native Join 입력은 뗌에서 무효과이며 전체 저장 뒤 이름 거부와 Source 실패의 현재7을 보존한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try{
        prepareNativeFortState(false,s.context,s.devices);const templates=app._clientTemplates,storage=app._surfaceStorage,game=app._clientGameplay,local=app._clientLocal,slot=game.player.templateOwner>>>0,records=new Uint8Array(120);records.set([2,1,3,4,5,6]);
        const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);sections[SECTION_NAMES.indexOf('State')][17]=1;sections[SECTION_NAMES.indexOf('Territory')]=records;templates.install(slot,{sections,territory:records},'native-join-input.fort');game.player.battleOwner=1;app._gameData.setInt('readOnlyForts',0);s.owner.interpretOptions();
        const islands=storage.islands,view=new DataView(islands.buffer,islands.byteOffset,islands.byteLength);view.setUint32(0,1,true);view.setUint32(8,1,true);view.setUint32(12,0,true);islands[16]=0;storage.chunks.at(0,0).island=0;
        const command=local.joinTestBattleCommand().value,event={code:command,x:0,y:0},state=local.state(),before=local.blocks().map((words)=>words.slice()),random=app._clientRandom.game.state;let selected=0;
        const source=()=>{selected++;assert.equal(state.phase[0],29);assert.equal(state.current[0],7);assert.equal(state.current[31],game.gameServerPort().value);assert.equal(s.files.work.read('native-join-input.fort')[0],0x46);throw new Error('관측 Source 중단');}; // 실제 저장/현재7 뒤의 Source 선택 시점만 관측한다.
        assert.equal(s.owner.testBattleInput({...event,code:command|InputCode.release},source),true);assert.equal(s.owner.testBattleInput({...event,code:0x0200002a},source),false);assert.equal(s.files.work.read('native-join-input.fort'),null);assert.deepEqual(local.blocks(),before);assert.equal(app._clientRandom.game.state,random);
        app._clientSubscriber.handle().fill(0);app._clientSubscriber.handle().set(Buffer.from('visitor'));assert.equal(s.owner.testBattleInput(event,source),true);const file=s.files.work.read('native-join-input.fort');assert.equal(file[0],0x46);assert.equal(selected,0);assert.deepEqual(local.blocks(),before);assert.notEqual(app._clientRandom.game.state,random);assert.equal(app._campaignWorld,null);
        app._clientSubscriber.handle().fill(0);app._clientSubscriber.handle().set(Buffer.from('ZsImPsOn'));local.testBattleAddress().fill(0);local.testBattleAddress().set(Buffer.from('tcp,127.0.0.1:6799,c'));assert.throws(()=>s.owner.testBattleInput(event,source),/관측 Source 중단/u);assert.equal(selected,1);assert.equal(game.server().value,false);assert.equal(state.current[0],7);assert.equal(state.phase[0],29);assert.equal(app._campaignWorld,null);
        await s.finish();assert.throws(()=>s.owner.testBattleInput(event,source),/반납/u);assert.throws(()=>s.owner.joinNativeTestBattle(source),/반납/u);
    }finally{await s.finish();}
});

// 새 준비/전체 저장 API가 실제 같은 Client와 Gump·파일 owner를 선택하고 반납 뒤 실행을 거부한다.
test('자연 Client FortDescend 전체 저장은 실제 Route 뒤 같은 파일·35섹션을 저장하고 상태/World를 보존한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try{
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),templates=app._clientTemplates,storage=app._surfaceStorage,game=app._clientGameplay,slot=game.player.templateOwner>>>0,records=new Uint8Array(120);records.set([2,1,3,4,5,6]);
        const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);sections[SECTION_NAMES.indexOf('State')][17]=1;sections[SECTION_NAMES.indexOf('Territory')]=records;templates.install(slot,{sections,territory:records},'native-descend-full.fort');game.player.battleOwner=1;app._gameData.setInt('readOnlyForts',0);s.owner.interpretOptions();
        const islands=storage.islands,view=new DataView(islands.buffer,islands.byteOffset,islands.byteLength);view.setUint32(0,1,true);view.setUint32(8,1,true);view.setUint32(12,0,true);islands[16]=0;storage.chunks.at(0,0).island=0;
        const state=app._clientLocal.state(),names=['old','phase','immediate','current','next'],before=names.map((name)=>state[name].slice()),input=app._clientGump.input(),route=input.route.bind(input),events=[];
        input.route=(...args)=>{events.push(args);assert.equal(s.files.work.read('native-descend-full.fort'),null);return route(...args);}; // 실제 Route의 시점과 이후 실제 파일 생성만 관측한다.
        const result=client.prepareFortDescendSnapshot(0),file=s.files.work.read('native-descend-full.fort');assert.deepEqual([...result],[2,5,3,4,5,6]);assert.deepEqual(events,[[0x02000003,0,0,true]]);assert.equal(file[0],0x46);assert.equal(templates.template(slot).sections.length,SECTION_NAMES.length);assert.ok(templates.template(slot).sections[SECTION_NAMES.indexOf('TypeNames')].length>0);assert.equal(templates.template(slot).sections[SECTION_NAMES.indexOf('Money')].length,4);assert.equal(templates.template(slot).sections[SECTION_NAMES.indexOf('Territory')].length,120);assert.equal(app._campaignWorld,null);assert.deepEqual(names.map((name)=>state[name]),before);
        await s.finish();assert.throws(()=>client.prepareFortDescendSnapshot(0),/반납/u);
    }finally{await s.finish();}
});

test('자연 Client 현재 이름은 NoWorld의 같은 Native 저장/통지·설정/제목과 기본/원격 경로를 사용한다',async(t)=>{
    const s=scene(t,true),app=s.app;
    try {
        prepareNativeFortState(false,s.context,s.devices);const client=s.owner.client(),templates=app._clientTemplates,names=app._clientFort,game=app._clientGameplay,slot=game.player.templateOwner>>>0,pending=names.pendingBytes().slice(),next=app._clientLocal.state().next.slice();templates.clear(slot);const random=app._clientRandom.game,before=random.state;client.selectConfiguredNewFort();assert.equal(names.current(),app._gameData.pathSpec('newFort'));assert.equal(random.state,before);const remote=client.remoteFortPath(0xffffffff);assert.equal(remote,app._gameData.pathSpec('BattleFortSpec',names.current(),'-1'));
        const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=new Uint8Array(28);sections[SECTION_NAMES.indexOf('Territory')]=new Uint8Array(120);templates.install(slot,{sections},'d/Old.fort');const headers=new DataView(templates.headers().buffer);headers.setUint32(slot*20+8,1,true);headers.setUint32(slot*20+16,1,true);const dirty=names.catalogDirty().value;client.setCurrentFortName('NamedNative');assert.equal(app._clientFort,names);assert.equal(names.current(),'NamedNative');assert.equal(templates.name(slot),Buffer.from(app._gameData.pathSpec('fortSpec','NamedNative')).toString('latin1'));assert.equal(headers.getUint32(slot*20+8,true),0);assert.equal(app._gameData.get('lastMultiplayerFort'),'NamedNative');assert.notEqual(names.catalogDirty().value,dirty);assert.equal(templates.template(slot).sections[SECTION_NAMES.indexOf('Money')].length,4);assert.notEqual(random.state,before);assert.equal(app._campaignWorld,null);assert.deepEqual(names.pendingBytes(),pending);assert.deepEqual(app._clientLocal.state().next,next);await s.finish();assert.throws(()=>client.setCurrentFortName('After'),/반납/u);assert.throws(()=>client.selectConfiguredNewFort(),/반납/u);assert.throws(()=>client.remoteFortPath(2),/반납/u);
    }finally{await s.finish();}
});

test('메타27에서 실제 Guide의 다음7은 공유 앱의 같은 요청을 소비하고 내부 미션 World에 인계된다',async(t)=>{
    const s=scene(t,true),frames=prepareNetworkFrames(s,{broadcastPort:0,service:{status:()=>{throw new Error('선택하지 않은 Root 조회');}}}),app=s.app;
    try {
        const driver=await s.owner.activateState(frames.ui),state=app._clientLocal.state();app._state=AppState.MAIN_MENU;
        state.next[0]=27;app._gameClock.captureFrame();await driver.poll();
        app._clientGuide.begin('Tutorial1');app._clientGuide.run();app._clientGuide.run();
        const request=app._clientGuide.fortRequest(),guide=app._clientGuide.current();assert.equal(state.next[0],7);assert.equal(driver.destination(),7);assert.equal(request.consumed,false);
        await frames.frame();assert.equal(request.consumed,true);assert.equal(app._clientGuide.current().runtime,guide.runtime);assert.equal(app._clientGuide.current().script,guide.script);assert.ok(app._campaignWorld);assert.equal(app._campaignWorld.connecting,true);assert.equal(driver.active(),false);assert.equal(driver.destination(),0);
        assert.equal(state.phase[0],8);assert.equal(state.old[0],7);assert.equal(state.next[0],9);
    }finally{await s.finish();}
});

test('메타 메뉴 복귀는 실제 음향 준비 동안 next3을 보유하고 준비 뒤 Native 앞단을 한 번 실행한다',async(t)=>{
    const s=scene(t,true),frames=prepareNetworkFrames(s,{broadcastPort:0,service:{status:()=>{throw new Error('선택하지 않은 Root 조회');}}}),app=s.app;let release;
    const gate=new Promise((resolve)=>{release=resolve;});
    try {
        const driver=await s.owner.activateState(frames.ui),state=app._clientLocal.state(),prepare=app._prepareCampaignAudio.bind(app);let preparing,calls=0;
        app._gameData.set('intro',1);app._gameData.set('WelcomeGiven',1);state.next[0]=20;app._gameClock.captureFrame();await driver.poll();app._clientSoundPlayer=null;app._settings=new Settings(); // 저장 장치 없는 실행의 실제 메모리 기본값이다.
        app._prepareCampaignAudio=()=>{calls++;preparing=gate.then(prepare);return preparing;}; // 실제 비활성 음향 장치 생성은 유지하고 준비 시점만 지연한다.
        const poll=()=>app.platform.extensions.invoke('state.poll',()=>assert.fail('실제 Poll 누락'),app);
        assert.equal(poll(),true);assert.equal(poll(),true);assert.equal(calls,1);assert.equal(state.phase[0],20);assert.equal(state.next[0],3);assert.equal(state.current[0],0);
        release();await preparing;assert.ok(app._clientSoundPlayer);assert.equal(poll(),true);assert.equal(state.phase[0],3);assert.equal(state.next[0],4);assert.equal(poll(),true);assert.equal(state.phase[0],4);assert.equal(calls,1);
    }finally{release();await app.platform.extensions.invoke('client.dispose',()=>{},app);await s.finish();}
});

test('실제1Dh 버전 거부12는 같은 Raw 확정 뒤 메타 Poll 소유권을 반납하고 다음 예약을 합성하지 않는다',async(t)=>{
    const s=scene(t,true),frames=prepareNetworkFrames(s,{broadcastPort:0,service:{status:()=>{throw new Error('선택하지 않은 Root 조회');}}}),app=s.app;
    try {
        const driver=await s.owner.activateState(frames.ui),runtime=await s.owner.ensureMeta(),state=app._clientLocal.state();app._gameData.setInt('suppressVersionMessage',0);
        state.next[0]=23;app._gameClock.captureFrame();await driver.poll();
        runtime.dispatch.invokeDirect(0x1d,0,null,Buffer.from('011d0d000b004e000403020106','hex'));await driver.pending();
        assert.equal(state.phase[0],12);assert.equal(state.old[0],23);assert.equal(state.phase[14],0);assert.equal(state.next[0],0);assert.equal(app._clientSubscriber.mySubscriber().value,0x01020304);
        assert.ok(app._tellDialog);assert.equal(app._tellDialog.closed,false); // 실제 Native 버전 안내 창이 열려야 한다.
        assert.equal(driver.active(),false);assert.equal(driver.destination(),0);assert.equal(s.owner.pollState(),false);
        assert.equal(app.platform.extensions.invoke('state.poll',()=>assert.fail('실제 Poll 누락'),app),false);
    }finally{await s.finish();}
});

test('검색은 실제 Client CRT를 빌리고 설정 해석은 현재 NSInfo 포트를 갱신하며 누락 때 보존한다',async(t)=>{
    const s=scene(t),client=s.owner.client(),ns=s.app._clientNsInfo,data=s.app._gameData;try{
        assert.equal(client.randomGlobals(),s.app._clientRandom);const random=client.randomGlobals().crt,state=random.state;
        data.setInt('rootServerBroadcastPort',43210);s.owner.interpretOptions();assert.equal(ns.rootServerBroadcastPort,43210);assert.equal(random.state,state);
        data.setInt('rootServerBroadcastPort',-1);s.owner.interpretOptions();assert.equal(ns.rootServerBroadcastPort,-1);
        const read=data.readInt.bind(data);data.readInt=(key,current)=>key==='rootServerBroadcastPort'?{changed:false,value:current}:read(key,current);s.owner.interpretOptions();assert.equal(ns.rootServerBroadcastPort,-1);
        await s.owner.dispose();assert.throws(()=>client.randomGlobals(),/반납/u);
    }finally{await s.finish();}
});

test('검색 팔레트는 현재 Client 화면에 설정된 chalPal을 적용한다',async(t)=>{
    const s=scene(t),app=s.app,client=s.owner.client(),expected=app._gameData.pathSpec('chalPal'),transition=app._changeClientFortPalette.bind(app),names=[];try{
        app._changeClientFortPalette=(name)=>{names.push(name);return transition(name);};client.changeFortPalette();assert.deepEqual(names,[expected]);assert.ok(app._clientPaletteScreen.palette().some((value)=>value!==0));
    }finally{await s.finish();}
});

test('설정의 게임 포트는 실제 같은 DWORD에 signed 비트로 반영하고 누락 시 보존하며 소켓을 열지 않는다',async(t)=>{
    const s=scene(t),data=s.app._gameData,port=s.app._clientGameplay.gameServerPort(),before=s.app._clientRandom.crt.state;
    try{
        data.setInt('gameServerPort',60023);s.owner.interpretOptions();assert.equal(port.value,60023);
        data.setInt('gameServerPort',-1);s.owner.interpretOptions();assert.equal(port.value,0xffffffff);
        const read=data.readInt.bind(data);data.readInt=(key,current)=>key==='gameServerPort'?{changed:false,value:current}:read(key,current);
        s.owner.interpretOptions();assert.equal(port.value,0xffffffff);assert.equal(s.app._clientRandom.crt.state,before);assert.equal(s.view.listeners.size,0);
        assert.equal(s.owner.client().gameplayGlobals().gameServerPort(),port);
    }finally{await s.finish();}
});

test('동시 접속 옵션은 같은 Client bool에 비영을 반영하고 누락 시 보존하며 준비/난수를 실행하지 않는다',async(t)=>{
    const s=scene(t),data=s.app._gameData,local=s.app._clientLocal,random=s.app._clientRandom.crt.state;
    try{
        for(const [value,expected] of [[0,false],[1,true],[-1,true],[0,false]]){data.setInt('simulconnect',value);s.owner.interpretOptions();assert.equal(local.simulconnect().value,expected);} // C++ ReadInt 뒤 비0 bool 판정과 같은 장기 저장소를 확인한다.
        local.simulconnect().value=true;const read=data.readInt.bind(data);data.readInt=(key,current)=>key==='simulconnect'?{changed:false,value:current}:read(key,current);s.owner.interpretOptions();assert.equal(local.simulconnect().value,true);assert.equal(s.app._clientRandom.crt.state,random);assert.equal(s.view.listeners.size,0);
    }finally{await s.finish();}
});

// 설정 주소는 같은 Client 고정 배열에 쓰며 기존 꼬리와 누락 키를 보존한다.
test('테스트 전투 주소 옵션은 실제 Client BYTE 저장소를 갱신한다',async(t)=>{
    const s=scene(t),data=s.app._gameData,local=s.app._clientLocal,address=local.testBattleAddress(),random=s.app._clientRandom.crt.state;
    try {
        address.fill(0x7a);data.set('testBattleAddress','127.0.0.1');s.owner.interpretOptions();
        assert.equal(local.testBattleAddress(),address);assert.deepEqual([...address.slice(0,10)],[49,50,55,46,48,46,48,46,49,0]);assert.equal(address[10],0x7a);
        data.set('testBattleAddress','');s.owner.interpretOptions();assert.equal(address[0],0);assert.equal(address[1],50);
        const read=data.configuration.get.bind(data.configuration);data.configuration.get=(key)=>key==='testBattleAddress'?null:read(key);
        address[0]=81;s.owner.interpretOptions();assert.equal(address[0],81);assert.equal(s.app._clientRandom.crt.state,random);assert.equal(s.view.listeners.size,0);
    } finally { await s.finish(); }
});

// 제품 Client 송신은 준비된 같은 Runtime만 사용하고 미준비·종료 상태를 거절한다.
test('메타 송신은 현재 Client Runtime에만 전달하고 조회로 생성하지 않는다',async(t)=>{const s=scene(t);try{const writer=()=>{},bytes=Uint8Array.of(1,2,3);assert.throws(()=>s.owner.sendMetaStatus(writer),/미준비/u);assert.throws(()=>s.owner.sendMetaData(8,bytes,3),/미준비/u);const runtime=await s.owner.ensureMeta(s.ui),calls=[];runtime.sendMetaStatus=value=>{calls.push(['status',value]);return 7;};runtime.sendMetaData=(...args)=>{calls.push(['data',...args]);return 8;};assert.equal(s.owner.sendMetaStatus(writer),7);assert.equal(s.owner.sendMetaData(8,bytes,3),8);assert.deepEqual(calls,[['status',writer],['data',8,bytes,3]]);await s.owner.dispose();assert.throws(()=>s.owner.sendMetaStatus(writer),/반납/u);}finally{await s.finish();}});

// 메타 UI가 갱신을 별도로 제공하지 않아도 실제 Client HUD를 사용한다.
test('메타 Runtime의 기본 NSInfo 갱신은 같은 현재 HUD를 사용한다',async t=>{const s=scene(t);try{const {refreshInfo,...ui}=s.ui;assert.equal(typeof refreshInfo,'function');await s.owner.ensureMeta(ui);const app=s.app,token=app._clientNsInfo.current,node=app._clientGump.node(token);assert.ok(app._campaignProduction?.ui&&node);node.flags&=~1;s.owner.refreshNativePacketInfo();assert.equal(node.flags&1,1);}finally{await s.finish();}});

// 실제 메타 전송도 같은 26h 수신과 송신 관측을 장기 등록표에 설치한다.
test('메타 Runtime은 26h 실제 배치 수신기를 설치한다',async t=>{const s=scene(t);try{const runtime=await s.owner.ensureMeta(s.ui),entry=runtime.dispatch.snapshotReceiver(0x26);assert.equal(entry.nativeEntry,0x004b45a0);assert.equal(typeof runtime.dispatch.registration(0x26).packetObserver,'function');const packet=Uint8Array.of(1,0x26,9,0,0,0,0,80,60);entry.invoke(0,null,packet);assert.equal(s.owner.client().challengeGlobals().geometryMode,0);}finally{await s.finish();}});

// 현재 Player가 알려졌을 때만 준비 전 Form 호스트를 거부하고 존 기록을 건드리지 않는다.
test('메타 장면은 Form 호스트가 없는 World에서 부분 생성 전에 거부한다',async t=>{
 const s=scene(t),{app,owner}=s,client=owner.client();let old;
 try{const cs=client.challengeGlobals();cs.prepare(()=>{});old=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.battleOwner=1;
  app._campaignUserInput??={bindMetaPointer:()=>()=>{}}; // e2724(EL-9-63): 장면 준비가 실제 포인터 결선을 요구하므로 이 World 시험에는 해제 함수만 돌려주는 입력을 둔다.
  const local=client.localStateGlobals(),zones=local.metaZones().records,v=new DataView(zones.buffer,zones.byteOffset,zones.byteLength);v.setUint32(144,1,true);v.setUint32(288,2,true);v.setUint32(292,4,true);v.setUint32(296,17,true);client.nsInfoGlobals().zone=1;local.metaRefresh().value=1;client.gameplayGlobals().player.playerKnown=0;assert.doesNotThrow(()=>owner.buildMetaScene());client.gameplayGlobals().player.playerKnown=1;assert.throws(()=>owner.buildMetaScene(),/Form 호스트 미연결/u);assert.equal(v.getUint32(288+0x4c,true),0);assert.equal(local.metaRefresh().value,1);
 }finally{if(old!==undefined)app._surfaceStorage.ownerMode.challenge=old;await s.finish();}
});
