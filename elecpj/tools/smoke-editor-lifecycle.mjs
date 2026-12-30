// 실제 개발/배포 창에서 Edit→메뉴→같은 앱 재초기화→Edit와 열린 이름 모달의 최종 반납을 검사한다.
// 사용: node elecpj/tools/smoke-editor-lifecycle.mjs 새_결과폴더. 배포판은 NETSTORM_EDITOR_EXECUTABLE에 Netstorm.exe를 지정한다.
// NETSTORM_EDITOR_DETACH=1은 Windows에서 quit 전 CDP만 반납한다. HIDE=1은 과거 숨김 실행 조건의 진단용이다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {readNativeTestWindow} from './native-test-window.mjs';
import {checkMainMenuKnowledge} from './main-menu-knowledge-check.mjs'; // 편집기에서 돌아온 메인 메뉴의 지식 창도 본다. (2026-12-30 E3072)

// 제품 실행 파일/공개 Chromium 검사 연결만 사용한다. 렌더러 Node 권한은 켜지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{chromium}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{OptionsFileStore}=require('../main/options-file-store.js');
const output=path.resolve(process.argv[2]||path.join(root,'out','editor-lifecycle-'+Date.now())),packaged=process.env.NETSTORM_EDITOR_EXECUTABLE,executable=packaged?path.resolve(packaged):require('electron'),user=path.join(output,'사용자 자료'),hiddenLaunch=process.env.NETSTORM_EDITOR_HIDE==='1',report={output,packaged:Boolean(packaged),hiddenLaunch,stages:[],errors:[],consoleErrors:[],ok:false}; // 숨김 실행은 이전 검사 조건을 재현하는 진단 선택이며 기본은 실제 창 표시다.
let child,browser,page,exited,stderr='',stdout=''; // 실패 시에도 이 시험이 띄운 프로세스만 반납한다.
// 실제 OS 창 관측이 끝난 뒤 quit을 실행할 여유다. 분리부터 종료까지 전체30초 기한에는 이 대기도 포함한다.
const DETACHED_QUIT_DELAY=10000;
if(fs.existsSync(output))throw new Error('새 편집 수명 결과 폴더가 필요합니다.');fs.mkdirSync(output,{recursive:true});
if(process.env.NETSTORM_EDITOR_DETACH==='1'&&process.platform!=='win32')throw new Error('OS 창 생존을 대조하는 CDP 분리 검사는 현재 Windows 전용입니다.');

// 원래 UI가 제공한 버튼 중심을 실제 마우스로 누른다.
async function click(label) {
    await page.waitForFunction((label)=>Boolean(window.netstorm._mainMenu.controlPoint(label)),label);
    const p=await page.evaluate((label)=>{const app=window.netstorm,p=app._mainMenu.controlPoint(label),r=app.canvas.getBoundingClientRect();return{x:r.left+p.x*r.width/app._layout.logicalWidth,y:r.top+p.y*r.height/app._layout.logicalHeight};},label);await page.mouse.click(p.x,p.y,{delay:60});
}

// 같은 실제 목록의 TEST01 행을 선택한다. 다음 페이지도 실제 버튼으로만 넘긴다.
async function edit() {
    await click('Edit');let target;
    // 목록의50행 페이지를 유한 횟수 방문한다.
    for(let index=0;index<30;index++) {
        await page.waitForFunction(()=>Boolean(window.netstorm._mainMenu.dialog?.menu));
        const current=await page.evaluate(()=>{const items=window.netstorm._mainMenu.dialog.menu.items,text=(item)=>item?.fragments.map((part)=>String.fromCharCode(...part.bytes)).join('');return{target:text(items.find((item)=>item.command?.name?.toLowerCase()==='readfort'&&item.command.argument.toLowerCase()==='test01')),next:text(items.find((item)=>item.command?.name?.toLowerCase()==='scrollmaplist'&&Number(item.command.argument)>0))};});
        if(current.target){target=current.target;break;}if(!current.next)break;await click(current.next);
    }
    assert.ok(target,'실제 Edit 목록 TEST01');await click(target);
    await page.waitForFunction(()=>{const app=window.netstorm;return app._campaignDisplayActive()&&app._campaignWorld?.session().loaded&&app._clientFort.current()==='TEST01'&&app._clientLocal.state().phase[0]===4;});
}

// 같은 앱/새 Client 물리와 실제 World 진입 결과만 관찰한다.
async function observe(stage) {
    const state=await page.evaluate(()=>{const app=window.netstorm;return{fort:app._clientFort.current(),editor:app._clientGameplay.world.editor,loaded:app._campaignWorld?.session().loaded,phase:app._clientLocal.state().phase[0],bindings:app._clientConnections.bindings.size,process:typeof window.process,require:typeof window.require};});assert.equal(state.editor,1);assert.equal(state.loaded,true);assert.equal(state.phase,4);assert.equal(state.process,'undefined');assert.equal(state.require,'undefined');report.stages.push({stage,...state});await page.screenshot({path:path.join(output,stage+'.png')});
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:1}}));
    // DevTools 접속 주소를 전달할 Promise와 격리된 실행 환경을 준비한다.
    let resolveEndpoint,rejectEndpoint;const endpoint=new Promise((resolve,reject)=>{resolveEndpoint=resolve;rejectEndpoint=reject;}),env={...process.env,NETSTORM_USER_DATA:user};delete env.NODE_OPTIONS;
    child=spawn(executable,['--remote-debugging-port=0','--user-data-dir='+path.join(output,'ChromiumProfile'),...(packaged?[]:[root])],{env,windowsHide:hiddenLaunch,stdio:['ignore','pipe','pipe']});
    // Chromium 준비가 60초를 넘기면 실패시키는 타이머다.
    const timer=setTimeout(()=>rejectEndpoint(new Error('편집 검사 Chromium 준비 기한 초과')),60000);exited=new Promise((resolve)=>child.once('exit',(code,signal)=>{clearTimeout(timer);rejectEndpoint(new Error('편집 앱 조기 종료:'+code));resolve({code,signal});}));child.once('error',rejectEndpoint);child.stdout.on('data',(bytes)=>{stdout=(stdout+bytes).slice(-32768);});child.stderr.on('data',(bytes)=>{stderr=(stderr+bytes).slice(-32768);const match=stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u);if(match){clearTimeout(timer);resolveEndpoint(match[1]);}});
    // DevTools 프로토콜로 앱에 붙어 첫 페이지와 컨텍스트를 얻는다.
    browser=await chromium.connectOverCDP(await endpoint);const context=browser.contexts()[0];page=context.pages()[0]||await context.waitForEvent('page');page.setDefaultTimeout(90000);page.on('pageerror',(error)=>report.errors.push(error.stack??error.message));page.on('console',(message)=>{if(message.type()==='error')report.consoleErrors.push(message.text());});
    await enterMainMenu(page);if(process.platform==='win32'){report.windowAtMenu=await readNativeTestWindow(child);assert.ok(report.windowAtMenu.running);if(!hiddenLaunch)assert.notEqual(report.windowAtMenu.handle,'0','실제 표시한 시험 창');}await edit();await observe('first-edit');
    await page.evaluate(()=>window.netstorm._runScriptCommand({name:'SaveGoMain',argument:0}));await page.waitForFunction(()=>window.netstorm.state==='mainMenu'&&!window.netstorm._campaignWorld);
    report.knowledge=await checkMainMenuKnowledge(page,path.join(output,'knowledge-after-edit.png'));
    await page.evaluate(()=>{const app=window.netstorm;window.__editorBefore={app,local:app._clientLocal,connections:app._clientConnections,players:app._clientPlayers};const root=app._root;app.destroy();app.init(root);});await page.waitForFunction(()=>window.netstorm.state==='clickToStart');await enterMainMenu(page);
    // 앱을 파괴하고 다시 만든 뒤의 객체들이 새것인지 비교할 값을 읽는다.
    const identity=await page.evaluate(()=>{const app=window.netstorm,old=window.__editorBefore;return{sameApp:old.app===app,newLocal:old.local!==app._clientLocal,newRegistry:old.connections!==app._clientConnections,newPlayers:old.players!==app._clientPlayers,oldBindings:old.connections.bindings.size};});assert.deepEqual(identity,{sameApp:true,newLocal:true,newRegistry:true,newPlayers:true,oldBindings:0});report.stages.push({stage:'same-app-reinitialized',...identity});
    await edit();await observe('second-edit');
    // 활성 World의 직접 destroy/init도 실제 정리 순서로 검증한다.
    const active=await page.evaluate(()=>{const app=window.netstorm,registry=app._clientConnections,root=app._root,world=app._campaignWorld,events=[],end=app._mods.end.bind(app._mods),shutdown=registry.shutdownDevices.bind(registry),dispose=world.dispose.bind(world); // 실제 제품 호출 순서만 관찰하고 반환/상태를 대체하지 않는다.
        app._mods.end=(reason)=>{events.push('mods:'+reason);return end(reason);};registry.shutdownDevices=()=>{events.push('native');return shutdown();};world.dispose=()=>{events.push('world');return dispose();};app.destroy();const result={worldReleased:app._campaignWorld===null,oldBindings:registry.bindings.size,events};app.init(root);return result;});assert.equal(active.worldReleased,true);assert.equal(active.oldBindings,0);assert.equal(active.events[0],'mods:destroy');assert.ok(active.events.includes('native')&&active.events.includes('world'));assert.ok(active.events.indexOf('native')<active.events.indexOf('world'));report.stages.push({stage:'active-editor-destroyed',...active});await page.waitForFunction(()=>window.netstorm.state==='clickToStart');await enterMainMenu(page);
    await click('Edit');await click('Create New Map');await page.waitForFunction(()=>Boolean(window.netstorm.platform.extensions.invoke('input.dialog',()=>0,window.netstorm)));await page.screenshot({path:path.join(output,'new-fort-before-quit.png')});
    // 진단 선택 시 기존 보호 로그로 메인 활동 버퍼만 저장한다. 종료 조건/기한/게임 상태는 바꾸지 않는다.
    if(process.env.NETSTORM_EDITOR_TRACE==='1')await page.evaluate(()=>window.netstormHost.log({level:'warning',scope:'test.editor-lifecycle',message:'편집 수명 시험의 실제 종료 전 메인 활동 저장'}));
    const quitAt=performance.now(),detach=process.env.NETSTORM_EDITOR_DETACH==='1'; // 분리 시험은 실제 quit 호출만 예약하며 원래30초 총기한을 늘리지 않는다.
    if(detach){await page.evaluate((delay)=>{window.setTimeout(()=>{void window.netstorm.quit();},delay);},DETACHED_QUIT_DELAY);await browser.close();browser=null;report.detachedWindow=await readNativeTestWindow(child);report.disconnectMs=performance.now()-quitAt;assert.ok(report.detachedWindow.running&&report.detachedWindow.handle!=='0');assert.ok(report.disconnectMs<DETACHED_QUIT_DELAY,'실제 quit 실행 전 CDP 분리/창 생존 확인');report.quitResult='scheduled-after-disconnect';}
    // 아직 종료 전이면 quit을 호출하고, 앱이 제한 시간 안에 종료 코드 0으로 끝나는지 확인한다.
    else report.quitResult=await page.evaluate(()=>window.netstorm.quit()).catch((error)=>{if(!/closed|destroyed/u.test(error.message))throw error;return'closed';});let quitTimer;const exit=await Promise.race([exited,new Promise((resolve,reject)=>{quitTimer=setTimeout(()=>reject(new Error('편집 앱 정상 종료 기한 초과')),detach?Math.max(1,30000-(performance.now()-quitAt)):30000);})]).finally(()=>clearTimeout(quitTimer));report.quitMs=performance.now()-quitAt;assert.equal(exit.code,0);report.stages.push({stage:'name-modal-quit',exit});assert.deepEqual(report.errors,[]);assert.deepEqual(report.consoleErrors,[]);report.ok=true;
}catch(error){report.error=error.stack??String(error);report.pageClosed=page?.isClosed();process.exitCode=1;if(page&&!page.isClosed())await page.screenshot({path:path.join(output,'failure.png')}).catch(()=>{});
    // 창 반납 뒤 종료 시간 초과만 추가 관측한다. CDP 연결만 끊고 원래 실패/30초 기준은 유지한다.
    if(report.pageClosed&&/정상 종료 기한/u.test(error.message)&&child?.exitCode===null&&browser){report.windowAtTimeout=await readNativeTestWindow(child).catch((failure)=>({error:failure.message}));report.aliveBeforeDisconnect=child.exitCode===null&&child.signalCode===null;const detached=Date.now();await browser.close().catch(()=>{});browser=null;let diagnosticTimer;report.exitAfterDisconnect=await Promise.race([exited,new Promise((resolve)=>{diagnosticTimer=setTimeout(()=>resolve(null),5000);})]).finally(()=>clearTimeout(diagnosticTimer));report.disconnectWaitMs=Date.now()-detached;}
}finally{
    if(child?.exitCode===null)child.kill();if(exited)await exited;await browser?.close().catch(()=>{});Object.assign(report,{stderr,stdout,pid:child?.pid});fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify({output,ok:report.ok,error:report.error,stages:report.stages}));
}
