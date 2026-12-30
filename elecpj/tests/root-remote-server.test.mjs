// 실제 CPP 원격 서버13사례의4세션/handler·집합/실패/EOF와 최종 OS 반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {RootRemoteCommandServer} from '../src/root/remote-command-server.js';
import {ROOT_REMOTE_COMMAND_EVENT as EVENT,ROOT_REMOTE_INVALID_SOCKET} from '../src/root/remote-command-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {RootNetworkSocketSet} from '../src/root/network-pump.js';

// 실제 Node OS 소켓을 명시 loopback에서만 생성한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 원문 stdout/출처이며0~5개 peer의 빈 마지막 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-remote-server-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-remote-server-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// callback/행의 raw BYTE를 그대로 직렬화한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 실제 준비/변경 반환만 유한 기한으로 기다린다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,2));}throw new Error('실제 원격 서버 준비 기한 초과'); }
// fd 숫자 대신 같은 실제 집합의 순서 동등성/원문 signed 최대 관계를 비교한다.
function sets(server) { const read=new RootNetworkSocketSet(),write=new RootNetworkSocketSet(),error=new RootNetworkSocketSet(),maximum=server.sets(read,write,error);let expected=0;for(let index=0;index<read.count;index++)if(BigInt.asIntN(64,BigInt(read.sockets[index]))>=BigInt.asIntN(64,BigInt(expected)))expected=read.sockets[index];return[read.count,write.count,error.count,Number(BigInt(maximum)===BigInt(expected)),Number(read.count===write.count&&read.count===error.count&&read.sockets.slice(0,read.count).every((value,index)=>value===write.sockets[index]&&value===error.sockets[index]))].join(','); }
// 원문 현재 세션/전체160BYTE 행의 논리 필드 순서다.
function states(server) { const output=[];for(let index=0;index<4;index++){const session=server.session(index),s=session.state();output.push([Number(session.active()),s.negotiation,s.subnegotiation,s.command,s.lineLength,s.outputLength,s.masking,s.maskCharacter,s.userData,hex(s.line)].join(','));}return output.join(';'); }
// 실제 EOF까지의 TCP 접두를 모으며 가변 packet 경계를 가정하지 않는다.
async function collect(socket) { const chunks=[];await until(()=>{const buffer=new Uint8Array(8192),count=socket.receive(buffer);if(count<0)return true;if(count)chunks.push(buffer.slice(0,count));return false;});return Buffer.concat(chunks); }
// 현재 실제 생성/accept 장치를 관찰만 한다. OS 반환/입력/handler를 대체하지 않는다.
function scene(t,mode) {
    const devices=[],listeners=[],accepted=[],peers=[],events=[];let incoming=0,server;
    const factory=()=>{const device=new RootSocketDevice();devices.push(device);listeners.push(device);const accept=device.accept.bind(device);device.accept=()=>{const result=accept();if(result.device){accepted.push(result.device);devices.push(result.device);}return result;};return device;};
    const hooks={log:mode===11?null:(level,text)=>{events.push('log\t'+level+'\t'+hex(Buffer.from(text)));if(text==='Incoming remote command connection\n')incoming++;},assertion:mode===12?null:(expression,file,line)=>events.push('assert\t'+line+'\t'+hex(Buffer.from(expression))+'\t'+hex(Buffer.from(file)))};server=new RootRemoteCommandServer(factory,hooks);
    // 각 callback은 현재 실제 세션 주소와 전체 행을 관찰하며 교체 뒤에도 이전 함수가 복귀한다.
    const event=(name,kind,session,line)=>{let index=0;while(index<4&&server.session(index)!==session)index++;events.push(name+kind+':'+index+':'+hex(line));if(kind===EVENT.Started)session.print('hi>');return !(mode===4&&kind===EVENT.Started)&&!(mode===6&&kind===EVENT.Line);},b=(...args)=>event('B',...args),a=(kind,session,line)=>{if(kind===EVENT.Started&&mode===5)server.handler(b);return event('A',kind,session,line);};server.handler(a);
    // 종료 때 원격 서버와 모든 소켓을 반납하고 닫힘을 기다리도록 예약한다.
    t.after(async()=>{await server.dispose();for(const device of devices)device.close();await Promise.all(devices.map((device)=>device.waitClosed()));});
    // 첫 현재 빈칸에 실제 accepted 소유권이 게시될 때까지 원문 Poll을 순서대로 호출한다.
    const connect=async()=>{const listener=listeners.at(-1),address=listener.localAddress(),peer=new RootSocketDevice(),wanted=incoming+1;devices.push(peer);peers.push(peer);assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+((address[2]<<8)|address[3])+',c')),true);await until(async()=>{await server.poll();return incoming>=wanted;});};
    // 시작 협상/인사 송신이 끝난 뒤 실제4BYTE를 보내 같은 한 번의 행 Poll에 공급한다.
    const line=async()=>{assert.equal(peers[0].send(Uint8Array.of(97,98,99,13)),4);await until(()=>accepted[0].availableBytes()===4);await server.poll();};return{server,devices,listeners,accepted,peers,events,connect,line};
}

test('CPP13사례의4세션/현재 handler·집합/실패·각 실제 TCP EOF가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,13);
    // 개별 사례는 실제 listener/두 세션 이상과 새 peer를 독립 소유한다.
    for(const row of rows){const mode=Number(row[0]),s=scene(t,mode),{server}=s;let status='ok',result='';try{if(mode===0){result+=Number(server.active());result+=Number(await server.shutdown());await assert.rejects(()=>server.poll(),/NULL listener/u);result+='P';assert.throws(()=>server.sets(),/NULL listener/u);result+='S';assert.throws(()=>server.session(4),/4세션 범위/u);result+='R';}else if(mode===9){const occupied=new RootSocketDevice();s.devices.push(occupied);assert.equal(await occupied.listen(0),true);const address=occupied.localAddress();result=String(Number(await server.open((address[2]<<8)|address[3])));await server.poll();}else{result=String(Number(await server.open(0)));if([2,3,4,5,6,7,8,10].includes(mode))await s.connect();if(mode===3){await s.connect();await s.connect();await s.connect();await s.connect();}if([2,5,6].includes(mode))await s.line();if(mode===7){await s.connect();await server.shutdown();}if(mode===8){await server.open(0);await s.connect();}if(mode===10){s.listeners.at(-1).close();await server.shutdown();}if(mode===11){const address=s.listeners.at(-1).localAddress(),peer=new RootSocketDevice();s.devices.push(peer);s.peers.push(peer);assert.equal(await peer.connectStream(new RootAddressCodec().parse('tcp,127.0.0.1:'+((address[2]<<8)|address[3])+',c')),true);await until(async()=>{await server.poll();return false;});}if(mode===12)await server.open(0);}}catch(error){assert.match(error.message,/미연결/u);status='failure';}assert.equal(status,row[1],mode+' status');assert.equal(result,row[2],mode+' result');assert.equal(Number(server.active()),Number(row[3]),mode+' active');assert.equal([0,7,10].includes(mode)?'null':sets(server),row[4],mode+' sets');assert.equal(states(server),row[5],mode+' states');assert.equal(hex(Buffer.from(s.events.map((event)=>event+'\n').join(''))),row[6],mode+' events');server.handler(null);await server.shutdown();for(let index=0;index<4;index++)if(server.session(index).active())await server.session(index).end();
        // 같은 채널의 실제 EOF는 선택 집합/현재 callback 관찰과 별도로 대조한다.
        assert.equal(s.peers.length,row.length-7,mode+' peer count');for(let index=0;index<s.peers.length;index++)assert.equal(hex(await collect(s.peers[index])),row[7+index],mode+' peer'+index);
    }
});

test('비활성 생성/Bind는 IO를 하지 않고 실제64칸 중복·nullable 집합과 높은 핸들을 유지한다',async()=>{
    let created=0,closed=0;const handles=[0x100000001n,0x100000002n],devices=[],factory=()=>{const id=created,device={flags:()=>0x40,handle:()=>handles[id],listen:async(port)=>{assert.equal(port,65535);return true;},accept:()=>({result:0}),close:()=>{closed++;},waitClosed:async()=>{}};devices.push(device);created++;return device;},server=new RootRemoteCommandServer(factory,{assertion:()=>{}}),hooks={};server.bind(hooks);assert.equal(created,0);assert.equal(hooks.auxiliaryActive(),false);assert.throws(()=>hooks.auxiliarySets({read:new RootNetworkSocketSet(),error:new RootNetworkSocketSet()}),/NULL listener/u);await server.open(-1);const read=new RootNetworkSocketSet(),error=new RootNetworkSocketSet();read.count=63;read.sockets.fill(7);const maximum=hooks.auxiliarySets({read,error});assert.equal(maximum,0x100000001n);assert.equal(read.count,64);assert.equal(read.sockets[63],0x100000001n);assert.equal(error.count,1);assert.equal(await hooks.auxiliaryPoll(),true);await server.open(-1);assert.equal(closed,0);await server.dispose();assert.equal(created,2);assert.equal(closed,2);
});

test('닫힌 하위 소켓도 세션 포인터는 남기고 INVALID_SOCKET·원문 최대 비교를 보존한다',async()=>{
    const server=new RootRemoteCommandServer(()=>({listen:async()=>true,flags:()=>0x40,handle:()=>10,accept:()=>({result:0}),close:()=>{},waitClosed:async()=>{}}),{});await server.open(0);let open=true;const socket={isOpen:()=>open,handle:()=>20,close:()=>{open=false;},receive:()=>0,send:(bytes)=>bytes.length,waitClosed:async()=>{}};server.session(0).start(socket,null);socket.close();assert.equal(server.session(0).active(),true);assert.equal(server.session(0).handle(),ROOT_REMOTE_INVALID_SOCKET);const read=new RootNetworkSocketSet();assert.equal(server.sets(read,null,null),10);assert.deepEqual(read.sockets.slice(0,read.count),[10,ROOT_REMOTE_INVALID_SOCKET]);await server.dispose();
});
