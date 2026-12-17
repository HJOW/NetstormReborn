// 별도 worker의 실제 로컬 LLMNR 응답으로 동기 Player 이름 해석을 확인한다.
// 사용: node elecpj/tools/smoke-sync-lan-name.mjs. 같은 링크 멀티캐스트 외에 DNS/외부 서버를 쓰지 않는다.
import assert from 'node:assert/strict';
import dgram from 'node:dgram';
import os from 'node:os';
import {createRequire} from 'node:module';
import {Worker,isMainThread,parentPort,workerData} from 'node:worker_threads';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

// 같은 제품 파서와 인터페이스 정책을 사용한다.
const require=createRequire(import.meta.url),{localInterfaces,question}=require('../main/lan-name-resolver.js'),{LanSyncNameResolver}=require('../main/lan-sync-name.js');

// 선택한 실제 인터페이스에서 같은 질문만 응답하고 요청자의 source 포트로 보낸다.
function respond(){
 const socket=dgram.createSocket({type:'udp4',reuseAddr:true});
 socket.on('error',error=>{parentPort.postMessage({error:error.message});try{socket.close();}catch{parentPort.close();}});
 socket.on('message',(packet,remote)=>{
  if(packet.length<12||!packet.equals(question(workerData.name,packet.readUInt16BE(0))))return;
  const head=Buffer.from(packet),rr=Buffer.alloc(16);head.writeUInt16BE(0x8000,2);head.writeUInt16BE(1,6);rr.writeUInt16BE(0xc00c,0);rr.writeUInt16BE(1,2);rr.writeUInt16BE(1,4);rr.writeUInt32BE(30,6);rr.writeUInt16BE(4,10);Buffer.from(workerData.ip).copy(rr,12);socket.send(Buffer.concat([head,rr]),remote.port,remote.address);
 });
 socket.bind(5355,'0.0.0.0',()=>{try{socket.addMembership('224.0.0.252',workerData.address);parentPort.postMessage({ready:true});}catch(error){parentPort.postMessage({error:error.message});socket.close();}});
 parentPort.on('message',value=>{if(value==='close')socket.close();});socket.on('close',()=>parentPort.close());
}

// 테스트에서만 사용할 실제 같은 링크 응답기를 시작하고 최종 종료 함수를 반환한다.
export async function startResponder(name){
 const interfaces=localInterfaces(os.networkInterfaces());if(!interfaces.length)throw new Error('실제 LAN IPv4 인터페이스가 없습니다.');
 const selected=interfaces[0],worker=new Worker(new URL(import.meta.url),{workerData:{name,address:selected.text,ip:[...selected.ip]}});
 const ended=new Promise(resolve=>worker.once('exit',resolve));
 try{
  const ready=await new Promise((resolve,reject)=>{worker.once('error',reject);worker.once('message',value=>value.error?reject(new Error(value.error)):resolve(value));});assert.equal(ready.ready,true);
 }catch(error){await worker.terminate();throw error;}
 return{name,address:selected.text,ip:[...selected.ip],close:async()=>{worker.postMessage('close');assert.equal(await ended,0);}};
}

// 실제 응답기의 준비 뒤 제품 동기 경로를 실행하고 양쪽 worker의 최종 종료를 기다린다.
async function smoke(){
 const responder=await startResponder('netstorm-test-'+process.pid),resolver=new LanSyncNameResolver();
 try{const result=resolver.resolve(responder.name);assert.ok(result,'실제 링크 응답 누락');assert.deepEqual([...result],responder.ip);await resolver.drain();console.log(JSON.stringify({name:responder.name,address:responder.address,result:[...result],externalDns:false}));}
 finally{await resolver.dispose();await responder.close();}
}

if(!isMainThread)respond();else if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url))await smoke();
