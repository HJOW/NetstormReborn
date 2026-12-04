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
// 실사용 main의 소켓/파일/worker를 같은 유계 검사 범위에서 빌린다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js'),{LocalRootService}=require('../main/local-root-service.js'),{ClientRootServerListFile}=require('../main/client-root-server-list.js'),{ClientPacketRecordFiles}=require('../main/client-packet-record.js');
// Node MessagePort 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port) { const listeners=new Map();return{on:(name,fn)=>{const wrapped=name==='message'?(data)=>fn({data}):fn;listeners.set(fn,wrapped);port.on(name,wrapped);},off:(name,fn)=>{port.off(name,listeners.get(fn));listeners.delete(fn);},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// 실제 시계 capture와 메시지/OS 콜백만 기한까지 진행한다.
async function until(read) { const end=performance.now()+15000;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,3));}throw new Error('자연 Client 실제 진행 기한 초과'); } // 각 순회에 실제 소켓/worker 콜백 기회를 준다.
// 실제 앱·기존 Fort 전체 설치·같은 파일/포트 장치를 준비하고 Player/Core 성공 비트는 직접 쓰지 않는다.
function scene(t) {
    let records,list,deliver;const sessions=[],host={lan:{open:(token)=>deliver(token)},packetRecord:{open:(...args)=>records.open(...args),write:(...args)=>records.write(...args),close:(...args)=>records.close(...args)},rootServers:{load:()=>list.load(),save:(rows)=>list.save(rows)}},extensions=createNetworkClientExtensions(host),s=netstormEditorInstallScene(t,'TEST01',0,()=>{},{platform:{kind:'electron',capabilities:{canQuit:true},extensions}}),{app}=s,view={crypto:globalThis.crypto,location:{origin:'netstorm-app://game'},listeners:new Set(),addEventListener:(_name,listener)=>view.listeners.add(listener),removeEventListener:(_name,listener)=>view.listeners.delete(listener)};app._root.ownerDocument.defaultView=view;records=new ClientPacketRecordFiles(s.metadataRoot);list=new ClientRootServerListFile(s.metadataRoot,fileURLToPath(new URL('../../originals/d',import.meta.url)));
    deliver=async(token)=>{const {port1,port2}=new MessageChannel();sessions.push(new LanSocketSession(mainPort(port1)));for(const listener of [...view.listeners])listener({source:view,origin:view.location.origin,data:{type:'netstorm:lan-port',token},ports:[port2]});}; // 보호 인계 모양만 어댑트하며 실제 소켓 응답/접속 상태는 main이 결정한다.
    const owner=app.platform.extensions.invoke('client.ready',()=>assert.fail('실제 Client ready 누락'),app),unsupported=()=>{throw new Error('이 검사에서 선택하지 않은 실제 메타 UI');},ui=Object.fromEntries(['progress','request','processState','tell','refreshInfo','recreateHud','battleState','chatReceive'].map((name)=>[name,unsupported]));
    return{...s,host,owner,view,ui,step:(runtime)=>{app._gameClock.captureFrame();runtime.pump();},finish:async()=>{await owner.dispose();await Promise.all(sessions.map((session)=>session.dispose()));records.dispose();}};
}

test('자연 Client의 Player/Core/표·프레임/CRT/87BYTE는 복제 없이 유지되고 생성/조회가 IO·난수를 실행하지 않는다',async(t)=>{
    const s=scene(t),{app,owner}=s;try{const client=owner.client(),random=app._clientRandom.crt.state,frame=app._gameClock.time();assert.ok(app._clientConnections instanceof ClientLanConnectionGlobals);assert.ok(app._clientNsInfo instanceof ClientLanNsInfoGlobals);assert.equal(client.playerRecords(),app._clientPlayers);assert.equal(client.coreDataGlobals(),app._clientCoreData);assert.equal(client.gameplayGlobals(),app._clientGameplay);assert.equal(client.connectionGlobals(),app._clientConnections);assert.equal(client.localStateGlobals(),app._clientLocal);assert.equal(client.nsInfoGlobals(),app._clientNsInfo);assert.equal(client.packetDelays().wall(),frame.wall);assert.equal(app._clientRandom.crt.state,random);assert.equal(fs.existsSync(path.join(s.metadataRoot,'Diagnostics')),false);const first=owner.ensureMeta(s.ui);assert.equal(owner.ensureMeta(s.ui),first);const runtime=await first;assert.equal(await owner.ensureMeta(s.ui),runtime);assert.equal(runtime.options,app._clientGameplay.battleOptionsOwner());assert.equal(runtime.sharedNetwork().tcp.registry,app._clientConnections);assert.equal(app._clientRandom.crt.state,random);assert.equal(s.view.listeners.size,0);owner.packetRecord().requested=7;app._gameData.setInt('lag',2);owner.interpretOptions();assert.equal(owner.packetRecord().requested,0);assert.deepEqual(client.packetDelays().distribution,[0,0,0,0,1,-1]);}finally{await s.finish();}
});

test('실제 앱 Client는 같은 메타 TCP10으로 내장 Root 요청/수신·현재 FILE·Source 반납을 수행한다',async(t)=>{
    const s=scene(t),{app,owner}=s,service=new LocalRootService({userRoot:s.metadataRoot,setupFile:fileURLToPath(new URL('../../webpj/www/data/d/setup.cfg',import.meta.url)),moduleDirectory:path.dirname(process.execPath),warning:(message)=>{throw new Error("실제 Root 경고:"+JSON.stringify(message));}}),probe=new RootSocketDevice(),datagram=new RootSocketDevice();try{assert.equal(await probe.listen(0),true);const addr=probe.localAddress(),port=addr[2]<<8|addr[3];probe.close();await probe.waitClosed();assert.equal(await datagram.openDatagram(0),true);const udp=datagram.localAddress(),broadcastPort=udp[2]<<8|udp[3];datagram.close();await datagram.waitClosed();assert.equal((await service.start({port,broadcastPort})).phase,'running');const runtime=await owner.ensureMeta(s.ui),players=app._clientPlayers.records().slice(),known=app._clientGameplay.player.playerKnown,server=app._clientGameplay.server().value,core=app._clientCoreData.current;assert.ok(core instanceof Uint8Array);const client=owner.client(),clear=client.clearMetaZoneRecords;client.clearMetaZoneRecords=()=>{assert.throws(()=>owner.dispose(),/callback/u);clear();};owner.packetRecord().open('natural-client.packet');assert.equal(await runtime.connect('127.0.0.1',port,0),true);await until(()=>{s.step(runtime);return runtime.sharedNetwork().tcp.status(10)>0;});const node=runtime.sharedNetwork().tcp.connection(10);assert.equal(app._clientConnections.packetSources().resolve(node).device,runtime);assert.equal(runtime.sendRootLogin(10),true);await until(()=>{s.step(runtime);return app._clientLocal.metaRefresh().value>0;});assert.deepEqual(app._clientPlayers.records(),players);assert.equal(app._clientGameplay.player.playerKnown,known);assert.equal(app._clientGameplay.server().value,server);assert.equal(app._clientCoreData.current,core);await owner.dispose();assert.equal(app._clientConnections.bindings.size,0);assert.throws(()=>owner.client(),/반납/u);assert.throws(()=>client.localStateGlobals(),/반납/u);assert.ok(fs.readFileSync(path.join(s.metadataRoot,'Diagnostics','natural-client.packet')).length>21);assert.ok(fs.existsSync(path.join(s.metadataRoot,'Saves','!rootservers.dat')));}finally{probe.close();datagram.close();await s.finish();await service.stop();}
});

test('자연 Client 폐기는 진행 중 보호 포트 인계가 실제 완료·반납될 때까지 기다리며 새 Runtime을 공개하지 않는다',async(t)=>{
    const s=scene(t),original=s.host.lan.open;let release;const wait=new Promise((resolve)=>{release=resolve;});s.host.lan.open=async(token)=>{await wait;return original(token);};const pending=s.owner.ensureMeta(s.ui).catch((error)=>error),closing=s.owner.dispose();let done=false;closing.then(()=>{done=true;});await new Promise(setImmediate);assert.equal(done,false);release();assert.match((await pending).message,/포트 준비/u);await closing;assert.equal(s.app._clientConnections.bindings.size,0);assert.equal(s.app._clientConnections.executionLedger().read().count,0);assert.equal(s.view.listeners.size,0);assert.throws(()=>s.owner.ensureMeta(s.ui),/반납/u);await s.finish();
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
