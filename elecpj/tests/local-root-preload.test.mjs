// 실제 sandbox preload의 로컬 서버 계약·구독 수명과 오류를 격리 VM에서 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
// 최소 Electron 경계만 관측한다. 실제 worker/앱은 별도 집중/창 검사다.
function scene() { const calls=[],listeners=new Set();let host,response={ok:true,value:{phase:'idle'}};const ipcRenderer={invoke:async(...args)=>{calls.push(args);return response;},on:(channel,callback)=>{assert.equal(channel,'netstorm:local-root');listeners.add(callback);},removeListener:(channel,callback)=>{assert.equal(channel,'netstorm:local-root');listeners.delete(callback);}};vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js',import.meta.url),'utf8'),{require:()=>({ipcRenderer,contextBridge:{exposeInMainWorld:(name,value)=>{assert.equal(name,'netstormHost');host=value;}}}),console});return{host,calls,listeners,setResponse:(next)=>{response=next;}}; }
// VM 값의 프로토타입만 분리해 실제 구조화 복사 내용으로 비교한다.
const copy=(value)=>JSON.parse(JSON.stringify(value));

test('preload는 네 고정 서버 요청/두 포트만 전달하고 Node/채널/파일 권한을 공개하지 않는다',async()=>{const s=scene(),api=s.host.localRoot;assert.equal(Object.isFrozen(api),true);assert.deepEqual(Object.keys(api),['exists','status','start','reset','stop','onChanged']);await api.status();await api.start(6778,6799);await api.reset();await api.stop();assert.deepEqual(copy(s.calls),[['netstorm:local-root',{op:'status'}],['netstorm:local-root',{op:'start',port:6778,broadcastPort:6799}],['netstorm:local-root',{op:'reset'}],['netstorm:local-root',{op:'stop'}]]);assert.equal(api.require,undefined);assert.equal(api.worker,undefined);});

test('preload 실패/없는 응답을 준비 성공으로 바꾸지 않고 원래 오류를 전달한다',async()=>{const s=scene();s.setResponse({ok:false,error:'실제 포트 실패'});await assert.rejects(()=>s.host.localRoot.start(1,2),/실제 포트 실패/u);s.setResponse(null);await assert.rejects(()=>s.host.localRoot.status(),/응답 실패/u);s.setResponse({ok:true,value:{phase:'running',port:6778}});assert.deepEqual(copy(await s.host.localRoot.status()),{phase:'running',port:6778});});

// 상태 구독이 Electron 사건 객체를 빼고 상태만 넘기며 자기 listener만 해제하는지 확인한다.
test('상태 구독은 Electron 사건을 버리고 자기 listener만 반납한다',()=>{const s=scene(),received=[];assert.throws(()=>s.host.localRoot.onChanged(1),/콜백/u);const first=s.host.localRoot.onChanged(function(state){received.push([arguments.length,state]);}),second=s.host.localRoot.onChanged(()=>received.push('other'));for(const callback of s.listeners)callback({secret:true},{phase:'running'});assert.deepEqual(received,[[1,{phase:'running'}],'other']);first();first();assert.equal(s.listeners.size,1);second();assert.equal(s.listeners.size,0);});
