// 실제 MessageChannel/고정 host/renderer 장치로 출처·세대·포트 인계/반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {MessageChannel} from 'node:worker_threads';
import {randomUUID} from 'node:crypto';
import {createRequire} from 'node:module';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
// 같은 실제 세션과 controller이며 OS 성공을 주입하지 않는다.
const require=createRequire(import.meta.url),{LanPortController}=require('../main/lan-port-controller.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// Electron의 event.data 형식만 실제 Node port 위에서 맞춘다.
function mainPort(port) { const map=new Map();return{on:(name,listener)=>{const wrapped=name==='message'?(data)=>listener({data}):listener;map.set(listener,wrapped);port.on(name,wrapped);},off:(name,listener)=>{const wrapped=map.get(listener);if(wrapped){port.off(name,wrapped);map.delete(listener);}},start:()=>port.start(),postMessage:(value)=>port.postMessage(value),close:()=>port.close()}; }
// Electron main 장치 경계에서 실제 채널만 만들고 전달받은 DOM port를 그 같은 renderer 구현으로 소비한다.
function scene(t) { const clients=[],errors=[],delivered=[];let trusted=true,created=0,failDelivery=false;const event={sender:'actual-test-frame'},controller=new LanPortController({createChannel:()=>{created++;const{port1,port2}=new MessageChannel();return{port1:mainPort(port1),port2};},isTrustedSender:(value)=>trusted&&value===event,deliver:(current,token,port)=>{assert.equal(current,event);if(failDelivery)throw new Error('실제 프레임 전달 실패');delivered.push(token);clients.push(new LanSocketPort(port));},onError:(error)=>errors.push(error.message)});t.after(async()=>{for(const client of clients)client.dispose();await controller.dispose();});return{controller,event,clients,errors,delivered,count:()=>created,trust:(value)=>{trusted=value;},fail:()=>{failDelivery=true;}}; }
// renderer에는 유효 포트만 주며 bind0는 실제 검사 장치에서 고른다.
async function choosePort() { const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const local=socket.localAddress(),port=(local[2]<<8)|local[3];socket.close();await socket.waitClosed();return port; }

// 검증된 요청만 전용 포트 채널이 열리고 renderer에 host bind 완료가 전달되는지 확인한다.
test('검증된 단일 UUID/출처만 실제 전용 채널을 만들고 host bind 완료를 renderer에 전달한다',async(t)=>{const s=scene(t);assert.equal(s.count(),0);for(const args of [[],[{token:'bad'}],[{token:randomUUID(),path:'main.js'}],[{token:randomUUID()},{}]])assert.equal((await s.controller.open(s.event,...args)).ok,false);assert.equal((await s.controller.open({}, {token:randomUUID()})).ok,false);assert.equal(s.count(),0);const token=randomUUID();assert.deepEqual(await s.controller.open(s.event,{token}),{ok:true});assert.deepEqual(s.delivered,[token]);const port=await choosePort(),socket=await s.clients[0].listen(port);assert.equal((socket.localAddress()[2]<<8)|socket.localAddress()[3],port);await socket.close();});

test('이전 문서 포트를 교체하면 살아 있는 상대 renderer도 명시 종료를 받아 다음 요청이 멈추지 않는다',async(t)=>{const s=scene(t);assert.equal((await s.controller.open(s.event,{token:randomUUID()})).ok,true);const old=s.clients[0];await old.listen(await choosePort());assert.equal((await s.controller.open(s.event,{token:randomUUID()})).ok,true);const result=await Promise.race([old.listen(await choosePort()).then(()=> 'success',()=> 'closed'),new Promise((resolve)=>setTimeout(()=>resolve('no-close-signal'),500))]);assert.equal(result,'closed');assert.equal(s.count(),2);assert.equal((await s.clients[1].listen(await choosePort())).isOpen(),true);});

test('준비 세대/출처 변경은 채널 생성 전에 요청을 취소하고 앱 최종 종료 뒤 재개하지 않는다',async(t)=>{const s=scene(t),pending=s.controller.open(s.event,{token:randomUUID()}),released=s.controller.release();assert.equal((await pending).ok,false);await released;assert.equal(s.count(),0);const changed=s.controller.open(s.event,{token:randomUUID()});s.trust(false);assert.equal((await changed).ok,false);assert.equal(s.count(),0);s.trust(true);assert.equal((await s.controller.open(s.event,{token:randomUUID()})).ok,true);await s.controller.dispose();assert.equal((await s.controller.open(s.event,{token:randomUUID()})).ok,false);assert.equal(s.count(),1);});

test('실제 프레임 전달 예외는 두 port/같은 host owner를 반납하고 다음 정리 요청도 동작한다',async(t)=>{const s=scene(t);s.fail();const result=await s.controller.open(s.event,{token:randomUUID()});assert.equal(result.ok,false);assert.match(result.error,/프레임 전달 실패/u);assert.equal(s.count(),1);assert.equal(s.clients.length,0);assert.equal(s.errors.length,1);await s.controller.release();});
