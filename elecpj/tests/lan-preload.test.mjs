// 실제 sandbox preload의 포트 전달 계약만 VM에서 관측한다. 실제 Electron transferable 검사는 별도 두 창 도구다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import {randomUUID} from 'node:crypto';
// Node/IPC 사건을 window에 넘기지 않는 고정 경계와 승인/전달의 완료 순서를 관측한다.
function scene() { const calls=[],messages=[],listeners=new Map();let host,response={ok:true},rejectPost=false;const ipcRenderer={invoke:async(...args)=>{calls.push(args);return response;},on:(channel,callback)=>{listeners.set(channel,callback);}},window={location:{origin:'netstorm-app://game'},postMessage:(...args)=>{if(rejectPost)throw new Error('실제 window 전달 실패');messages.push(args);}};vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js',import.meta.url),'utf8'),{require:()=>({ipcRenderer,contextBridge:{exposeInMainWorld:(name,value)=>{assert.equal(name,'netstormHost');host=value;}}}),window,console});return{host,calls,messages,listeners,response:(value)=>{response=value;},failPost:()=>{rejectPost=true;}}; }
// Node IPC 포인터는 넣지 않고 반납 횟수만 가진 transferable 경계 객체다.
function port() { let count=0;return{close:()=>{count++;},closed:()=>count}; }

test('preload LAN은 고정 UUID만 승인 요청하고 실제 단일 port를 같은 window origin으로 전달한다',async()=>{const s=scene(),token=randomUUID(),p=port(),pending=s.host.lan.open(token);assert.equal(Object.isFrozen(s.host.lan),true);assert.deepEqual(Object.keys(s.host.lan),['open']);assert.equal(s.messages.length,0);assert.equal(s.calls[0][0],'netstorm:lan-open');assert.equal(s.calls[0][1].token,token);s.listeners.get('netstorm:lan-port')({ports:[p],secret:'Node event'},{token});assert.equal(await pending,true);assert.equal(s.messages.length,1);assert.equal(s.messages[0][0].type,'netstorm:lan-port');assert.equal(s.messages[0][0].token,token);assert.equal(s.messages[0][0].secret,undefined);assert.equal(s.messages[0][1],'netstorm-app://game');assert.equal(s.messages[0][2][0],p);assert.equal(p.closed(),0);const stale=port();s.listeners.get('netstorm:lan-port')({ports:[stale]},{token});assert.equal(stale.closed(),1);assert.equal(s.messages.length,1);});

test('preload LAN의 승인/포트 전달 실패와 중복/잘못된 UUID는 준비 성공으로 바뀌지 않는다',async()=>{const s=scene();await assert.rejects(()=>s.host.lan.open('bad'),/UUID/u);assert.equal(s.calls.length,0);const token=randomUUID(),first=s.host.lan.open(token);await assert.rejects(()=>s.host.lan.open(token),/UUID/u);s.listeners.get('netstorm:lan-port')({ports:[]},{token});await assert.rejects(first,/전달 형식/u);s.response({ok:false,error:'실제 caller 거부'});await assert.rejects(()=>s.host.lan.open(randomUUID()),/caller 거부/u);const p=port();s.listeners.get('netstorm:lan-port')({ports:[p]},{token:randomUUID()});assert.equal(p.closed(),1);});

test('preload window.postMessage 예외는 실제 port를 반납하고 승인 Promise가 성공이어도 거부한다',async()=>{const s=scene(),token=randomUUID(),p=port();s.failPost();const pending=s.host.lan.open(token);s.listeners.get('netstorm:lan-port')({ports:[p]},{token});await assert.rejects(pending,/window 전달 실패/u);assert.equal(p.closed(),1);});
