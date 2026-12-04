// 실제 Electron 두 창의 보호 preload/transferable port/같은 renderer 소스로 TCP 왕복·문서/앱 반납을 검사한다.
// 사용: node elecpj/tools/smoke-lan-port.mjs [새 결과 경로]. NETSTORM_LAN_EXECUTABLE은 검증할 배포판 Netstorm.exe, NETSTORM_LAN_BEGIN_CONNECT=1은 실제 비동기 개시 경로다.
// 개발 두 번째 창의 네이티브 닫기는 자기 named pipe의 고정 close-window 명령만 사용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {createConnection} from 'node:net';
import {randomUUID} from 'node:crypto';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {RootAddressCodec} from '../src/root/address-codec.js';
// Electron/Chromium debugger는 브라우저 검사에만 사용하고 Node debugger/renderer Node API는 켜지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{chromium}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{RootSocketDevice}=require('../main/root-socket-device.js'),{OptionsFileStore}=require('../main/options-file-store.js'),packaged=process.env.NETSTORM_LAN_EXECUTABLE,beginConnect=process.env.NETSTORM_LAN_BEGIN_CONNECT==='1',executable=packaged?path.resolve(packaged):createRequire(path.join(root,'package.json'))('electron'),output=path.resolve(process.argv[2]||path.join(root,'out','lan-port-'+Date.now())),report={output,packaged:Boolean(packaged),beginConnect,errors:[],stages:[],ok:false},apps=[];
// 같은 renderer ES 모듈 원문을 변경 없이 실제 Chromium에서 실행한다. 게임 Client owner/로비 결합 완료를 뜻하지 않는다.
const clientModule='data:text/javascript;base64,'+fs.readFileSync(path.join(root,'src/network/lan-socket-port.js')).toString('base64');
if(fs.existsSync(output))throw new Error('새 실제 창 결과 경로가 필요합니다.');fs.mkdirSync(output,{recursive:true});
// 실제 OS/메시지 완료 조건만 유한 시간 기다린다.
async function until(read,timeout=20000) { const end=performance.now()+timeout;while(performance.now()<end){const value=await read();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 두 앱 LAN 완료 기한 초과'); }
// 검사만 사용할 실제 OS 포트를 고르고 바로 반납한다.
async function choosePort() { const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const bytes=socket.localAddress(),port=(bytes[2]<<8)|bytes[3];socket.close();await socket.waitClosed();return port; }
// 같은 고정20BYTE LAN 주소를 두 앱의 실제 장치에 전달한다.
function address(port) { return [...new RootAddressCodec().parse('tcp,127.0.0.1:'+port+',c')]; }
// 새 프로필/사용자 폴더로 실행하고 실제 게임 메뉴까지 마우스로 진입한다.
async function launch(name,nativeClose=false) {
    const directory=path.join(output,name),user=path.join(directory,'UserData');fs.mkdirSync(directory,{recursive:true});const store=new OptionsFileStore(user);store.setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:1}}));
    const state={name,directory,user,stderr:'',stdout:'',errors:[],nativeClose,options:fs.readFileSync(path.join(user,'Saves/options.cfg'))};apps.push(state);const env={...process.env,NETSTORM_USER_DATA:user};delete env.NODE_OPTIONS;let entry=root;
    if(nativeClose&&!packaged){
        state.control=process.platform==='win32'?['','','.','pipe','netstorm-lan-'+randomUUID()].join('\\'):path.join(directory,'close.sock');env.NETSTORM_LAN_CLOSE_PIPE=state.control;entry=path.join(directory,'native-close.cjs');
        const source="const {app,BrowserWindow}=require('electron');\n// 자기 고정 named pipe 닫기만 처리하며 임의 코드는 받지 않는다.\nconst server=require('node:net').createServer(socket=>{socket.on('error',()=>{});socket.once('data',bytes=>{if(bytes.toString().trim()==='close-window')BrowserWindow.getAllWindows()[0]?.close();socket.end();});});server.listen(process.env.NETSTORM_LAN_CLOSE_PIPE);server.unref();app.once('will-quit',()=>server.close());\nrequire("+JSON.stringify(path.join(root,'main/main.js'))+");\n";fs.writeFileSync(entry,source);
    }
    let resolveEndpoint,rejectEndpoint;const endpoint=new Promise((resolve,reject)=>{resolveEndpoint=resolve;rejectEndpoint=reject;}),child=spawn(executable,['--remote-debugging-port=0','--user-data-dir='+path.join(directory,'ChromiumProfile'),...(packaged?[]:[entry])],{env,windowsHide:true,stdio:['ignore','pipe','pipe']});state.child=child;state.pid=child.pid;const timer=setTimeout(()=>rejectEndpoint(new Error('실제 앱 Chromium 준비 기한 초과: '+state.stderr)),60000);
    state.exit=new Promise((resolve)=>child.once('exit',(code,signal)=>{clearTimeout(timer);rejectEndpoint(new Error('실제 앱이 먼저 종료됐습니다: '+code));resolve({code,signal});}));child.once('error',rejectEndpoint);child.stdout.on('data',(bytes)=>{state.stdout=(state.stdout+bytes).slice(-32768);});child.stderr.on('data',(bytes)=>{state.stderr=(state.stderr+bytes).slice(-32768);const match=state.stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u);if(match){clearTimeout(timer);resolveEndpoint(match[1]);}});
    state.browser=await chromium.connectOverCDP(await endpoint);const context=state.browser.contexts()[0];state.page=context.pages()[0]||await context.waitForEvent('page');state.page.setDefaultTimeout(90000);state.page.on('pageerror',(error)=>state.errors.push(error.stack??error.message));await state.page.waitForFunction(()=>window.netstorm?.state==='clickToStart');await enterMainMenu(state.page,{timeout:120000});state.authority=await state.page.evaluate(()=>({process:typeof window.process,require:typeof window.require,lan:Object.keys(window.netstormHost.lan)}));assert.deepEqual(state.authority,{process:'undefined',require:'undefined',lan:['open']});state.optionsAtMenu=fs.readFileSync(path.join(user,'Saves/options.cfg'));console.log(JSON.stringify({stage:'main-menu',name,pid:child.pid}));return state;
}
// 같은 문서 window의 실제 origin/token/transferable을 받은 뒤 제품 renderer 모듈에 연결한다.
async function openPort(state) {
    await state.page.evaluate(async(moduleUrl)=>{
        const token=crypto.randomUUID(),module=await import(moduleUrl);let resolvePort,rejectPort;
        const delivered=new Promise((resolve,reject)=>{resolvePort=resolve;rejectPort=reject;}),listener=(event)=>{if(event.source!==window||event.origin!==window.location.origin||event.data?.type!=='netstorm:lan-port'||event.data?.token!==token)return;window.removeEventListener('message',listener);if(event.ports.length!==1)rejectPort(new Error('실제 Chromium 포트 인계 형식'));else resolvePort(event.ports[0]);};window.addEventListener('message',listener);
        try{const[port]=await Promise.all([delivered,window.netstormHost.lan.open(token)]);window.__lanPort=new module.LanSocketPort(port);}catch(error){window.removeEventListener('message',listener);rejectPort(error);throw error;}
    },clientModule);
}
// 실제 양수 송신 완료 뒤만 전달한 BYTE 수를 반환한다.
async function send(state,key,bytes) { let first;const count=await until(async()=>{const current=await state.page.evaluate(({key,bytes})=>{const device=window[key];return{count:device.send(new Uint8Array(bytes)),error:device.lastError()};},{key,bytes});first??=current;assert.ok(current.count>=0);return current.count||null;});assert.equal(first.count,0);assert.equal(first.error,10035);assert.equal(count,bytes.length);return count; }
// 실제 renderer IO가 현재 읽은 전체 BYTE만 모은다.
async function receive(state,key,size) {
    const result=[];await until(async()=>{const bytes=await state.page.evaluate(({key,size})=>{const output=new Uint8Array(size),count=window[key].receive(output);if(count<0)throw new Error('실제 TCP 응답 전 EOF');return Array.from(output.subarray(0,count));},{key,size:Math.min(size,3)});result.push(...bytes);return result.length===size;});return result;
}
// 실제 listener/accepted/client를 두 앱에 연결한다.
async function connect(a,b,port) {
    await a.page.evaluate(async(port)=>{window.__lanListener=await window.__lanPort.listen(port);},port);await b.page.evaluate(async({bytes,begin})=>{window.__lanClient=await window.__lanPort[begin?'beginConnect':'connect'](new Uint8Array(bytes));},{bytes:address(port),begin:beginConnect});
    if(beginConnect)await until(()=>b.page.evaluate(async()=>await window.__lanClient.pollStatus()===1)); // 실제 OS 준비를 별도로 확인하고 데이터 송신을 시작한다.
    await until(()=>a.page.evaluate(()=>{const value=window.__lanListener.accept();if(value.result===1){window.__lanPeer=value.device;return true;}return false;}));
}
// 같은 실제 앱의 정상 종료만 유한 기한까지 기다린다.
async function waitExit(state) { const result=await Promise.race([state.exit,new Promise((resolve,reject)=>{const timer=setTimeout(()=>reject(new Error('실제 앱 종료 기한 초과: '+state.name)),30000);state.exit.finally(()=>clearTimeout(timer));})]);assert.equal(result.code,0);return result; }
// OS에서 새 접속이 실제 거부되는지 검사한다.
async function closedPort(port) { const probe=new RootSocketDevice();try{return!(await probe.connectStream(new Uint8Array(address(port))));}finally{probe.close();await probe.waitClosed();} }
try {
    const a=await launch('a'),b=await launch('b',!packaged);const invalid=await a.page.evaluate(async()=>{try{await window.netstormHost.lan.open('bad');return'accepted';}catch(error){return error.message;}});assert.match(invalid,/UUID/u);await openPort(a);await openPort(b);const port=await choosePort();await connect(a,b,port);
    const frame=[1,65,7,0,0,128,255],reply=[1,6,4,0];await send(a,'__lanPeer',frame);assert.deepEqual(await receive(b,'__lanClient',frame.length),frame);await send(b,'__lanClient',reply);assert.deepEqual(await receive(a,'__lanPeer',reply.length),reply);report.stages.push({stage:'two-app-wire',port,frame,reply});
    for(const state of apps)assert.deepEqual(fs.readFileSync(path.join(state.user,'Saves/options.cfg')),state.optionsAtMenu); // LAN 송수신 자체는 사용자 설정 BYTE를 쓰지 않는다.
    await a.page.screenshot({path:path.join(a.directory,'main-menu-connected.png')});await b.page.screenshot({path:path.join(b.directory,'main-menu-connected.png')});
    await a.page.evaluate(()=>{window.__oldLanPeer=window.__lanPeer;});await openPort(a);await until(()=>a.page.evaluate(()=>{try{window.__oldLanPeer.status();return false;}catch(error){return/종료/u.test(error.message);}}));assert.equal(await closedPort(port),true);report.stages.push({stage:'same-document-replaced',closedPort:true});
    const reloadPort=await choosePort();await a.page.evaluate(async(port)=>{window.__lanListener=await window.__lanPort.listen(port);},reloadPort);await a.page.reload();await a.page.waitForFunction(()=>window.netstorm?.state==='clickToStart');await enterMainMenu(a.page,{timeout:120000});assert.equal(await closedPort(reloadPort),true);report.stages.push({stage:'document-reloaded',closedPort:true});await openPort(a);
    const quitPort=await choosePort();await connect(a,b,quitPort);await a.page.evaluate(()=>window.netstorm.quit()).catch((error)=>{if(!/closed|destroyed/u.test(error.message))throw error;});const exitedA=await waitExit(a);assert.equal(await closedPort(quitPort),true);report.stages.push({stage:'game-quit',exit:exitedA,closedPort:true});
    const closePort=await choosePort();await b.page.evaluate(async(port)=>{window.__lanListener=await window.__lanPort.listen(port);},closePort);
    if(b.control)await new Promise((resolve,reject)=>{const socket=createConnection(b.control);socket.once('error',reject);socket.once('connect',()=>socket.end('close-window\n',resolve));});else await b.page.evaluate(()=>window.netstorm.quit()).catch((error)=>{if(!/closed|destroyed/u.test(error.message))throw error;});
    const exitedB=await waitExit(b);assert.equal(await closedPort(closePort),true);report.stages.push({stage:b.control?'native-window-close':'packaged-game-quit',exit:exitedB,closedPort:true});
    for(const state of apps){
        assert.deepEqual(state.errors,[]);const settings=JSON.parse(new OptionsFileStore(state.user).getItem('netstorm.settings')),expected={welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:1};
        assert.deepEqual(Object.fromEntries(Object.keys(expected).map((key)=>[key,settings.values[key]])),expected); // 정상 Quit의 Settings.save는 전체 기본 키도 저장하므로 최종 비교는 기존 설정값의 보존이다.
        report.stages.push({stage:'settings-preserved',name:state.name,networkBytesUnchanged:true,values:expected});
    }report.ok=true;
}catch(error){report.error=error.stack??String(error);process.exitCode=1;}finally{
    for(const state of apps){if(state.child?.exitCode===null)state.child.kill();if(state.exit)await state.exit;await state.browser?.close().catch(()=>{});report.errors.push(...state.errors);}
    report.apps=apps.map(({name,pid,authority,stderr,stdout,errors})=>({name,pid,authority,stderr,stdout,errors}));fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify({output,ok:report.ok,error:report.error,stages:report.stages}));
}
