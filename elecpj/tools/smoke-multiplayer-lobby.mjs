// 실제 개발/배포 두 창에서 메인 Multiplayer·옵션·LAN 명단/취소·실패/재시도와 정상 종료를 검사한다.
// 사용: node elecpj/tools/smoke-multiplayer-lobby.mjs 새결과폴더. 배포본은 NETSTORM_LAN_EXECUTABLE에 지정한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {readNativeTestWindow} from './native-test-window.mjs';

// 제품 실행 파일과 같은 main 저장/실제 소켓만 빌리며 renderer Node 권한은 켜지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{chromium}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{OptionsFileStore}=require('../main/options-file-store.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
const output=path.resolve(process.argv[2]||path.join(root,'out','multiplayer-lobby-'+Date.now())),packaged=process.env.NETSTORM_LAN_EXECUTABLE,executable=packaged?path.resolve(packaged):require('electron'),report={output,packaged:Boolean(packaged),apps:[],stages:[],ok:false}; // 소유한 프로세스/출력만 종료·기록한다.
if(fs.existsSync(output))throw new Error('새 대기실 결과 폴더가 필요합니다.');fs.mkdirSync(output,{recursive:true});

// OS에서 고른 실제 임시 포트를 반납한 뒤 제품 설정 입력으로 사용한다.
async function choosePort(){const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const address=socket.localAddress(),port=(address[2]<<8)|address[3];socket.close();await socket.waitClosed();return port;}
// 같은 게임의 공개 검사 조회기는 원래 Client 대기실만 읽고 상태/Player를 변경하지 않는다.
async function lobbyState(page){return page.evaluate(()=>{const app=window.netstorm,ui=app.platform.extensions.invoke('network.client',()=>{throw new Error('현재 Client 미준비');},app).lanLobby(),lobby=ui.current(),root=app._clientGump,node=root.node(root.lifetimeState().currentDialog),native=node?{vtable:node.vtable,width:node.requestedWidth,height:node.requestedHeight,commands:node.controls?.slice(0,node.controlCount).map(row=>[row.command,row.parameter])}:null;return{native,participants:lobby?.participants()??[],failed:lobby?.failed()??false,error:lobby?.error()??'',request:Boolean(ui.battleRequest()),phase:app._clientLocal.state().phase[0],next:app._clientLocal.state().next[0],dialog:app._mainMenu.dialog?.content.styleText??null};});}
// 현재 메뉴/HTML 배치의 버튼 중심만 실제 마우스로 누른다.
async function click(page,label){await page.waitForFunction((label)=>Boolean(window.netstorm._mainMenu.controlPoint(label)),label);const point=await page.evaluate((label)=>{const app=window.netstorm,p=app._mainMenu.controlPoint(label),rect=app.canvas.getBoundingClientRect();return{x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},label);await page.mouse.click(point.x,point.y,{delay:70});}
// 원문 옵션의 실제 Gump/하위 돌 버튼 경계를 읽어 같은 포인터 입력으로 선택한다.
async function option(page,key){
    await page.waitForFunction(()=>{const root=window.netstorm._clientGump;return [...root.createState().entries].some((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});
    const point=await page.evaluate((key)=>{const app=window.netstorm,root=app._clientGump,token=[...root.createState().entries].find((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004)),node=root.node(token),box=root.collection().bounds(node[key]),rect=app.canvas.getBoundingClientRect();return{x:rect.left+(box.left+box.right)*.5*rect.width/app._layout.logicalWidth,y:rect.top+(box.top+box.bottom)*.5*rect.height/app._layout.logicalHeight};},key);await page.mouse.click(point.x,point.y,{delay:70});
}
// 실제 키/문자 입력으로 기본 Unnamed의 이름 모달을 확정한다.
async function acceptName(page,name){await page.waitForFunction(()=>Boolean(window.netstorm._campaignInputDialogOpen()));await page.keyboard.press('Home');await page.keyboard.down('Shift');await page.keyboard.press('End');await page.keyboard.up('Shift');await page.keyboard.type(name,{delay:45});await page.keyboard.press('Enter');await page.waitForFunction(()=>!window.netstorm._campaignInputDialogOpen());}
// 같은 정상 프레임과 실제 MessagePort/OS 콜백의 완료만 유한 기한 기다린다.
async function until(read){const end=performance.now()+20000;while(performance.now()<end){if(await read())return;await new Promise((resolve)=>setTimeout(resolve,25));}throw new Error('제품 대기실 관측 기한 초과');} // 각 순회에 실제 창 프레임이 진행할 기회를 준다.
// 같은 Client/World/프레임 결과와 실제 화면을 보존한다.
async function observe(app,name){const state=await lobbyState(app.page);if(state.participants.length||state.failed){assert.equal(state.native?.vtable,0x515e7c);assert.equal(state.native.width,440);assert.equal(state.native.height,0);assert.ok(state.native.commands.some(([code,value])=>code===0x020000c4&&value===6));}report.stages.push({app:app.name,name,...state});console.log(JSON.stringify({app:app.name,stage:name,participants:state.participants.length}));await app.page.screenshot({path:path.join(app.directory,name+'.png')});return state;}
// 독립 사용자/프로필로 실제 창을 띄워 첫 메인 Multiplayer 버튼을 누른다.
async function launch(name,port){
    const directory=path.join(output,name),user=path.join(directory,'사용자 자료');fs.mkdirSync(directory,{recursive:true});new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:1}}));
    const state={name,directory,user,stderr:'',stdout:'',errors:[],consoleErrors:[],external:[]};report.apps.push(state);const env={...process.env,NETSTORM_USER_DATA:user,NETSTORM_ROOT_PRESENCE_DATA:path.join(output,'RootPresence')};delete env.NODE_OPTIONS;
    let resolveEndpoint,rejectEndpoint;const endpoint=new Promise((resolve,reject)=>{resolveEndpoint=resolve;rejectEndpoint=reject;}),child=spawn(executable,['--remote-debugging-port=0','--user-data-dir='+path.join(directory,'ChromiumProfile'),...(packaged?[]:[root])],{env,windowsHide:false,stdio:['ignore','pipe','pipe']});state.child=child;state.pid=child.pid;
    const timer=setTimeout(()=>rejectEndpoint(new Error('대기실 앱 Chromium 준비 기한 초과')),60000);state.exit=new Promise((resolve)=>child.once('exit',(code,signal)=>{clearTimeout(timer);rejectEndpoint(new Error('대기실 앱 조기 종료:'+code));resolve({code,signal});}));child.once('error',rejectEndpoint);child.stdout.on('data',(bytes)=>{state.stdout=(state.stdout+bytes).slice(-65536);});child.stderr.on('data',(bytes)=>{state.stderr=(state.stderr+bytes).slice(-65536);const match=state.stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u);if(match){clearTimeout(timer);resolveEndpoint(match[1]);}});
    state.browser=await chromium.connectOverCDP(await endpoint);const context=state.browser.contexts()[0],page=context.pages()[0]||await context.waitForEvent('page');state.page=page;page.setDefaultTimeout(90000);page.on('pageerror',(error)=>state.errors.push(error.stack??error.message));page.on('console',(message)=>{if(message.type()==='error')state.consoleErrors.push(message.text());});page.on('request',(request)=>{if(/^https?:/iu.test(request.url()))state.external.push(request.url());});
    await enterMainMenu(page);if(process.platform==='win32'){state.window=await readNativeTestWindow(child);assert.ok(state.window.running&&state.window.handle!=='0','실제 표시한 제품 창');}
    await page.evaluate(({name,port})=>{const app=window.netstorm;app._gameData.setInt('lanLobbyPort',port);app._gameData.set('lanServerAddress','127.0.0.1');app._gameData.set('lastMultiplayerFort','Lobby'+name);},{name,port});await click(page,'Multiplayer');await acceptName(page,name);
    await page.waitForFunction(()=>{const app=window.netstorm;return app._campaignWorld?.session().loaded&&app._clientLocal.state().phase[0]===6;});
    state.authority=await page.evaluate(()=>({process:typeof window.process,require:typeof window.require,lan:Object.keys(window.netstormHost.lan)}));assert.deepEqual(state.authority,{process:'undefined',require:'undefined',lan:['open']});await observe(state,'multiplayer-options');return state;
}
// 실제 옵션 Connect부터 동일 LAN 선택을 연다. 원문 Cancel 뒤 Fort를 보존한 재진입은 Connect0 parser를 사용한다.
async function connect(app,reopen=false){if(reopen){await app.page.evaluate(()=>window.netstorm._runScriptCommand({name:'Connect',argument:'0'}));await app.page.waitForFunction(()=>window.netstorm._clientLocal.state().next[0]===0);}await option(app.page,'connect');await app.page.waitForFunction(()=>window.netstorm._mainMenu.dialog?.buttons.some((button)=>button.command.argument==='2'));await nativeChoice(app);}
// 실제 현재 Native HTML 노드와 창 안 메뉴 행·돌 단추를 읽고 같은 화면을 보존한다.
async function nativeChoice(app){
    const native=await app.page.evaluate(()=>{const current=window.netstorm,root=current._clientGump,token=root.lifetimeState().currentDialog,node=root.node(token);return{token,serial:node.serial,vtable:node.vtable,width:node.requestedWidth,height:node.requestedHeight,commands:current._mainMenu.dialog.buttons.map(row=>[row.command.code,row.command.parameter]),text:current._mainMenu.dialog.content.styleText};});
    assert.equal(native.vtable,0x515e7c);assert.equal(native.width,440);assert.equal(native.height,0);assert.deepEqual(native.commands,[2,3,4,7,9,6].map(value=>[0x020000c4,value]));
    app.nativeChoiceCount=(app.nativeChoiceCount??0)+1;await observe(app,'native-lan-choice-'+app.nativeChoiceCount);report.stages.at(-1).native=native;
}
// 실제 주소 입력의 전체 선택/확정·취소를 수행하고 같은 Native 선택 창의 복귀만 기다린다.
async function address(app,value,cancel=false){
    await click(app.page,'Server Address');await app.page.waitForFunction(()=>Boolean(window.netstorm._campaignInputDialogOpen()));
    await app.page.keyboard.press('Home');await app.page.keyboard.down('Shift');await app.page.keyboard.press('End');await app.page.keyboard.up('Shift');await app.page.keyboard.type(value,{delay:15});
    if(cancel){const point=await app.page.evaluate(()=>{const current=window.netstorm,root=current._clientGump,node=root.node(current._campaignInputDialogOpen()),box=root.collection().bounds(node.cancel),rect=current.canvas.getBoundingClientRect();return{x:rect.left+(box.left+box.right)*.5*rect.width/current._layout.logicalWidth,y:rect.top+(box.top+box.bottom)*.5*rect.height/current._layout.logicalHeight};});await app.page.mouse.click(point.x,point.y,{delay:70});}else await app.page.keyboard.press('Enter'); // 원문 취소는 실제 Cancel 단추 경계로 수행한다.
    await app.page.waitForFunction(()=>!window.netstorm._campaignInputDialogOpen()&&Boolean(window.netstorm._mainMenu.controlPoint('Host Local Battle')));await nativeChoice(app);
}
// 정상 종료30초를 지키며 지연 시 CDP 분리 전/후 OS 창/종료를 구분해서 기록한다.
async function quit(app){
    const at=performance.now();await app.page.evaluate(()=>window.netstorm.quit()).catch((error)=>{if(!/closed|destroyed/u.test(error.message))throw error;});let timer;
    try{app.exitResult=await Promise.race([app.exit,new Promise((resolve,reject)=>{timer=setTimeout(()=>reject(new Error('대기실 앱 정상 종료30초 초과')),30000);})]);assert.equal(app.exitResult.code,0);app.quitMs=performance.now()-at;}
    catch(error){if(process.platform==='win32')app.windowAtTimeout=await readNativeTestWindow(app.child);const detached=performance.now();await app.browser.close().catch(()=>{});app.browser=null;let diagnostic;app.exitAfterDisconnect=await Promise.race([app.exit,new Promise((resolve)=>{diagnostic=setTimeout(()=>resolve(null),5000);})]).finally(()=>clearTimeout(diagnostic));app.disconnectWaitMs=performance.now()-detached;throw error;}
    finally{clearTimeout(timer);}
}

try{
    // 빈 포트를 고른 뒤 그 포트를 쓰는 Host 창과 Peer 창을 차례로 띄운다.
    const port=await choosePort();report.port=port;const host=await launch('Host',port),peer=await launch('Peer',port);
    await option(host.page,'cancel');await host.page.waitForFunction(()=>{const root=window.netstorm._clientGump;return ![...root.createState().entries].some((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});await observe(host,'options-cancel');
    await connect(host,true);await address(host,'127.0.0.2');assert.equal(await host.page.evaluate(()=>window.netstorm._gameData.get('lanServerAddress')),'127.0.0.2');
    await address(host,'127.0.0.3',true);assert.equal(await host.page.evaluate(()=>window.netstorm._gameData.get('lanServerAddress')),'127.0.0.2');await address(host,'127.0.0.1');
    await click(host.page,'Host Local Battle');await until(async()=>Boolean((await lobbyState(host.page)).participants.length));await observe(host,'host-lobby');
    await connect(peer);await click(peer.page,'Join Local Battle');await until(async()=>(await lobbyState(host.page)).participants.length===2&&(await lobbyState(peer.page)).participants.length===2);await observe(host,'two-player-host');await observe(peer,'two-player-peer');
    await click(peer.page,'Cancel');await until(async()=>(await lobbyState(host.page)).participants.length===1);await observe(host,'peer-left');await connect(peer);await click(peer.page,'Join Local Battle');await until(async()=>(await lobbyState(peer.page)).participants.length===2);await observe(peer,'join-retry');
    await click(host.page,'Cancel');await until(async()=>(await lobbyState(peer.page)).failed);await observe(peer,'host-left-failure');await click(peer.page,'Cancel');
    await connect(host);await click(host.page,'Host Local Battle');await until(async()=>(await lobbyState(host.page)).participants.length===1);await observe(host,'same-port-rehost');
    await quit(peer);await quit(host);
    for(const app of report.apps){assert.deepEqual(app.errors,[]);assert.deepEqual(app.consoleErrors,[]);assert.deepEqual(app.external,[]);} // 실제 오류/검증 서버 접속을 빈 성공으로 마스킹하지 않는다.
    report.ok=true;
}catch(error){report.error=error.stack??String(error);process.exitCode=1;for(const app of report.apps)if(app.page&&!app.page.isClosed())await app.page.screenshot({path:path.join(app.directory,'failure.png')}).catch(()=>{});} // 실패 시 같은 실제 창을 증거로 남긴다.
finally{
    for(const app of report.apps){if(app.child?.exitCode===null)app.child.kill();if(app.exit)await app.exit;await app.browser?.close().catch(()=>{});delete app.child;delete app.browser;delete app.page;delete app.exit;} // 직접 띄운 자기 프로세스만 최종 반납한다.
    fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify({output,ok:report.ok,error:report.error,stages:report.stages.map(({app,name,participants})=>({app,name,participants:participants.length}))}));
}
