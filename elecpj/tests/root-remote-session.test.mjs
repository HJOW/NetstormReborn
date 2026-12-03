// 원격 세션의 실제 CPP30행/전체 버퍼·TCP EOF와 부분송신/현재 callback 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {RootRemoteCommandSession} from '../src/root/remote-command-session.js';
import {ROOT_REMOTE_COMMAND_EVENT as EVENT,ROOT_REMOTE_INVALID_SOCKET} from '../src/root/remote-command-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {RootNetworkSocketSet} from '../src/root/network-pump.js';

// 실제 메인 소켓은 검사 프로세스에서만 열며 renderer에 Node를 노출하지 않는다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 전체 원문 stdout/출처이며 빈 마지막 peer 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-remote-session-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-remote-session-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 실제 BYTE/NUL을 정규화 없이 비교한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 원문 logical 필드 순서이며 포인터 padding/플랫폼 fd 값은 비교하지 않는다.
function fields(s) { return[s.negotiation,s.subnegotiation,s.command,s.lineLength,s.outputLength,s.masking,s.maskCharacter,s.userData].join(','); }
// 실제 OS 준비 반환만 유한하게 기다린다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 원격 세션 OS 준비 기한 초과'); }
// CPP 순수 입력만 준비하며 실제 경계/붙이기는 제품 메서드다.
function pure(session,mode) { const s=session.state();if(mode===1){session.print(Buffer.from('one\0tail'));session.print('end');}if(mode===2||mode===3)return session.write(new Uint8Array(mode===2?4800:4801).fill(0x6d));if(mode===4){s.outputLength=4799;return session.write(Uint8Array.of(1,2));}if(mode===5||mode===6){s.outputLength=mode===5?0xffffffff:0x80000000;return session.write(mode===5?Uint8Array.of(7):new Uint8Array());}if(mode===7)session.print(Uint8Array.of(255,128));if(mode===8){s.output.set([1,2,3]);s.outputLength=2;s.userData=0xffffffffffffffffn;return session.write(s.output.subarray(0,3));} }
// 같은 실제 TCP/accept 소유권을 명시적으로 준비한다.
async function socketPair(t) { const listener=new RootSocketDevice(),peer=new RootSocketDevice(),devices=[listener,peer];t.after(async()=>{for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});assert.equal(await listener.listen(0),true);const local=listener.localAddress();assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+((local[2]<<8)|local[3])+',c')),true);const socket=await until(()=>{const result=listener.accept();if(result.result<0)throw new Error('실제 원격 accept 실패');return result.result===1&&result.device;});devices.push(socket);listener.close();return{socket,peer}; }
// 원문20BYTE 이하의 현재 입력이며 수신 큐 전체 도착을 실제로 확인한다.
function input(mode) { if(mode===1)return[97,8,66,13,10,0];if(mode===3)return[255,255,13];if(mode===4)return[255,251,1,88,13];if(mode===5)return[65,255,0,240,66,13];if(mode===6)return[255,0,250,65,13];if(mode===7)return[250,65,13];if(mode===8)return[255,65,13];if(mode===9)return[88,89,90,13];if(mode===10)return[88,13];if([11,12,17].includes(mode))return[88];if([13,16,19,20].includes(mode))return[];if(mode===14||mode===15)return[98,121,101,13];return[104,105,13]; }
// CPP와 같은 초기 현재 필드만 설정한다. Start가 남긴 협상/버퍼를 임의 초기화하지 않는다.
function prepare(s,mode) { if(mode===2){s.masking=2;s.maskCharacter=35;}if(mode===5)s.subnegotiation=1;if(mode===7)s.negotiation=2;if(mode===8)s.negotiation=1;if(mode===9||mode===10){s.line.fill(65);s.lineLength=mode===9?158:159;}if(mode===11)s.lineLength=0x80000000;if(mode===12)s.outputLength=4799;if(mode===13)s.outputLength=4801;if(mode===17)s.negotiation=3; }
// 실제 EOF까지 모든 수신 접두를 모으며 TCP packet 경계를 가정하지 않는다.
async function collect(socket) { const chunks=[];await until(()=>{const buffer=new Uint8Array(8192),count=socket.receive(buffer);if(count<0)return true;if(count)chunks.push(buffer.slice(0,count));return false;});return Buffer.concat(chunks); }

test('CPP 순수9·실제 TCP21의 모든 현재 필드/4800·160BYTE/이벤트·EOF가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,30);
    // 실제 현재 입력과 원문 본문만 사용하고 출력/행 tail을 정규화하지 않는다.
    for(const row of rows){const mode=Number(row[1]),session=new RootRemoteCommandSession(),s=session.state(),events=[];let pair,result,status='ok';if(row[0]==='tcp'){pair=await socketPair(t);if(mode===18){Object.assign(s,{negotiation:1,subnegotiation:2,command:77,masking:9,maskCharacter:35,userData:0xffffffffffffffffn,lineLength:159,outputLength:4799});s.output.fill(0x6d);s.line.fill(0x3c);}session.start(pair.socket,async(event,selected,line)=>{events.push(event+'\t'+hex(line));if(event===EVENT.Line&&mode===15)await selected.end();return !(event===EVENT.Line&&(mode===14||mode===15));});prepare(s,mode);const request=Uint8Array.from(input(mode));if(request.length){assert.equal(pair.peer.send(request),request.length);await until(()=>pair.socket.availableBytes()===request.length);}}
        try{if(row[0]==='pure')result=pure(session,mode);else if(mode===16){pair.peer.close();await until(async()=>{const sets={read:new RootNetworkSocketSet(),write:new RootNetworkSocketSet(),error:new RootNetworkSocketSet()};sets.read.add(pair.socket.handle());return await RootSocketDevice.select(pair.socket.handle()+1,sets,0)>0;});result=Number(await session.poll());}else if(mode===19)result=Number(await session.flushComplete());else if(mode===20){await session.end();await session.end();result=1;}else result=Number(await session.poll());}catch(error){assert.ok(error instanceof RangeError);status='range';}
        assert.equal(status,row[2],row[0]+mode+' status');assert.equal(result===undefined?'':String(result),row[3],row[0]+mode+' result');assert.equal(Number(session.active()),Number(row[4]),mode+' active');assert.equal(fields(s),row[5],mode+' fields');assert.equal(hex(s.output),row[6],mode+' output');assert.equal(hex(s.line),row[7],mode+' line');if(row[0]==='pure')assert.equal(String(session.handle()),row[8],mode+' invalid');assert.equal(hex(Buffer.from(events.map((event)=>event+'\n').join(''))),row[9],mode+' events');if(session.active())await session.end();if(pair&&mode!==16)assert.equal(hex(await collect(pair.peer)),row[10],mode+' peer');
    }
});

test('Poll의0/부분 송신은 남기고 FlushComplete는 첫 짧은 송신에서 실제 Ended로 종료한다',async()=>{
    const sent=[],device={receive:()=>0,send:(bytes)=>{sent.push(bytes.slice());return 2;},close:()=>sent.push('close'),handle:()=>99},events=[],session=new RootRemoteCommandSession();session.start(device,(event)=>{events.push(event);return true;});assert.equal(await session.poll(),true);assert.equal(session.state().outputLength,4);assert.deepEqual([...session.state().output.subarray(0,4)],[3,255,251,1]);assert.equal(await session.flushComplete(),false);assert.equal(session.active(),false);assert.deepEqual(events,[EVENT.Ended]);assert.equal(sent.at(-1),'close');assert.equal(session.state().outputLength,4);await session.end();assert.deepEqual(events,[EVENT.Ended,EVENT.Ended]);assert.equal(session.handle(),ROOT_REMOTE_INVALID_SOCKET);
});

test('실행 중 callback lease/교체·비동기 완료와 현재 행 물리를 보존하고 잘못된 OS 반환은 거부한다',async()=>{
    const session=new RootRemoteCommandSession(),events=[],packet=Uint8Array.of(65,13,66,13);let received=false;const device={receive:(output)=>{if(received)return 0;received=true;output.set(packet);return packet.length;},send:(bytes)=>bytes.length,close:()=>{},handle:()=>1};session.start(device,async(event,current,line)=>{await Promise.resolve();assert.equal(line,current.state().line);events.push('first');current.handler((next,owner,bytes)=>{events.push('next'+next);if(next===EVENT.Line)assert.equal(bytes[0],66);return true;});return true;});await session.poll();assert.deepEqual(events,['first','next2']);device.receive=()=>Promise.resolve(0);await assert.rejects(()=>session.poll(),/signed 송수신 반환/u);await session.end();assert.deepEqual(events,['first','next2','next1']);
});

test('선택 printf 장치의 실제 BYTE/첫NUL·1024BYTE 경계는 보존하고 미연결을 성공시키지 않는다',()=>{
    const missing=new RootRemoteCommandSession();assert.throws(()=>missing.printf(null),/NULL 서식/u);assert.throws(()=>missing.printf('%d',7),/서식 장치 미연결/u);const session=new RootRemoteCommandSession({format:(pattern,value)=>{assert.equal(Buffer.from(pattern).toString(),'%s');assert.equal(value,7);return Uint8Array.of(255,128,0,65);}});session.printf('%s\0tail',7);assert.equal(hex(session.state().output.subarray(0,session.state().outputLength)),'ff80');const long=new RootRemoteCommandSession({format:()=>new Uint8Array(1024)});assert.throws(()=>long.printf('x'),/1024BYTE/u);assert.equal(long.state().outputLength,0);
});
