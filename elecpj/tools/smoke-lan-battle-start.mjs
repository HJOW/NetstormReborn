// 실제 개발/배포 두 창에서 LAN 대기실 Start·두 World 준비·Native 저장·종료를 검사한다.
// 사용: node elecpj/tools/smoke-lan-battle-start.mjs 새결과폴더. 배포본은 NETSTORM_LAN_EXECUTABLE과 선택적 NETSTORM_LAN_PEER_EXECUTABLE에 지정한다.
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import {execFileSync,spawn} from 'node:child_process';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {readNativeTestWindow} from './native-test-window.mjs';
import {startResponder} from './smoke-sync-lan-name.mjs'; // 선택 검사에서만 실제 링크 응답기를 시작한다.

// 제품 실행 파일과 같은 main 저장/실제 소켓만 빌리며 renderer Node 권한은 켜지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{chromium}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{OptionsFileStore}=require('../main/options-file-store.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
const output=path.resolve(process.argv[2]||path.join(root,'out','lan-battle-start-'+Date.now())),packaged=process.env.NETSTORM_LAN_EXECUTABLE,executable=packaged?path.resolve(packaged):require('electron'),report={output,packaged:Boolean(packaged),apps:[],stages:[],ok:false}; // 소유한 프로세스/출력만 종료·기록한다.
const peerExecutable=process.env.NETSTORM_LAN_PEER_EXECUTABLE; // 두 압축 해제본을 비교할 때 피어의 실제 실행 파일을 별도로 선택한다.
const testMovement=process.env.NETSTORM_LAN_TEST_MOVEMENT==='1'; // 선택한 검사에서만 두 참가자의 실제 이동 입력을 수행한다.
const testAgentView=process.env.NETSTORM_LAN_TEST_AGENT_VIEW==='1'; // EL-MCP-2: 두 창의 netstorm_dialog·netstorm_view 응답을 견주어 상대의 스톰파워가 나오지 않는지 본다. (2026-12-29)
const testRemoteView=process.env.NETSTORM_LAN_TEST_REMOTE_VIEW==='1'; // 미니맵으로 상대 사제를 화면에 올리는 선택적 실물 검사다.
const constructionChoice=process.env.NETSTORM_LAN_TEST_CONSTRUCTION; // 선택한 검사에서만 실제 사제 건설 메뉴와 배치를 사용한다.
const testConstruction=constructionChoice==='1'||constructionChoice==='temple'||constructionChoice==='altar'||constructionChoice==='both';
const testGameTime=process.env.NETSTORM_LAN_TEST_GAME_TIME==='1'; // 실제 T 입력과 같은 CRT 시간 표시의 경과/원점을 관찰한다.
const testAudio=process.env.NETSTORM_LAN_TEST_AUDIO==='1'; // 명시한 검사만 소리/음악 옵션을 켜고 실제 열린 출력 장치도 확인한다.
const testProduction=process.env.NETSTORM_LAN_TEST_PRODUCTION==='1'; // 신전·작업장과 실제 생산 메뉴의 선택적 검사다.
const traceProduction=process.env.NETSTORM_LAN_TRACE_PRODUCTION==='1'; // 요청한 경우 실제 공장 입력의 생산 재계산을 별도로 관측한다.
const testProductionPlacement=process.env.NETSTORM_LAN_TEST_PRODUCTION_PLACEMENT==='1'; // 생산 패널의 실제 항목을 지형에 배치한다.
const testProductionPeer=process.env.NETSTORM_LAN_TEST_PRODUCTION_PEER==='1'; // 양쪽 참가자가 각각 건설·생산·배치를 수행한다.
const testLocalName=process.env.NETSTORM_LAN_TEST_LOCAL_NAME==='1'; // 두 실제 렌더러의 제한된 로컬 이름 IPC를 읽는다.
const testTyping=process.env.NETSTORM_LAN_TEST_TYPING==='1'; // NB12: 두 참가자가 글자를 입력하는 동안 Battlemaster가 시작돼도 게임에서 나가지 않는지 검사한다. (2026-12-22 EL-10-02)
const testSpell=process.env.NETSTORM_LAN_TEST_SPELL==='1'; // 시험용 주문 보유 상태 뒤 실제 사제 메뉴에서 시전한다.
const testHealPatient=process.env.NETSTORM_LAN_TEST_HEAL_PATIENT==='1'; // 피해 상태를 시험 입력으로 준비한 아군 유닛의 치유 효과를 본다.
const testResume=process.env.NETSTORM_LAN_TEST_RESUME==='1'||['fault','removed'].includes(process.env.NETSTORM_LAN_TEST_MOD); // 같은 저장 프로필의 시작 질문과 실제 원격 재입장을 관찰한다.
// 켜면 벌프의 운반(Drop·줍기) 검사를 실행한다.
const testCarrier=process.env.NETSTORM_LAN_TEST_CARRIER==='1'; // EL-10-04·05: 시험용 벌프·결정을 준비한 뒤 실제 메뉴 Drop·클릭 줍기·다시 Drop의 양쪽 결과를 본다. (2026-12-22)
// 켜면 Rain 생산물(제네레이터·애시드 바리케이드)의 회전 프레임 검사를 실행한다.
const testAcid=process.env.NETSTORM_LAN_TEST_ACID==='1'; // EL-10-03: Rain 신전·워크샾에서 제네레이터·애시드 바리케이드를 실제 생산해 양쪽 회전 프레임을 센다. (2026-12-22)
const learnedTechnology=testAcid?[145,76]:[]; // 애시드 검사에서만 전투 중 Host(서버)에 GetTechnology 지급 경로로 배우게 하는 기술 TYPE이다. (2026-12-22)
const element=testAcid?'rain':''; // 건설 하위 메뉴에서 고를 신전·워크샾의 자산 이름 앞부분이다. 빈 값이면 첫 항목이다. (2026-12-22)
// 검사 화면 언어 번호로, 2는 한국어이며 기본값은 1이다.
const testLanguage=Number(process.env.NETSTORM_LAN_TEST_LANGUAGE||1); // EL-9-70: 2 는 한국어 화면이다. (2026-12-22)
// 켜면 참가자가 게임 메뉴로 전투를 떠난 뒤 양쪽 안내 화면을 확인한다.
const testLeave=process.env.NETSTORM_LAN_TEST_LEAVE==='1'; // EL-9-70: 참가자가 게임 메뉴로 전투를 떠나 양쪽 안내 화면을 남긴다. (2026-12-22)
// 켜면 참가자 퇴각 뒤 결과 창의 Continue가 LAN 선택 창을 여는지 확인한다.
const testLeaveContinue=process.env.NETSTORM_LAN_TEST_LEAVE_CONTINUE==='1'; // EL-9-90·EL-CP1551-1: 참가자가 LeaveBattle,1로 퇴각한 뒤 결과 창(BattleOver)의 Continue(GoMultiplayer,1)가 LAN 선택 창을 여는지 본다. (2026-12-24 E2998)
// 한국어 화면에서는 같은 단추를 번역 글자로 찾는다(xlat.korean 값).
const koreanLabels={'Multiplayer':'멀티플레이어','Yes':'예','Start Battle':'전투 시작','Host Local Battle':'로컬 전투 열기','Join Local Battle':'로컬 전투 참가'};
const testPray=process.env.NETSTORM_LAN_TEST_PRAY==='1'; // 신전 뒤 사제의 실제 Pray 메뉴로 주문을 자연 획득해 양쪽 보유를 본다. (2026-12-22 EL-9-31)
// 두 앱에 공용 검사 MOD(lan.tcp-probe)를 설치·활성화하고, 호스트에서 'fault'(owner1 공개 tick 오류) 또는 'removed'(관리 비활성·삭제)를 만든 뒤 인수·재기동·복구 Yes에서
// 최초 고정 구성·seed·전투 ID·오류 목록이 유지되고 다음 설치 상태를 덮어쓰지 않는지 본다(CPP tools/cpp_mod_frozen_recovery.py와 같은 판정, 2026-12-23 E2974, EL-9-14·15). 인수·재접속 흐름을 함께 켠다.
const testMod=process.env.NETSTORM_LAN_TEST_MOD??'';if(testMod&&!['fault','removed','mismatch','recovery-mismatch'].includes(testMod))throw new Error('NETSTORM_LAN_TEST_MOD는 fault·removed·mismatch·recovery-mismatch'); // recovery-mismatch: A 전투 참가자의 복구 저장을 다른 구성의 B 전투에 붙여 게임 연결 거절을 본다(CPP cpp_mod_mismatch_recovery 대응). // mismatch: 호스트와 참가자가 서로 다른 MOD 구성으로 시작해 입장 거절과 오류 안내를 관측한다(CPP cpp_mod_mismatch_lobby 대응).
const testTakeover=process.env.NETSTORM_LAN_TEST_TAKEOVER==='1'||testResume||['fault','removed'].includes(testMod); // 시험 소유 호스트의 의도된 중단 뒤 남은 실제 창의 서버 인수를 관찰한다.
const testFortPriest=process.env.NETSTORM_LAN_TEST_FORT_PRIEST==='1'; // 새 일반 Fort의 실제 사제 수를 검사한다.
const testResolution=process.env.NETSTORM_LAN_TEST_RESOLUTION==='1'; // 실제 LAN 전투 중 메뉴 해상도 변경과 연결 유지를 관찰한다.
const testPlayers=process.env.NETSTORM_LAN_TEST_PLAYERS==='1'; // 실제 전투의 메뉴막대와 F9 참가자 목록을 관찰한다.
if(peerExecutable&&!packaged)throw new Error('피어 배포본은 호스트 배포본과 함께 지정해야 합니다.');
if(testRemoteView&&!testMovement)throw new Error('상대 화면 검사는 실제 이동 검사가 필요합니다.');
if(testProductionPlacement&&!testProduction)throw new Error('생산물 배치 검사는 생산 검사가 필요합니다.');
if(traceProduction&&!testProduction&&!testConstruction)throw new Error('공장 생산 관측은 실제 건설 검사가 필요합니다.');
if(testProductionPeer&&!testProductionPlacement)throw new Error('피어 생산 검사는 생산물 배치 검사가 필요합니다.');
if(testHealPatient&&!testSpell)throw new Error('치유 대상 검사는 주문 시전 검사가 필요합니다.');
if(fs.existsSync(output))throw new Error('새 대기실 결과 폴더가 필요합니다.');fs.mkdirSync(output,{recursive:true});

// OS에서 고른 실제 임시 포트를 반납한 뒤 제품 설정 입력으로 사용한다.
async function choosePort(){const socket=new RootSocketDevice();assert.equal(await socket.listen(0),true);const address=socket.localAddress(),port=(address[2]<<8)|address[3];socket.close();await socket.waitClosed();return port;}
// 같은 게임의 공개 검사 조회기는 원래 Client 대기실만 읽고 상태/Player를 변경하지 않는다.
async function lobbyState(page){return page.evaluate(()=>{const app=window.netstorm,ui=app.platform.extensions.invoke('network.client',()=>{throw new Error('현재 Client 미준비');},app).lanLobby(),lobby=ui.current(),root=app._clientGump,node=root.node(root.lifetimeState().currentDialog),native=node?{vtable:node.vtable,width:node.requestedWidth,height:node.requestedHeight,commands:node.controls?.slice(0,node.controlCount).map(row=>[row.command,row.parameter])}:null;return{native,participants:lobby?.participants()??[],failed:lobby?.failed()??false,error:lobby?.error()??'',request:Boolean(ui.battleRequest()),phase:app._clientLocal.state().phase[0],next:app._clientLocal.state().next[0],dialog:app._mainMenu.dialog?.content.styleText??null};});}
// 현재 표시 부모가 실제 CRT 장치로 계산한 값만 읽는다. 게임 시각/원점/성공 상태는 쓰지 않는다.
async function gameTimeState(app){return app.page.evaluate(()=>{const app=window.netstorm,game=app._clientGameplay,seconds=app._campaignWarningDevices(app._campaignProduction).context.gameTimeSeconds();return{seconds,stamp:game.battleClockStamp().value,origin:game.battleClockOrigin().value,shown:game.showGameTime().value,frame:app._gameClock.time().number};});}
// 현재 메뉴/HTML 배치의 버튼 중심만 실제 마우스로 누른다.
async function click(page,label){const text=testLanguage===2?koreanLabels[label]??label:label;await page.waitForFunction((label)=>Boolean(window.netstorm._mainMenu.controlPoint(label)),text);const point=await page.evaluate((label)=>{const app=window.netstorm,p=app._mainMenu.controlPoint(label),rect=app.canvas.getBoundingClientRect();return{x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},text);await page.mouse.click(point.x,point.y,{delay:70});}
// 원문 옵션의 실제 Gump/하위 돌 버튼 경계를 읽어 같은 포인터 입력으로 선택한다.
async function option(page,key){
    await page.waitForFunction(()=>{const root=window.netstorm._clientGump;return [...root.createState().entries].some((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004));});
    const point=await page.evaluate((key)=>{const app=window.netstorm,root=app._clientGump,token=[...root.createState().entries].find((token)=>token&&root.node(token)?.constructor.name==='MultiplayerOptionsWindowNode'&&!(root.node(token).flags&0x10004)),node=root.node(token),box=root.collection().bounds(node[key]),rect=app.canvas.getBoundingClientRect();return{x:rect.left+(box.left+box.right)*.5*rect.width/app._layout.logicalWidth,y:rect.top+(box.top+box.bottom)*.5*rect.height/app._layout.logicalHeight};},key);await page.mouse.click(point.x,point.y,{delay:70});
}
// 실제 키/문자 입력으로 기본 Unnamed의 이름 모달을 확정한다.
async function acceptName(page,name){await page.waitForFunction(()=>Boolean(window.netstorm._campaignInputDialogOpen()));await page.keyboard.press('Home');await page.keyboard.down('Shift');await page.keyboard.press('End');await page.keyboard.up('Shift');await page.keyboard.type(name,{delay:45});await page.keyboard.press('Enter');await page.waitForFunction(()=>!window.netstorm._campaignInputDialogOpen());}
// 같은 정상 프레임과 실제 MessagePort/OS 콜백의 완료만 유한 기한 기다린다.
async function until(read,timeout=20000,interval=25){const end=performance.now()+timeout;while(performance.now()<end){if(await read())return;await new Promise((resolve)=>setTimeout(resolve,interval));}throw new Error('제품 관측 기한 초과');} // 각 순회에 실제 창 프레임이 진행할 기회를 준다.
// 현재 제품 World와 실제 Native Client 준비만 읽는다. 상태나 준비 신호를 쓰지 않는다.
async function battleState(page) {
    return page.evaluate(() => {
        const app = window.netstorm, world = app._campaignWorld;
        if (!world) return { phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], world: false };
        const session = world.session(), gump = app._clientGump, owner = app._clientGameplay.player.battleOwner, records = app._clientPlayers.records(), panel = app._campaignProduction?.ui?.node();
        const technology = new DataView(records.buffer, records.byteOffset + owner * 180 + 0x9c, 4).getUint32(0, true);
        // 실제 두 격자와 같은 Form 호스트의 현재 종속 부모만 관측하며 패널/슬롯을 변경하지 않는다.
        const productionGrids = panel ? [panel.bridge, panel.teleport].map(token => { const node = gump.node(token); return { id: node.id, object: node.object, form: node.form, parent: node.form ? gump.formHost().parent(node.form) : 0 }; }) : [];
        return { phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], world: true, loaded: session.loaded, ready: session.localConnectionReady(), connecting: world.connecting, owner, technology, productionGrids,
            gumps: [...gump.createState().entries].filter(Boolean).map(token => gump.node(token)?.constructor.name).filter(Boolean) };
    });
}
// 실제 전송 역할·현재 게임 수명과 자금을 읽는다. 상태를 직접 변경하지 않는다.
async function takeoverState(page){return page.evaluate(()=>{const app=window.netstorm,world=app._campaignWorld;if(!world)return{world:false,phase:app._clientLocal.state().phase[0]};const session=world.session(),wire=session.sharedConnectionTransport(),owner=app._clientGameplay.player.battleOwner,sid=session.findPriestParticipation(owner),raw=sid?session.core().pool.slot(sid):null,view=raw?new DataView(raw.buffer,raw.byteOffset,raw.byteLength):null,priest=raw?{sid,type:raw[10],owner:raw[34],x:view.getFloat32(14,true),y:view.getFloat32(18,true)}:null;return{world:true,sameWorld:world===window.__lanTakeoverWorld,phase:app._clientLocal.state().phase[0],next:app._clientLocal.state().next[0],role:wire.role,listener:wire.role==='LanHost'&&wire.sharedNetwork().tcp.isListening(),own9:wire.exists(9),ready:session.localConnectionReady(),owner,sp:session.sp(owner),savedGame:app._clientLocal.savedGame().value,priest};});}
// 서버 SID의 실제 TYPE·소유자·좌표 비트만 읽는다. 나머지 슬롯 바이트의 일치는 주장하지 않는다.
async function sharedServerObjects(page){return page.evaluate(()=>{const pool=window.netstorm._campaignWorld.session().core().pool,bytes=pool.bytes(),rows=[];for(let sid=pool.layout.serverFirst;sid<pool.layout.predictableFirst;sid++){const raw=bytes.subarray(sid*50,sid*50+50);if(raw[11]&1)continue;const view=new DataView(raw.buffer,raw.byteOffset,raw.byteLength);rows.push([sid,raw[10],raw[34],view.getUint32(14,true),view.getUint32(18,true)]);}return rows;});}
// 실제 현재 World에서 지정 소유자의 사제 SID·좌표와 화면 투영만 조회한다.
async function priestState(page,owner){return page.evaluate((owner)=>{const app=window.netstorm,session=app._campaignWorld.session(),sid=session.findPriestParticipation(owner);if(!sid)return null;const slot=session.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),x=raw.getFloat32(14,true),y=raw.getFloat32(18,true),camera=app._clientGameplay.camera().snapshot(),point=camera.project(x+2,y),priest=camera.project(x,y),rect=app.canvas.getBoundingClientRect(),scaleX=rect.width/app._layout.logicalWidth,scaleY=rect.height/app._layout.logicalHeight,dialog=app._mainMenu?.dialog;return{sid,x,y,selected:app._campaignWorld.selected(),localOwner:session.localOwner(),paused:app._gameClock.paused(),focused:document.hasFocus(),nativeInput:app._clientNativeInputEnabled,dialog:dialog?{kind:dialog.constructor.name,title:dialog.title,buttons:dialog.buttons?.map(button=>({label:button.label,command:button.command})),content:dialog.content?.styleText}:null,inputDialog:app._campaignInputDialogOpen(),queueSize:app._clientInputQueue.size,display:app._campaignDisplayActive(),input:Boolean(app._campaignUserInput),pointer:{...app._input.pointer},point:{x:rect.left+point.x*scaleX,y:rect.top+point.y*scaleY},select:{x:rect.left+(priest.x-16)*scaleX,y:rect.top+(priest.y-11)*scaleY},packets:session.localConnectionPackets()};},owner);}
// 상대 창의 실제 미니맵을 클릭해 원격 사제가 보이는 지도로 카메라를 이동한다.
async function viewRemotePriest(app,owner){
    await app.page.bringToFront();
    // 화면 밖 방향의 미니맵 가장자리를 차례로 눌러 실제 카메라 프레임을 진행한다.
    for(let attempt=0;attempt<10;attempt+=1){
        const view=await app.page.evaluate((owner)=>{const app=window.netstorm,session=app._campaignWorld.session(),sid=session.findPriestParticipation(owner),slot=session.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),point=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true)),gump=app._clientGump,token=[...gump.createState().entries].find(value=>value&&gump.node(value)?.constructor.name==='MinimapNode'),bounds=gump.collection().bounds(token),rect=app.canvas.getBoundingClientRect();return{point,bounds,rect:{left:rect.left,top:rect.top,width:rect.width,height:rect.height},width:app._layout.logicalWidth,height:app._layout.logicalHeight};},owner);
        if(view.point.x>120&&view.point.x<view.width-40&&view.point.y>40&&view.point.y<view.height-40)return view;
        const x=view.point.x<120?view.bounds.left+3:view.point.x>view.width-40?view.bounds.right-3:(view.bounds.left+view.bounds.right)/2,y=view.point.y<40?view.bounds.top+3:view.point.y>view.height-40?view.bounds.bottom-3:(view.bounds.top+view.bounds.bottom)/2;
        await app.page.mouse.click(view.rect.left+x*view.rect.width/view.width,view.rect.top+y*view.rect.height/view.height,{delay:80});await new Promise(resolve=>setTimeout(resolve,700));
    }
    throw new Error('상대 사제가 미니맵 이동 뒤에도 화면 밖입니다.');
}
// 실제 P 키와 좌클릭으로 사제를 선택·이동하고 상대 World에도 좌표 변경이 배송되는지 확인한다.
async function movePriest(source,target,owner){
    await until(async()=>Boolean(await priestState(source.page,owner))&&Boolean(await priestState(target.page,owner)));
    if(testRemoteView)await viewRemotePriest(source,owner); // 앞선 원격 관측으로 자기 섬을 벗어났으면 실제 미니맵으로 돌아온다.
    const before=await priestState(source.page,owner),remoteBefore=await priestState(target.page,owner);assert.ok(before.sid>0&&remoteBefore.sid>0);
    if(testRemoteView){const view=await viewRemotePriest(target,owner);report.stages.push({name:'remote-view-before',app:target.name,owner,view});await target.page.screenshot({path:path.join(target.directory,'remote-before-'+owner+'.png')});}
    report.stages.push({name:'movement-before',app:source.name,owner,before,remoteBefore}); // 중간 실패에서도 실제 두 좌표와 SID를 보존한다.
    if(before.dialog)throw new Error('사제 입력 전 현재 메뉴 대화창이 남았습니다.');
    await source.page.bringToFront();await source.page.keyboard.press('p');
    try{await until(async()=>(await priestState(source.page,owner)).selected===before.sid);}catch(error){report.stages.push({name:'movement-selection-failure',app:source.name,owner,current:await priestState(source.page,owner)});throw error;}
    await source.page.mouse.click(before.point.x,before.point.y,{delay:70});
    try{await until(async()=>{const current=await priestState(source.page,owner),remote=await priestState(target.page,owner);return(current.x!==before.x||current.y!==before.y)&&(remote.x!==remoteBefore.x||remote.y!==remoteBefore.y)&&current.x===remote.x&&current.y===remote.y;});}
    catch(error){report.stages.push({name:'movement-delivery-failure',app:source.name,owner,current:await priestState(source.page,owner),remote:await priestState(target.page,owner)});throw error;}
    const after=await priestState(source.page,owner),remoteAfter=await priestState(target.page,owner),serverPackets=source.name==='Host'?after.packets.slice(before.packets.length):remoteAfter.packets.slice(remoteBefore.packets.length);
    assert.equal(after.sid,remoteAfter.sid);assert.ok(serverPackets.includes(0x40),'실제 서버의 이동 요청 40h 수신');report.stages.push({name:'priest-movement',app:source.name,owner,before,remoteBefore,after,remoteAfter,serverPackets});
    if(testRemoteView){
        // 상대 화면의 실제 화면 좌표에서 같은 SID를 고를 수 있는지 확인하고 그 화면을 남긴다.
        const hit=await target.page.evaluate((owner)=>{const app=window.netstorm,world=app._campaignWorld,session=world.session(),sid=session.findPriestParticipation(owner),slot=session.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),point=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true));for(let y=Math.max(0,Math.floor(point.y-48));y<Math.min(app._layout.logicalHeight,Math.ceil(point.y+16));y+=2)for(let x=Math.max(85,Math.floor(point.x-48));x<Math.min(app._layout.logicalWidth,Math.ceil(point.x+16));x+=2)if(world.pick(x,y,0)===sid)return{sid,x,y,point};return null;},owner);
        assert.ok(hit,'상대 화면의 실제 사제 적중');report.stages.push({name:'remote-view-after',app:target.name,owner,hit});
    }
    await source.page.screenshot({path:path.join(source.directory,'movement-'+owner+'.png')});await target.page.screenshot({path:path.join(target.directory,'remote-movement-'+owner+'.png')});
}
// 현재 실제 World의 해당 소유자·TYPE 객체와 SP를 값 사본으로 조회한다.
async function buildingState(page,owner,type){return page.evaluate(({owner,type})=>{const session=window.netstorm._campaignWorld.session(),core=session.core();return{sp:session.sp(owner),objects:session.world().objects().filter(({object})=>object.owner===owner&&object.type===type).map(({sid,object})=>{const slot=core.pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{sid,x:object.x,y:object.y,building:Boolean(slot[40]&1),hp:raw.getUint32(26,true),vtable:raw.getUint32(0,true),postPopBound:core.postPop.handlesDerived(sid)};})};},{owner,type});}
// 메뉴의 각 행이 가리키는 자산 이름 가운데 asset으로 시작하는 첫 행 번호를 돌려준다. 빈 asset이면 0이며, 없으면 실제 행 이름을 담아 실패한다. (2026-12-22 EL-10-03)
async function menuRowByAsset(page,token,asset){
    if(!asset)return 0;
    const names=await page.evaluate(token=>{const app=window.netstorm,node=app._clientGump.node(token);return node.items.slice(0,node.itemCount).map(item=>app._gameAssets.types()[(item.parameter>>>16)-70]?.assetName??String(item.parameter));},token);
    const index=names.findIndex(name=>name.toLowerCase().startsWith(asset.toLowerCase()));assert.ok(index>=0,'메뉴에 '+asset+' 행 없음: '+JSON.stringify(names));return index;
}
// 실제 사제 우클릭 메뉴의 선택 행을 누르고 Native 하위 메뉴가 펼쳐질 때까지 기다린다.
async function clickPriestMenuRow(page,token,index){
    const point=await page.evaluate(({token,index})=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),bounds=root.collection().bounds(token),rect=app.canvas.getBoundingClientRect();if(!node?.items?.[index])throw new Error('사제 건설 메뉴 행 없음');return{child:node.items[index].childId?root.createState().entries[node.items[index].childId]:0,x:rect.left+(bounds.left+8)*rect.width/app._layout.logicalWidth,y:rect.top+(bounds.top+node.offsets[index]+node.heights[index]/2)*rect.height/app._layout.logicalHeight};},{token,index});
    await page.mouse.move(point.x,point.y);await page.mouse.click(point.x,point.y,{delay:70});
    if(point.child)await page.waitForFunction(child=>{const node=window.netstorm._clientGump.node(child);return node&&(node.flags&1)&&!node.expanding;},point.child,{timeout:10000});return point.child;
}
// 두 World의 사제 주문 보유·SP와 현재 치유 주문 객체만 조회한다.
async function spellState(page,owner){return page.evaluate(owner=>{const app=window.netstorm,s=app._campaignWorld.session(),sid=s.findPriestParticipation(owner),wire=s.sharedConnectionTransport(),first=s.core().pool.layout.serverFirst;return{sid,content:s.priests().carrier.findContained(sid,1,116,0),sp:s.sp(owner),objects:s.world().objects().filter(({sid,object})=>sid>=first&&object.type===116).map(({sid,object})=>({sid,x:object.x,y:object.y,owner:object.owner})),packets:s.localConnectionPackets().slice(-40),runtimeActive:app._clientGameplay.runtimeCallActive(s),registrationActive:wire.connectionCallbackActive()};},owner);}
// 같은 서버 SID의 현재 생존 객체와 체력을 읽는다.
async function healPatientState(page,sid){return page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),found=s.world().objects().find(entry=>entry.sid===sid);if(!found)return null;const raw=s.core().pool.slot(sid),view=new DataView(raw.buffer,raw.byteOffset,raw.byteLength);return{sid,owner:found.object.owner,x:found.object.x,y:found.object.y,hp:view.getUint32(26,true),maximum:s.hitPoints().maxHitPoints(sid)};},sid);}
// 서버 사제에 시험용 치유 주문을 부착한 뒤 실제 우클릭 메뉴 입력과 양쪽 배송을 확인한다.
async function castPreparedSpell(source,target,owner){
    await viewRemotePriest(source,owner);await viewRemotePriest(target,owner);await source.page.bringToFront();
    const before=await spellState(source.page,owner),remoteBefore=await spellState(target.page,owner);assert.equal(before.content,0,'시험 전 사제의 주문 부재');
    let patient=null;
    if(testHealPatient){
        // 아군 골렘의 생성·소유권·피해 체력은 명시적인 시험 준비이며 상대에 대한 공격은 실행하지 않는다.
        patient=await source.page.evaluate(({owner,priest,patientName})=>{const app=window.netstorm,s=app._campaignWorld.session(),w=s.world(),p=w.objects().find(entry=>entry.sid===priest).object,type=app._gameAssets.typeTable.find(patientName),sid=w.create(type,0);w.setAssetOwner(sid,owner);const maximum=s.hitPoints().maxHitPoints(sid),hp=Math.max(1,Math.trunc(maximum/4)),raw=s.core().pool.allocated(sid);new DataView(raw.buffer,raw.byteOffset,raw.byteLength).setUint32(26,hp,true);w.pop(sid,p.x-1,p.y,0);return{sid,type,hp,maximum};},{owner,priest:before.sid,patientName:process.env.NETSTORM_LAN_TEST_PATIENT_TYPE||'sunWalker'}); // EL-10-07: sunAviary(훨리베이스)처럼 BYTE HP 대상도 고를 수 있다.
        try{await until(async()=>{const local=await healPatientState(source.page,patient.sid),remote=await healPatientState(target.page,patient.sid);return local?.hp===patient.hp&&remote?.hp===patient.hp;},20000,100);}catch(error){report.stages.push({name:'heal-patient-fixture-failure',app:source.name,owner,patient,local:await healPatientState(source.page,patient.sid),remote:await healPatientState(target.page,patient.sid)});throw error;}
        report.stages.push({name:'heal-patient-fixture',app:source.name,owner,patient,local:await healPatientState(source.page,patient.sid),remote:await healPatientState(target.page,patient.sid)});
    }
    // 시험 준비만 실제 Session 생성·부착기로 수행한다. 이후 시전 결과와 SP는 주입하지 않는다.
    const setup=await source.page.evaluate(sid=>{const app=window.netstorm,s=app._campaignWorld.session(),content=s.createContained(sid,116,0,1,0,0);return{content,cost:s.hitPoints().typeCostUnits(116)};},before.sid);report.stages.push({name:'spell-fixture',app:source.name,owner,before,remoteBefore,...setup});
    try{await until(async()=>Boolean((await spellState(target.page,owner)).content),20000,100);}catch(error){report.stages.push({name:'spell-fixture-delivery-failure',app:source.name,owner,current:await spellState(source.page,owner),remote:await spellState(target.page,owner)});throw error;}
    // 주문을 가진 사제가 화면에서 실제 선택되는 점을 찾는다.
    const point=await source.page.evaluate(sid=>{const app=window.netstorm,world=app._campaignWorld,slot=world.session().core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),point=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true)),rect=app.canvas.getBoundingClientRect();for(let y=Math.max(0,Math.floor(point.y-48));y<Math.min(app._layout.logicalHeight,Math.ceil(point.y+16));y+=2)for(let x=Math.max(85,Math.floor(point.x-48));x<Math.min(app._layout.logicalWidth,Math.ceil(point.x+16));x+=2)if(world.pick(x,y,0)===sid)return{x:rect.left+x*rect.width/app._layout.logicalWidth,y:rect.top+y*rect.height/app._layout.logicalHeight};throw new Error('주문 사제의 실제 화면 적중 없음');},before.sid);
    // 사제를 우클릭하고 그 객체의 메뉴(명령 26)가 열릴 때까지 기다린다.
    await source.page.mouse.click(point.x,point.y,{button:'right',delay:70});await source.page.waitForFunction(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next)if(root.node(token).command===26&&root.node(token).object===sid)return true;return false;},before.sid,{timeout:10000});
    // 열린 객체 메뉴에서 주문 시전 명령(0x0300011a) 행을 찾아 누를 수 있는지 확인한다.
    const row=await source.page.evaluate(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next){const node=root.node(token);if(node.command!==26||node.object!==sid)continue;for(let index=0;index<node.itemCount;index+=1)if(node.items[index].command===0x0300011a)return{token,index,flags:node.items[index].flags};}return null;},before.sid);assert.ok(row&&(row.flags&0x10000),'실제 사제 메뉴의 활성 Cast 행');await source.page.screenshot({path:path.join(source.directory,'spell-menu.png')});
    await clickPriestMenuRow(source.page,row.token,row.index);const seen={local:[],remote:[]};
    // 원래 프레임이 진행되는 동안 임시 주문 객체와 실제 SP를 별도로 관찰한다.
    try{await until(async()=>{const local=await spellState(source.page,owner),remote=await spellState(target.page,owner);if(local.objects.length&&!seen.local.length)seen.local=local.objects;if(remote.objects.length&&!seen.remote.length)seen.remote=remote.objects;return local.sp===before.sp-setup.cost&&remote.sp===before.sp-setup.cost&&seen.local.length&&seen.remote.length;},10000,75);}
    catch(error){report.stages.push({name:'spell-cast-failure',app:source.name,owner,setup,seen,current:await spellState(source.page,owner),remote:await spellState(target.page,owner)});throw error;}
    assert.ok(seen.local.some(local=>seen.remote.some(remote=>remote.sid===local.sid&&remote.x===local.x&&remote.y===local.y)),'양쪽 실제 서버 주문 SID·위치');
    const after=await spellState(source.page,owner),remoteAfter=await spellState(target.page,owner);assert.equal(after.runtimeActive,false,'호스트 Runtime pin 반납');assert.equal(remoteAfter.runtimeActive,false,'피어 Runtime pin 반납');report.stages.push({name:'spell-cast-delivered',app:source.name,owner,setup,seen,after,remoteAfter});
    if(patient){
        const expected=Math.trunc((patient.hp+patient.maximum)/2);
        // 실제 주문 정기 효과를 기다리며 두 World의 같은 유닛 체력을 직접 비교한다.
        try{await until(async()=>{const local=await healPatientState(source.page,patient.sid),remote=await healPatientState(target.page,patient.sid);return local?.hp===expected&&remote?.hp===expected;},60000,100);}catch(error){report.stages.push({name:'heal-effect-failure',app:source.name,owner,patient,expected,local:await healPatientState(source.page,patient.sid),remote:await healPatientState(target.page,patient.sid)});throw error;}
        report.stages.push({name:'heal-effect-complete',app:source.name,owner,patient,expected,local:await healPatientState(source.page,patient.sid),remote:await healPatientState(target.page,patient.sid)});
    }
    await source.page.screenshot({path:path.join(source.directory,'spell-after.png')});await target.page.screenshot({path:path.join(target.directory,'remote-spell-after.png')});
}
// 같은 SID 벌프의 운반물 Form·바닥 결정·SP를 값 사본으로 읽는다. (2026-12-22 EL-10-04·05)
async function carrierState(page,sid,owner){return page.evaluate(({sid,owner})=>{const s=window.netstorm._campaignWorld.session(),entry=s.world().objects().find(item=>item.sid===sid),content=entry?s.priests().carrier.findContained(sid,32,154,0):0,raw=content?s.core().pool.slot(content):null,crystals=s.world().objects().filter(({sid:other,object})=>other>=s.core().pool.layout.serverFirst&&object.type===154&&!(s.core().pool.slot(other)[11]&1)).map(({sid:other,object})=>({sid:other,x:object.x,y:object.y}));return{alive:Boolean(entry),owner:entry?.object.owner,x:entry?.object.x,y:entry?.object.y,content,kind:raw?raw[18]|raw[19]<<8:0,flags:raw?raw[20]|raw[21]<<8:0,crystals,sp:s.sp(owner)};},{sid,owner});}
// 실제 카메라 화면에서 지정 SID가 적중하는 점을 찾는다. (2026-12-22 EL-10-04·05)
async function screenHit(page,sid){return page.evaluate(sid=>{const app=window.netstorm,world=app._campaignWorld,slot=world.session().core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),point=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true)),rect=app.canvas.getBoundingClientRect(),hits=[];for(let y=Math.max(0,Math.floor(point.y-60));y<Math.min(app._layout.logicalHeight,Math.ceil(point.y+30));y+=2)for(let x=Math.max(85,Math.floor(point.x-60));x<Math.min(app._layout.logicalWidth,Math.ceil(point.x+40));x+=2)if(world.pick(x,y,0)===sid)hits.push([x,y]);if(!hits.length)return null;const hit=hits[Math.floor(hits.length/2)];return{x:rect.left+hit[0]*rect.width/app._layout.logicalWidth,y:rect.top+hit[1]*rect.height/app._layout.logicalHeight};},sid);}
// 벌프 우클릭 메뉴의 Drop Storm Crystal 행(명령 0x03000076)을 실제 마우스로 선택한다. (2026-12-22 EL-10-05)
async function dropCrystal(app,sid){
    const point=await screenHit(app.page,sid);assert.ok(point,'벌프의 실제 화면 적중');await app.page.mouse.click(point.x,point.y,{button:'right',delay:70});
    // 벌프를 우클릭한 뒤 그 객체의 메뉴가 열릴 때까지 기다린다.
    await app.page.waitForFunction(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next)if(root.node(token).command===26&&root.node(token).object===sid)return true;return false;},sid,{timeout:10000});
    // 벌프 메뉴에서 Drop 명령(0x03000076) 행을 찾아 누를 수 있는지 확인한다.
    const row=await app.page.evaluate(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next){const node=root.node(token);if(node.command!==26||node.object!==sid)continue;for(let index=0;index<node.itemCount;index+=1)if(node.items[index].command===0x03000076)return{token,index,flags:node.items[index].flags};}return null;},sid);assert.ok(row&&(row.flags&0x10000),'실제 벌프 메뉴의 활성 Drop 행: '+JSON.stringify(row));await clickPriestMenuRow(app.page,row.token,row.index);
}
// 시험용 벌프·결정을 서버에 만든 뒤, 소유자 창의 실제 입력으로 Drop→Pickup→Drop하고 매번 양쪽 내용물·바닥 결정·SP가 같은지 확인한다. (2026-12-22 EL-10-04·05)
async function exerciseCarrier(server,actor,observer,owner){
    await viewRemotePriest(server,owner);await viewRemotePriest(actor,owner);await viewRemotePriest(observer,owner);
    const priest=await server.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),sid=s.findPriestParticipation(owner),entry=s.world().objects().find(item=>item.sid===sid);return{sid,x:entry.object.x,y:entry.object.y};},owner);
    const prepared=await server.page.evaluate(({owner,priest})=>{const app=window.netstorm,s=app._campaignWorld.session(),w=s.world(),type=app._gameAssets.typeTable.find('bulf'),sid=w.create(type,0);w.setAssetOwner(sid,owner);w.pop(sid,priest.x-3,priest.y,0);const content=s.createContained(sid,154,0,0x20,0,0);return{sid,type,content};},{owner,priest});
    const label=actor.name+'-bulf-'+owner,settled={};
    // 두 World가 같은 벌프·내용물·SP를 가질 때까지 실제 프레임을 진행한다.
    const same=async(name,accept)=>{try{await until(async()=>{const a=await carrierState(actor.page,prepared.sid,owner),b=await carrierState(observer.page,prepared.sid,owner);settled.a=a;settled.b=b;return a.alive&&b.alive&&accept(a)&&accept(b)&&a.content===b.content&&a.x===b.x&&a.y===b.y&&a.sp===b.sp&&JSON.stringify(a.crystals)===JSON.stringify(b.crystals);},30000,200);}catch(error){report.stages.push({name:label+'-'+name+'-failure',prepared,settled});throw error;}report.stages.push({name:label+'-'+name,prepared,state:settled.a});return settled.a;};
    const loaded=await same('prepared',s=>s.content>0&&s.kind===154);
    await actor.page.bringToFront();await dropCrystal(actor,prepared.sid);
    const dropped=await same('first-drop',s=>s.content===0&&s.crystals.length>loaded.crystals.length);assert.equal(dropped.sp,loaded.sp,'첫 Drop의 SP 보존');
    const crystal=dropped.crystals.find(item=>!loaded.crystals.some(old=>old.sid===item.sid));assert.ok(crystal,'새 바닥 결정');
    // 벌프를 실제 좌클릭으로 고른 뒤 바닥 결정을 눌러 줍는다. Drop 직후 비켜서는 이동이 끝나기를 몇 번 다시 시도한다.
    for(let attempt=0;attempt<4;attempt+=1){
        await new Promise(resolve=>setTimeout(resolve,2000));const unit=await screenHit(actor.page,prepared.sid);assert.ok(unit,'선택할 벌프 화면 적중');await actor.page.mouse.click(unit.x,unit.y,{delay:70});await until(async()=>actor.page.evaluate(sid=>window.netstorm._campaignWorld.selected()===sid,prepared.sid),10000,100);
        const goal=await screenHit(actor.page,crystal.sid);assert.ok(goal,'바닥 결정의 화면 적중');await actor.page.mouse.move(goal.x,goal.y);await new Promise(resolve=>setTimeout(resolve,300));await actor.page.mouse.click(goal.x,goal.y,{delay:70});
        // 내용물이 실릴 때까지 최대 8초 확인하고, 실리면 줍기 재시도를 끝낸다.
        const end=performance.now()+8000;let done=false;while(performance.now()<end&&!done){done=(await carrierState(actor.page,prepared.sid,owner)).content>0;if(!done)await new Promise(resolve=>setTimeout(resolve,200));}if(done)break;
    }
    const picked=await same('pickup',s=>s.content>0&&s.kind===154&&!s.crystals.some(item=>item.sid===crystal.sid));assert.equal(picked.sp,loaded.sp,'Pickup의 SP 보존');
    await dropCrystal(actor,prepared.sid);
    const final=await same('second-drop',s=>s.content===0&&s.crystals.length>picked.crystals.length);assert.equal(final.sp,loaded.sp,'두 번째 Drop의 SP 보존');
    await actor.page.screenshot({path:path.join(actor.directory,label+'-after.png')});await observer.page.screenshot({path:path.join(observer.directory,label+'-remote-after.png')});
}
// 현재 생산 패널의 실제 Form 종류·대기 비트를 읽으며 새 재고를 만들지 않는다.
async function productionStock(page,type){return page.evaluate((type)=>{const app=window.netstorm,root=app._clientGump,panel=root.node(app._campaignProduction.ui.node().teleport),pool=app._campaignWorld.session().core().pool,result=[];
    // 생산 패널의 자식마다 원본 Form의 종류와 대기 상태를 확인한다.
    for(let token=panel.child;token;token=root.node(token).next){const content=root.node(token).content;if(!content)continue;const raw=pool.slot(content),kind=raw[18]|(raw[19]<<8),flags=raw[20]|(raw[21]<<8);if(kind===type)result.push({token,content,flags});}return result;},type);}
// 실제 배치된 공장과 종속 원시 입력을 복사하고 같은 제품 생산 재계산을 한 번 호출한다.
async function observeProductionRefresh(app,owner,stage){
    const observed=await app.page.evaluate((owner)=>{const app=window.netstorm,session=app._campaignWorld.session(),production=session.production(),core=session.core(),storage=app._surfaceStorage,book=storage.postPopState.currentFactories(),ids=book.storage().slice(0,book.readCount()),hex=bytes=>Array.from(bytes,byte=>byte.toString(16).padStart(2,'0')).join(''),factories=[];
        // 실제 공장 목록과 각 공장의 현재 종속 연결을 순서대로 복사한다.
        for(const sid of ids){const raw=core.pool.slot(sid),contents=[],seen=new Set();let next=raw[6]|raw[7]<<8;
            // 손상된 순환은 관측에서 정상 입력으로 숨기지 않는다.
            while(next){if(seen.has(next)||seen.size>=512)throw new Error('생산 관측의 종속 순환');seen.add(next);const child=core.pool.slot(next);contents.push({sid:next,raw:hex(child)});next=child[4]|child[5]<<8;}
            const type=core.types[raw[10]];factories.push({sid,raw:hex(raw),type:{name:type.name,flags1:type.flags1>>>0,flags2:type.flags2>>>0},contents});}
        const token=production.deck.get(owner),before=hex(production.deck.bytes(token)),fullDeck=app._clientGameplay.fullDeck().value,config=app._gameData.readInt('getTeleportTechFree',0).value,fort=storage.ownerMode.fort,battle=storage.ownerMode.battle,randomBefore=app._clientRandom.game.state,allowedTypes=new Set([133]);
        // 실제 내용물 TYPE의 현재 허용 상태도 같은 생산 장치에서 읽는다.
        for(const factory of factories)for(const item of factory.contents){const raw=Uint8Array.from(item.raw.match(/../gu),value=>parseInt(value,16));if(raw[10]===6)allowedTypes.add(raw[18]|raw[19]<<8);}
        const allowed=Array.from(allowedTypes,type=>({type,value:production.allowed(type)}));
        production.refresh(owner);return{owner,fort,battle,fullDeck,config,allowed,factories,before,after:hex(production.deck.bytes(token)),randomBefore,randomAfter:app._clientRandom.game.state};},owner);
    assert.ok(observed.factories.length,'실제 공장 목록 관측 누락');assert.equal(observed.before.length,704);assert.equal(observed.after.length,704);report.stages.push({name:'production-refresh-input',app:app.name,stage,...observed});return observed;
}
// 실제 사제 메뉴에서 신전이나 제단을 들고 유효한 땅을 눌러 양쪽 전투 World의 배치를 관찰한다.
async function buildAltar(source,target,owner,kind=constructionChoice==='altar'?'altar':'temple'){
    await viewRemotePriest(source,owner);await viewRemotePriest(target,owner);await source.page.bringToFront();
    // 사제가 화면에서 선택되는 점들을 훑어 가운데 점을 화면 좌표로 구한다.
    const priest=await source.page.evaluate((owner)=>{const app=window.netstorm,world=app._campaignWorld,sid=world.session().findPriestParticipation(owner),hits=[];for(let y=10;y<app._layout.logicalHeight-8;y+=3)for(let x=90;x<app._layout.logicalWidth-8;x+=3)if(world.pick(x,y,0)===sid)hits.push([x,y]);if(!hits.length)throw new Error('건설 사제의 화면 적중 없음');const rect=app.canvas.getBoundingClientRect(),hit=hits[Math.floor(hits.length/2)];return{sid,x:rect.left+hit[0]*rect.width/app._layout.logicalWidth,y:rect.top+hit[1]*rect.height/app._layout.logicalHeight};},owner);
    // 창 전환 직후의 첫 입력은 포커스 처리에 먹힐 수 있어 메뉴가 열릴 때까지 최대 세 번 우클릭한다. (2026-12-22)
    for(let attempt=0;;attempt+=1){
        await source.page.mouse.click(priest.x,priest.y,{button:'right',delay:70});
    // 사제 메뉴가 열릴 때까지 4초 기다리고, 세 번째에도 실패하면 오류를 올린다.
    try{await source.page.waitForFunction(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next)if(root.node(token).command===26&&root.node(token).object===sid)return true;return false;},priest.sid,{timeout:4000});break;}catch(error){if(attempt>=2)throw error;}
    }
    // 열린 사제 객체 메뉴의 토큰을 찾는다.
    let menu=await source.page.evaluate(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next)if(root.node(token).command===26&&root.node(token).object===sid)return token;return 0;},priest.sid);
    menu=await clickPriestMenuRow(source.page,menu,0);assert.ok(menu,'실제 Construct 하위 메뉴');
    if(kind==='altar')await clickPriestMenuRow(source.page,menu,2);else{menu=await clickPriestMenuRow(source.page,menu,kind==='workshop'?1:0);assert.ok(menu,'실제 건물 하위 메뉴');await clickPriestMenuRow(source.page,menu,await menuRowByAsset(source.page,menu,element));}
    await source.page.waitForFunction(()=>window.netstorm._campaignWorld.session().cursorDropSettings().preview!==0,null,{timeout:10000});
    const type=await source.page.evaluate(()=>window.netstorm._campaignWorld.session().cursorDropSettings().type),assetName=await source.page.evaluate(type=>window.netstorm._gameAssets.types()[type-70]?.assetName??null,type),before=await buildingState(source.page,owner,type),remoteBefore=await buildingState(target.page,owner,type),rings=[[0,0]];assert.ok(type>0);report.stages.push({name:'construction-choice',app:source.name,owner,type,assetName,before,remoteBefore});
    // 사제 주변 안쪽부터 실제 마우스를 움직여 게임이 판정한 유효 자리만 선택한다.
    for(let radius=40;radius<=280;radius+=30)for(let angle=0;angle<360;angle+=30)rings.push([Math.round(radius*Math.cos(angle*Math.PI/180)),Math.round(radius*0.75*Math.sin(angle*Math.PI/180))]);
    // 사제 주변 후보를 마우스로 훑어 게임이 배치 가능하다고 판정한 자리를 찾는다.
    let spot=null;for(const [dx,dy] of rings){const x=priest.x+dx,y=priest.y+dy;if(x<100||x>1000||y<30||y>740)continue;await source.page.mouse.move(x,y);await new Promise(resolve=>setTimeout(resolve,120));if(await source.page.evaluate(()=>Boolean(window.netstorm._campaignWorld.session().cursorDropSettings().legal))){spot={x,y};break;}}
    assert.ok(spot,'실제 건물 유효 배치 위치');report.stages.push({name:'construction-before',app:source.name,owner,type,spot,before,remoteBefore});await source.page.screenshot({path:path.join(source.directory,'construction-preview.png')});await source.page.mouse.click(spot.x,spot.y,{delay:70});
    try{await until(async()=>{const local=await buildingState(source.page,owner,type),remote=await buildingState(target.page,owner,type),known=new Set(before.objects.map(object=>object.sid));return local.objects.some(object=>!known.has(object.sid)&&remote.objects.some(other=>other.sid===object.sid&&other.x===object.x&&other.y===object.y));},20000,250);}
    catch(error){report.stages.push({name:'construction-failure',app:source.name,owner,type,current:await buildingState(source.page,owner,type),remote:await buildingState(target.page,owner,type)});throw error;}
    const after=await buildingState(source.page,owner,type),remoteAfter=await buildingState(target.page,owner,type);assert.equal(after.sp,remoteAfter.sp,'양쪽 현재 소유자 SP');assert.ok(after.sp<before.sp,'실제 건설 비용 차감');report.stages.push({name:'construction-delivered',app:source.name,owner,type,before,remoteBefore,after,remoteAfter});
    // 실제 사제가 건설을 끝낸 뒤 양쪽에서 같은 SID의 건설 중 비트가 꺼질 때까지 기다린다.
    const known=new Set(before.objects.map(object=>object.sid)),built=after.objects.find(object=>!known.has(object.sid)&&remoteAfter.objects.some(other=>other.sid===object.sid&&other.x===object.x&&other.y===object.y));
    const hpSamples=[]; // 건설 중 양쪽 HP를 함께 읽어 원격 쪽이 먼저 전체로 보이는 일이 없는지 본다. (EL-10-07)
    try{await until(async()=>{const local=await buildingState(source.page,owner,type),remote=await buildingState(target.page,owner,type),mine=local.objects.find(object=>object.sid===built.sid),other=remote.objects.find(object=>object.sid===built.sid);if(mine&&other)hpSamples.push({localBuilding:mine.building,remoteBuilding:other.building,local:mine.hp,remote:other.hp});return local.objects.some(object=>object.sid===built.sid&&!object.building)&&remote.objects.some(object=>object.sid===built.sid&&!object.building);},150000,250);}
    catch(error){report.stages.push({name:'construction-completion-failure',app:source.name,owner,type,sid:built.sid,current:await buildingState(source.page,owner,type),remote:await buildingState(target.page,owner,type)});throw error;}
    {const last=hpSamples.at(-1),early=hpSamples.filter(row=>row.localBuilding&&!row.remoteBuilding);report.stages.push({name:'construction-hp-samples',count:hpSamples.length,first:hpSamples[0],last});assert.equal(early.length,0,'원격이 먼저 건설 완료로 보임: '+JSON.stringify(early.slice(0,3)));const prematureFull=hpSamples.filter(row=>row.localBuilding&&row.remote>row.local&&row.remote>=Math.max(...hpSamples.map(sample=>sample.local)));assert.equal(prematureFull.length,0,'원격 HP가 로컬보다 앞서 전체로 보임: '+JSON.stringify(prematureFull.slice(0,3)));assert.equal(last.local,last.remote,'완공 뒤 양쪽 HP 일치');}
    report.stages.push({name:'construction-complete',app:source.name,owner,type,sid:built.sid,after:await buildingState(source.page,owner,type),remoteAfter:await buildingState(target.page,owner,type)});
    await source.page.screenshot({path:path.join(source.directory,'construction-'+kind+'-after.png')});await target.page.screenshot({path:path.join(target.directory,'remote-construction-'+kind+'-after.png')});return{sid:built.sid,type};
}
// 완공된 작업장의 실제 우클릭 메뉴에서 생산 항목을 선택하고 현재 재고에 나타날 때까지 기다린다.
async function produceFromWorkshop(app,workshop,owner,asset=''){
    await viewRemotePriest(app,owner);await app.page.bringToFront();
    // 워크샾이 화면에서 실제 선택되는 점을 찾는다.
    const point=await app.page.evaluate((sid)=>{const app=window.netstorm,world=app._campaignWorld,slot=world.session().core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),point=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true)),rect=app.canvas.getBoundingClientRect();for(let y=Math.floor(point.y-100);y<=Math.ceil(point.y+30);y+=2)for(let x=Math.floor(point.x-100);x<=Math.ceil(point.x+30);x+=2)if(x>=85&&y>=0&&x<app._layout.logicalWidth&&y<app._layout.logicalHeight&&world.pick(x,y,0)===sid)return{x:rect.left+x*rect.width/app._layout.logicalWidth,y:rect.top+y*rect.height/app._layout.logicalHeight};throw new Error('작업장의 실제 화면 적중 없음');},workshop.sid);
    // 워크샾을 우클릭하고 객체 메뉴가 열릴 때까지 기다린다.
    await app.page.mouse.click(point.x,point.y,{button:'right',delay:70});await app.page.waitForFunction(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next)if(root.node(token).command===26&&root.node(token).object===sid)return true;return false;},workshop.sid,{timeout:10000});
    // 워크샾 메뉴의 둘째 행으로 생산 하위 메뉴를 연다.
    const root=await app.page.evaluate(sid=>{const tree=window.netstorm._clientGump;for(let token=tree.root().child;token;token=tree.node(token).next)if(tree.node(token).command===26&&tree.node(token).object===sid)return token;return 0;},workshop.sid),menu=await clickPriestMenuRow(app.page,root,1);assert.ok(menu,'실제 작업장 생산 하위 메뉴');
    const row=await menuRowByAsset(app.page,menu,asset),type=await app.page.evaluate(({token,row})=>window.netstorm._clientGump.node(token).items[row].parameter>>>16,{token:menu,row});assert.ok(type>0,'실제 선택한 생산 TYPE');
    const before=await app.page.evaluate(type=>({present:window.netstorm._campaignWorld.session().production().contains(type),assetName:window.netstorm._gameAssets.types()[type-70]?.assetName??null}),type);before.stock=await productionStock(app.page,type);assert.equal(before.present,false,'생산 선택 전 Deck 항목 부재');assert.equal(before.stock.length,0,'생산 선택 전 실제 Form 부재');
    await clickPriestMenuRow(app.page,menu,row);report.stages.push({name:'production-selected',app:app.name,owner,workshop:workshop.sid,type,before});
    await app.page.waitForFunction(type=>window.netstorm._campaignWorld.session().production().contains(type),type,{timeout:240000});report.stages.push({name:'production-deck-enabled',app:app.name,owner,workshop:workshop.sid,type});
    await until(async()=>(await productionStock(app.page,type)).some(item=>!(item.flags&0x100)),240000,250);report.stages.push({name:'production-complete',app:app.name,owner,workshop:workshop.sid,type,stock:await productionStock(app.page,type)});await app.page.screenshot({path:path.join(app.directory,'production-complete.png')});return type;
}
// 실제 재고 아이콘을 집고 유효 위치를 클릭한 뒤 양쪽 객체·SP와 상대 화면 적중을 확인한다.
async function placeProduction(source,target,owner,type,near=null){
    await viewRemotePriest(source,owner);await viewRemotePriest(target,owner);await source.page.bringToFront();
    await until(async()=>(await productionStock(source.page,type)).some(value=>!(value.flags&0x100)),240000,250); // 직전 배치의 재장전이 끝날 때까지 기다린다.
    const item=(await productionStock(source.page,type)).find(value=>!(value.flags&0x100));assert.ok(item,'배치 가능한 생산 재고');
    const bounds=await source.page.evaluate(token=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),box=root.collection().bounds(node.child),rect=app.canvas.getBoundingClientRect();return{left:rect.left+box.left*rect.width/app._layout.logicalWidth,top:rect.top+box.top*rect.height/app._layout.logicalHeight,right:rect.left+box.right*rect.width/app._layout.logicalWidth,bottom:rect.top+box.bottom*rect.height/app._layout.logicalHeight};},item.token);
    // 투명 픽셀은 선택되지 않으므로 같은 실제 아이콘 범위 안에서 불투명 지점을 찾는다.
    let held=false;for(let y=bounds.top+2;y<bounds.bottom&&!held;y+=3)for(let x=bounds.left+2;x<bounds.right&&!held;x+=3){await source.page.mouse.click(x,y,{delay:40});held=await source.page.evaluate(()=>Boolean(window.netstorm._campaignWorld.session().cursorDropSettings().preview));}
    assert.ok(held,'실제 생산 아이콘 선택');const selected=await source.page.evaluate(()=>{const cursor=window.netstorm._campaignWorld.session().cursorDropSettings();return{type:cursor.type,preview:cursor.preview};});assert.equal(selected.type,type,'생산 커서 TYPE');
    const before=await buildingState(source.page,owner,type),remoteBefore=await buildingState(target.page,owner,type),priest=await priestState(source.page,owner),rings=[[0,0]];
    // 사제 근처의 실제 배치 판정이 허용하는 화면점을 안쪽부터 찾는다.
    for(let radius=40;radius<=280;radius+=30)for(let angle=0;angle<360;angle+=30)rings.push([Math.round(radius*Math.cos(angle*Math.PI/180)),Math.round(radius*0.75*Math.sin(angle*Math.PI/180))]);
    // near가 있으면 사제 둘레 대신 첫 시설과 같은 축의 셀을 화면점으로 바꿔 시도한다. (2026-12-22 EL-10-03)
    let spot=null;
    if(near){
        // 첫 시설과 같은 축의 목표 셀마다 커서가 실제로 읽은 셀과의 차이를 화면점에 되먹여 정확히 겨냥한다. (2026-12-22 EL-10-03)
        const screen=(cell)=>source.page.evaluate(({x,y})=>{const app=window.netstorm,p=app._clientGameplay.camera().snapshot().project(x,y),rect=app.canvas.getBoundingClientRect();return{x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},cell);
        const read=()=>source.page.evaluate(()=>{const d=window.netstorm._campaignWorld.session().cursorDropSettings();return{x:d.x,y:d.y,legal:d.legal};});
        // 기준 객체 주변 3~8칸의 네 방향을 마우스로 보정하며 배치 가능한 칸을 찾는다.
        outer:for(let distance=3;distance<=8;distance+=1)for(const [ux,uy] of [[1,0],[-1,0],[0,1],[0,-1]]){
            const target={x:near.x+ux*distance,y:near.y+uy*distance};let point=await screen(target);
            // 보정은 최대 네 번이며 같은 셀에 도달하면 배치 가능 여부를 본다.
            for(let step=0;step<4;step+=1){await source.page.mouse.move(point.x,point.y);await new Promise(resolve=>setTimeout(resolve,70));const got=await read();if(Math.abs(got.x-target.x)<0.6&&Math.abs(got.y-target.y)<0.6){if(got.legal){spot=point;break outer;}break;}const want=await screen(target),have=await screen(got);point={x:point.x+want.x-have.x,y:point.y+want.y-have.y};}
        }
    }else{
        const candidates=rings.map(([dx,dy])=>({x:priest.select.x+dx,y:priest.select.y+dy}));
        // 사제 주변 후보를 차례로 가리켜 생산물을 놓을 수 있는 첫 자리를 고른다.
        for(const {x,y} of candidates){if(x<100||x>1000||y<30||y>740)continue;await source.page.mouse.move(x,y);await new Promise(resolve=>setTimeout(resolve,120));if(await source.page.evaluate(()=>Boolean(window.netstorm._campaignWorld.session().cursorDropSettings().legal))){spot={x,y};break;}}
    }
    assert.ok(spot,'생산물의 실제 유효 배치 위치');report.stages.push({name:'production-placement-before',app:source.name,owner,type,item,selected,spot,before,remoteBefore});await source.page.screenshot({path:path.join(source.directory,'production-placement-preview.png')});await source.page.mouse.click(spot.x,spot.y,{delay:70});
    try{await until(async()=>{const local=await buildingState(source.page,owner,type),remote=await buildingState(target.page,owner,type),known=new Set(before.objects.map(object=>object.sid));return local.objects.some(object=>!known.has(object.sid)&&remote.objects.some(other=>other.sid===object.sid&&other.x===object.x&&other.y===object.y));},30000,250);}
    catch(error){report.stages.push({name:'production-placement-failure',app:source.name,owner,type,current:await buildingState(source.page,owner,type),remote:await buildingState(target.page,owner,type)});throw error;}
    const after=await buildingState(source.page,owner,type),remoteAfter=await buildingState(target.page,owner,type),known=new Set(before.objects.map(object=>object.sid)),placed=after.objects.find(object=>!known.has(object.sid)&&remoteAfter.objects.some(other=>other.sid===object.sid&&other.x===object.x&&other.y===object.y));assert.equal(after.sp,remoteAfter.sp,'생산 배치 뒤 양쪽 SP');assert.ok(after.sp<before.sp,'생산물 배치 비용 차감');
    // 원격 화면에서 같은 객체 SID가 실제 적중하는 화면점을 읽는다.
    const hit=await target.page.evaluate(sid=>{const app=window.netstorm,world=app._campaignWorld,slot=world.session().core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),point=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true));for(let y=Math.max(0,Math.floor(point.y-100));y<Math.min(app._layout.logicalHeight,Math.ceil(point.y+30));y+=2)for(let x=Math.max(85,Math.floor(point.x-100));x<Math.min(app._layout.logicalWidth,Math.ceil(point.x+30));x+=2)if(world.pick(x,y,0)===sid)return{x,y};return null;},placed.sid);assert.ok(hit,'상대 화면의 생산물 적중');report.stages.push({name:'production-placement-delivered',app:source.name,owner,type,sid:placed.sid,before,remoteBefore,after,remoteAfter,hit});
    // 양쪽 World에서 같은 객체의 건설 중 비트가 해제될 때까지 실제 게임 프레임을 진행한다.
    try{await until(async()=>{const local=await buildingState(source.page,owner,type),remote=await buildingState(target.page,owner,type);return local.objects.some(object=>object.sid===placed.sid&&!object.building)&&remote.objects.some(object=>object.sid===placed.sid&&!object.building);},150000,250);}
    catch(error){const builders=[];for(let round=0;round<6;round+=1){builders.push(await source.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),pool=s.core().pool;return{time:window.netstorm._gameClock.time(),objects:s.world().objects().filter(({object})=>object.type===134||object.type===145||object.type===87).map(({sid,object})=>({sid,type:object.type,owner:object.owner,x:object.x,y:object.y,frame:object.frame,slot:Array.from(pool.slot(sid),v=>v.toString(16).padStart(2,'0')).join('')}))};},placed.sid));await new Promise(resolve=>setTimeout(resolve,2000));}report.stages.push({name:'production-placement-builders',sid:placed.sid,builders}); // 완공되지 않는 원인 기록용 표본이다.
    report.stages.push({name:'production-placement-completion-failure',app:source.name,owner,type,sid:placed.sid,current:await buildingState(source.page,owner,type),remote:await buildingState(target.page,owner,type)});throw error;}
    report.stages.push({name:'production-placement-complete',app:source.name,owner,type,sid:placed.sid,after:await buildingState(source.page,owner,type),remoteAfter:await buildingState(target.page,owner,type)});await new Promise(resolve=>setTimeout(resolve,2000)); // 비용 표시의 원본 숫자 이동을 진행한 뒤 화면을 보존한다.
    await source.page.screenshot({path:path.join(source.directory,'production-placement-'+owner+'-after.png')});await target.page.screenshot({path:path.join(target.directory,'remote-production-placement-'+owner+'-after.png')});
    return (await buildingState(source.page,owner,type)).objects.find(object=>object.sid===placed.sid);
}
// 두 창의 같은 애시드 바리케이드 그림 프레임을 여러 번 읽어 시설마다 서로 다른 프레임 집합을 만든다. (2026-12-22 EL-10-03)
async function sampleFrames(pages,sids){
    const seen=pages.map(()=>new Map(sids.map(sid=>[sid,new Set()])));
    // 실제 게임 프레임이 진행하는 동안 60번 읽는다.
    for(let round=0;round<60;round+=1){
        // 두 창을 돌며 지정 객체들의 현재 그림 프레임을 누적해 읽는다.
        for(let side=0;side<pages.length;side+=1){
            const rows=await pages[side].evaluate(sids=>window.netstorm._campaignWorld.session().world().objects().filter(entry=>sids.includes(entry.sid)).map(entry=>[entry.sid,entry.object.frame]),sids);
            for(const [sid,frame] of rows)seen[side].get(sid).add(frame); // 시설별 관측 프레임을 누적한다.
        }
        await new Promise(resolve=>setTimeout(resolve,120));
    }
    return seen.map(side=>Object.fromEntries([...side].map(([sid,set])=>[sid,[...set].sort((a,b)=>a-b)])));
}
// 상대의 실제 송금 두 번, Rain 신전·워크샾·제네레이터·바리케이드 두 개의 실제 생산·배치 뒤 양쪽 회전을 판정한다. (2026-12-22 EL-10-03)
async function exerciseAcid(host,peer,owner){
    await host.page.evaluate(types=>{const session=window.netstorm._campaignWorld.session();for(const type of types)session.learnNewTechnology(type);},learnedTechnology); // 브리핑 GetTechnology 단추와 같은 지급 경로이다.
    const spBefore=await host.page.evaluate(owner=>window.netstorm._campaignWorld.session().sp(owner),owner);
    await peer.page.bringToFront();
    // 상대 창의 실제 송금 명령을 두 번 올리고 잔액이 줄어든 것을 확인하며 진행한다.
    for(let count=0;count<2;count+=1){const sent=await peer.page.evaluate(target=>{const app=window.netstorm,s=app._campaignWorld.session(),before=s.sp(s.localOwner());const queued=app._queueDialogPlayerCommand({name:'SendBucks',argument:String(target)});return{queued,before};},owner);await new Promise(resolve=>setTimeout(resolve,1500));report.stages.push({name:'acid-send-money',sent,after:await peer.page.evaluate(()=>{const s=window.netstorm._campaignWorld.session();return{sp:[1,2].map(value=>s.sp(value)),packets:s.localConnectionPackets().slice(-8)};})});}
    try{await until(async()=>(await host.page.evaluate(owner=>window.netstorm._campaignWorld.session().sp(owner),owner))>=spBefore+2000,20000,200);}
    catch(error){const money=await Promise.all([host,peer].map(app=>app.page.evaluate(owner=>{const app=window.netstorm,s=app._campaignWorld.session();return{dialog:app._mainMenu.dialog?{title:app._mainMenu.dialog.title,text:String(app._mainMenu.dialog.content?.styleText).slice(0,200)}:null,local:s.localOwner(),sp:[1,2].map(value=>s.sp(value)),flags:s.moneyInputHooks().flags(owner),queue:app._clientInputQueue.size,packets:s.localConnectionPackets().slice(-12)};},owner)));report.stages.push({name:'acid-money-failure',spBefore,money});throw error;}
    await buildAltar(host,peer,owner,'temple');const workshop=await buildAltar(host,peer,owner,'workshop');
    const generatorType=await produceFromWorkshop(host,workshop,owner,'rainBattery');const generator=await placeProduction(host,peer,owner,generatorType);
    const fenceType=await produceFromWorkshop(host,workshop,owner,'rainFence');const first=await placeProduction(host,peer,owner,fenceType),second=await placeProduction(host,peer,owner,fenceType,first);
    report.stages.push({name:'acid-placed',generator,first,second});
    const frames=await sampleFrames([host.page,peer.page],[first.sid,second.sid]);report.stages.push({name:'acid-frames',frames});
    await host.page.screenshot({path:path.join(host.directory,'acid-after.png')});await peer.page.screenshot({path:path.join(peer.directory,'remote-acid-after.png')});
    for(const side of frames)for(const [sid,list] of Object.entries(side))assert.ok(list.length>1,'회전 프레임 변화 부족: '+sid+' '+JSON.stringify(frames)); // 양쪽 두 시설 모두 그림이 바뀌어야 한다.
}
// 사제 우클릭 메뉴에서 Pray(명령 0x030000de) 행을 실제 마우스로 눌러 주문을 얻고 두 창이 같은 내용물을 가질 때까지 기다린다. 하위 메뉴는 첫 활성 항목을 고른다. (2026-12-22 EL-9-31)
async function prayForSpell(source,target,owner){
    await viewRemotePriest(source,owner);await viewRemotePriest(target,owner);await source.page.bringToFront();
    const before=await spellState(source.page,owner);assert.equal(await source.page.evaluate(sid=>window.netstorm._campaignWorld.session().priests().carrier.findContained(sid,1,0,0),before.sid),0,'기도 전 주문 부재');
    // 기도할 사제가 화면에서 선택되는 점을 찾는다.
    const point=await source.page.evaluate(sid=>{const app=window.netstorm,world=app._campaignWorld,slot=world.session().core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength),p=app._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true)),rect=app.canvas.getBoundingClientRect();for(let y=Math.max(0,Math.floor(p.y-48));y<Math.min(app._layout.logicalHeight,Math.ceil(p.y+16));y+=2)for(let x=Math.max(85,Math.floor(p.x-48));x<Math.min(app._layout.logicalWidth,Math.ceil(p.x+16));x+=2)if(world.pick(x,y,0)===sid)return{x:rect.left+x*rect.width/app._layout.logicalWidth,y:rect.top+y*rect.height/app._layout.logicalHeight};throw new Error('기도 사제의 화면 적중 없음');},before.sid);
    // 사제 객체 메뉴의 토큰과 각 행의 명령·인자·플래그를 읽는 함수다.
    const menuRows=()=>source.page.evaluate(sid=>{const app=window.netstorm,root=app._clientGump;for(let token=root.root().child;token;token=root.node(token).next){const node=root.node(token);if(node.command!==26||node.object!==sid)continue;return{token,rows:node.items.slice(0,node.itemCount).map((item,index)=>({index,command:item.command,parameter:item.parameter,flags:item.flags,childId:item.childId}))};}return null;},before.sid);
    // 우클릭 뒤 메뉴가 읽힐 때까지 최대 세 번 다시 시도한다.
    let menu=null;for(let attempt=0;attempt<3&&!menu;attempt+=1){await source.page.mouse.click(point.x,point.y,{button:'right',delay:70});await new Promise(resolve=>setTimeout(resolve,800));menu=await menuRows();}
    assert.ok(menu,'사제 메뉴 열림');report.stages.push({name:'pray-menu',rows:menu.rows});report.stages.push({name:'pray-menu-tree',tree:await source.page.evaluate(token=>{const app=window.netstorm,root=app._clientGump,entries=root.createState().entries,dump=(t,depth)=>{const node=root.node(t);return node.items.slice(0,node.itemCount).map(item=>({text:String(item.styled??item.text??''),command:item.command,parameter:item.parameter,flags:item.flags,child:item.childId&&depth<2?dump(entries[item.childId],depth+1):null}));};return dump(token,0);},menu.token)});await source.page.screenshot({path:path.join(source.directory,'pray-menu.png')});
    // 하위 메뉴를 열기 전에 메뉴 트리에서 Pray 명령이 든 루트 행을 찾는다.
    const root=await source.page.evaluate(token=>{const app=window.netstorm,gump=app._clientGump,node=gump.node(token),entries=gump.createState().entries;return node.items.slice(0,node.itemCount).findIndex(item=>item.childId&&gump.node(entries[item.childId]).items.some(child=>child.command===0x030000de&&(child.flags&0x10000)));},menu.token);
    assert.ok(root>=0,'활성 Pray 하위 메뉴');const token=await clickPriestMenuRow(source.page,menu.token,root);
    const row=await source.page.evaluate(token=>{const node=window.netstorm._clientGump.node(token);return node.items.slice(0,node.itemCount).findIndex(item=>item.command===0x030000de&&(item.flags&0x10000));},token);await source.page.screenshot({path:path.join(source.directory,'pray-submenu.png')});
    await clickPriestMenuRow(source.page,token,row);
    // 기도 결과는 사제가 든 주문 내용물이며 종류는 기도 메뉴가 정하므로(현재 Devastation=168) 종류를 정하지 않고 첫 주문을 읽는다.
    const held=(app)=>app.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),sid=s.findPriestParticipation(owner),content=s.priests().carrier.findContained(sid,1,0,0),raw=content?s.core().pool.slot(content):null;return{content,kind:raw?raw[18]|raw[19]<<8:0,flags:raw?raw[20]|raw[21]<<8:0,sp:s.sp(owner)};},owner);
    try{await until(async()=>Boolean((await held(source)).content)&&Boolean((await held(target)).content),90000,500);}
    catch(error){report.stages.push({name:'pray-failure',local:await held(source),remote:await held(target)});throw error;}
    const local=await held(source),remote=await held(target),kinds=[local,remote].map(({content,kind,flags})=>({content,kind,flags}));
    report.stages.push({name:'pray-complete',kinds,sp:[local.sp,remote.sp]});assert.deepEqual(kinds[0],kinds[1],'양쪽 주문 종류·플래그');assert.equal(local.sp,remote.sp,'양쪽 SP');
    await source.page.screenshot({path:path.join(source.directory,'pray-after.png')});await target.page.screenshot({path:path.join(target.directory,'remote-pray-after.png')});
}
// cpppj CP1551 도구(`cpp_meta_master_loss_probe.py --result-continue`)처럼 원문 LeaveBattle(인자1, 퇴각)을 실제 입력 큐로 보내고,
// 떠난 쪽 결과 창(BattleOver)의 GoMultiplayer(Continue) 단추를 실제 마우스로 눌러 LAN 선택 창이 열리는지 본다. (2026-12-24 E2998, EL-9-90·EL-CP1551-1)
async function retreatContinue(leaver){
    await leaver.page.bringToFront();
    await leaver.page.evaluate(()=>window.netstorm._clientInputQueue.pushCommand(0x020000c5,1,1));
    await leaver.page.waitForFunction(()=>Boolean(window.netstorm._mainMenu.dialog?.buttons?.length),null,{timeout:60000});
    const result=await leaver.page.evaluate(()=>{const value=window.netstorm._mainMenu.dialog;return{phase:window.netstorm._clientLocal.state().phase[0],buttons:value.buttons.map(button=>({label:String(button.label),command:String(button.command?.name??''),argument:String(button.command?.argument??'')}))};});
    await leaver.page.screenshot({path:path.join(leaver.directory,'battle-over.png')});report.stages.push({app:leaver.name,name:'battle-over',result});
    const go=result.buttons.find(button=>button.command.toLowerCase()==='gomultiplayer');assert.ok(go,'결과 창의 GoMultiplayer 단추');await click(leaver.page,go.label);
    const host=testLanguage===2?koreanLabels['Host Local Battle']:'Host Local Battle';
    await leaver.page.waitForFunction(text=>Boolean(window.netstorm._mainMenu.controlPoint(text)),host,{timeout:30000});
    await leaver.page.screenshot({path:path.join(leaver.directory,'after-continue.png')});report.stages.push({app:leaver.name,name:'continue-lan-choice',control:host});
}
// 게임 메뉴 막대를 열어 모든 하위 메뉴의 글자를 모으고, 떠나기 항목을 실제 마우스로 눌러 확인 창과 상대의 안내 화면을 남긴다. (2026-12-22 EL-9-70)
async function leaveBattle(leaver,stayer){
    await leaver.page.bringToFront();await leaver.page.locator('[data-netstorm="game-menu-button"]').click();await new Promise(resolve=>setTimeout(resolve,500));
    const bar=await leaver.page.evaluate(()=>window.netstorm._campaignProduction.ui.gameMenu().token());
    const labels=token=>leaver.page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token).map(String),token);
    const rowPoint=(token,row)=>leaver.page.evaluate(({token,row})=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),bounds=root.collection().bounds(token),rect=app.canvas.getBoundingClientRect(),horizontal=(node.menuFlags&0x40000)!==0,x=horizontal?node.itemWidth*(row+.5):20,y=horizontal?(bounds.bottom-bounds.top)/2:node.offsets[row]+node.heights[row]/2;return{child:node.items[row].childId?root.createState().entries[node.items[row].childId]:0,x:rect.left+(bounds.left+x)*rect.width/app._layout.logicalWidth,y:rect.top+(bounds.top+y)*rect.height/app._layout.logicalHeight};},{token,row});
    const top=await labels(bar);report.stages.push({name:'leave-menu-bar',top});
    let found=null;const tree=[];
    // 메뉴 바의 하위 메뉴들을 열어 가며 떠나기·종료 항목을 찾는다.
    for(let index=0;index<top.length&&!found;index+=1){const point=await rowPoint(bar,index);if(!point.child)continue;await leaver.page.mouse.click(point.x,point.y,{delay:60});await new Promise(resolve=>setTimeout(resolve,700));const rows=await labels(point.child);tree.push(rows);const at=rows.findIndex(text=>/Leave|Retreat|Quit|떠나|게임 종료/iu.test(text));if(at>=0)found={token:point.child,row:at};}
    report.stages.push({name:'leave-menu-tree',tree});await leaver.page.screenshot({path:path.join(leaver.directory,'leave-menu.png')});assert.ok(found,'떠나기 메뉴 항목');
    const point=await rowPoint(found.token,found.row);await leaver.page.mouse.click(point.x,point.y,{delay:60});await new Promise(resolve=>setTimeout(resolve,1500));
    const dialog=app=>app.page.evaluate(()=>{const value=window.netstorm._mainMenu.dialog;return value?{buttons:value.buttons.map(button=>String(button.label))}:null;});
    await leaver.page.screenshot({path:path.join(leaver.directory,'leave-confirm.png')});const confirm=await dialog(leaver);report.stages.push({name:'leave-confirm',confirm});assert.ok(confirm,'떠나기 확인 창');
    const accept=confirm.buttons.find(label=>/Leave|떠나|나가|Anyway|Quit|종료/iu.test(label));assert.ok(accept,'떠나기 단추');await click(leaver.page,accept);
    // 상대의 접속 감시가 끊김을 알릴 때까지 최대 60초 동안 안내(MessageGump)를 관측한다. 안내는 10초만 보이므로 처음 보인 때 화면을 남긴다.
    await stayer.page.bringToFront();
    const messages=()=>stayer.page.evaluate(()=>{const root=window.netstorm._clientGump;return [...root.createState().entries].filter(Boolean).map(token=>root.node(token)).filter(node=>node&&/Message/u.test(node.constructor.name)).map(node=>({name:node.constructor.name,kind:node.kind,player:node.player}));});
    const seen=[];let shot=false;
    // 남은 쪽에 안내 메시지가 뜰 때까지 1초 간격으로 최대 60초 관찰하고 화면을 남긴다.
    for(let second=0;second<60&&!shot;second+=1){await new Promise(resolve=>setTimeout(resolve,1000));const rows=await messages();if(rows.length)seen.push({second,rows});if(rows.some(row=>row.kind===5||row.kind===3||row.kind===4)){await stayer.page.screenshot({path:path.join(stayer.directory,'after-leave.png')});shot=true;}}
    if(!shot)await stayer.page.screenshot({path:path.join(stayer.directory,'after-leave.png')});
    report.stages.push({app:stayer.name,name:'after-leave',noticeSeen:shot,seen:seen.slice(0,12),dialog:await dialog(stayer)});
}
// 실제 두 창의 현재 상태와 화면을 같은 결과 폴더에 기록한다.
async function observeBattle(app,name){const state=await battleState(app.page);report.stages.push({app:app.name,name,...state});console.log(JSON.stringify({app:app.name,stage:name,...state}));await app.page.screenshot({path:path.join(app.directory,name+'.png')});return state;}
// 같은 Client/World/프레임 결과와 실제 화면을 보존한다.
async function observe(app,name){const state=await lobbyState(app.page);if(state.participants.length||state.failed){assert.equal(state.native?.vtable,0x515e7c);assert.equal(state.native.width,440);assert.equal(state.native.height,0);assert.ok(state.native.commands.some(([code,value])=>code===0x020000c4&&value===6));}report.stages.push({app:app.name,name,...state});console.log(JSON.stringify({app:app.name,stage:name,participants:state.participants.length}));await app.page.screenshot({path:path.join(app.directory,name+'.png')});return state;}
// 현재 게임 메뉴의 행을 실제 포인터로 누르고 하위 메뉴가 열릴 때까지 기다린다.
async function clickGameMenuRow(page,token,row){
    const point=await page.evaluate(({token,row})=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),bounds=root.collection().bounds(token),rect=app.canvas.getBoundingClientRect(),horizontal=Boolean(node.menuFlags&0x40000),x=bounds.left+(horizontal?node.itemWidth*(row+.5):20),y=bounds.top+(horizontal?(bounds.bottom-bounds.top)/2:node.offsets[row]+node.heights[row]/2);return{child:node.items[row].childId?root.createState().entries[node.items[row].childId]:0,x:rect.left+x*rect.width/app._layout.logicalWidth,y:rect.top+y*rect.height/app._layout.logicalHeight};},{token,row});
    await page.mouse.move(point.x,point.y);await page.mouse.click(point.x,point.y,{delay:60});if(point.child)await page.waitForFunction(token=>{const node=window.netstorm._clientGump.node(token);return node&&(node.flags&1)&&!node.expanding;},point.child);return point.child;
}
// 실제 LAN 참가자 목록을 메뉴막대와 F9 입력에서 확인하고 표시 화면을 보존한다.
async function observePlayers(app){
    await app.page.bringToFront();await app.page.locator('[data-netstorm="game-menu-button"]').click();
    const bar=await app.page.evaluate(()=>{const menu=window.netstorm._campaignProduction.ui.gameMenu();return{token:menu.token(),rows:menu.labels(menu.token())};});
    const index=bar.rows.indexOf('Players');assert.ok(index>=0,'실제 전투 Players 메뉴');
    const players=await clickGameMenuRow(app.page,bar.token,index);assert.ok(players,'실제 Players 하위 토큰');
    const labels=await app.page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token),players);
    assert.ok(labels.some(value=>value.includes('Host')&&value.includes('Level ')),'호스트 참가자와 레벨');assert.ok(labels.some(value=>value.includes('Peer')&&value.includes('Level ')),'피어 참가자와 레벨');
    const cores=await app.page.evaluate(()=>{const app=window.netstorm,records=app._clientPlayers.records(),metadata=app._clientCoreData.records(),hex=bytes=>Array.from(bytes,value=>value.toString(16).padStart(2,'0')).join(''),rows=[];
        // 표시된 각 참가자의 현재 Player Core와 같은 Client의 복원 장부만 읽는다.
        for(let owner=1;owner<=8;owner++){const row=records.subarray(owner*180,owner*180+180),subscriber=new DataView(row.buffer,row.byteOffset,row.byteLength).getUint32(0x2c,true);if(subscriber)rows.push({owner,subscriber,core:hex(row.subarray(0x6c,0x76)),metadata:hex(metadata.subarray(owner*16,owner*16+16))});}return{localOwner:app._clientGameplay.player.battleOwner,rows,restoreTrace:window.__playersCoreTrace};});
    await app.page.screenshot({path:path.join(app.directory,'players-menu.png')});report.stages.push({name:'players-menu',app:app.name,labels,cores});
    await app.page.locator('[data-netstorm="game-menu-button"]').click();
    const before=await app.page.evaluate(()=>Array.from(window.netstorm._clientGump.createState().entries));await app.page.keyboard.press('F9');
    const read=()=>app.page.evaluate(before=>{const root=window.netstorm._clientGump,old=new Set(before);return [...root.createState().entries].filter(token=>token&&!old.has(token)).map(token=>{const node=root.node(token);if(!node?.items||!(node.menuFlags&0x800000))return null;return{token,count:node.itemCount,flags:node.flags,items:node.items.slice(0,node.itemCount).map(item=>({styled:item.styled,childId:item.childId,flags:item.flags}))};}).filter(Boolean);},before);
    let menus;try{await until(async()=>{menus=await read();return menus.some(menu=>menu.count===2&&menu.items.every(item=>item.styled&&item.childId));},10000,50);}catch(error){report.stages.push({name:'players-f9-failure',app:app.name,menus});throw error;}
    await app.page.screenshot({path:path.join(app.directory,'players-f9.png')});report.stages.push({name:'players-f9',app:app.name,menus});
}
// 전투 중 실제 Options에서 해상도를 선택하며 World와 연결 객체의 동일성을 읽는다.
async function changeBattleResolution(app,width,height){
    await app.page.bringToFront();await app.page.evaluate(()=>{window.__lanResolutionWorld=window.netstorm._campaignWorld;window.__lanResolutionWire=window.netstorm._campaignWorld.session().sharedConnectionTransport();});
    if(!(await app.page.evaluate(()=>window.netstorm._campaignProduction.ui.gameMenu().isOpen())))await app.page.locator('[data-netstorm="game-menu-button"]').click();
    const bar=await app.page.evaluate(()=>{const menu=window.netstorm._campaignProduction.ui.gameMenu();return{token:menu.token(),rows:menu.labels(menu.token())};});const index=bar.rows.indexOf('Options');assert.ok(index>=0,'전투 Options 메뉴');const options=await clickGameMenuRow(app.page,bar.token,index);
    const resolutionIndex=await app.page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf('Resolution'),options);assert.ok(resolutionIndex>=0,'전투 Resolution 메뉴');const resolutions=await clickGameMenuRow(app.page,options,resolutionIndex);
    const sizeIndex=await app.page.evaluate(({token,label})=>window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(label),{token:resolutions,label:`${width} by ${height}`});assert.ok(sizeIndex>=0,'전투 해상도 항목');await clickGameMenuRow(app.page,resolutions,sizeIndex);
    await app.page.waitForFunction(({width,height})=>window.netstorm._layout.logicalWidth===width&&window.netstorm._layout.logicalHeight===height,{width,height});
    const result=await app.page.evaluate(()=>({sameWorld:window.__lanResolutionWorld===window.netstorm._campaignWorld,sameWire:window.__lanResolutionWire===window.netstorm._campaignWorld.session().sharedConnectionTransport(),display:window.netstormHost.display.read()}));assert.equal(result.sameWorld,true);assert.equal(result.sameWire,true);assert.deepEqual(result.display,{width,height});report.stages.push({app:app.name,name:'battle-resolution',...result});await app.page.screenshot({path:path.join(app.directory,'resolution-'+width+'x'+height+'.png')});
    await app.page.evaluate(()=>{delete window.__lanResolutionWorld;delete window.__lanResolutionWire;});
}
// 독립 사용자/프로필로 실제 창을 띄워 첫 메인 Multiplayer 버튼을 누른다.
async function launch(name,port,restart=false){
    const directory=path.join(output,name),user=path.join(directory,'사용자 자료');fs.mkdirSync(directory,{recursive:true});if(!restart)new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:testAudio?1:0,music:testAudio?1:0,language:testLanguage}}));
    const selectedExecutable=name==='Peer'&&peerExecutable?path.resolve(peerExecutable):executable,state={name:restart?name+'Restart':name,directory,user,executable:selectedExecutable,stderr:'',stdout:'',errors:[],consoleErrors:[],external:[]};report.apps.push(state);const env={...process.env,NETSTORM_USER_DATA:user,NETSTORM_ROOT_PRESENCE_DATA:path.join(output,'RootPresence')};delete env.NODE_OPTIONS;
    let resolveEndpoint,rejectEndpoint;const endpoint=new Promise((resolve,reject)=>{resolveEndpoint=resolve;rejectEndpoint=reject;}),child=spawn(selectedExecutable,['--remote-debugging-port=0','--user-data-dir='+path.join(directory,'ChromiumProfile'),...(packaged?[]:[root]),...(testAgentView?['--netstorm-mcp']:[])],{env,windowsHide:false,stdio:['ignore','pipe','pipe']});state.child=child;state.pid=child.pid;
    const timer=setTimeout(()=>rejectEndpoint(new Error('대기실 앱 Chromium 준비 기한 초과')),60000);state.exit=new Promise((resolve)=>child.once('exit',(code,signal)=>{clearTimeout(timer);rejectEndpoint(new Error('대기실 앱 조기 종료:'+code));resolve({code,signal});}));child.once('error',rejectEndpoint);child.stdout.on('data',(bytes)=>{state.stdout=(state.stdout+bytes).slice(-65536);});child.stderr.on('data',(bytes)=>{state.stderr=(state.stderr+bytes).slice(-65536);const match=state.stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u);if(match){clearTimeout(timer);resolveEndpoint(match[1]);}});
    state.browser=await chromium.connectOverCDP(await endpoint);const context=state.browser.contexts()[0],page=context.pages()[0]||await context.waitForEvent('page');state.page=page;page.setDefaultTimeout(90000);page.on('pageerror',(error)=>state.errors.push(error.stack??error.message));page.on('console',(message)=>{if(message.type()==='error')state.consoleErrors.push(message.text());});page.on('request',(request)=>{if(/^https?:/iu.test(request.url()))state.external.push(request.url());});
    await enterMainMenu(page);if(testAudio){state.audio=await page.evaluate(()=>({enabled:window.netstorm.options.audio,open:Boolean(window.netstorm._audio&&!window.netstorm._audio.closed)}));assert.deepEqual(state.audio,{enabled:true,open:true});}if(process.platform==='win32'){state.window=await readNativeTestWindow(child);assert.ok(state.window.running&&state.window.handle!=='0','실제 표시한 제품 창');}
    if(testPlayers)await page.evaluate(()=>{const app=window.netstorm,core=app._clientCoreData,original=core.restore,hex=bytes=>Array.from(bytes,value=>value.toString(16).padStart(2,'0')).join('');window.__playersCoreTrace=[];
        // 실제 복원 호출을 그대로 실행하고 호출 전후의 같은 Player·장부만 기록한다.
        core.restore=function(...args){const owner=args[3],rows=app._clientPlayers.records(),view=()=>hex(rows.subarray(owner*180+0x6c,owner*180+0x76)),entry={owner,localOwner:app._clientGameplay.player.battleOwner,before:view(),metadata:hex(core.records().subarray(owner*16,owner*16+16))};try{return original.apply(this,args);}finally{entry.after=view();window.__playersCoreTrace.push(entry);}};});
    await page.evaluate(({name,port,restart})=>{const app=window.netstorm;app._gameData.setInt('lanLobbyPort',port);app._gameData.set('lanServerAddress','127.0.0.1');if(!restart)app._gameData.set('lastMultiplayerFort','Lobby'+name);},{name,port,restart});await click(page,'Multiplayer');
    if(restart){
        // 기존 프로필의 실제 이름 입력 또는 저장 상태 질문이 나타날 때까지 기다린다.
        await page.waitForFunction(()=>window.netstorm._campaignInputDialogOpen()||window.netstorm._mainMenu.dialog?.buttons?.some(button=>button.command.name==='StateReconnect'),null,{timeout:30000});
        if(await page.evaluate(()=>Boolean(window.netstorm._campaignInputDialogOpen())))await acceptName(page,name);
        await page.waitForFunction(()=>window.netstorm._mainMenu.dialog?.buttons?.some(button=>button.command.name==='StateReconnect'),null,{timeout:30000});
        const question=await page.evaluate(()=>({text:window.netstorm._mainMenu.dialog.content.styleText,buttons:window.netstorm._mainMenu.dialog.buttons.map(button=>({label:button.label,command:button.command}))}));report.stages.push({app:state.name,name:'resume-question',...question});await page.screenshot({path:path.join(directory,'resume-question.png')});
        return state;
    }
    await acceptName(page,name);
    await page.waitForFunction(()=>{const app=window.netstorm;return app._campaignWorld?.session().loaded&&app._clientLocal.state().phase[0]===6;});
    if(testFortPriest){
        const priests=await page.evaluate(()=>{const pool=window.netstorm._campaignWorld.session().core().pool,bytes=pool.bytes(),result=[];for(let sid=5;sid<pool.capacity;sid++){const raw=bytes.subarray(sid*50,sid*50+50);if((raw[11]&1)||raw[10]!==158)continue;const view=new DataView(raw.buffer,raw.byteOffset,raw.byteLength);result.push({sid,owner:raw[34],x:view.getFloat32(14,true),y:view.getFloat32(18,true)});}return result;}); // 실제 Pool의 할당된 사제만 읽는다.
        assert.equal(priests.length,1,'새 일반 Fort의 실제 사제 수');assert.equal(priests[0].owner,1);report.stages.push({app:name,name:'fort-priest',priests});
    }
    state.authority=await page.evaluate(()=>({process:typeof window.process,require:typeof window.require,lan:Object.keys(window.netstormHost.lan)}));assert.deepEqual(state.authority,{process:'undefined',require:'undefined',lan:['open']});await observe(state,'multiplayer-options');return state;
}
// 실제 옵션 Connect부터 동일 LAN 선택을 연다. 원문 Cancel 뒤 Fort를 보존한 재진입은 Connect0 parser를 사용한다.
async function connect(app,reopen=false){if(reopen){await app.page.evaluate(()=>window.netstorm._runScriptCommand({name:'Connect',argument:'0'}));await app.page.waitForFunction(()=>window.netstorm._clientLocal.state().next[0]===0);}await option(app.page,'connect');await app.page.waitForFunction(()=>window.netstorm._mainMenu.dialog?.buttons.some((button)=>button.command.argument==='2'));}
// 정상 종료30초를 지키며 지연 시 CDP 분리 전/후 OS 창/종료를 구분해서 기록한다.
async function quit(app){
    const at=performance.now();await app.page.evaluate(()=>window.netstorm.quit()).catch((error)=>{if(!/closed|destroyed/u.test(error.message))throw error;});let timer;
    try{app.exitResult=await Promise.race([app.exit,new Promise((resolve,reject)=>{timer=setTimeout(()=>reject(new Error('대기실 앱 정상 종료30초 초과')),30000);})]);assert.equal(app.exitResult.code,0);app.quitMs=performance.now()-at;}
    catch(error){if(process.platform==='win32')app.windowAtTimeout=await readNativeTestWindow(app.child);const detached=performance.now();await app.browser.close().catch(()=>{});app.browser=null;let diagnostic;app.exitAfterDisconnect=await Promise.race([app.exit,new Promise((resolve)=>{diagnostic=setTimeout(()=>resolve(null),5000);})]).finally(()=>clearTimeout(diagnostic));app.disconnectWaitMs=performance.now()-detached;throw error;}
    finally{clearTimeout(timer);}
}

// 공용 검사 MOD 패키지 원문이다. fault는 owner1만 공개 tick 30번째에 오류를 던지는 사본이다(CPP fault_package와 같은 꼬리, 대상 owner만 이 흐름의 재기동 앱인 호스트로 바꿈).
function modPackageText(kind){
    const pkg=JSON.parse(fs.readFileSync(path.join(root,'..','shared','modding','lan-v1','examples','tcp-probe.nsmod.json'),'utf8')),source=pkg.modules['main.js'];
    if(kind==='fault'){if(!source.endsWith('}\n'))throw new Error('고정 probe의 등록 함수 꼬리 불일치');pkg.modules['main.js']=source.slice(0,-2)+"    let faultTicks = 0; // 최초 입장/선택을 확인할 시간을 확보하는 로컬 tick 계수다.\n    // 같은 패키지를 실행해도 owner1만 공개 사건에서 오류 중지한다.\n    ns.on('tick', () => {\n        if (ns.getState().localOwner === 1 && ++faultTicks >= 30) throw new Error('frozen-recovery-owner1-fault');\n    });\n}\n";}
    return JSON.stringify(pkg);
}
// 현재 앱의 MOD 전투 진단(고정 구성·seed·전투 ID·오류 목록)과 실행 중인 고정 사본 수, 관리 설정의 설치 목록을 읽는다.
async function modState(page){return page.evaluate(()=>{const game=window.netstorm,net=game.platform.extensions.invoke('network.client',()=>null,game),context=net?.lanBattleContext?.(),battle=context?.modBattle??null,store=game._mods?.store,items=store?.list?.()??[];return{battle:battle?battle.diagnostics():null,active:battle?battle.sessionPackages().length:null,installed:items.map(item=>({id:item.manifest?.id??item.id,enabled:item.enabled,lastError:item.lastError??null}))};});}

try{
    const selected=new Set(); // 대기실과 각 게임 listener가 서로 다른 실제 OS 포트를 사용한다.
    // 서로 다른 빈 포트 세 개를 모은다.
    while(selected.size<3)selected.add(await choosePort());
    const [port,hostGamePort,peerGamePort]=process.env.NETSTORM_LAN_TEST_DEFAULT_PORTS==='1'?[6800,6799,6799]:[...selected]; // 사용자 확인 절차처럼 같은 PC 두 실행본이 기본 포트를 그대로 쓰는지도 확인한다. (2026-12-22)report.port=port;report.gamePorts=[hostGamePort,peerGamePort];
    if(process.env.NETSTORM_LAN_TEST_PEER_PORT_TOOL==='1'){execFileSync(process.execPath,[path.join(root,'tools/set-lan-game-port.mjs'),path.join(output,'Peer','사용자 자료'),'6798'],{stdio:'inherit'});} // 확인 절차의 포트 변경 도구가 실제로 동작하는지 본다. (2026-12-22)
    // 같은 대기실 포트로 Host와 Peer 두 앱을 띄운다.
    const host=await launch('Host',port),peer=await launch('Peer',port);
    if(process.env.NETSTORM_LAN_TEST_DEFAULT_PORTS!=='1')for(const [app,gamePort] of [[host,hostGamePort],[peer,peerGamePort]])await app.page.evaluate((value)=>{const current=window.netstorm;current._gameData.setInt('gameServerPort',value);current._interpretClientStateOptions();if(current._clientGameplay.gameServerPort().value!==value)throw new Error('실제 설정 해석의 LAN 게임 포트 불일치');},gamePort); // 사용자 설정을 같은 정식 옵션 해석으로 반영하며 전역에 포트를 직접 쓰지 않는다.
    if(testMod){for(const app of [host,peer]){const text=modPackageText(testMod==='mismatch'?(app===peer?'fault':'removed'):testMod==='recovery-mismatch'?'removed':testMod);await app.page.evaluate(async(value)=>{const store=window.netstorm._mods.store;await store.install(value);await store.setEnabled('lan.tcp-probe',true);},text);}report.modInstalled=await Promise.all([host,peer].map(app=>modState(app.page)));} // 두 앱의 실제 관리 저장소에 원문을 설치·활성화한다(mismatch는 참가자만 다른 원문).
    await connect(host);await click(host.page,'Host Local Battle');await until(async()=>Boolean((await lobbyState(host.page)).participants.length));await observe(host,'host-lobby');
    await connect(peer);await click(peer.page,'Join Local Battle');
    if(testMod==='mismatch'){
        // 서로 다른 구성의 대기실 입장: 60초 동안 두 앱의 State·World·대화상자·입장 장부 거절을 기록하고 끝낸다(판정은 결과 기록으로 한다).
        const rows=[];const started=Date.now();
        // 구성이 다른 입장에서 60초 동안 두 앱의 State·World·대화 창·거절 기록을 모은다.
        while(Date.now()-started<60000){const row=await Promise.all([host,peer].map(app=>app.page.evaluate(()=>{const game=window.netstorm,state=game._clientLocal.state(),net=game.platform.extensions.invoke('network.client',()=>null,game),ledger=net?.client?.()?.connectionGlobals?.()?.executionLedger?.()?.read?.(),dialog=game._mainMenu.dialog;return{phase:state.phase[0],next:state.next[0],world:Boolean(game._campaignWorld),connecting:Boolean(game._campaignWorld?.connecting),dialog:dialog?{buttons:(dialog.buttons??[]).map(button=>button.label)}:null,rejected:(ledger?.nodes??[]).filter(node=>node.rejected).map(node=>({code:node.rejectionCode,closed:node.closed}))};})));const key=JSON.stringify(row);if(rows.at(-1)?.key!==key)rows.push({key,at:Date.now()-started,row});await new Promise(resolve=>setTimeout(resolve,500));}
        report.mismatch=rows.map(({at,row})=>({at,row}));report.modMismatch=await Promise.all([host,peer].map(app=>modState(app.page)));
        // MOD 불일치 화면을 두 앱 모두 남긴다.
        for(const app of [host,peer])await app.page.screenshot({path:path.join(app.directory,'mismatch.png')});
        await quit(peer);await quit(host);report.mismatchOnly=true;
        fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2));console.log(JSON.stringify({output,mismatch:report.mismatch.slice(-3)}));process.exit(0);
    }
    await until(async()=>(await lobbyState(host.page)).participants.length===2&&(await lobbyState(peer.page)).participants.length===2);await observe(host,'two-player-host');await observe(peer,'two-player-peer');
    await click(host.page,'Start Battle');
    const typing=testTyping?Promise.all([host,peer].map(async(app)=>{for(let round=0;round<12;round++)await app.page.keyboard.type('abcdefghijklmnopqrstuvwxyz',{delay:12});})):null; // 시작 순간 두 창이 계속 글자를 입력한다(채팅 입력줄은 시작 전 없으므로 시작 구간의 키 입력으로 재현).
    const deadline=performance.now()+90000;let states=[]; // 실제 제품 프레임/소켓이 진행하는 동안 양쪽 현재 상태를 읽는다.
    // 두 앱이 모두 전투 준비 상태(State 14)가 될 때까지 최대 90초 상태를 읽는다.
    while(performance.now()<deadline){states=await Promise.all([battleState(host.page),battleState(peer.page)]);if(states.every(state=>state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting&&state.owner>0))break;await new Promise(resolve=>setTimeout(resolve,50));}
    assert.ok(states.every(state=>state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting&&state.owner>0),'두 World 준비 실패: '+JSON.stringify(states));
    assert.ok(states.every(state=>['MinimapNode','ProductionPanelNode','HudChatNode'].every(name=>state.gumps.includes(name))),'두 실제 전투 HUD 누락');
    if(testTyping){await typing;report.typingAfter=await Promise.all([host,peer].map(app=>app.page.evaluate(()=>({alive:Boolean(window.netstorm._campaignWorld),phase:window.netstorm._clientLocal.state().phase[0],visible:Boolean(window.netstorm._campaignProduction?.ui?.chat()?.inputVisible())}))));assert.ok(report.typingAfter.every(row=>row.alive&&row.phase===14),'입력 중 시작에서 게임을 나감: '+JSON.stringify(report.typingAfter));}
    assert.notEqual(states[0].owner,states[1].owner);await observeBattle(host,'battle-ready-host');await observeBattle(peer,'battle-ready-peer');
    if(testGameTime){report.gameTime=[];for(const app of [host,peer]){await app.page.bringToFront();await app.page.keyboard.press('t');await app.page.waitForFunction(()=>window.netstorm._clientGameplay.showGameTime().value!==0);const before=await gameTimeState(app);assert.ok(Number.isInteger(before.seconds)&&before.seconds>=0&&before.seconds<60,'실제 초기 CRT 경과 초');report.gameTime.push({app:app.name,before});}} // 각 실제 창의 T 입력만 사용한다.
    // 시각 동기화가 시작된 뒤에도 실제 프레임을 잠시 진행하고 두 World의 준비를 다시 확인한다.
    await new Promise(resolve=>setTimeout(resolve,5000));states=await Promise.all([battleState(host.page),battleState(peer.page)]);
    assert.ok(states.every(state=>state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting),'동기화 뒤 World 유지 실패: '+JSON.stringify(states));
    assert.ok(states.every(state=>state.technology>0&&state.productionGrids.length===2&&state.productionGrids.every(grid=>grid.object===state.technology&&grid.form>0&&grid.parent===state.technology)),'두 실제 생산 격자의 기술 부모/Form 누락: '+JSON.stringify(states)); // 늦게 받은 기술도 정상 Idle에서 두 실제 Form에 연결돼야 한다.
    report.productionParents=states.map(({owner,technology,productionGrids})=>({owner,technology,productionGrids})); // 동기화 뒤 읽은 같은 실제 연결을 결과에도 보존한다.
    if(testPlayers){await observePlayers(host);await observePlayers(peer);} // 데이터 주입 없이 각 창의 실제 사용자 메뉴를 선택한다.
    if(testGameTime){for(const app of [host,peer]){const row=report.gameTime.find(value=>value.app===app.name);row.after=await gameTimeState(app);const elapsed=row.after.seconds-row.before.seconds;assert.ok(elapsed>=3&&elapsed<=30,'5초 유지 중 실제 CRT 경과');assert.notEqual(row.after.shown,0);report.stages.push({name:'game-time',...row});}} // 자연 대기 뒤 같은 표시/장기 시계가 계속 전진함을 확인한다.
    if(testResolution){await changeBattleResolution(peer,800,600);await changeBattleResolution(host,1280,720);await new Promise(resolve=>setTimeout(resolve,5000));states=await Promise.all([battleState(host.page),battleState(peer.page)]);assert.ok(states.every(state=>state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting),'해상도 변경 뒤 LAN 연결 유지');await movePriest(peer,host,states[1].owner);} // 변경 후 실제 이동을 상대에게 배송한다.
    if(testAgentView){ // 같은 전투를 두 창에서 동시에 조회한다. 상대 객체는 보이되 스톰파워·생산 목록은 각자의 것만 있어야 한다.
        // 두 창에서 AI 조회 API의 객체 목록·대화 창·소유자별 스톰파워를 동시에 읽는다.
        const read=page=>page.evaluate(()=>({view:window.netstormAgent.netstorm_view({limit:1000}),dialog:window.netstormAgent.netstorm_dialog(),sp:[1,2,3,4,5,6,7,8].map(owner=>window.netstorm._campaignWorld.session().sp(owner))})),views=await Promise.all([read(host.page),read(peer.page)]);
        report.agentViews=views.map(({view,dialog,sp})=>({localOwner:view.localOwner,stormPower:view.stormPower,phase:view.phase,mission:view.mission,keys:Object.keys(view).sort(),dialogOpen:dialog.open,sections:dialog.section,sp,relations:Object.fromEntries(['self','ally','enemy','neutral'].map(name=>[name,view.objects.filter(item=>item.relation===name).length])),fields:[...new Set(view.objects.filter(item=>item.relation==='enemy').flatMap(item=>Object.keys(item)))].sort()}));
        assert.notEqual(views[0].view.localOwner,views[1].view.localOwner);
        // 각 창의 조회 결과가 자기 스톰파워만 담고 상대 사제는 보이는지 확인한다.
        for(const {view,sp} of views){assert.equal(view.stormPower,sp[view.localOwner-1]);assert.equal(JSON.stringify(view).match(/stormPower/gu).length,1,'스톰파워는 내 것 하나뿐');assert.ok(view.objects.some(item=>item.relation==='enemy'&&item.type==='priest'));assert.ok(view.objects.filter(item=>item.relation==='self').every(item=>item.owner===view.localOwner));}
    }
    if(testSpell)await castPreparedSpell(host,peer,states[0].owner);
    if(testCarrier){await exerciseCarrier(host,host,peer,states[0].owner);await exerciseCarrier(host,peer,host,states[1].owner);} // 호스트 소유와 원격 Client 소유를 각각 검사한다.
    if(testAcid)await exerciseAcid(host,peer,states[0].owner);
    if(testPray){await buildAltar(host,peer,states[0].owner,'temple');await prayForSpell(host,peer,states[0].owner);}
    if(testLeaveContinue)await retreatContinue(peer); else if(testLeave)await leaveBattle(peer,host);
    if(testLocalName){
        // LAN 이름 검사를 위해 프로세스 번호가 든 이름의 응답기를 띄운다.
        const responder=await startResponder('netstorm-test-'+process.pid);
        try{
            // Player 메뉴가 사용하는 실제 IPC에서 localhost·자기 이름·모의 링크 이름·없는 이름을 조회한다.
            for(const app of [host,peer]){const value=await app.page.evaluate(({hostname,remote})=>{const app=window.netstorm,parse=(name)=>Array.from(app.platform.extensions.invoke('network.parsePlayerAddress',()=>{throw new Error('로컬 이름 확장 없음');},app,'tcp,'+name+':6800',0).subarray(0,8));return{localhost:parse('localhost'),hostname:parse(hostname),remote:parse(remote),missing:parse('unknown-local-name-invalid')};},{hostname:os.hostname(),remote:responder.name});assert.deepEqual(value.localhost,[2,0,26,144,127,0,0,1]);assert.deepEqual(value.remote,[2,0,26,144,...responder.ip]);assert.deepEqual(value.missing,[2,0,26,144,0,0,0,0]);assert.ok(value.hostname.slice(4).some(Boolean),'현재 PC의 로컬 IPv4');report.stages.push({name:'local-name',app:app.name,...value});}
        }finally{await responder.close();}
    }
    if(testMovement){await movePriest(host,peer,states[0].owner);await movePriest(peer,host,states[1].owner);} // 상태 주입 없이 양쪽 실제 사용자 입력을 각각 전송한다.
    if(testConstruction||testProduction){await buildAltar(host,peer,states[0].owner);if(traceProduction)await observeProductionRefresh(host,states[0].owner,'temple');if(constructionChoice==='both')await buildAltar(peer,host,states[1].owner);} // 실제 사제 메뉴·배치 입력만 사용한다.
    // 호스트 쪽에서 워크샾을 짓고 생산하며, 요청되면 배치까지 검사한다.
    if(testProduction){const workshop=await buildAltar(host,peer,states[0].owner,'workshop');if(traceProduction)await observeProductionRefresh(host,states[0].owner,'workshop');const type=await produceFromWorkshop(host,workshop,states[0].owner);if(traceProduction)await observeProductionRefresh(host,states[0].owner,'produced');if(testProductionPlacement)await placeProduction(host,peer,states[0].owner,type);}
    // 참가자 쪽에서도 워크샾 건설·생산·배치를 검사한다.
    if(testProductionPeer){if(constructionChoice!=='both')await buildAltar(peer,host,states[1].owner);const workshop=await buildAltar(peer,host,states[1].owner,'workshop'),type=await produceFromWorkshop(peer,workshop,states[1].owner);await placeProduction(peer,host,states[1].owner,type);}
    if(testMod==='recovery-mismatch')report.modInitialA=await Promise.all([modState(host.page),modState(peer.page)]);
    if(testMod==='recovery-mismatch'){
        // A: 참가자를 강제 종료해 복구 저장을 남기고 호스트는 정상 종료한다. 참가자 폴더를 Foreign으로 복사해 둔다.
        const file=path.join(peer.user,'Saves','!state.dat');await until(()=>fs.existsSync(file)&&fs.statSync(file).size===976&&fs.existsSync(file+'.lan'),60000,100);await new Promise(resolve=>setTimeout(resolve,10000)); // 정기 복구 저장이 한 번 더 지나도록 기다린다.
        assert.equal(peer.child.kill(),true);await peer.exit;await quit(host);
        fs.cpSync(path.join(output,'Peer'),path.join(output,'Foreign'),{recursive:true,filter:source=>!/ChromiumProfile/u.test(source)});
        // B: 같은 대기실·게임 포트에서 다른 구성(fault 사본)으로 새 두 앱의 전투를 연다.
        const hostB=await launch('HostB',port),peerB=await launch('PeerB',port);
        // 새 두 앱에 각자의 게임 포트를 설정하고 옵션을 다시 해석한다.
        for(const [app,gamePort] of [[hostB,hostGamePort],[peerB,peerGamePort]])await app.page.evaluate((value)=>{const current=window.netstorm;current._gameData.setInt('gameServerPort',value);current._interpretClientStateOptions();},gamePort);
        // fault 구성의 MOD 사본을 두 새 앱에 설치하고 활성화한다.
        const textB=modPackageText('fault');for(const app of [hostB,peerB])await app.page.evaluate(async(value)=>{const store=window.netstorm._mods.store;await store.install(value);await store.setEnabled('lan.tcp-probe',true);},textB);
        await connect(hostB);await click(hostB.page,'Host Local Battle');await until(async()=>Boolean((await lobbyState(hostB.page)).participants.length));
        await connect(peerB);await click(peerB.page,'Join Local Battle');await until(async()=>(await lobbyState(hostB.page)).participants.length===2);await click(hostB.page,'Start Battle');
        await until(async()=>{const rows=await Promise.all([battleState(hostB.page),battleState(peerB.page)]);return rows.every(state=>state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting);},90000,100);
        report.modB=await Promise.all([modState(hostB.page),modState(peerB.page)]);report.modA=report.modInitialA;
        // Foreign: A 참가자의 복구 저장으로 시작해 Yes를 누르고 60초 동안 두 쪽 상태·안내·입장 장부를 기록한다.
        const foreign=await launch('Foreign',port,true);await click(foreign.page,'Yes');
        // 복구 시도에서 관찰할 State·World·네트워크 입장 장부·안내 문구를 읽는 함수다.
        const read=page=>page.evaluate(()=>{const game=window.netstorm,state=game._clientLocal.state(),net=game.platform.extensions.invoke('network.client',()=>null,game),ledger=net?.client?.()?.connectionGlobals?.()?.executionLedger?.()?.read?.(),dialog=game._mainMenu.dialog,tell=game._clientGump?.lifetimeState?.()?.currentDialog?game._clientGump.collection?.()?.text?.(game._clientGump.lifetimeState().currentDialog)??null:null;return{phase:state.phase[0],next:state.next[0],world:Boolean(game._campaignWorld),connecting:Boolean(game._campaignWorld?.connecting),dialog:dialog?{buttons:(dialog.buttons??[]).map(button=>button.label),text:String(dialog.content?.styleText??'').slice(0,300)}:null,tell,rejected:(ledger?.nodes??[]).filter(node=>node.rejected).map(node=>({code:node.rejectionCode,channel:node.channel,closed:node.closed}))};});
        // 복구 앱과 새 방장의 상태를 60초 동안 읽고 달라질 때만 기록한다.
        const rows=[],started=Date.now();while(Date.now()-started<60000){const row={foreign:await read(foreign.page),hostB:await read(hostB.page)},key=JSON.stringify(row);if(rows.at(-1)?.key!==key)rows.push({key,at:Date.now()-started,row});await new Promise(resolve=>setTimeout(resolve,500));}
        // 불일치 복구 기록을 보고서에 옮기고 두 앱 화면을 남긴다.
        report.recoveryMismatch=rows.map(({at,row})=>({at,row}));for(const app of [foreign,hostB])await app.page.screenshot({path:path.join(app.directory,'recovery-mismatch.png')});
        // 거절 뒤에도 새 방장의 전투가 유지되는지 상태를 읽는다.
        const hostBAfter=await battleState(hostB.page);report.hostBAfter={phase:hostBAfter.phase,ready:hostBAfter.ready,loaded:hostBAfter.loaded};
        await quit(foreign);await quit(peerB);await quit(hostB);
        fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2));console.log(JSON.stringify({output,last:report.recoveryMismatch.slice(-2),hostBAfter:report.hostBAfter}));process.exit(0);
    }
    for(const app of testLeaveContinue?[]:[host,peer]){const file=path.join(app.user,'Saves','!state.dat');await until(()=>fs.existsSync(file)&&fs.statSync(file).size===976);app.savedBytes=fs.statSync(file).size;} // 각 사용자 저장 파일의 실제 크기를 확인한다(퇴각 Continue 검사는 참가자가 이미 전투를 떠나 건너뛴다).
    if(testMod){
        // 두 앱이 같은 고정 구성·seed·전투 ID로 MOD를 실행하는지 먼저 본다.
        await until(async()=>{const rows=await Promise.all([modState(host.page),modState(peer.page)]);return rows.every(row=>row.battle?.ready&&row.battle.seedKnown);},60000,250);
        // 두 앱의 MOD 전투 정보를 읽어 호스트가 owner1인지 확인한다.
        const initial=await Promise.all([modState(host.page),modState(peer.page)]);report.modInitial=initial;assert.equal(states[0].owner,1,'MOD 사례의 호스트 owner1');
        // 두 앱의 MOD 구성 해시·seed·전투 ID가 같은지 확인한다.
        for(const key of ['configSha256','seed','battleId'])assert.equal(initial[0].battle[key],initial[1].battle[key],'두 앱의 MOD 고정 '+key);
        if(testMod==='fault'){
            // 호스트(owner1)만 오류로 멈추고 참가자는 계속 돈다. 오류는 다음 설정을 끄며, 사용자가 다시 켜도 현재 오류 VM은 되살아나지 않는다.
            await until(async()=>{const row=await modState(host.page);return JSON.stringify(row.battle.faultedIds)==='["lan.tcp-probe"]'&&row.active===0;},90000,250);
            // 호스트 MOD만 오류로 꺼지고 참가자는 계속 실행되며 다음 설정이 꺼졌는지 확인한다.
            const faulted=await Promise.all([modState(host.page),modState(peer.page)]);report.modFaulted=faulted;assert.deepEqual(faulted[1].battle.faultedIds,[]);assert.equal(faulted[1].active,1);assert.equal(faulted[0].installed[0]?.enabled,false,'오류가 다음 설정을 끔');
            await host.page.evaluate(()=>window.netstorm._mods.store.setEnabled('lan.tcp-probe',true));await new Promise(resolve=>setTimeout(resolve,2000));
            // 다시 활성화해도 오류가 난 현재 VM은 되살아나지 않는지 확인한다.
            const enabled=await modState(host.page);report.modReEnabled=enabled;assert.equal(enabled.installed[0]?.enabled,true);assert.equal(enabled.active,0,'다음 재활성이 현재 오류 VM을 되살리지 않음');
        }else{
            // 호스트가 다음 설정을 끄고 삭제해도 현재 전투의 고정 사본은 계속 돈다.
            await host.page.evaluate(async()=>{const store=window.netstorm._mods.store;await store.setEnabled('lan.tcp-probe',false);await store.remove('lan.tcp-probe');});await new Promise(resolve=>setTimeout(resolve,2000));
            // 설치를 삭제해도 현재 전투의 고정 사본은 계속 실행되는지 확인한다.
            const removed=await modState(host.page);report.modRemoved=removed;assert.deepEqual(removed.installed,[]);assert.equal(removed.active,1,'삭제가 현재 고정 사본을 끄지 않음');
        }
        report.modExpected=initial[0].battle;
    }
    if(testTakeover){
        // 시험이 띄운 호스트만 의도적으로 종료하여 운영체제의 실제 연결 단절을 만든다.
        await peer.page.evaluate(()=>{window.__lanTakeoverWorld=window.netstorm._campaignWorld;});
        // 호스트를 중단하기 전 참가자와 원래 호스트의 상태를 기록한다.
        const before=await takeoverState(peer.page),originalHost=await takeoverState(host.page);report.stages.push({name:'takeover-before',...before});report.stages.push({name:'resume-original-host',...originalHost});
        assert.equal(host.child.kill(),true,'시험 소유 호스트의 장애 유발');host.exitResult=await host.exit;host.intentionalTermination=true;
        const history=[];let after=null; // 실제 프레임과 소켓이 진행하는 동안 상태 변화만 보존한다.
        try{await until(async()=>{const value=await takeoverState(peer.page);if(JSON.stringify(history.at(-1))!==JSON.stringify(value))history.push(value);after=value;return value.sameWorld&&value.phase===14&&value.next===0&&value.role==='LanHost'&&value.listener&&value.own9&&value.ready;},120000,100);}
        catch(error){report.stages.push({name:'takeover-failure',history});throw error;}
        assert.ok(before.priest,'인수 전 실제 사제');assert.equal(after.owner,before.owner);assert.equal(after.sp,before.sp);assert.deepEqual(after.priest,before.priest);assert.equal(after.savedGame,true);
        report.stages.push({name:'takeover-restored',history});await peer.page.screenshot({path:path.join(peer.directory,'takeover-restored.png')});
        if(testResume){
            // 같은 사용자 장부를 재사용하기 전에 강제 종료한 시험 소유 PID가 OS에서 사라질 때까지 기다린다.
            await until(()=>{try{process.kill(host.pid,0);return false;}catch(error){if(error.code==='ESRCH')return true;throw error;}},10000,50);
            report.stages.push({app:host.name,name:'terminated-pid-released'});
            // 같은 사용자 자료로 호스트를 다시 띄우고 복구 질문에 Yes를 누른다.
            const resumed=await launch('Host',port,true);await click(resumed.page,'Yes');
            const reconnectHistory=[];let remote=null; // 실제 Yes 입력 뒤 State/전송 결과만 관찰한다.
            try{await until(async()=>{const value=await battleState(resumed.page);if(JSON.stringify(reconnectHistory.at(-1))!==JSON.stringify(value))reconnectHistory.push(value);remote=value;return value.phase===14&&value.next===0&&value.loaded&&value.ready&&!value.connecting;},120000,100);}
            catch(error){report.stages.push({app:resumed.name,name:'resume-failure',history:reconnectHistory});throw error;}
            assert.equal(remote.owner,states[0].owner);await new Promise(resolve=>setTimeout(resolve,5000)); // 복구 완료 직후 실제 프레임도 진행한다.
            // 인수한 참가자가 LanHost, 복구 앱이 LanClient로 준비됐는지 확인한다.
            const survivor=await takeoverState(peer.page),restored=await takeoverState(resumed.page);assert.equal(survivor.role,'LanHost');assert.equal(survivor.ready,true);assert.equal(restored.role,'LanClient');assert.equal(restored.ready,true);
            assert.equal(restored.owner,originalHost.owner);assert.equal(restored.sp,originalHost.sp);assert.deepEqual(restored.priest,originalHost.priest);
            // 양쪽 서버 객체 목록이 같은지 비교한다.
            const [serverRows,clientRows]=await Promise.all([sharedServerObjects(peer.page),sharedServerObjects(resumed.page)]);report.stages.push({name:'resume-server-objects',serverRows,clientRows});assert.ok(serverRows.length>0);assert.deepEqual(clientRows,serverRows);
            report.stages.push({app:resumed.name,name:'resume-ready',history:reconnectHistory,survivor,restored});await resumed.page.screenshot({path:path.join(resumed.directory,'resume-ready.png')});
            if(testMod){
                // 복구한 호스트는 최초 고정 구성·seed·전투 ID와 오류 목록을 그대로 갖고, 다음 설치 상태(재활성·삭제)를 덮어쓰지 않는다.
                await until(async()=>Boolean((await modState(resumed.page)).battle?.ready),60000,250);
                // 복구한 앱과 남은 참가자의 MOD 상태를 읽어 보고서에 남긴다.
                const after=await modState(resumed.page),survivorMod=await modState(peer.page);report.modResumed={resumed:after,survivor:survivorMod};
                // 복구 앱의 MOD 구성 해시·seed·전투 ID가 처음 기대값과 같은지 확인한다.
                for(const key of ['configSha256','seed','battleId'])assert.equal(after.battle[key],report.modExpected[key],'복구 MOD 고정 '+key);
                if(testMod==='fault'){assert.deepEqual(after.battle.faultedIds,['lan.tcp-probe'],'복구 뒤 오류 목록 유지');assert.equal(after.active,0,'복구가 오류 VM을 새로 만들지 않음');assert.equal(after.installed[0]?.enabled,true,'복구가 다음 활성 설정을 덮어쓰지 않음');}
                else{assert.deepEqual(after.battle.faultedIds,[]);assert.equal(after.active,1,'복구한 고정 사본 실행');assert.deepEqual(after.installed,[],'복구가 삭제한 설치를 되살리지 않음');}
                assert.deepEqual(survivorMod.battle.faultedIds,[]);assert.equal(survivorMod.active,1,'인수한 참가자의 MOD 계속 실행');
                if(testMod==='removed'){
                    // 복구한 앱이 실제 게임 메뉴(Quit Game → Quit)로 전투를 끝내면 앱이 정상 종료(0)하고, 남은 참가자의 MOD는 계속 돌며 이탈 안내를 받는다. (EL-9-15)
                    await leaveBattle(resumed,peer);const exited=await Promise.race([resumed.exit,new Promise(resolve=>setTimeout(()=>resolve({timeout:true}),30000))]);resumed.exitedByTest=true;
                    report.modLeft={resumedExit:exited,survivor:await modState(peer.page)};
                    assert.equal(exited.code??exited,0,'복구 앱의 정상 종료');assert.equal(report.modLeft.survivor.active,1,'남은 참가자의 MOD 계속 실행');assert.equal(report.modLeft.survivor.battle.disposed,false);
                }
            }
            if(!resumed.exitedByTest)await quit(resumed);
        }
        await peer.page.evaluate(()=>{delete window.__lanTakeoverWorld;});await quit(peer);
    }else{await quit(peer);await quit(host);}
    // 두 실행본이 반납한 대기실·게임 TCP 포트에 실제 장치를 다시 바인드한다.
    for(const released of new Set([port,hostGamePort,peerGamePort])){const socket=new RootSocketDevice();assert.equal(await socket.listen(released),true,'종료 뒤 TCP 포트 반납');socket.close();await socket.waitClosed();}
    report.reboundPorts=[port,hostGamePort,peerGamePort];
    for(const app of report.apps){assert.deepEqual(app.errors,[]);assert.deepEqual(app.consoleErrors,[]);assert.deepEqual(app.external,[]);} // 실제 오류와 외부 접속을 숨기지 않는다.
    report.ok=true;
}catch(error){report.error=error.stack??String(error);process.exitCode=1;for(const app of report.apps)if(app.page&&!app.page.isClosed())await app.page.screenshot({path:path.join(app.directory,'failure.png')}).catch(()=>{});} // 실패 시 같은 실제 창을 증거로 남긴다.
finally{
    for(const app of report.apps){if(app.child?.exitCode===null)app.child.kill();if(app.exit)await app.exit;await app.browser?.close().catch(()=>{});delete app.child;delete app.browser;delete app.page;delete app.exit;} // 직접 띄운 자기 프로세스만 최종 반납한다.
    fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify({output,ok:report.ok,error:report.error,stages:report.stages.map(({app,name,participants,phase,ready})=>({app,name,participants:participants?.length,phase,ready}))}));
}
