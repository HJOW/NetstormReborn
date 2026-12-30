// 사용자 홈 bootstrap/보호 요청과 실제 worker를 검사한다. 게임/GUI/외부 서버는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {rootChallengePacket,putRootField} from '../src/root/challenge-detail.js';
// 설치본의 실제 암호 setup을 읽기만 하고 같은 바이트로 작업본을 만든다.
const SETUP_FILE=fileURLToPath(new URL('../../webpj/www/data/d/setup.cfg',import.meta.url));
// main 내부 서비스/고정 연산과 실제 OS 소켓만 사용한다.
const require=createRequire(import.meta.url),{LocalRootService}=require('../main/local-root-service.js'),{makeLocalRootHandler}=require('../main/local-root-ipc.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// 별도 caller도 서비스의 실제 worker만 로컬 IPC로 확인한다.
const {findElectronRoot}=require('../main/root-presence.js');
// 각 프로토콜의 실제 bind0에서 고른 포트를 같은 다음 서버 입력으로 사용한다.
async function choosePort(udp=false) { const socket=new RootSocketDevice();assert.equal(await(udp?socket.openDatagram(0):socket.listen(0)),true);const address=socket.localAddress(),port=(address[2]<<8)|address[3];socket.close();await socket.waitClosed();return port; }
// 실제 종료를 기다린 뒤 검증한 검사 temp 루트만 반납한다.
function scene(t) { const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-root-service-')),user=path.join(root,'user'),notifications=[],service=new LocalRootService({userRoot:user,setupFile:SETUP_FILE,moduleDirectory:path.dirname(process.execPath),notify:(status)=>notifications.push(status)});t.after(async()=>{await service.stop();if(path.dirname(root)!==path.resolve(os.tmpdir())||!path.basename(root).startsWith('netstorm-root-service-'))throw new Error('서비스 검사 반납 경로');fs.rmSync(root,{recursive:true});});return{root,user,service,notifications}; }

test('생성/상태/잘못된 포트는 IO 없이 거부하고 main 절대 사용자 루트를 요구한다',async(t)=>{const s=scene(t);assert.equal(s.service.status().phase,'idle');assert.equal(fs.existsSync(s.user),false);await assert.rejects(()=>s.service.start({port:0,broadcastPort:1}),/포트/u);await assert.rejects(()=>s.service.start({port:1,broadcastPort:65536}),/포트/u);assert.equal(fs.existsSync(s.user),false);assert.throws(()=>new LocalRootService({userRoot:'.'}),/절대/u);await assert.rejects(()=>s.service.reset(),/실행 중/u);});

test('실제 서버 전용 user.cfg가 전역 옵션을 바꾸지 않고 유효 TCP/LAN 포트로 준비/반납된다',async(t)=>{const s=scene(t),port=await choosePort(),broadcastPort=await choosePort(true),options=Buffer.from('rootMode=0\r\nuseIPAsLanProtocol=0\r\nrootServerBasePort=1\r\n');fs.mkdirSync(path.join(s.user,'Saves'),{recursive:true});const optionFile=path.join(s.user,'Saves/options.cfg');fs.writeFileSync(optionFile,options);const status=await s.service.start({port,broadcastPort});assert.equal(status.phase,'running');assert.equal(status.port,port);assert.equal(status.modeFlags,14);assert.equal(Object.hasOwn(status,'logFile'),false);assert.equal(Object.hasOwn(status,'threadId'),false);assert.deepEqual(fs.readFileSync(optionFile),options);await assert.rejects(()=>s.service.start({port,broadcastPort}),/이미/u);assert.equal((await s.service.reset()).generation,2);assert.equal((await s.service.stop()).phase,'stopped');assert.deepEqual(fs.readdirSync(path.join(s.user,'Server')),[]);assert.deepEqual(fs.readFileSync(optionFile),options);});

test('사용자가 바꾼 자동 설정은 종료 뒤에도 보존하고 동일한 자기 파일만 제거한다',async(t)=>{const s=scene(t);await s.service.start({port:await choosePort(),broadcastPort:await choosePort(true)});const base=path.join(s.user,'Server'),session=path.join(base,fs.readdirSync(base).find((name)=>name.startsWith('session-'))),file=path.join(session,'d/user.cfg');fs.appendFileSync(file,'developerKept=1\r\n');const changed=fs.readFileSync(file);await s.service.stop();assert.deepEqual(fs.readFileSync(file),changed);assert.equal(fs.existsSync(path.join(session,'d/setup.cfg')),false);});

test('실제 bind 실패의 worker 반납 뒤 생성 설정만 정리하고 첫 오류를 보존한다',async(t)=>{const s=scene(t),blocker=new RootSocketDevice();assert.equal(await blocker.listen(0),true);const address=blocker.localAddress();try{await assert.rejects(async()=>s.service.start({port:(address[2]<<8)|address[3],broadcastPort:await choosePort(true)}),/listener/u);assert.equal(s.service.status().phase,'failed');assert.deepEqual(fs.readdirSync(path.join(s.user,'Server')),[]);assert.equal(blocker.isOpen(),true);}finally{blocker.close();await blocker.waitClosed();}});

test('LAN 서버를 먼저 시작한 뒤 같은 탐색 UDP 포트에 Client가 들어와 실제 Root 응답을 받는다',async(t)=>{
    const s=scene(t),port=await choosePort(),broadcastPort=await choosePort(true),client=new RootSocketDevice();try{assert.equal((await s.service.start({port,broadcastPort})).phase,'running');assert.equal(await client.openDatagram(broadcastPort,true),true,'서버 최초 bind 뒤 후발 Client의 UDP 공유');const target=new Uint8Array(20);target[0]=2;target[2]=broadcastPort>>>8;target[3]=broadcastPort;target.fill(255,4,8);assert.equal(await client.sendTo(Uint8Array.of(1,0x66,12,0,0,0,0,0,0,0,0,0),target),12);const input=new Uint8Array(64),source=new Uint8Array(20);await rootUntil(()=>{const count=client.receiveDatagram(input,source);return count===12&&input[1]===0x66&&new DataView(input.buffer).getUint32(4,true)===1;});assert.equal(new DataView(input.buffer).getUint32(8,true),port);assert.equal(source[2]<<8|source[3],broadcastPort);assert.equal(s.service.status().phase,'running');}finally{client.close();await client.waitClosed();await s.service.stop();}
});

// 보호 IPC가 잘못된 출처, 인수, 외부 주소, 배열을 서비스 생성 전에 거부하는지 확인한다.
test('보호 IPC는 출처/인수/추가 필드/외부 주소/배열을 실제 owner 생성 전에 거부한다',async()=>{let created=0;const failures=[],handler=makeLocalRootHandler({getService:()=>{created++;throw new Error('선택 금지');},isTrustedSender:(event)=>event.trusted===true,onError:(error)=>failures.push(error)});assert.equal((await handler({trusted:false},{op:'status'})).ok,false);assert.equal((await handler({trusted:true})).ok,false);for(const input of [[],{op:'start',port:1,broadcastPort:2,path:'C:\\x'},{op:'start',port:0,broadcastPort:2},{op:'start',port:1,broadcastPort:2,host:'8.8.8.8'},{op:'stop',extra:1},{op:'exec'}])assert.equal((await handler({trusted:true},input)).ok,false);assert.equal(created,0);assert.equal(failures.length,8);});

test('보호 IPC는 네 고정 연산의 실제 완료/오류만 같은 호출자에게 반환한다',async()=>{const calls=[],service={status:()=>({phase:'idle'}),start:async(input)=>{calls.push(input);return{phase:'running',port:input.port};},reset:async()=>{throw new Error('실제 reset 실패');},stop:async()=>({phase:'stopped'})},handler=makeLocalRootHandler({getService:()=>service,isTrustedSender:()=>true});assert.deepEqual(await handler({}, {op:'status'}),{ok:true,value:{phase:'idle'}});assert.deepEqual(await handler({}, {op:'start',port:6778,broadcastPort:6799}),{ok:true,value:{phase:'running',port:6778}});assert.equal(calls.length,1);assert.deepEqual(await handler({}, {op:'reset'}),{ok:false,error:'실제 reset 실패'});assert.deepEqual(await handler({}, {op:'stop'}),{ok:true,value:{phase:'stopped'}});});

// 실제 worker를 사용하는 독립 존재 조회와 서비스의 수명을 함께 확인한다.
test('내장 Root의 실제 시작/reset/종료와 독립 존재 조회가 같은 worker 수명을 따른다',async(t)=>{
    const s=scene(t);assert.equal(await findElectronRoot(s.user),false);
    await s.service.start({port:await choosePort(),broadcastPort:await choosePort(true)});assert.equal(await findElectronRoot(s.user),true);
    await s.service.reset();assert.equal(await findElectronRoot(s.user),true);
    await s.service.stop();assert.equal(await findElectronRoot(s.user),false);
});

test('존재 IPC 준비 중 stop한 서비스는 늦게 worker를 시작하지 않는다',async(t)=>{
    const s=scene(t),ports={port:await choosePort(),broadcastPort:await choosePort(true)},opening=s.service.start(ports); // listen이 끝나기 전 실제 종료를 요청한다.
    const rejected=assert.rejects(opening,/준비 중/u);await s.service.stop();await rejected;assert.equal(await findElectronRoot(s.user),false);assert.deepEqual(fs.readdirSync(path.join(s.user,'Server')),[]);
});

test('서로 다른 저장 프로필의 두 실제 worker는 공통 존재 IPC만 공유하고 독립적으로 반납된다',async(t)=>{
    const s=scene(t),shared=path.join(s.root,'shared'),secondUser=path.join(s.root,'second'),first=new LocalRootService({userRoot:s.user,presenceRoot:shared,setupFile:SETUP_FILE}),second=new LocalRootService({userRoot:secondUser,presenceRoot:shared,setupFile:SETUP_FILE}); // 파일/설정은 각각의 프로필에 남긴다.
    try{
        await first.start({port:await choosePort(),broadcastPort:await choosePort(true)});assert.equal(await findElectronRoot(shared),true);assert.equal(fs.existsSync(secondUser),false);
        await second.start({port:await choosePort(),broadcastPort:await choosePort(true)});await first.stop();assert.equal(await findElectronRoot(shared),true);assert.equal(second.status().phase,'running');
        await second.stop();assert.equal(await findElectronRoot(shared),false);assert.deepEqual(fs.readdirSync(path.join(s.user,'Server')),[]);assert.deepEqual(fs.readdirSync(path.join(secondUser,'Server')),[]);
    }finally{await first.stop();await second.stop();}
});

// 실제 OS 큐/원문 응답을 유한 시간 안에 조회한다.
async function rootUntil(readValue) { const end=performance.now()+15000;while(performance.now()<end){const value=readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 Root 로그인/목록 응답 기한 초과'); }
// 집합4h/개별 frame의 실제 선언 길이에서1Dh 성공 응답을 찾는다.
function loginResponse(bytes) { const scan=(first,last)=>{let offset=first;while(offset+4<=last){const length=bytes.readUInt16LE(offset+2);if(length<4)throw new Error('실제 Root frame 길이 오류');if(offset+length>last)return null;const type=bytes[offset+1];if(type===0x1d)return bytes.subarray(offset,offset+length);if(type===4){const found=scan(offset+4,offset+length);if(found)return found;}offset+=length;}return null;};return scan(0,bytes.length); }

test('실제 기본 설정/고정 owner는 두 TCP 참가자 로그인과 현재 목록 통계를 제공한다',async(t)=>{const s=scene(t),port=await choosePort(),peers=[],codec=new RootAddressCodec();await s.service.start({port,broadcastPort:await choosePort(true)});try{
    // 첫 참가자/기존 참가자가 있는 두 번째 로그인 모두 실제 pending 소켓 이전을 수행한다.
    for(let id=1;id<=2;id++){const socket=new RootSocketDevice();peers.push(socket);assert.equal(await socket.connectStream(codec.parse('tcp,127.0.0.1:'+port+',c')),true);const name=Buffer.from('Probe'+id),packet=rootChallengePacket(0x1c,47+name.length,47+name.length);packet.fill(0,4);putRootField(packet,4,10,2);putRootField(packet,6,71,2);putRootField(packet,11,100+id);packet[19]=1;packet[36]=10;packet[45]=name.length;packet.set(name,46);assert.equal(socket.send(packet),packet.length);const chunks=[];const reply=await rootUntil(()=>{const input=new Uint8Array(8192),count=socket.receive(input);if(count<0)throw new Error('로그인 응답 전 실제 EOF');if(count)chunks.push(input.slice(0,count));return loginResponse(Buffer.concat(chunks));});assert.equal(reply[12],1);assert.equal(reply.readUInt32LE(8),100+id);assert.equal(s.service.status().phase,'running');}
    const query=new RootSocketDevice();peers.push(query);assert.equal(await query.connectStream(codec.parse('tcp,127.0.0.1:'+port+',c')),true);const packet=rootChallengePacket(0x16,14,14);packet.fill(0,4);putRootField(packet,10,1);assert.equal(query.send(packet),14);const chunks=[];await rootUntil(()=>{const input=new Uint8Array(4096),count=query.receive(input);if(count<0)return true;if(count)chunks.push(input.slice(0,count));return false;});const response=Buffer.concat(chunks);assert.equal(response.length,23);assert.deepEqual([...response.subarray(20)],[1,2,10]);assert.equal(s.service.status().error,null);
// 열어 둔 시험 소켓을 모두 닫고 완료를 기다린 뒤 서버 서비스를 멈춘다.
}finally{for(const socket of peers)socket.close();await Promise.all(peers.map((socket)=>socket.waitClosed()));await s.service.stop();}});

// 실제 원문 LAN 유휴 exit1을 선택해 종료 신호/오류와 다음 실제 worker 재실행을 검증한다.
test('원문 서버 자체 exit 뒤 종료 코드를 보존하고 같은 서비스에서 새 worker로 다시 시작한다',async(t)=>{const s=scene(t),ports={port:await choosePort(),broadcastPort:await choosePort(true)};await s.service.start(ports);const base=path.join(s.user,'Server'),directory=path.join(base,fs.readdirSync(base).find((name)=>name.startsWith('session-'))),file=path.join(directory,'d/user.cfg');fs.writeFileSync(file,fs.readFileSync(file,'utf8').replace('rootServerShutdownTime=0','rootServerShutdownTime=1'));await s.service.reset();await rootUntil(()=>s.service.status().phase==='failed');assert.match(s.service.status().error,/종료 코드 1/u);const next=await s.service.start(ports);assert.equal(next.phase,'running');assert.equal(next.generation,1);assert.equal(next.error,null);assert.equal((await s.service.stop()).phase,'stopped');});
