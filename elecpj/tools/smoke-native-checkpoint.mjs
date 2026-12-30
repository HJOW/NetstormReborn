// Windows 새 배포판 두 창의 정상 시작·활동·비영 통계와 종료 후 재읽기를 검증한다.
// 사용: node elecpj/tools/smoke-native-checkpoint.mjs <배포 폴더> <새 결과 폴더> <host/bot 프로필 부모> [normal|early-present|early-absent]
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createHash} from 'node:crypto';
import {createRequire} from 'node:module';
import {launchPackagedTest} from './packaged-test-session.mjs';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {readLanRecoveryCheckpoint,deleteLanRecoveryCheckpoint} from '../src/network/lan-recovery-store.js';
// 실제 메인의 설정/OS 포트 장치만 빌리며 renderer에 Node 권한을 추가하지 않는다.
const {OptionsFileStore}=createRequire(import.meta.url)('../main/options-file-store.js'),{RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js'),{SavedStateFile}=createRequire(import.meta.url)('../main/saved-state-file.js');
// 입력과 출력은 재사용하지 않는 명시 경로이며 기존 자료는 읽기만 한다.
const [packageInput,outputInput,sourceInput,scenario='normal']=process.argv.slice(2);
if(!packageInput||!outputInput||!sourceInput)throw new Error('배포/새 결과/host·bot 입력 프로필 경로가 필요합니다.');
if(!['normal','early-present','early-absent'].includes(scenario))throw new Error('정상 또는 기존/부재 체크포인트의 조기 상실 검사를 선택하세요.');
// 배포, 결과, 입력 프로필의 절대 경로와 검사 보고서, 띄운 앱 목록을 준비한다.
const directory=path.resolve(packageInput),output=path.resolve(outputInput),source=path.resolve(sourceInput),report={directory,source,scenario,cases:[],normalExits:0,passed:false},live=[];
if(fs.existsSync(output)||output===source||output.startsWith(source+path.sep))throw new Error('입력 밖의 새 결과 폴더가 필요합니다.');
// 모든 상위와 선택 경로에서 junction/링크를 거부한다.
function noLinks(target){for(let current=target;;current=path.dirname(current)){if(fs.existsSync(current)&&fs.lstatSync(current).isSymbolicLink())throw new Error('검사 경로의 링크 금지:'+current);if(path.dirname(current)===current)break;}}
// 파일 해시는 불변 확인용이며 입력 일반 파일만 재귀적으로 읽는다.
function fingerprint(root){const result={};const visit=(folder)=>{for(const entry of fs.readdirSync(folder,{withFileTypes:true})){const file=path.join(folder,entry.name);assert.equal(fs.lstatSync(file).isSymbolicLink(),false);if(entry.isDirectory())visit(file);else{assert.ok(entry.isFile());result[path.relative(root,file).replaceAll('\\','/')]=digest(fs.readFileSync(file));}}};visit(root);return result;}
// 기존 라이브러리의 SHA-256으로 자료 동일성만 확인한다.
function digest(bytes){return createHash('sha256').update(bytes).digest('hex');}
// 정해진35섹션의 길이를 모두 검사하고 CoreData 앞10BYTE만 복사한다. 미사용 꼬리는 섹션으로 해석하지 않는다.
function diskCore(file){const data=fs.readFileSync(file);assert.equal(data[0],0x46);let at=2,core=null;for(let section=0;section<35;section++){const width=data.readUInt16LE(at);assert.ok(width>=2&&at+width<=data.length);if(section===3){assert.ok(width>=12);core=Array.from(data.subarray(at+2,at+12));}at+=width;}assert.ok(core);return core;}
// 같은 실제 조건을 유한 기한 동안 읽으며 게임 상태/시각을 주입하지 않는다.
async function until(read,label,timeout=90000){const end=performance.now()+timeout;while(performance.now()<end){const value=await read();if(value)return value;await new Promise(resolve=>setTimeout(resolve,100));}throw new Error('실제 검사 기한 초과:'+label);}
// OS가 선택한 자기 임시 포트를 반납한 뒤 옵션 입력에 사용한다.
async function port(){const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const address=socket.localAddress(),number=(address[2]<<8)|address[3];socket.close();await socket.waitClosed();return number;}
// 현재 표시 부모의 좌표로 실제 마우스 입력을 전달한다.
async function click(page,label){await page.bringToFront();await page.waitForFunction(label=>Boolean(window.netstorm._mainMenu.controlPoint(label)),label);const point=await page.evaluate(label=>{const app=window.netstorm,point=app._mainMenu.controlPoint(label),rect=app.canvas.getBoundingClientRect();return{x:rect.left+point.x*rect.width/app._layout.logicalWidth,y:rect.top+point.y*rect.height/app._layout.logicalHeight};},label);await page.mouse.click(point.x,point.y,{delay:70});}
// 실제 일반 Fort의 옵션 창에서 Connect 돌 단추의 현재 영역을 클릭한다.
async function connect(page){await page.bringToFront();await page.waitForFunction(()=>{const root=window.netstorm._clientGump;return [...root.createState().entries].some(token=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});const point=await page.evaluate(()=>{const app=window.netstorm,root=app._clientGump,token=[...root.createState().entries].find(token=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004)),node=root.node(token),box=root.collection().bounds(node.connect),rect=app.canvas.getBoundingClientRect();return{x:rect.left+(box.left+box.right)*.5*rect.width/app._layout.logicalWidth,y:rect.top+(box.top+box.bottom)*.5*rect.height/app._layout.logicalHeight};});console.log(JSON.stringify({stage:'connect-point',point,focused:await page.evaluate(()=>document.hasFocus())}));await page.mouse.move(point.x,point.y);await new Promise(resolve=>setTimeout(resolve,150));await page.mouse.click(point.x,point.y,{delay:100});await new Promise(resolve=>setTimeout(resolve,1000));console.log(JSON.stringify({stage:'connect-after',value:await page.evaluate(()=>({dialog:window.netstorm._mainMenu.dialog?.content?.styleText??null,applicationState:window.netstorm.state,fixed:window.netstorm.options.fixedFrameMs,hidden:document.hidden,frame:window.netstorm._gameClock.time().number,paused:window.netstorm._gameClock.paused(),nativeInput:window.netstorm._clientNativeInputEnabled,display:window.netstorm._campaignDisplayActive(),input:Boolean(window.netstorm._campaignUserInput),first:window.netstorm._clientInputQueue.peek(),pointer:{...window.netstorm._input.pointer},queue:window.netstorm._clientInputQueue.size}))}));}
// 현재 Client의 실제 owner/Core와 수신 기록·타이머만 읽는다.
async function state(app){return app.page.evaluate(()=>{const app=window.netstorm,session=app._campaignWorld?.session(),local=app._clientLocal;return{phase:local.state().phase[0],next:local.state().next[0],loaded:session?.loaded??false,ready:session?.localConnectionReady()??false,connecting:app._campaignWorld?.connecting??true,owner:app._clientGameplay.player.battleOwner,core:app._clientCoreData.current?Array.from(app._clientCoreData.current):null,applicationState:app.state,fixed:app.options.fixedFrameMs,hidden:document.hidden,focused:document.hasFocus(),frame:app._gameClock.time().number,paused:app._gameClock.paused(),nativeInput:app._clientNativeInputEnabled,display:app._campaignDisplayActive(),input:Boolean(app._campaignUserInput),queue:app._clientInputQueue.size,first:app._clientInputQueue.peek(),end:local.loginEnd().value,begin:local.begin().value,heartbeats:session?.localConnectionPackets().filter(type=>type===0x64).length??0,dialog:app._mainMenu?.dialog?.content?.styleText??null,inspectionCalls:window.nativeCheckpointReads??[],question:Boolean(app._mainMenu?.dialog?.buttons?.some(button=>button.command.name==='StateReconnect'))};});}
// 복구 거래의 기존 reader로 현재 확정 세대만 읽고 새 파일/실제 현재 Core/타이머 완료를 대조한다.
function checkpoint(app,current){const file=path.join(app.record.user,'Saves','!state.dat'),result=readLanRecoveryCheckpoint(file);if(!['Ordinary','LanEmpty'].includes(result.kind))return null;const image=Buffer.from(result.nativeImage);if(image.length!==976||digest(image)===app.record.beforeCheckpoint||image.readUInt32LE(972)!==0)return null;assert.equal(image.readUInt32LE(260),current.owner);const core=Array.from(image.subarray(272+(current.owner-1)*86+76,272+current.owner*86));assert.deepEqual(core,current.core);return{kind:result.kind,sha256:digest(image),owner:current.owner,core,loginEnd:image.readUInt32LE(972)};}
// 한 실제 실행본과 자기 오류/파일 기록을 연결한다. 재실행에서도 같은 Fort 선택만 사용한다.
async function launch(record,restart=false){const application=await launchPackagedTest(directory,record.user),page=await application.firstWindow(),entry={record,application,page,closed:false};live.push(entry);const placement=await application.positionWindow(record.role==='Host'?0:800,0);console.log(JSON.stringify({stage:'window',role:record.role,placement}));const observation={restart,placement,errors:[],warnings:[],external:[]};record.runs.push(observation);entry.observation=observation;page.on('pageerror',error=>observation.errors.push(error.stack??error.message));page.on('console',message=>{if(message.type()==='error')observation.errors.push(message.text());if(message.type()==='warning')observation.warnings.push(message.text());});page.on('request',request=>{if(/^https?:/iu.test(request.url()))observation.external.push(request.url());});await page.goto('netstorm-app://game/index.html?title=1&mute&aspect=4:3&lang=english');await enterMainMenu(page);
    if(restart)await page.evaluate(()=>{const app=window.netstorm,recovery=app.platform.extensions.invoke('network.client',()=>{throw new Error('현재 Client 없음');},app).lanRecovery();window.nativeCheckpointReads=[];
        // 원래 Inspect/Apply 호출을 그대로 실행하고 현재 Core와 반환만 기록한다.
        for(const name of ['inspectSaved','readSaved']){const original=recovery[name].bind(recovery);recovery[name]=(...args)=>{const before=Array.from(app._clientCoreData.current??[]),value=original(...args);window.nativeCheckpointReads.push({name,value,before,after:Array.from(app._clientCoreData.current??[])});return value;};}
    });
    await page.evaluate(({fort,lobby,game,restart})=>{const app=window.netstorm;app._gameData.set('startupStateCheck',restart?1:0);app._gameData.set('lastMultiplayerFort',fort);app._gameData.setInt('lanLobbyPort',lobby);app._gameData.setInt('gameServerPort',game);app._gameData.set('lanServerAddress','127.0.0.1');app._interpretClientStateOptions();},{fort:record.fort,lobby:report.ports[0],game:record.gamePort,restart});await click(page,'Multiplayer');await until(async()=>{const current=await state(entry);return current.phase===6&&(current.loaded||(restart&&current.question))?current:null;},'일반 Fort/복구 질문');observation.initial=await state(entry);if(!restart)assert.deepEqual(observation.initial.core,record.sourceCore);else{assert.ok(observation.initial.inspectionCalls.some(call=>call.name==='inspectSaved'));for(const call of observation.initial.inspectionCalls){assert.equal(call.name,'inspectSaved');assert.deepEqual(call.after,call.before);}}return entry;}
// 같은 앱의 정상 종료와 실제 디스크 Fort를 확인한다.
async function close(app){await app.application.close();app.closed=true;report.normalExits++;app.observation.diskCore=diskCore(path.join(app.record.user,'CustomMaps','D',app.record.fort+'.fort'));assert.deepEqual(app.observation.errors,[]);assert.deepEqual(app.observation.warnings,[]);assert.deepEqual(app.observation.external,[]);}
// 자기 복사본의 Native·metadata·교체 잔여 전부를 파일명/해시로 읽는다.
function checkpointFiles(record){const folder=path.join(record.user,'Saves'),result={};for(const name of fs.readdirSync(folder).filter(name=>name.startsWith('!state.dat')).sort()){const file=path.join(folder,name);assert.ok(fs.lstatSync(file).isFile());result[name]=digest(fs.readFileSync(file));}return result;}
// 상대의 실제 준비 함수에 CDP 중단점을 걸어 State7 호출 진입만 일시 정지한다. 게임 함수를 교체하지 않는다.
async function armEarlyPeer(peer){
    const debuggerSession=await peer.page.context().newCDPSession(peer.page);await debuggerSession.send('Debugger.enable');let paused=null;debuggerSession.on('Debugger.paused',event=>{paused=event;});
    // 같은 실제 Session prototype의 함수 객체만 읽어 원래 호출 위치에 결속한다.
    const selected=await debuggerSession.send('Runtime.evaluate',{expression:'Object.getPrototypeOf(window.netstorm._campaignWorld.session()).prepareLocalConnectionForState',objectGroup:'native-partial-loss'});
    assert.ok(selected.result.objectId);
    const {breakpointId}=await debuggerSession.send('Debugger.setBreakpointOnFunctionCall',{objectId:selected.result.objectId,condition:'window.netstorm._clientLocal.state().current[0] === 7'});
    return{debuggerSession,breakpointId,paused:()=>paused};
}
// 실제 Fort1/2·로그인14·Begin0인 호스트만 중단한 뒤 상대를 재개하고 현재 파일/통계를 확인한다.
async function earlyLoss(host,peer,hold){
    try{
        const paused=await until(()=>hold.paused(),'상대 실제 State7 준비 정지');
        const observed=await hold.debuggerSession.send('Debugger.evaluateOnCallFrame',{callFrameId:paused.callFrames[0].callFrameId,expression:'({phase:window.netstorm._clientLocal.state().phase[0],current:window.netstorm._clientLocal.state().current[0],frame:window.netstorm._gameClock.time().number,forts:window.netstorm._clientPlayers.fortCount().value,begin:window.netstorm._clientLocal.begin().value,core:Array.from(window.netstorm._clientCoreData.current??[])})',returnByValue:true});report.peerHeld=observed.result.value;assert.equal(report.peerHeld.current,7);await hold.debuggerSession.send('Debugger.removeBreakpoint',{breakpointId:hold.breakpointId});
        report.lossWindow=await until(async()=>{const current=await host.page.evaluate(()=>{const app=window.netstorm,local=app._clientLocal;return{phase:local.state().phase[0],forts:app._clientPlayers.fortCount().value,begin:local.begin().value,end:local.loginEnd().value,server:app._surfaceStorage.authority.server,boss:app._surfaceStorage.authority.boss,frame:app._gameClock.time().number,core:Array.from(app._clientCoreData.current??[])};});return current.phase===14&&current.forts===1&&current.begin===0&&current.end!==0&&current.server&&current.boss?current:null;},'실제 서버 Fort1/2·로그인14·Begin0',35000);
        for(const app of [host,peer])assert.deepEqual(checkpointFiles(app.record),app.record.beforeFiles); // 실제 부분 적재의 게시 차단을 파일 전체로 확인한다.
        await host.page.screenshot({path:path.join(output,'Host','partial-before-loss.png')});report.intentionalHostExit=await host.application.terminateOwn();assert.ok((Number.isInteger(report.intentionalHostExit.code)&&report.intentionalHostExit.code!==0)||typeof report.intentionalHostExit.signal==='string','실제 소유 호스트의 비정상 OS 종료');host.closed=true;host.observation.diskCore=diskCore(path.join(host.record.user,'CustomMaps','D',host.record.fort+'.fort'));
        await hold.debuggerSession.send('Debugger.resume');await new Promise(resolve=>setTimeout(resolve,5000));report.peerAfterLoss=await state(peer);assert.ok(report.peerAfterLoss.frame>report.peerHeld.frame,'실제 상대 재개 뒤 프레임 전진');await close(peer);
        for(const app of [host,peer]){ // 원래 비영 통계와 기존/부재 체크포인트를 정상 종료 후에도 보존해야 한다.
            assert.deepEqual(app.observation.diskCore,app.record.sourceCore);assert.deepEqual(checkpointFiles(app.record),app.record.beforeFiles);app.record.expectedCore=app.record.sourceCore;
        }
    }finally{await hold.debuggerSession.send('Debugger.removeBreakpoint',{breakpointId:hold.breakpointId}).catch(()=>{});await hold.debuggerSession.send('Debugger.resume').catch(()=>{});await hold.debuggerSession.detach().catch(()=>{});} // 실패에도 자기 상대를 정지 상태로 남기지 않는다.
}
// 두 입력 프로필과 출력의 모든 상위를 먼저 확인한다.
for(const target of [directory,source,output])noLinks(target);
// 결과 폴더를 만들고 루트 점유 표시가 그 안에 남게 환경 변수를 잠시 바꾼다.
fs.mkdirSync(output);const previousPresence=process.env.NETSTORM_ROOT_PRESENCE_DATA;process.env.NETSTORM_ROOT_PRESENCE_DATA=path.join(output,'RootPresence');
try{
    const ports=new Set();while(ports.size<3)ports.add(await port());report.ports=[...ports]; // 서로 다른 대기실/두 게임 listener 입력이다.
    for(const [index,role,profile,fort] of [[0,'Host','host','Nativehost'],[1,'Peer','bot','Nativebot']]){ // 원본 두 프로필을 각각 새 사용자 자료로만 복사한다.
        // 원본 프로필을 역할별 새 사용자 폴더에 복사하고 비교용 지문과 Core를 기록한다.
        const input=path.join(source,profile,'user'),folder=path.join(output,role),user=path.join(folder,'UserData');noLinks(input);const record={role,input,user,fort,gamePort:report.ports[index+1],sourceBefore:fingerprint(input),sourceCore:diskCore(path.join(input,'CustomMaps','D',fort+'.fort')),runs:[]};fs.mkdirSync(folder);fs.cpSync(input,user,{recursive:true,errorOnExist:true});const file=path.join(user,'Saves','!state.dat');if(scenario==='early-absent'){const device=new SavedStateFile(user);try{deleteLanRecoveryCheckpoint(file,()=>device.remove());}finally{device.dispose();}}record.beforeFiles=checkpointFiles(record);record.beforeCheckpoint=fs.existsSync(file)?digest(fs.readFileSync(file)):null;new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:1}}));report.cases.push(record);
    }
    const host=await launch(report.cases[0]),peer=await launch(report.cases[1]),apps=[host,peer]; // 실제 두 창의 수명이다.
    await connect(host.page);await click(host.page,'Host Local Battle');await connect(peer.page);await click(peer.page,'Join Local Battle');
    await until(async()=>{const counts=await Promise.all(apps.map(app=>app.page.evaluate(()=>{const app=window.netstorm;return app.platform.extensions.invoke('network.client',()=>{throw new Error('현재 Client 없음');},app).lanLobby().current()?.participants().length??0;})));return counts.every(count=>count===2);},'실제 두 참가자 명단');
    const hold=scenario==='normal'?null:await armEarlyPeer(peer); // 실제 두 참가자의 대기실 ACK 뒤 준비 호출을 기다린다.
    await click(host.page,'Start Battle');
    if(hold)await earlyLoss(host,peer,hold);else{
    // 두 창이 모두 전투 시작을 마치고 단계 14에 이를 때까지 기다려 상태를 받는다.
    const completed=await until(async()=>{const values=await Promise.all(apps.map(state));return values.every(value=>value.phase===14&&value.next===0&&value.loaded&&value.ready&&!value.connecting&&value.owner>0&&value.end===0&&value.begin===0)?values:null;},'양쪽 실제 시작 타이머 완료');assert.notEqual(completed[0].owner,completed[1].owner);
    await until(async()=>{const values=await Promise.all(apps.map(state));return values.every(value=>value.heartbeats>0);},'양쪽 실제64h 수신');
    for(const app of apps){ // 시작 완료 뒤 주기 저장까지 기다리고 현재·체크포인트를 비교한다.
        // 전투 상태와 정상 체크포인트를 읽어 Core 첫 16비트 값이 1 늘었는지 확인한다.
        app.record.battle=await state(app);app.record.checkpoint=await until(async()=>checkpoint(app,await state(app)),'확정 정상 체크포인트');const before=app.record.sourceCore,after=app.record.battle.core;assert.equal(after[0]+256*after[1],before[0]+256*before[1]+1);await app.page.screenshot({path:path.join(output,app.record.role,'battle.png')});
    }
    await close(peer);await close(host);for(const record of report.cases)record.expectedCore=record.battle.core; // 정상 시작만 첫 통계 증가를 기대한다.
    }
    for(const record of report.cases){ // 같은 프로필의 실제 시작 Inspect가 디스크 Core를 바꾸지 않는지 확인한다.
        // 같은 프로필을 다시 열어 디스크 Core가 그대로이고 원본 입력이 안 바뀌었는지 본다.
        assert.deepEqual(record.runs[0].diskCore,record.expectedCore);const replay=await launch(record,true);assert.deepEqual(replay.observation.initial.core,record.expectedCore);await replay.page.screenshot({path:path.join(output,record.role,'reopened.png')});await close(replay);assert.deepEqual(replay.observation.diskCore,record.expectedCore);record.sourceAfter=fingerprint(record.input);assert.deepEqual(record.sourceAfter,record.sourceBefore);
    }
    assert.equal(report.normalExits,scenario==='normal'?4:3);report.passed=true;
}catch(error){report.error=error.stack??String(error);process.exitCode=1;for(const app of live){if(!app.closed&&!app.page.isClosed()){if(app.observation)app.observation.failureState=await state(app).catch(error=>({error:error.message}));await app.page.screenshot({path:path.join(output,app.record.role,'failure.png')}).catch(()=>{});}}} // 같은 실제 실패 화면을 보존한다.
// 성패와 관계없이 남은 앱을 닫고 환경 변수를 되돌린 뒤 보고서를 저장한다.
finally{for(const app of live){if(!app.closed)await app.application.close().catch(error=>{(report.cleanupErrors??=[]).push(error.message);});}if(previousPresence===undefined)delete process.env.NETSTORM_ROOT_PRESENCE_DATA;else process.env.NETSTORM_ROOT_PRESENCE_DATA=previousPresence;fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify({passed:report.passed,normalExits:report.normalExits,error:report.error}));}
