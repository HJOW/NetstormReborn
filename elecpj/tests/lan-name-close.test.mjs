// 실제 MessagePort 수명에서 이름 조회 취소와 소켓 완료를 함께 기다린다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {EventEmitter} from 'node:events';
import {createRequire} from 'node:module';
// main 프로세스의 LAN 소켓 세션 클래스로, 이름 조회 취소 수명을 시험하는 대상이다.
const {LanSocketSession}=createRequire(import.meta.url)('../main/lan-socket-session.js');
// main이 사용하는 포트 사건과 응답을 같은 방식으로 전달한다.
class Port extends EventEmitter{
 // 수신 등록 뒤 포트를 시작한다.
 start(){}
 // 보낸 응답과 종료 사건을 기록한다.
 postMessage(value){this.messages.push(value);}
 // 실제 문서 포트가 닫힌 상태를 기록한다.
 close(){this.closed=true;}
 // 최초에는 응답과 종료가 없다.
 constructor(){super();this.messages=[];this.closed=false;}
}
// 조회 완료 전 반납 시 취소는 즉시 전달되고 실제 완료까지 반납이 지연된다.
test('문서 반납은 진행 중 이름 조회를 취소하고 닫힘 완료를 기다린다',async()=>{
 const port=new Port();let signal,finish,settled=false;const resolver=(_name,options)=>{signal=options.signal;return new Promise(resolve=>{finish=resolve;});},session=new LanSocketSession(port,{resolveName:resolver});
 port.emit('message',{data:{id:1,op:'resolveName',name:'other'}});await new Promise(resolve=>setImmediate(resolve));assert.ok(signal);assert.equal(signal.aborted,false);const disposal=session.dispose();disposal.then(()=>{settled=true;});assert.equal(signal.aborted,true);await new Promise(resolve=>setImmediate(resolve));assert.equal(settled,false);finish({address:null,error:11001});await disposal;assert.equal(settled,true);assert.equal(port.closed,true);assert.equal(port.messages.filter(message=>message.id===1).length,0);assert.equal(session.dispose(),disposal);
});
// 취소된 실제 조회가 오류로 끝나도 문서 반납은 나머지 정리를 마친다.
test('조회 취소 뒤 오류도 반납 실패나 늦은 응답을 만들지 않는다',async()=>{
 const port=new Port();let fail;const session=new LanSocketSession(port,{resolveName:()=>new Promise((_resolve,reject)=>{fail=reject;})});port.emit('message',{data:{id:2,op:'resolveName',name:'other'}});await new Promise(resolve=>setImmediate(resolve));const disposal=session.dispose();fail(new Error('닫힌 소켓'));await disposal;assert.equal(port.messages.filter(message=>message.id===2).length,0);
});
// 조회 작업이 시작되기 직전 문서를 닫아도 이미 취소된 신호를 넘긴다.
test('조회 예약 직후 반납하면 시작 장치가 취소 신호를 받는다',async()=>{
 const port=new Port();let aborted=false;const session=new LanSocketSession(port,{resolveName:(_name,{signal})=>{aborted=signal.aborted;return {address:null,error:11001};}});port.emit('message',{data:{id:3,op:'resolveName',name:'other'}});await session.dispose();assert.equal(aborted,true);assert.equal(port.messages.filter(message=>message.id===3).length,0);
});
