// 동기 Player 메뉴 조회의 링크 로컬 질의를 별도 Node worker에서 수행한다.
'use strict';
const {workerData}=require('node:worker_threads'); // 고정 이름과 공유 결과만 main에서 받는다.
const {resolveLanIpv4Name}=require('./lan-name-resolver.js'); // 외부 DNS 없이 같은 링크만 조회한다.

// 실제 UDP 닫힘 이후 결과를 게시하며 시간 초과로 취소된 요청은 덮어쓰지 않는다.
async function run(){
 const state=new Int32Array(workerData.buffer);
 try{
  const result=await resolveLanIpv4Name(workerData.name);
  if(result.address){/* 네 IPv4 바이트를 결과 슬롯에 복사한다. */for(let i=0;i<4;i++)Atomics.store(state,i+1,result.address[i]);}
  Atomics.compareExchange(state,0,0,result.address?1:2);
 }catch{/* 소켓 또는 worker 오류는 성공 주소로 바꾸지 않는다. */Atomics.compareExchange(state,0,0,3);}
 finally{Atomics.notify(state,0);}
}
void run();
