// Player 메뉴의 동기 이름 요청을 제한 시간의 링크 로컬 worker로 해석한다.
'use strict';
const path=require('node:path'); // 제품에 포함된 고정 worker 경로만 선택한다.
const {Worker}=require('node:worker_threads'); // 렌더러에는 worker나 Node API를 노출하지 않는다.
const {localName}=require('./root-platform-devices.js'); // localhost와 자기 이름은 기존 동기 장치로 처리한다.
const {normalized,lan}=require('./lan-name-resolver.js'); // 외부 도메인과 잘못된 레이블은 worker 생성 전에 거부한다.

// 한 번에 한 동기 요청만 처리하고 종료 시 해당 worker의 실제 종료를 기다린다.
class LanSyncNameResolver{
 // 선택된 worker 공장·제한 시간과 아직 종료되지 않은 자기 worker다.
 #create;#timeout;#pending=new Set();#terminations=new Set();#failure=null;#disposed=false;
 // 실제 제품은 고정 경로만 실행하며 독립 검사는 공장과 짧은 기한을 지정할 수 있다.
 constructor({createWorker=(name,buffer)=>new Worker(path.join(__dirname,'lan-sync-name-worker.js'),{workerData:{name,buffer}}),timeout=2500}={}){
  if(typeof createWorker!=='function'||!Number.isInteger(timeout)||timeout<1||timeout>10000)throw new TypeError('동기 LAN 이름 worker 장치/기한 오류');this.#create=createWorker;this.#timeout=timeout;
 }
 // 이미 알려진 자기 이름과 유효한 링크 이름만 처리하고 실패는 null이다.
 resolve(name){
  if(this.#disposed)throw new Error('반납한 동기 LAN 이름 장치');if(typeof name!=='string'||!name.length||Buffer.byteLength(name,'utf8')>79||name.includes('\0'))throw new TypeError('동기 LAN 이름 형식 오류');
  const own=localName(name);if(own&&lan(own))return own;if(!normalized(name))return null;
  const buffer=new SharedArrayBuffer(20),state=new Int32Array(buffer),worker=this.#create(name,buffer);
  if(!worker||typeof worker.once!=='function'||typeof worker.on!=='function'||typeof worker.terminate!=='function')throw new TypeError('동기 LAN 이름 worker 계약 오류');
  const ended=new Promise(resolve=>worker.once('exit',resolve));this.#pending.add(ended);ended.then(()=>this.#pending.delete(ended));worker.on('error',()=>{/* 실패는 공유 상태 또는 제한 시간으로 호출자에게 보고한다. */});
  Atomics.wait(state,0,0,this.#timeout);const status=Atomics.load(state,0);
  if(status===0){Atomics.compareExchange(state,0,0,4);const stop=worker.terminate().catch(error=>{this.#failure??=error;});this.#terminations.add(stop);stop.then(()=>this.#terminations.delete(stop));return null;}
  if(status===2)return null;if(status!==1)throw new Error('동기 LAN 이름 worker 조회 실패');
  const bytes=[Atomics.load(state,1),Atomics.load(state,2),Atomics.load(state,3),Atomics.load(state,4)];
  if(bytes.some(value=>value<0||value>255)||!lan(bytes))throw new Error('동기 LAN 이름 worker의 주소 범위 오류');return Uint8Array.from(bytes);
 }
 // 이미 시작된 worker와 시간 초과 종료의 실제 완료를 기다린다.
 async drain(){while(this.#terminations.size)await Promise.all([...this.#terminations]);if(this.#failure)throw this.#failure;while(this.#pending.size)await Promise.all([...this.#pending]);}
 // 새 요청을 막고 동일한 실제 worker 반납을 기다린다.
 async dispose(){this.#disposed=true;await this.drain();}
}
module.exports={LanSyncNameResolver};
