// 메인 메뉴 → Multiplayer → 선택 화면 Cancel 이 메인 메뉴와 버튼 입력을 복원하는지 실제 창에서 반복 검사한다(EL-9-66·67).
// 사용: node elecpj/tools/smoke-multiplayer-cancel.mjs 새결과폴더 [--language korean]. 배포본은 NETSTORM_LAN_EXECUTABLE에 지정한다.
// 창을 띄우므로 AGENTS.md 의 예외 호스트이거나 실행 확인을 받은 곳에서만 실행한다. 사용자 자료는 결과 폴더 아래로 격리한다.
// (2026-12-18 WB04-E2796: 선택 창만 닫히고 메뉴가 복원되지 않던 제보 검사)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {readNativeTestWindow} from './native-test-window.mjs';
import {checkMainMenuKnowledge} from './main-menu-knowledge-check.mjs'; // LAN 선택 화면에서 돌아온 메인 메뉴의 지식 창도 본다. (2026-12-30 E3072)

// elecpj 루트와 같은 자리의 도구·저장 장치를 빌리며 renderer 의 Node 권한은 켜지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{chromium}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{OptionsFileStore}=require('../main/options-file-store.js');
const korean=process.argv.includes('--language')&&process.argv[process.argv.indexOf('--language')+1]==='korean';
const output=path.resolve(process.argv[2]||path.join(root,'out','multiplayer-cancel-'+Date.now())),packaged=process.env.NETSTORM_LAN_EXECUTABLE,executable=packaged?path.resolve(packaged):require('electron');
// 검사 결과 보고 객체이며 끝에 report.json 으로 남긴다.
const report={output,packaged:Boolean(packaged),language:korean?'korean':'english',cycles:[],ok:false};
if(fs.existsSync(output))throw new Error('새 결과 폴더가 필요합니다.');fs.mkdirSync(output,{recursive:true});

// 제품 번역을 그대로 읽어 현재 화면의 메인 메뉴·대화창 버튼 이름을 고른다.
const label=(page,key)=>page.evaluate((key)=>window.netstorm._menuLabel(key),key);
// 현재 메뉴·HTML 버튼의 화면 좌표를 실제 마우스로 누른다.
async function click(page,text){
    await page.waitForFunction((text)=>Boolean(window.netstorm._mainMenu.controlPoint(text)),text);
    const point=await page.evaluate((text)=>{const app=window.netstorm,p=app._mainMenu.controlPoint(text),rect=app.canvas.getBoundingClientRect();return{x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},text);
    await page.mouse.click(point.x,point.y,{delay:70});
}
// 살아 있는 Multiplayer Options 창이 있는지 읽는다.
const optionsOpen=(page)=>page.evaluate(()=>{const root=window.netstorm._clientGump;return Boolean(root)&&[...root.createState().entries].some((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});
// 선택 창의 지정한 돌 버튼(cancel·connect)이나 '>' 화살표(arrows 번호)를 실제 포인터로 누른다.
async function option(page,key){
    await page.waitForFunction(()=>{const root=window.netstorm._clientGump;return [...root.createState().entries].some((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});
    const point=await page.evaluate((key)=>{const app=window.netstorm,root=app._clientGump,token=[...root.createState().entries].find((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004)),node=root.node(token),child=Array.isArray(key)?node.arrows[key[1]]:node[key],box=root.collection().bounds(child),rect=app.canvas.getBoundingClientRect();return{x:rect.left+(box.left+box.right)*.5*rect.width/app._layout.logicalWidth,y:rect.top+(box.top+box.bottom)*.5*rect.height/app._layout.logicalHeight};},key);
    await page.mouse.click(point.x,point.y,{delay:70});
}
// 이름/서버 입력 모달의 Cancel 단추를 누른다.
async function cancelInput(page){
    await page.waitForFunction(()=>Boolean(window.netstorm._campaignInputDialogOpen()));
    const point=await page.evaluate(()=>{const app=window.netstorm,root=app._clientGump,node=root.node(app._campaignInputDialogOpen()),box=root.collection().bounds(node.cancel),rect=app.canvas.getBoundingClientRect();return{x:rect.left+(box.left+box.right)*.5*rect.width/app._layout.logicalWidth,y:rect.top+(box.top+box.bottom)*.5*rect.height/app._layout.logicalHeight};});
    await page.mouse.click(point.x,point.y,{delay:70});
    await page.waitForFunction(()=>!window.netstorm._campaignInputDialogOpen());
}
// 처음 실행의 Unnamed 이름 모달만 실제 키 입력으로 확정한다(이미 이름이 있으면 모달이 없다).
async function acceptName(page,name){
    await page.waitForFunction(()=>Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home');await page.keyboard.down('Shift');await page.keyboard.press('End');await page.keyboard.up('Shift');await page.keyboard.type(name,{delay:45});await page.keyboard.press('Enter');
    await page.waitForFunction(()=>!window.netstorm._campaignInputDialogOpen());
}
// 일반 Fort World 와 선택 창이 실제 준비될 때까지 기다린다.
async function waitOptions(page){
    await page.waitForFunction(()=>{const app=window.netstorm,root=app._clientGump;return Boolean(app._campaignWorld?.session().loaded&&app._clientLocal.state().phase[0]===6)&&[...root.createState().entries].some((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});
}
// 복귀 뒤 상태를 읽고 정상 메인 메뉴(World 없음·선택 창 없음·State3)인지 확인한다.
async function mainMenuState(page){
    return page.evaluate(()=>{const app=window.netstorm;return{state:app.state,display:app._campaignDisplayActive(),world:Boolean(app._campaignWorld),guide:Boolean(app._clientGuide?.current()),phase:app._clientLocal.state().phase[0],next:app._clientLocal.state().next[0],dialog:app._mainMenu.dialog?.content?.styleText??null,popup:Boolean(app._mainMenu.popup?.isOpen),title:app.canvas.ownerDocument.title};});
}
// Cancel 뒤 제한 시간 안에 메인 메뉴가 복원되는지 기다리고, 복원되지 않으면 그 상태를 그대로 보고한다.
async function waitMainMenu(page,name){
    try{await page.waitForFunction(()=>{const app=window.netstorm;return !app._campaignWorld&&!app._campaignDisplayActive()&&app._clientLocal.state().phase[0]===3&&app._clientLocal.state().next[0]!==3&&!app._mainMenu.dialog;},null,{timeout:15000});}
    catch(error){const state=await mainMenuState(page);throw new Error(name+': 메인 메뉴 미복원 '+JSON.stringify(state),{cause:error});}
}

// 이번 회차에 띄운 앱의 창, 프로세스, 수집한 로그를 담는 변수이다.
let app;
try{
    // 결과 폴더 아래 앱 폴더와, 한글 이름을 쓴 사용자 자료 폴더 경로이다.
    const directory=path.join(output,'app'),user=path.join(directory,'사용자 자료');fs.mkdirSync(directory,{recursive:true});
    new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:korean?2:1}}));
    // 오류와 외부 요청, 표준 출력을 모을 기록과 격리 환경 변수를 준비한다.
    app={errors:[],consoleErrors:[],external:[],stderr:'',stdout:''};const env={...process.env,NETSTORM_USER_DATA:user,NETSTORM_ROOT_PRESENCE_DATA:path.join(output,'RootPresence')};delete env.NODE_OPTIONS;
    // CDP 주소를 기다리는 약속과 그 해결 함수를 만들고 게임 프로세스를 띄운다.
    let resolveEndpoint,rejectEndpoint;const endpoint=new Promise((resolve,reject)=>{resolveEndpoint=resolve;rejectEndpoint=reject;}),child=spawn(executable,['--remote-debugging-port=0','--user-data-dir='+path.join(directory,'ChromiumProfile'),...(packaged?[]:[root])],{env,windowsHide:false,stdio:['ignore','pipe','pipe']});app.child=child;report.pid=child.pid;
    // 60초 시작 제한 타이머를 걸고, 앱 종료 결과를 기다리는 약속을 만들어 둔다.
    const timer=setTimeout(()=>rejectEndpoint(new Error('앱 Chromium 준비 기한 초과')),60000);app.exit=new Promise((resolve)=>child.once('exit',(code,signal)=>{clearTimeout(timer);rejectEndpoint(new Error('앱 조기 종료:'+code));resolve({code,signal});}));child.once('error',rejectEndpoint);
    child.stdout.on('data',(bytes)=>{app.stdout=(app.stdout+bytes).slice(-65536);});child.stderr.on('data',(bytes)=>{app.stderr=(app.stderr+bytes).slice(-65536);const match=app.stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u);if(match){clearTimeout(timer);resolveEndpoint(match[1]);}});
    // CDP로 앱에 연결해 게임 창 페이지를 얻고 대기 시간을 90초로 늘린다.
    app.browser=await chromium.connectOverCDP(await endpoint);const context=app.browser.contexts()[0],page=context.pages()[0]||await context.waitForEvent('page');page.setDefaultTimeout(90000);
    page.on('pageerror',(error)=>app.errors.push(error.stack??error.message));page.on('console',(message)=>{if(message.type()==='error')app.consoleErrors.push(message.text());});page.on('request',(request)=>{if(/^https?:/iu.test(request.url()))app.external.push(request.url());});
    await enterMainMenu(page);if(process.platform==='win32')report.window=await readNativeTestWindow(child);
    await page.evaluate(()=>{window.netstorm._gameData.set('lastMultiplayerFort','CancelCheck');window.netstorm._gameData.set('lanServerAddress','127.0.0.1');});
    // 메인 메뉴의 Multiplayer, Campaign, Options, Back 단추 문구를 현재 언어로 얻는다.
    const multiplayer=await label(page,'Multiplayer'),campaign=await label(page,'Campaign'),options=await label(page,'Options'),back=await label(page,'Back');

    // 같은 창에서 세 번 왕복한다. 첫 번째만 이름 입력이 필요하다.
    for(let index=1;index<=3;index+=1){
        // 이번 왕복 회차의 기록을 만들어 결과에 넣는다.
        const cycle={index};report.cycles.push(cycle);
        await click(page,multiplayer);if(index===1)await acceptName(page,'CancelTester');await waitOptions(page);
        cycle.name=await page.evaluate(()=>{const bytes=window.netstorm._clientSubscriber.handle();return new TextDecoder().decode(bytes.subarray(0,bytes.indexOf(0)));});
        // 첫 순환에서는 하위 입력창의 개별 취소가 선택 화면을 보존하는지 먼저 확인한다.
        if(index===1){
            await option(page,['arrows',1]);await cancelInput(page);assert.equal(await optionsOpen(page),true,'이름 입력 취소 뒤 선택 화면 보존');cycle.nameCancel=true;
            await option(page,['arrows',2]);await cancelInput(page);assert.equal(await optionsOpen(page),true,'서버 입력 취소 뒤 선택 화면 보존');cycle.serverCancel=true;
        }
        await page.screenshot({path:path.join(directory,`cycle${index}-options.png`)});
        await option(page,'cancel');await waitMainMenu(page,`순환${index}`);
        cycle.afterCancel=await mainMenuState(page);await page.screenshot({path:path.join(directory,`cycle${index}-menu.png`)});
        assert.equal(await optionsOpen(page),false,'선택 창 정리');assert.equal(cycle.afterCancel.guide,false);
        // 복귀한 메인 버튼·입력이 실제로 동작하는지 Campaign → Back, Options → ESC 로 확인한다.
        await click(page,campaign);await page.waitForFunction(()=>Boolean(window.netstorm._mainMenu.dialog));await click(page,back);await page.waitForFunction(()=>!window.netstorm._mainMenu.dialog);cycle.campaign=true;
        await click(page,options);await page.waitForFunction(()=>Boolean(window.netstorm._mainMenu.popup?.isOpen));await page.keyboard.press('Escape');await page.waitForFunction(()=>!window.netstorm._mainMenu.popup?.isOpen);cycle.options=true;if(index===1)cycle.knowledge=await checkMainMenuKnowledge(page,path.join(directory,'knowledge.png'));
    }

    // Connect → LAN 선택의 Host → 대기실 Cancel(대기실 반납) → 선택 화면 Cancel 순서로 연결 뒤 취소 경로를 확인한다.
    await click(page,multiplayer);await waitOptions(page);
    await option(page,'connect');await page.waitForFunction(()=>window.netstorm._mainMenu.dialog?.buttons.some((button)=>button.command.argument==='2'));
    report.choice=await page.evaluate(()=>{const dialog=window.netstorm._mainMenu.dialog;return{buttons:dialog?.buttons?.map((button)=>button.label),text:dialog?.content?.styleText??null};});
    await click(page,'Host Local Battle').catch(async()=>{await click(page,await label(page,'Host Local Battle'));});
    await page.waitForFunction(()=>Boolean(window.netstorm.platform.extensions.invoke('network.client',()=>null,window.netstorm)?.lanLobby().current()?.participants().length));
    // 대기실 Native HTML 의 실제 단추·본문을 보고에 남긴다(번역 단추가 본문 글자로 새지 않아야 한다).
    report.lobby=await page.evaluate(()=>{const app=window.netstorm,dialog=app._mainMenu.dialog;return{buttons:dialog?.buttons?.map((button)=>button.label),text:dialog?.content?.styleText??null,cancel:Array.from(app._resources.translate('Cancel'),(c)=>c.charCodeAt(0)),start:app._resources.translate('Start Battle')};});
    await page.screenshot({path:path.join(directory,'host-lobby.png')});
    await click(page,await label(page,'Cancel'));await page.waitForFunction(()=>!window.netstorm._mainMenu.dialog);
    report.lobbyCancel={optionsOpen:await optionsOpen(page),state:await mainMenuState(page)};
    if(report.lobbyCancel.optionsOpen)await option(page,'cancel');
    await waitMainMenu(page,'대기실 취소 뒤');report.afterLobby=await mainMenuState(page);await page.screenshot({path:path.join(directory,'after-lobby-menu.png')});report.knowledgeAfterLobby=await checkMainMenuKnowledge(page);
    await click(page,campaign);await page.waitForFunction(()=>Boolean(window.netstorm._mainMenu.dialog));await click(page,back);await page.waitForFunction(()=>!window.netstorm._mainMenu.dialog);
    // 프로필·설정은 취소 복귀 때 초기화하지 않는다.
    report.preserved=await page.evaluate(()=>({fort:window.netstorm._gameData.get('lastMultiplayerFort'),server:window.netstorm._gameData.get('lanServerAddress')}));assert.equal(report.preserved.fort,'CancelCheck');assert.equal(report.preserved.server,'127.0.0.1');

    // 정상 종료를 유한 기한 안에 확인한다.
    const at=performance.now();await page.evaluate(()=>window.netstorm.quit()).catch((error)=>{if(!/closed|destroyed/u.test(error.message))throw error;});let quitTimer;
    report.exit=await Promise.race([app.exit,new Promise((resolve,reject)=>{quitTimer=setTimeout(()=>reject(new Error('앱 정상 종료30초 초과')),30000);})]);clearTimeout(quitTimer);report.quitMs=performance.now()-at;assert.equal(report.exit.code,0);
    assert.deepEqual(app.errors,[]);assert.deepEqual(app.consoleErrors,[]);assert.deepEqual(app.external,[]);report.ok=true;
} catch(error){
    report.error=error.stack??error.message;process.exitCode=1;
} finally{
    if(app){report.errors=app.errors;report.consoleErrors=app.consoleErrors;report.external=app.external;report.stderr=app.stderr.slice(-4000);await app.browser?.close().catch(()=>{});if(app.child.exitCode===null&&app.child.signalCode===null)app.child.kill();}
    fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,1));
    console.log(JSON.stringify({ok:report.ok,error:report.error?.split('\n')[0],cycles:report.cycles.length,output}));
}
