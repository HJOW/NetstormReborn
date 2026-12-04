// 별도 R.exe/GUI 없이 앱 내부와 같은 실제 worker/번들·TCP/UDP/파일 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {RootAddressCodec} from '../src/root/address-codec.js';
// main 전용 실제 worker/controller·소켓 장치다.
const require=createRequire(import.meta.url),{RootWorkerController}=require('../main/root-worker-controller.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// 실제 OS 준비 상태만 유한 기한으로 기다린다.
async function until(readValue) { const end=performance.now()+15000;while(performance.now()<end){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('Root worker 실제 OS 준비 기한 초과'); }
// 실제 bind0에서 선택한 유효 UDP 포트를 반환하며 검사 원본 소켓은 즉시 반납한다.
async function udpPort() { const socket=new RootSocketDevice();assert.equal(await socket.openDatagram(0),true);const address=socket.localAddress(),port=(address[2]<<8)|address[3];socket.close();await socket.waitClosed();return port; }
// 새 검사 디렉터리/정해진 cfg만 소유하고 worker의 실제 종료 뒤에만 지운다.
async function scene(t,{basePort=65536,extra='',warning}={}) { const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-root-worker-')),user=path.join(root,'user'),notifications=[];fs.mkdirSync(path.join(root,'d'));fs.writeFileSync(path.join(root,'d/setup.cfg'),'clientadmin=Admin\r\nrootMode=1\r\nuseIPAsLanProtocol=1\r\nrootServerBasePort='+basePort+'\r\nrootServerBroadcastPort='+await udpPort()+'\r\nrootServerTraceLevel=0\r\n'+extra);const controller=new RootWorkerController({workingDirectory:root,userRoot:user,moduleDirectory:path.dirname(process.execPath),warning,notify:(status)=>notifications.push(status)});t.after(async()=>{await controller.stop();if(path.dirname(root)!==path.resolve(os.tmpdir())||!path.basename(root).startsWith('netstorm-root-worker-'))throw new Error('worker 검사 반납 경로');fs.rmSync(root,{recursive:true});});return{root,user,notifications,controller}; }

test('실제 worker 준비/TCP 접속·같은 owner reset·정상 종료와 사용자 로그를 확인한다',async(t)=>{const s=await scene(t),peer=new RootSocketDevice();assert.equal(s.controller.status().phase,'idle');assert.equal(fs.existsSync(s.user),false);const pending=s.controller.start();assert.equal(s.controller.status().phase,'starting');assert.throws(()=>s.controller.start(),/이미 실행/u);const first=await pending;assert.equal(first.phase,'running');assert.equal(first.modeFlags,14);assert.equal(first.challengeStateCount,2);assert.ok(first.port>0&&first.port<=65535);assert.match(path.basename(first.logFile),/^\d{14}\.log$/u);assert.equal(path.dirname(first.logFile),path.join(s.user,'logs'));try{assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+first.port+',c')),true);assert.equal(peer.send(Uint8Array.of(1,6,4,0)),4);const second=await s.controller.reset();assert.equal(second.threadId,first.threadId);assert.equal(second.generation,2);await until(()=>peer.receive(new Uint8Array(128))<0);assert.equal((await s.controller.stop()).phase,'stopped');assert.match(fs.readFileSync(first.logFile,'utf8'),/Netstorm Root Server 11\.01/u);assert.ok(s.notifications.some((value)=>value.phase==='resetting'));assert.throws(()=>s.controller.reset(),/실행 중/u);}finally{peer.close();await peer.waitClosed();}});

test('실제 TCP bind 실패는 준비 성공 없이 오류/로그와 worker 최종 반납으로 끝난다',async(t)=>{const blocker=new RootSocketDevice();assert.equal(await blocker.listen(0),true);const address=blocker.localAddress(),s=await scene(t,{basePort:(address[2]<<8)|address[3]});try{await assert.rejects(s.controller.start(),/listener/u);const ended=await s.controller.stop();assert.equal(ended.phase,'failed');assert.ok(!s.notifications.some((value)=>value.phase==='running'));assert.equal(blocker.isOpen(),true);const logs=fs.readdirSync(path.join(s.user,'logs'));assert.ok(logs.length>0);assert.match(fs.readFileSync(path.join(s.user,'logs',logs[0]),'utf8'),/Root worker 오류/u);}finally{blocker.close();await blocker.waitClosed();}});

test('실제 Config 진단은 parent의 완료를 동기로 기다리고 같은 사용자 HTML/스택을 남긴다',async(t)=>{const warnings=[],s=await scene(t,{extra:'chalServerBadVersionMessage="{&UNKNOWN\\Root#Value}"\r\n',warning:async(message)=>{warnings.push(message);await new Promise((resolve)=>setTimeout(resolve,5));}});const status=await s.controller.start();assert.equal(status.phase,'running');assert.ok(warnings.length>=1);assert.equal(warnings[0].title,'Assertion failed.');assert.match(warnings[0].message,/keyValue/u);assert.match(fs.readFileSync(path.join(s.user,'Diagnostics/assert.html'),'utf8'),/ZAssertion failed \(keyValue\)/u);assert.equal((await s.controller.stop()).phase,'stopped');});

test('시작 중 종료 요청은 준비 promise를 취소하고 실제 worker/소켓 반납을 기다린다',async(t)=>{const s=await scene(t),start=s.controller.start(),canceled=assert.rejects(start,/취소/u),ended=s.controller.stop();await canceled;assert.equal((await ended).phase,'stopped');assert.equal(s.controller.status().phase,'stopped');assert.ok(!s.notifications.some((value)=>value.phase==='running'));});

// 실제 무입력 select에 진입할 시간을 준 뒤 추가 peer/heartbeat 없이 제어 종료가 완료되는지 확인한다.
test('유휴 실제 worker는 stop 제어에서 현재 소켓 대기를 깨우고 추가 TCP 없이 종료한다',async(t)=>{
    const s=await scene(t),started=await s.controller.start();await new Promise((resolve)=>setTimeout(resolve,100));const stopping=s.controller.stop();let timer;
    const result=await Promise.race([stopping,new Promise((resolve)=>{timer=setTimeout(()=>resolve(null),10000);})]);clearTimeout(timer);
    if(result===null){ // 최초 실패 재현도 같은 실제 listener 이벤트로 정리해 다음 검사를60초 막지 않는다. 성공 판정에는 포함하지 않는다.
        const peer=new RootSocketDevice();try{await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+started.port+',c'));await stopping;}finally{peer.close();await peer.waitClosed();}
    }
    assert.ok(result,'실제 유휴 select 종료가 추가 TCP 없이10초 안에 복귀해야 합니다.');assert.equal(result.phase,'stopped');
});
