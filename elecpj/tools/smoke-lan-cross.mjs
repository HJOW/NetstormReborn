// 서로 다른 구현의 11.01 LAN 교차 시험: elecpj 한 창과 dotnetpj 한 프로세스(또는 cpppj 한 창)를 같은 PC에서 붙인다(EL-9-87, E2952~E2959·E2957).
// 사용: CROSS_ROLE=elec-host|dn-host|elec-host-cpp|cpp-host [CROSS_BUILD=1|CROSS_TAKEOVER=1|CROSS_CHAT=1|CROSS_MONEY=1|CROSS_PRODUCE=1|CROSS_DN_BUILD=1 [CROSS_DN_WORKSHOP=1]|CROSS_DN_CARRIER=1] (dn-host도 CROSS_DN_CARRIER=1) node elecpj/tools/smoke-lan-cross.mjs <새 결과 폴더>
//   DN은 --ui-follow 실제 입력 큐(800×600 좌표), cpppj는 tools/cpp_lan_opponent.py의 MCP 드라이버(elecpj/tools/cpp-lan-side.py)를 쓴다. 실제 창을 띄우므로 AGENTS 실행 확인 규칙을 따른다.
//   아래 elecpj 보조 함수(launch·click·battleState·buildAltar 등)는 smoke-lan-battle-start.mjs(2026-12-23 기준)에서 그대로 가져왔다. 그쪽을 고치면 같이 맞춘다.
// (2026-12-23 E2962: extracted 임시 스크립트를 정식 도구로 옮김)
// 실제 개발/배포 두 창에서 LAN 대기실 Start·두 World 준비·Native 저장·종료를 검사한다.
// 사용: node elecpj/tools/smoke-lan-battle-start.mjs 새결과폴더. 배포본은 NETSTORM_LAN_EXECUTABLE과 선택적 NETSTORM_LAN_PEER_EXECUTABLE에 지정한다.
/* global window, document */
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {readNativeTestWindow} from './native-test-window.mjs';

// 제품 실행 파일과 같은 main 저장/실제 소켓만 빌리며 renderer Node 권한은 켜지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{chromium}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{OptionsFileStore}=require('../main/options-file-store.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
const output=path.resolve(process.argv[2]||path.join(root,'out','lan-battle-start-'+Date.now())),packaged=process.env.NETSTORM_LAN_EXECUTABLE,executable=packaged?path.resolve(packaged):require('electron'),report={output,packaged:Boolean(packaged),apps:[],stages:[],ok:false}; // 소유한 프로세스/출력만 종료·기록한다.
const peerExecutable=process.env.NETSTORM_LAN_PEER_EXECUTABLE; // 두 압축 해제본을 비교할 때 피어의 실제 실행 파일을 별도로 선택한다.
const testMovement=process.env.NETSTORM_LAN_TEST_MOVEMENT==='1'; // 선택한 검사에서만 두 참가자의 실제 이동 입력을 수행한다.
const testRemoteView=process.env.NETSTORM_LAN_TEST_REMOTE_VIEW==='1'; // 미니맵으로 상대 사제를 화면에 올리는 선택적 실물 검사다.
const constructionChoice=process.env.NETSTORM_LAN_TEST_CONSTRUCTION; // 선택한 검사에서만 실제 사제 건설 메뉴와 배치를 사용한다.
const testConstruction=constructionChoice==='1'||constructionChoice==='temple'||constructionChoice==='altar'||constructionChoice==='both';
const testAudio=process.env.NETSTORM_LAN_TEST_AUDIO==='1'; // 명시한 검사만 소리/음악 옵션을 켜고 실제 열린 출력 장치도 확인한다.
const testProduction=process.env.NETSTORM_LAN_TEST_PRODUCTION==='1'; // 신전·작업장과 실제 생산 메뉴의 선택적 검사다.
const traceProduction=process.env.NETSTORM_LAN_TRACE_PRODUCTION==='1'; // 요청한 경우 실제 공장 입력의 생산 재계산을 별도로 관측한다.
const testProductionPlacement=process.env.NETSTORM_LAN_TEST_PRODUCTION_PLACEMENT==='1'; // 생산 패널의 실제 항목을 지형에 배치한다.
const testProductionPeer=process.env.NETSTORM_LAN_TEST_PRODUCTION_PEER==='1'; // 양쪽 참가자가 각각 건설·생산·배치를 수행한다.
const testSpell=process.env.NETSTORM_LAN_TEST_SPELL==='1'; // 시험용 주문 보유 상태 뒤 실제 사제 메뉴에서 시전한다.
const testHealPatient=process.env.NETSTORM_LAN_TEST_HEAL_PATIENT==='1'; // 피해 상태를 시험 입력으로 준비한 아군 유닛의 치유 효과를 본다.
// 켜면 Rain 생산물(제네레이터·애시드 바리케이드)의 회전 프레임 검사를 실행한다.
const testAcid=process.env.NETSTORM_LAN_TEST_ACID==='1'; // EL-10-03: Rain 신전·워크샾에서 제네레이터·애시드 바리케이드를 실제 생산해 양쪽 회전 프레임을 센다. (2026-12-22)
const element=testAcid?'rain':''; // 건설 하위 메뉴에서 고를 신전·워크샾의 자산 이름 앞부분이다. 빈 값이면 첫 항목이다. (2026-12-22)
// 검사 화면 언어 번호로, 2는 한국어이며 기본값은 1이다.
const testLanguage=Number(process.env.NETSTORM_LAN_TEST_LANGUAGE||1); // EL-9-70: 2 는 한국어 화면이다. (2026-12-22)
// 한국어 화면에서는 같은 단추를 번역 글자로 찾는다(xlat.korean 값).
const koreanLabels={'Multiplayer':'멀티플레이어','Yes':'예','Start Battle':'전투 시작','Host Local Battle':'로컬 전투 열기','Join Local Battle':'로컬 전투 참가'};
const testFortPriest=process.env.NETSTORM_LAN_TEST_FORT_PRIEST==='1'; // 새 일반 Fort의 실제 사제 수를 검사한다.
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
// 현재 실제 World의 해당 소유자·TYPE 객체와 SP를 값 사본으로 조회한다.
async function buildingState(page,owner,type){return page.evaluate(({owner,type})=>{const session=window.netstorm._campaignWorld.session(),core=session.core();return{sp:session.sp(owner),objects:session.world().objects().filter(({sid,object})=>object.owner===owner&&object.type===type&&sid>=core.pool.layout.serverFirst).map(({sid,object})=>{const slot=core.pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{sid,x:object.x,y:object.y,building:Boolean(slot[40]&1),hp:raw.getUint32(26,true),vtable:raw.getUint32(0,true),postPopBound:core.postPop.handlesDerived(sid)};})};},{owner,type});}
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
// 같은 서버 SID의 현재 생존 객체와 체력을 읽는다.
// 서버 사제에 시험용 치유 주문을 부착한 뒤 실제 우클릭 메뉴 입력과 양쪽 배송을 확인한다.
// 같은 SID 벌프의 운반물 Form·바닥 결정·SP를 값 사본으로 읽는다. (2026-12-22 EL-10-04·05)
// 실제 카메라 화면에서 지정 SID가 적중하는 점을 찾는다. (2026-12-22 EL-10-04·05)
// 벌프 우클릭 메뉴의 Drop Storm Crystal 행(명령 0x03000076)을 실제 마우스로 선택한다. (2026-12-22 EL-10-05)
// 시험용 벌프·결정을 서버에 만든 뒤, 소유자 창의 실제 입력으로 Drop→Pickup→Drop하고 매번 양쪽 내용물·바닥 결정·SP가 같은지 확인한다. (2026-12-22 EL-10-04·05)
// 현재 생산 패널의 실제 Form 종류·대기 비트를 읽으며 새 재고를 만들지 않는다.
async function productionStock(page,type){return page.evaluate((type)=>{const app=window.netstorm,root=app._clientGump,panel=root.node(app._campaignProduction.ui.node().teleport),pool=app._campaignWorld.session().core().pool,result=[];
    // 생산 패널의 자식마다 원본 Form의 종류와 대기 상태를 확인한다.
    for(let token=panel.child;token;token=root.node(token).next){const content=root.node(token).content;if(!content)continue;const raw=pool.slot(content),kind=raw[18]|(raw[19]<<8),flags=raw[20]|(raw[21]<<8);if(kind===type)result.push({token,content,flags});}return result;},type);}
// 실제 배치된 공장과 종속 원시 입력을 복사하고 같은 제품 생산 재계산을 한 번 호출한다.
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
// 상대의 실제 송금 두 번, Rain 신전·워크샾·제네레이터·바리케이드 두 개의 실제 생산·배치 뒤 양쪽 회전을 판정한다. (2026-12-22 EL-10-03)
// 사제 우클릭 메뉴에서 Pray(명령 0x030000de) 행을 실제 마우스로 눌러 주문을 얻고 두 창이 같은 내용물을 가질 때까지 기다린다. 하위 메뉴는 첫 활성 항목을 고른다. (2026-12-22 EL-9-31)
// 게임 메뉴 막대를 열어 모든 하위 메뉴의 글자를 모으고, 떠나기 항목을 실제 마우스로 눌러 확인 창과 상대의 안내 화면을 남긴다. (2026-12-22 EL-9-70)
// 실제 두 창의 현재 상태와 화면을 같은 결과 폴더에 기록한다.
// 같은 Client/World/프레임 결과와 실제 화면을 보존한다.
async function observe(app,name){const state=await lobbyState(app.page);if(state.participants.length||state.failed){assert.equal(state.native?.vtable,0x515e7c);assert.equal(state.native.width,440);assert.equal(state.native.height,0);assert.ok(state.native.commands.some(([code,value])=>code===0x020000c4&&value===6));}report.stages.push({app:app.name,name,...state});console.log(JSON.stringify({app:app.name,stage:name,participants:state.participants.length}));await app.page.screenshot({path:path.join(app.directory,name+'.png')});return state;}
// 현재 게임 메뉴의 행을 실제 포인터로 누르고 하위 메뉴가 열릴 때까지 기다린다.
async function clickGameMenuRow(page,token,row){
    const point=await page.evaluate(({token,row})=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),bounds=root.collection().bounds(token),rect=app.canvas.getBoundingClientRect(),horizontal=Boolean(node.menuFlags&0x40000),x=bounds.left+(horizontal?node.itemWidth*(row+.5):20),y=bounds.top+(horizontal?(bounds.bottom-bounds.top)/2:node.offsets[row]+node.heights[row]/2);return{child:node.items[row].childId?root.createState().entries[node.items[row].childId]:0,x:rect.left+x*rect.width/app._layout.logicalWidth,y:rect.top+y*rect.height/app._layout.logicalHeight};},{token,row});
    await page.mouse.move(point.x,point.y);await page.mouse.click(point.x,point.y,{delay:60});if(point.child)await page.waitForFunction(token=>{const node=window.netstorm._clientGump.node(token);return node&&(node.flags&1)&&!node.expanding;},point.child);return point.child;
}
// 실제 LAN 참가자 목록을 메뉴막대와 F9 입력에서 확인하고 표시 화면을 보존한다.
// 전투 중 실제 Options에서 해상도를 선택하며 World와 연결 객체의 동일성을 읽는다.
// 독립 사용자/프로필로 실제 창을 띄워 첫 메인 Multiplayer 버튼을 누른다.
async function launch(name,port,restart=false){
    const directory=path.join(output,name),user=path.join(directory,'사용자 자료');fs.mkdirSync(directory,{recursive:true});if(!restart)new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:testAudio?1:0,music:testAudio?1:0,language:testLanguage}}));
    const selectedExecutable=name==='Peer'&&peerExecutable?path.resolve(peerExecutable):executable,state={name:restart?name+'Restart':name,directory,user,executable:selectedExecutable,stderr:'',stdout:'',errors:[],consoleErrors:[],external:[]};report.apps.push(state);const env={...process.env,NETSTORM_USER_DATA:user,NETSTORM_ROOT_PRESENCE_DATA:path.join(output,'RootPresence')};delete env.NODE_OPTIONS;
    let resolveEndpoint,rejectEndpoint;const endpoint=new Promise((resolve,reject)=>{resolveEndpoint=resolve;rejectEndpoint=reject;}),child=spawn(selectedExecutable,['--remote-debugging-port=0','--user-data-dir='+path.join(directory,'ChromiumProfile'),...(testAudio?['--mute-audio']:[]),...(packaged?[]:[root])],{env,windowsHide:false,stdio:['ignore','pipe','pipe']});state.child=child;state.pid=child.pid;
    const timer=setTimeout(()=>rejectEndpoint(new Error('대기실 앱 Chromium 준비 기한 초과')),60000);state.exit=new Promise((resolve)=>child.once('exit',(code,signal)=>{clearTimeout(timer);rejectEndpoint(new Error('대기실 앱 조기 종료:'+code));resolve({code,signal});}));child.once('error',rejectEndpoint);child.stdout.on('data',(bytes)=>{state.stdout=(state.stdout+bytes).slice(-65536);});child.stderr.on('data',(bytes)=>{state.stderr=(state.stderr+bytes).slice(-65536);const match=state.stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u);if(match){clearTimeout(timer);resolveEndpoint(match[1]);}});
    state.browser=await chromium.connectOverCDP(await endpoint);const context=state.browser.contexts()[0],page=context.pages()[0]||await context.waitForEvent('page');state.page=page;page.setDefaultTimeout(90000);page.on('pageerror',(error)=>state.errors.push(error.stack??error.message));page.on('console',(message)=>{if(message.type()==='error')state.consoleErrors.push(message.text());});page.on('request',(request)=>{if(/^https?:/iu.test(request.url()))state.external.push(request.url());});
    state.modLines=[];page.on('console',message=>{if(/\[mod:|MOD/u.test(message.text()))state.modLines.push(message.text());});
    await enterMainMenu(page);if(elecMod&&!restart)await page.evaluate(async text=>{const store=window.netstorm._mods.store;await store.install(text);await store.setEnabled(JSON.parse(text).manifest.id,true);},elecMod);if(testAudio){state.audio=await page.evaluate(()=>({enabled:window.netstorm.options.audio,open:Boolean(window.netstorm._audio&&!window.netstorm._audio.closed)}));assert.deepEqual(state.audio,{enabled:true,open:true});}if(process.platform==='win32'){state.window=await readNativeTestWindow(child);assert.ok(state.window.running&&state.window.handle!=='0','실제 표시한 제품 창');}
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


// ===== DN ↔ elecpj 교차: elecpj 호스트 한 창 + DN 참가자 한 프로세스 (임시 검사, 2026-12-23) =====
const DN_EXE=path.resolve(process.env.NETSTORM_CROSS_DN_EXE||path.join(root,'../dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe')); // DN 개발 빌드(Release) 또는 지정한 실행 파일이다.
const role=process.env.CROSS_ROLE||'elec-host'; // elec-host: elecpj 호스트·DN 참가자, dn-host: DN 호스트·elecpj 참가자
function dnStart(name,args,follow){if(process.env.CROSS_DN_TRACE==='1'){const at=args.indexOf('--set');if(at>=0)args=[...args.slice(0,at+1),args[at+1]+';tracelevel=29',...args.slice(at+2)];} // CROSS_DN_TRACE=1이면 cpp 시험처럼 원문 1d(29) 결과 로그(Reconnection accepted/denied)를 켠다(2.430).
 const dir=path.join(output,name),user=path.join(dir,'user');fs.mkdirSync(user,{recursive:true});fs.writeFileSync(follow,'');
 if(process.env.CROSS_SEED_FORT){const target=path.join(user,'CustomMaps','D','MyOnlineGame.fort');fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.resolve(process.env.CROSS_SEED_FORT),target);} // 비영 통계 Fort를 DN 개인 Fort 자리에 미리 둔다(시작 전 상실의 통계 보존 확인용, 2026-12-24 DN 2.419).
 if(dnMod){fs.mkdirSync(path.join(user,'Saves'),{recursive:true});fs.writeFileSync(path.join(user,'Saves','mods.json'),JSON.stringify({version:1,mods:[{enabled:true,lastError:null,package:dnMod.trim()}]}));const mod=JSON.parse(dnMod),folder=path.join(user,'Mods',mod.manifest.id);for(const [name,text] of [['manifest.json',JSON.stringify(mod.manifest)],...Object.entries(mod.modules)]){const file=path.join(folder,name);fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,text);}} // 검사용 모드를 켠 상태로 시작한다.
 const errFd=fs.openSync(path.join(dir,'stderr-'+Date.now()+'.log'),'w'); // DN 표준 오류(원문 진단 로그 Reconnection accepted/denied 등)를 남긴다(2026-12-24 DN 2.430, DN-MP-04b).
 const child=spawn(DN_EXE,['--window','--width','800','--height','600','--mute-audio','--ui-follow',follow,...args],{env:{...process.env,NETSTORM_USER_DATA:user},cwd:path.dirname(DN_EXE),stdio:['ignore',fs.openSync(path.join(dir,'stdout-'+Date.now()+'.log'),'w'),errFd]}); // 원문 진단 로그 기본 스트림은 표준 출력이다.
 const state={name,child,follow,dir,user,exitCode:null};child.once('exit',(code,signal)=>{state.exitCode=code??signal??'exited';});dnChildren.push(state);report.apps.push({name,dn:true});return state;}
// 실패로 끝나도 finally에서 DN 프로세스를 닫도록 띄운 DN 상태를 모은다(실패 뒤 DN 창과 node가 남던 문제). (2026-12-23 E2983)
const dnChildren=[];
// CROSS_MODS(DN 쪽)·CROSS_MODS_ELEC(elecpj 쪽, 없으면 같은 파일)에 모드 패키지 경로를 주면 두 끝에 설치해 켠 채 LAN 전투를 연다. 모드는 shared/modding/lan-v1/examples/tcp-probe.nsmod.json처럼 lan-tcp-probe 줄을 남겨야 한다. (2026-12-25 DN 2.457 MOD-5b)
const dnMod=process.env.CROSS_MODS?fs.readFileSync(path.resolve(process.env.CROSS_MODS),'utf8'):null,elecMod=process.env.CROSS_MODS_ELEC?fs.readFileSync(path.resolve(process.env.CROSS_MODS_ELEC),'utf8'):dnMod;
// DN 사용자 로그에서 모드가 남긴 줄과 입장 거부 줄만 모은다.
function dnModLog(dn){const logs=path.join(dn.user,'logs');return fs.existsSync(logs)?fs.readdirSync(logs).flatMap(name=>fs.readFileSync(path.join(logs,name),'utf8').split(/\r?\n/u)).filter(line=>/lan-tcp-probe|MOD|mod /u.test(line)):[];}
// 두 끝의 모드가 같은 첫 난수를 얻고 자기 사제를 실제 입력으로 골랐는지 확인한다.
async function checkMods(app,dn){const read=()=>({elec:app.modLines??[],dn:dnModLog(dn)}),done=lines=>lines.some(line=>line.includes('"selection"'));
 try{await until(()=>{const lines=read();return done(lines.elec)&&done(lines.dn);},60000,500);}finally{report.mods=read();}
 const starts=['elec','dn'].map(side=>{const line=report.mods[side].find(text=>text.includes('"sessionStart"'));assert.ok(line,side+' 모드 시작 기록');return JSON.parse(line.slice(line.indexOf('{"event"'),line.lastIndexOf('}')+1));});report.modStarts=starts;assert.deepEqual(starts[0].samples,starts[1].samples,'두 끝의 첫 모드 난수');assert.notEqual(starts[0].localOwner,starts[1].localOwner);
}
// DN 입력 대본 파일에 줄을 덧붙여 실행 중인 DN에 명령을 보낸다.
function dnSend(dn,...lines){fs.appendFileSync(dn.follow,lines.map(l=>l+'\n').join(''));}
// DN에 화면 저장을 요청하고 BMP가 생기거나 종료될 때까지 기다려 성공 여부를 돌려준다.
async function dnSnap(dn,name){const file=path.join(dn.dir,name+'.bmp');dnSend(dn,'1\tsnapshot\t'+file);await until(()=>fs.existsSync(file)||dn.exitCode!==null,20000,200);await new Promise(r=>setTimeout(r,300));return fs.existsSync(file);}
// 지정한 밀리초만큼 기다리는 함수다.
const sleep=ms=>new Promise(r=>setTimeout(r,ms));

// 객체를 우클릭해 연 객체 메뉴 토큰과 메뉴 행 정보(라벨 후보·명령·하위 여부)를 읽는다(송금 교차 탐색용).

// DN 스냅샷 BMP(24/32비트)에서 빨간 테두리(배치 불가 미리보기) 화소 수를 센다.
// DN 화면 좌표: DN 카메라는 자기 섬에 고정돼 있으므로, DN 사제가 처음 (408,296)에 보였다는 기준과 elecpj 호스트의 같은 투영 차이로 DN 화면의 월드 점을 환산한다. (2026-12-23 E2983)
async function dnScreen(host,start,point){const delta=await host.page.evaluate(({start,point})=>{const camera=window.netstorm._clientGameplay.camera().snapshot(),a=camera.project(start.x,start.y),b=camera.project(point.x,point.y);return{x:b.x-a.x,y:b.y-a.y};},{start,point});return{x:Math.round(408+delta.x),y:Math.round(296+delta.y)};}
// 호스트에서 객체 우클릭 메뉴를 열고 행 경로(번호 배열)를 따라가며 각 행 중심의 논리 좌표를 우클릭점 기준 오프셋으로 잰다. click이면 마지막 행도 누르고, 아니면 Esc로 메뉴·커서를 닫는다. (2026-12-23 E2983)
async function measureMenu(host,sid,clickPoint,rows,{click=false}={}){
    const page=host.page,rect=await page.evaluate(()=>{const r=window.netstorm.canvas.getBoundingClientRect(),l=window.netstorm._layout;return{left:r.left,top:r.top,sx:r.width/l.logicalWidth,sy:r.height/l.logicalHeight};}),screen=p=>({x:rect.left+p.x*rect.sx,y:rect.top+p.y*rect.sy});
    await page.bringToFront();
    // 객체를 우클릭해 객체 메뉴가 열릴 때까지 최대 세 번 시도한다.
    for(let attempt=0;;attempt+=1){const at=screen(clickPoint);await page.mouse.click(at.x,at.y,{button:'right',delay:70});try{await page.waitForFunction(sid=>{const root=window.netstorm._clientGump;for(let token=root.root().child;token;token=root.node(token).next)if(root.node(token).command===26&&root.node(token).object===sid)return true;return false;},sid,{timeout:4000});break;}catch(error){if(attempt>=2)throw error;}}
    // 열린 객체 메뉴의 토큰을 찾고 단계별 행 위치를 담을 목록을 준비한다.
    let token=await page.evaluate(sid=>{const tree=window.netstorm._clientGump;for(let t=tree.root().child;t;t=tree.node(t).next)if(tree.node(t).command===26&&tree.node(t).object===sid)return t;return 0;},sid);const offsets=[];
    for(let i=0;i<rows.length;i+=1){ // 각 단계의 실제 행 중심을 재고 하위 메뉴를 연다.
        const row=await page.evaluate(({token,index})=>{const root=window.netstorm._clientGump,node=root.node(token),bounds=root.collection().bounds(token);return{x:bounds.left+8,y:bounds.top+node.offsets[index]+node.heights[index]/2,parameter:node.items[index].parameter>>>0,rows:node.items.slice(0,node.itemCount).map(item=>Object.fromEntries(Object.entries(item).filter(([,value])=>typeof value!=='object')))};},{token,index:rows[i]});
        offsets.push({dx:Math.round(row.x-clickPoint.x),dy:Math.round(row.y-clickPoint.y),index:rows[i],parameter:row.parameter,rows:row.rows}); // 각 단계 메뉴의 행 원시 필드도 남긴다(행 선택 판단용).
        if(i<rows.length-1||click)token=await clickPriestMenuRow(page,token,rows[i]);
    }
    if(!click){await page.keyboard.press('Escape');await sleep(400);await page.keyboard.press('Escape');await sleep(400);}
    return offsets;
}
// 호스트 화면에서 sid 객체의 적중 논리 좌표(가운데)를 찾는다. 없으면 null이다. (2026-12-23 E2983)
async function hitPoint(host,sid){return host.page.evaluate(sid=>{const app=window.netstorm,world=app._campaignWorld,hits=[];for(let y=10;y<app._layout.logicalHeight-8;y+=3)for(let x=90;x<app._layout.logicalWidth-8;x+=3)if(world.pick(x,y,0)===sid)hits.push([x,y]);if(!hits.length)return null;const hit=hits[Math.floor(hits.length/2)];return{x:hit[0],y:hit[1]};},sid);}
// 호스트 사제 곁에 상대 사제를 이미 담은 제단을 준비하고, 자기 사제로 제단을 눌러 이른 희생 안내 → 기한 뒤 보상 창 → 보상 선택 → 의식 완료까지 실제 입력으로 본다.
// 포획까지의 플레이만 시험 준비로 대신한다. 결과는 화면 PNG와 report.sacrifice에 남긴다. (2026-12-25 E3017, EL-CP1564-1)
async function sacrificeCross(host,dn,owner){
 const victim=owner===1?2:1,shot=name=>host.page.screenshot({path:path.join(host.directory,'sacrifice-'+name+'.png')});await host.page.bringToFront();
 const prepared=await host.page.evaluate(({owner,victim})=>{const app=window.netstorm,s=app._campaignWorld.session(),w=s.world(),types=app._gameAssets.typeTable,priestSid=s.findPriestParticipation(owner),p=w.objects().find(o=>o.sid===priestSid).object;
  // 제단 받침(기준점에서 왼쪽 위 약 7×7칸)이 통째로 들어가는, 사제가 선 섬의 가까운 빈자리를 찾는다(시험 섬은 매번 모양이 다르다).
  const c=s.core(),group=(x,y)=>{const cx=Math.trunc(x+.9999),cy=Math.trunc(y+.9999);if(cx<0||cy<0||cx>255||cy>255)return -1;const sid=c.hash.cell(0,cx,cy);if(!sid)return -1;const b=c.pool.slot(sid);return b[8]|b[9]<<8;},home=group(p.x,p.y),blocked=w.objects().map(o=>o.object).filter(o=>o.owner===owner),spots=[];
  // 사제 주변 ±16칸 후보를 만들어 가까운 순으로 정렬한다.
  for(let dx=-16;dx<=16;dx+=1)for(let dy=-16;dy<=16;dy+=1)spots.push([dx,dy]);spots.sort((l,r)=>l[0]**2+l[1]**2-r[0]**2-r[1]**2);
  // 기존 객체와 겹치지 않고 사제와 같은 섬에 9×9칸이 들어가는 제단 자리를 고른다.
  const spot=spots.find(([dx,dy])=>{const x=p.x+dx,y=p.y+dy;if(blocked.some(o=>o.x>x-9&&o.x<x+5&&o.y>y-9&&o.y<y+5))return false;for(let i=0;i<81;i+=1)if(group(x-7+i%9,y-7+Math.trunc(i/9))!==home)return false;return true;});if(!spot)throw new Error('희생: 섬에 제단을 놓을 빈자리 없음');
  const dais=w.create(types.find('dais'),0);w.setAssetOwner(dais,owner);w.pop(dais,p.x+spot[0],p.y+spot[1],0);const captured=s.createContained(dais,p.type,victim,0x20,0,0);return{priest:priestSid,priestType:p.type,dais,captured,spot,home,wall:app._gameClock.wallSeconds()};},{owner,victim});
 // 지금 곡의 기한을 지난 것으로 만들어 감독이 다음 프레임에 다시 고르게 하고, 고른 곡 이름을 돌려준다. 소리를 켠 실행(NETSTORM_LAN_TEST_AUDIO=1)만 뜻이 있다. (2026-12-30 E3079)
 const expireMusic=async()=>{await host.page.evaluate(()=>window.netstorm._sceneMusic?.writeSongEndBits(0n));await sleep(700);return host.page.evaluate(()=>window.netstorm._sceneMusic?.selected??null);};
 // 제단·받침의 내용물 상태를 서버에서 읽는 함수다.
 const look=()=>host.page.evaluate(({dais,owner})=>{const app=window.netstorm,s=app._campaignWorld.session(),pool=s.core().pool,contents=[];for(let sid=1;sid<pool.capacity;sid+=1){const b=pool.slot(sid);if(!b||(b[11]&0x60)||b[10]!==6)continue;const v=new DataView(b.buffer,b.byteOffset,b.byteLength);if(v.getUint16(8,true)===0&&(v.getUint16(18,true)===93||(b[20]&4)))contents.push([sid,v.getUint16(12,true),v.getUint16(18,true),b[20]]);}return{sp:s.sp(owner),daisAlive:s.world().objects().some(o=>o.sid===dais),contents:contents.length};},{dais:prepared.dais,owner});
 report.sacrifice={prepared,before:await look()};await sleep(1500);await shot('prepared');
 const priestPoint=await hitPoint(host,prepared.priest);assert.ok(priestPoint,'희생: 사제 화면 적중');await hostMouse(host,priestPoint);await sleep(800);
 // 제단과 받침은 그림이 겹치므로 둘 가운데 화면에서 잡히는 쪽을 누른다.
 const altarSid=await host.page.evaluate(dais=>{const s=window.netstorm._campaignWorld.session(),type=window.netstorm._gameAssets.typeTable.find('altar'),d=s.world().objects().find(o=>o.sid===dais).object;return s.world().objects().find(o=>o.object.type===type&&o.object.x===d.x&&o.object.y===d.y)?.sid??0;},prepared.dais);
 const altarPoint=(altarSid?await hitPoint(host,altarSid):null)??await hitPoint(host,prepared.dais);assert.ok(altarPoint,'희생: 제단 화면 적중');report.sacrifice.points={priestPoint,altarPoint,altarSid};
 await hostMouse(host,altarPoint);await sleep(1500);await shot('early');
 const remaining=()=>host.page.evaluate(()=>{const app=window.netstorm;return app._campaignWorld.session()?app._clientLocal.captureEnd().value-app._gameClock.wallSeconds():null;}).catch(()=>null);
 report.sacrifice.remaining=await remaining();await hostMouse(host,{x:554,y:463});await sleep(1000);await shot('early-closed'); // 1024×768 안내 창의 OK 단추다.
 await sleep(Math.max(0,report.sacrifice.remaining??200)*1000+5000);await hostMouse(host,altarPoint);await sleep(2000);await shot('menu');
 // 보상 창은 Tell 창이라 이름으로 행을 찾는다. 이미 가진 기술은 고를 수 없으므로 고를 수 있는 첫 유닛 행을 누른다.
 const rows=await host.page.evaluate(()=>{const game=window.netstorm,menu=game._mainMenu.dialog?.menu,rect=game.canvas.getBoundingClientRect();return(menu?.items??[]).map(item=>{const label=item.label??'',point=label&&menu.controlPoint(label);return{label,enabled:item.enabled!==false,command:item.command??null,x:point?rect.left+point.x*rect.width/game._layout.logicalWidth:null,y:point?rect.top+point.y*rect.height/game._layout.logicalHeight:null};});});
 report.sacrifice.menu=rows;const row=rows.find(r=>r.enabled&&r.x!==null&&r.command?.name==='GetNewTech'&&/Level/u.test(r.label));assert.ok(row,'희생 보상 창: '+JSON.stringify(rows));
 assert.ok(rows.some(r=>r.command?.name==='UpgradeAltar'),'희생: 제단 업그레이드 행');report.sacrifice.choice=row;await host.page.mouse.click(row.x,row.y,{delay:70});await sleep(2500);await shot('chosen');report.sacrifice.chosen=await look();report.sacrifice.music=[await expireMusic()];
 for(let i=0;i<14;i+=1){await sleep(12000);await shot('ritual'+String(i).padStart(2,'0'));report.sacrifice.done=await look();if(!report.sacrifice.done.daisAlive)break;report.sacrifice.music.push(await expireMusic());} // 의식이 끝나면 제단이 사라진다(약 2분 20초).
 await sleep(4000);await shot('done');assert.equal(report.sacrifice.done.daisAlive,false,'희생: 의식 뒤 제단 소멸');report.sacrifice.music.push(await expireMusic());
 // 원본 판정은 의식 0단계(사제가 제단으로 가 준비하는 동안)를 의식 중으로 보지 않는다. 한 번 희생 곡이 되면 의식이 끝날 때까지 이어지고, 끝난 뒤에는 날씨 곡이어야 한다.
 if(testAudio){const names=report.sacrifice.music,after=names.at(-1),during=names.slice(names.indexOf('sacrifice.mus'),-1);assert.ok(names.includes('sacrifice.mus')&&during.length>5&&during.every(name=>name==='sacrifice.mus'),'희생: 의식 중 곡 '+JSON.stringify(names));assert.match(after??'',/^(wind|rain|thu|sun)22\.mus$/u,'희생: 의식 뒤 곡');}
await dnSnap(dn,'sacrifice-dn');assert.equal(dn.exitCode,null,'희생 뒤 DN 생존');
}
// DN 화면에서 빨간 불가 표시가 없는 배치 자리를 centre 주변 고리로 찾아 누른다. 유닛은 불가 표시가 작은 빨간 '!'라 0픽셀일 때만 누른다. verify가 있으면 누른 뒤 실제 배치를 확인하고, 실패면(건물 위라 표시가 숨은 자리 등) 다음 후보로 간다. 누른 점을 돌려주고, 없으면 null이다. (2026-12-23 E2983)
async function dnPlace(dn,centre,tag,verify=null){
    // 중심점 주변의 타원 고리 위 배치 후보 화면점을 만든다.
    const rings=[];for(let radius=50;radius<=230;radius+=30)for(let angle=0;angle<360;angle+=30)rings.push([Math.round(centre.x+radius*Math.cos(angle*Math.PI/180)),Math.round(centre.y+radius*0.75*Math.sin(angle*Math.PI/180))]);
    // 후보를 차례로 가리켜 빨간 불가 표시가 없는 자리를 눌러 배치한다.
    for(const [x,y] of rings){if(x<100||x>1000||y<20||y>600)continue;dnSend(dn,'5\tpointer\t0,'+x+','+y,'5\tpointer\t0,'+(x+2)+','+(y+2));await sleep(1200);const f=path.join(dn.dir,'cand.bmp');if(fs.existsSync(f))fs.rmSync(f);await dnSnap(dn,'cand');const red=bmpRed(f);report.stages.push({name:'dn-candidate-'+tag,x,y,red});if(red<(tag==='unit'?1:20)){dnSend(dn,'5\tclick\tscreen:'+(x+2)+','+(y+2));if(!verify||await verify())return{x:x+2,y:y+2};}}
    return null;
}
// elecpj 서버 아래 DN 참가자의 워크샾 건설·생산·배치를 elecpj 월드에서 확인한다. 메뉴·재고 아이콘의 DN 화면 위치는 같은 원본 배치를 그리는 elecpj 호스트에서 재서 옮긴다. (2026-12-23 E2983, EL-9-87·DN-MP-02-03)
async function dnWorkshopProduction(host,dn,state){
    const owner=state.owner,dnOwner=owner===1?2:1,start=report.dnPriestStart;assert.ok(start,'DN 사제 시작 위치');
    const objects=o=>host.page.evaluate(o=>{const s=window.netstorm._campaignWorld.session(),pool=s.core().pool,first=pool.layout.serverFirst;return s.world().objects().filter(({sid,object})=>sid>=first&&object.owner===o).map(({sid,object})=>({sid,type:object.type,x:object.x,y:object.y,building:Boolean(pool.slot(sid)[40]&1)}));},o);
    // 1) 호스트가 자기 신전·워크샾을 짓고 한 유닛을 생산한다(메뉴·재고 위치 측정용).
    const hostBefore=await objects(owner);await buildAltar(host,host,owner,'temple');await buildAltar(host,host,owner,'workshop');
    const workshopType=report.stages.filter(stage=>stage.name==='construction-choice').at(-1)?.type;assert.ok(workshopType,'호스트 워크샾 TYPE');
    let hostWorkshop=null;await until(async()=>{const list=await objects(owner);hostWorkshop=list.filter(o=>!hostBefore.some(b=>b.sid===o.sid)&&o.type===workshopType).find(o=>!o.building);return Boolean(hostWorkshop);},180000,1000);
    await viewRemotePriest(host,owner);const hostPriestSid=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().findPriestParticipation(o),owner),hostPriestPoint=await hitPoint(host,hostPriestSid);assert.ok(hostPriestPoint,'호스트 사제 화면점');
    try{report.menuWorkshop=await measureMenu(host,hostPriestSid,hostPriestPoint,[0,1,0]);}catch(error){await host.page.screenshot({path:path.join(host.directory,'measure-failure.png')});throw error;}
    // 생산 패널의 재고 항목 TYPE과 화면 위치를 읽는 함수다.
    const deckTypes=()=>host.page.evaluate(()=>{const app=window.netstorm,root=app._clientGump,panel=root.node(app._campaignProduction.ui.node().teleport),pool=app._campaignWorld.session().core().pool,out=[];for(let t=panel.child;t;t=root.node(t).next){const node=root.node(t);if(!node.content)continue;const raw=pool.slot(node.content),b=root.collection().bounds(node.child??t);out.push({type:raw[18]|(raw[19]<<8),flags:raw[20]|(raw[21]<<8),left:b.left,top:b.top,right:b.right,bottom:b.bottom});}return out;}),deckBefore=await deckTypes();
    const workshopPoint=await hitPoint(host,hostWorkshop.sid);assert.ok(workshopPoint,'호스트 워크샾 화면점');report.menuProduce=await measureMenu(host,hostWorkshop.sid,workshopPoint,[1,0],{click:true});assert.ok((report.menuProduce.at(-1).parameter>>>16)>0,'호스트 생산 행의 실제 TYPE: '+JSON.stringify(report.menuProduce));
    // 호스트 생산 전후 Deck 차이로 생산 TYPE과 그 재고 아이콘 위치를 정한다(DN HUD 왼쪽 패널은 같은 배치다).
    await until(async()=>{const now=await deckTypes(),added=now.filter(item=>!deckBefore.some(b=>b.type===item.type));report.hostStock=added;return added.length>0;},240000,500);report.hostUnitType=report.hostStock[0].type;
    report.stages.push({name:'host-measured',workshop:report.menuWorkshop,produce:report.menuProduce,stock:report.hostStock});
    // 2) DN 사제의 현재 화면점을 환산해 우클릭하고, 메뉴 행은 DN 자동 입력의 행 조회("#row:N", 펼친 사슬 끝 메뉴의 N행)로 호스트와 같은 행 번호 경로를 따라 골라 배치한다.
    const dnPriestNow=await host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(s.findPriestParticipation(owner)),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{x:raw.getFloat32(14,true),y:raw.getFloat32(18,true)};},dnOwner);
    const p=await dnScreen(host,start,dnPriestNow);report.dnPriestScreen=p;const beforeDn=await objects(dnOwner);
    dnSend(dn,'5\tright\tscreen:'+p.x+','+p.y,...report.menuWorkshop.map(level=>'20\tclick\t#row:'+level.index));await sleep(3500);await dnSnap(dn,'dn-workshop-menu');
    // 불가 표시가 신전 뒤에 가리면 놓을 수 없는 자리를 고르므로, 누른 뒤 서버에 새 건물이 생겼는지 보고 아니면 다음 자리로 간다. (2026-12-28 DN 2.491)
    let workshop=null;const findWorkshop=async()=>{const list=await objects(dnOwner);workshop=list.find(o=>!beforeDn.some(b=>b.sid===o.sid)&&o.type!==123);return Boolean(workshop);};
    const placed=await dnPlace(dn,p,'workshop',()=>until(findWorkshop,8000,500).then(()=>true,()=>false));assert.ok(placed,'DN 워크샾 배치 위치');
    const workshopSid=workshop.sid;await until(async()=>{const list=await objects(dnOwner);workshop=list.find(o=>o.sid===workshopSid);return Boolean(workshop)&&!workshop.building;},180000,1000);report.dnWorkshop=workshop;await dnSnap(dn,'dn-workshop-done');
    // 3) DN 워크샾 우클릭 → 생산 → 첫 유닛(DN 첫 생산 행은 원소별 목록이라 호스트와 다를 수 있어 새 서버 객체로 판정한다). 생산이 끝나면 재고 첫 칸을 집어 사제 주변에 배치한다.
    const w={x:placed.x,y:placed.y-8};report.dnWorkshopScreen=w;await dnSnap(dn,'dn-panel-before'); // 생산 전 왼쪽 패널(재고 아이콘 위치 차이 계산용)이다. // 건물 기준점은 사제와 달라 투영 차로 맞추지 않고, DN에서 배치를 누른 점(건물 자리)을 쓴다.
    dnSend(dn,'5\tright\tscreen:'+w.x+','+w.y,...report.menuProduce.map(level=>'20\tclick\t#row:'+level.index));await sleep(3000);await dnSnap(dn,'dn-produce-menu');
    const unitType=report.hostUnitType;report.dnUnitType=unitType;await sleep(60000);await dnSnap(dn,'dn-produced');
    // DN 창(800×600)의 왼쪽 생산 패널은 elecpj(1024×768)와 세로 배치가 달라, 생산 전후 DN 화면의 패널 차이로 새 재고 아이콘 위치를 찾는다.
    const panel=bmpDiffBox(path.join(dn.dir,'dn-panel-before.bmp'),path.join(dn.dir,'dn-produced.bmp'),{left:4,top:130,right:80,bottom:520});report.dnStockBox=panel;assert.ok(panel,'DN 생산 재고 아이콘(패널 차이)');
    const ix=Math.round((panel.left+panel.right)/2),iy=Math.round((panel.top+panel.bottom)/2);const beforeUnits=await objects(dnOwner);
    let unit=null;const findUnit=async()=>{const list=await objects(dnOwner);unit=list.find(o=>!beforeUnits.some(b=>b.sid===o.sid)&&o.type!==123&&o.type!==workshop.type);return Boolean(unit);};
    dnSend(dn,'5\tclick\tscreen:'+ix+','+iy);await sleep(1500);const unitPlaced=await dnPlace(dn,p,'unit',()=>until(findUnit,6000,500).then(()=>true,()=>false));assert.ok(unitPlaced,'DN 유닛 배치 위치');
    report.dnUnit=unit;report.dnSpAfter=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner);await dnSnap(dn,'dn-unit-placed');await host.page.screenshot({path:path.join(host.directory,'dn-unit.png')});
    // DN-CP1529-1-02: 생산·배치한 유닛과 완공 워크샾의 HP가 elecpj 서버와 DN에서 같은지 본다(교전 없음, 2026-12-24 DN 2.418).
    await sleep(3000);const hpPairs={};for(const [name,sid] of [['workshop',workshopSid],['unit',unit.sid]]){const h=await hostSlotHp(host,sid),d=await dnSlotHp(dn,sid);hpPairs[name]={sid,host:h,dn:d};assert.ok(d&&h.hp===d.hp,`${name} HP 일치: `+JSON.stringify({h,d}));}
    report.dnProductionHp=hpPairs;
    if(process.env.CROSS_DN_RECHARGE==='1'){ // R6-02(2026-12-24 DN 2.430): 사람이 덱에서 배치한 생산 항목이 재충전(ContentForm 정기 Damage, 2.309)된 뒤 같은 재고 아이콘으로 두 번째 유닛을 놓을 수 있는지 본다.
     for(let n=0;n<3;n+=1)await hostSendMoneyToDn(host); // 배치 뒤 SP가 유닛 값보다 적으면 재충전 생산을 못 하므로 방장이 300씩 세 번 보낸다.
     const firstUnit=unit.sid,spBefore=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner);await dnSnap(dn,'dn-recharge-start');let second=null;
     for(let wait=0;wait<6&&!second;wait+=1){ // 재충전 시간을 모르므로 30초씩 기다리며 다시 집어 본다.
      await sleep(30000);await dnSnap(dn,'dn-recharge-'+wait);const before2=await objects(dnOwner);dnSend(dn,'5\tclick\tscreen:'+ix+','+iy);await sleep(1500);
      const found=async()=>{const list=await objects(dnOwner);second=list.find(o=>!before2.some(b=>b.sid===o.sid)&&o.type===unit.type)??null;return Boolean(second);};
      const placed2=await dnPlace(dn,p,'unit',()=>until(found,6000,500).then(()=>true,()=>false));report.stages.push({name:'dn-recharge-try',wait,placed2,second});if(!second)dnSend(dn,'2\tesc');}
     report.dnRecharge={firstUnit,second,spBefore,spAfter:await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner),dnExit:dn.exitCode};await dnSnap(dn,'dn-recharge-done');
     assert.ok(second,'재충전 뒤 두 번째 유닛 배치');assert.equal(dn.exitCode,null,'재충전 배치 뒤 DN 생존');
    }
    if(process.env.CROSS_DN_UPGRADE==='1'){ // DN이 완공 워크샾의 업그레이드 행(호스트 메뉴 측정의 command 0x03000032)을 눌러 LAN 전투의 업그레이드 요청이 종료 없이 처리되는지 본다. (2026-12-24 DN 2.420 확인)
     const upgradeRow=report.menuProduce?.[0]?.rows?.findIndex(row=>row.command===0x03000032)??-1;report.upgradeRow=upgradeRow;
     const look=()=>host.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{type:slot[10],word:raw.getUint16(12,true),building:Boolean(slot[40]&1),hp:raw.getUint32(26,true)};},workshopSid);
     if(process.env.CROSS_DN_UPGRADE_FUND==='1'){for(let n=0;n<2;n+=1)await hostSendMoneyToDn(host);} // 업그레이드 비용(600)을 넘도록 방장이 300씩 두 번 보낸다(2.422).
     const before=await look(),spBefore=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner);
     dnSend(dn,'5\tright\tscreen:'+w.x+','+w.y);await sleep(2500);await dnSnap(dn,'dn-upgrade-menu');
     if(upgradeRow>=0){dnSend(dn,'5\tclick\t#row:'+upgradeRow);await sleep(process.env.CROSS_DN_UPGRADE_FUND==='1'?45000:6000);} // 자금이 있으면 실제 업그레이드 건설이 끝나도록 기다린다.
     await dnSnap(dn,'dn-upgrade-after');const after=await look(),spAfter=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner);
     report.dnUpgrade={before,after,spBefore,spAfter,dnExit:dn.exitCode};assert.equal(dn.exitCode,null,'업그레이드 뒤 DN 생존');
     if(process.env.CROSS_DN_SALVAGE==='1'){ // 회수 행(0x02000095, 'Salvage gains')을 눌러 확인 창이 뜨면 화면을 남기고, 워크샾 제거·SP 증가를 호스트에서 본다(2.420 회수 장치).
      dnSend(dn,'5\tclick-if\tOK');await sleep(1500);const salvageRow=report.menuProduce?.[0]?.rows?.findIndex(row=>row.command===0x02000095)??-1;report.salvageRow=salvageRow;
      dnSend(dn,'5\tright\tscreen:'+w.x+','+w.y);await sleep(2500);if(salvageRow>=0)dnSend(dn,'5\tclick\t#row:'+salvageRow);await sleep(2500);await dnSnap(dn,'dn-salvage-1');
      const confirm=process.env.CROSS_DN_SALVAGE_YES??'Salvage It!';if(confirm){dnSend(dn,'5\tclick-if\t'+confirm);await sleep(6000);} // 원본 회수 경고 창의 확인 단추 라벨이다.await dnSnap(dn,'dn-salvage-2');
      const alive=await host.page.evaluate(sid=>window.netstorm._campaignWorld.session().world().objects().some(o=>o.sid===sid),workshopSid),sp=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner);
      report.dnSalvage={workshopAlive:alive,sp,dnExit:dn.exitCode};assert.equal(dn.exitCode,null,'회수 뒤 DN 생존');
     }
    }
}
// Fort 파일의 고정35섹션 중 넷째(CoreData) 앞 10바이트 16진이다(tools/fort.py SECTION_NAMES 순서). 없으면 null이다. (2026-12-24 DN 2.419)
function fortCore(file){if(!fs.existsSync(file))return null;const d=fs.readFileSync(file);let end=2;for(let index=0;index<3;index+=1)end+=d.readUInt16LE(end);const length=d.readUInt16LE(end);return d.subarray(end+2,end+2+Math.min(10,length-2)).toString('hex');}
// elecpj 방장이 게임 메뉴 Players → dnguest → Send Money → 첫 금액(Send 300)으로 DN에게 송금한다. 위 CROSS_MONEY 흐름(E2958)과 같은 UI 경로다. (2026-12-24 DN 2.422 업그레이드 자금용)
async function hostSendMoneyToDn(host){
 await host.page.bringToFront();await host.page.locator('[data-netstorm="game-menu-button"]').click();
 const bar=await host.page.evaluate(()=>{const m=window.netstorm._campaignProduction.ui.gameMenu();return{token:m.token(),rows:m.labels(m.token())};});
 const players=await clickGameMenuRow(host.page,bar.token,bar.rows.indexOf('Players'));const labels=await host.page.evaluate(t=>window.netstorm._campaignProduction.ui.gameMenu().labels(t),players);
 await clickGameMenuRow(host.page,players,labels.findIndex(v=>v.includes('dnguest')));await sleep(800);
 // 열려 있는 메뉴들의 토큰, 행 수, 하위 메뉴 유무를 읽는다.
 const popup=await host.page.evaluate(()=>{const root=window.netstorm._clientGump,out=[];for(const t of root.createState().entries){const n=t&&root.node(t);if(n?.items&&n.itemCount)out.push({token:t,count:n.itemCount,children:n.items.slice(0,n.itemCount).map(i=>i.childId?1:0)});}return out;});
 const target=popup.filter(m=>m.count===7&&m.children[4]===1&&m.children.reduce((a,c)=>a+c,0)===1).at(-1);assert.ok(target,'플레이어 창 메뉴(7행, Send Money 하위)');
 const amounts=await clickPriestMenuRow(host.page,target.token,4);assert.ok(amounts,'송금 금액 하위 메뉴');await clickPriestMenuRow(host.page,amounts,0);await sleep(3000);
}
// 사용자 자료 폴더의 모든 파일 SHA-256(상대 경로 → 해시)이다. logs 폴더는 실행 기록이라, *.lock은 실행 중 잠겨 읽을 수 없어 뺀다. (2026-12-24 DN 2.419)
function userFiles(root){const result={};const walk=dir=>{for(const entry of fs.readdirSync(dir,{withFileTypes:true})){const full=path.join(dir,entry.name);if(entry.isDirectory()){if(entry.name!=='logs')walk(full);}else if(!/\.lock$/iu.test(entry.name))result[path.relative(root,full)]=createHash('sha256').update(fs.readFileSync(full)).digest('hex');}};if(fs.existsSync(root))walk(root);return result;}
// DN session-dump(검사 전용, 다음 프레임)로 같은 SID 슬롯의 HP(raw+26 DWORD)·건설 비트(+40 bit0)를 읽는다. 덤프가 없거나 슬롯이 없으면 null이다. (2026-12-24 DN 2.418, DN-CP1529-1-02)
let dnDumpIndex=0;
// DN 덤프에서 지정 SID의 HP와 건설 중 비트를 읽고, 없으면 null을 돌려주는 함수다.
async function dnSlotHp(dn,sid){const file=path.join(dn.dir,`hp-${dnDumpIndex++}.tsv`);dnSend(dn,'1\tsession-dump\t'+file);await until(()=>fs.existsSync(file)||dn.exitCode!==null,20000,100);await new Promise(r=>setTimeout(r,200));if(!fs.existsSync(file))return null;const line=fs.readFileSync(file,'utf8').split(/\r?\n/u).find(l=>l.startsWith(`slot\t${sid}\t`));if(!line)return null;const bytes=Buffer.from(line.split('\t')[2],'hex');return{hp:bytes.readUInt32LE(26),building:Boolean(bytes[40]&1)};}
// elecpj 쪽 같은 SID 슬롯의 HP·건설 비트를 읽는다. 읽기만 한다. (2026-12-24 DN 2.418)
function hostSlotHp(host,sid){return host.page.evaluate(sid=>{const slot=window.netstorm._campaignWorld.session().core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{hp:raw.getUint32(26,true),building:Boolean(slot[40]&1)};},sid);}
// 벌프 슬롯 원시 바이트에서 결정 내용물(kind 154·mask 0x20)과 좌표를 읽고, 서버 SID 바닥 결정(TYPE 154, 숨김 비트 없음)을 SID 순으로 모은다. get은 SID→바이트, sids는 후보 SID 목록이다. (2026-12-24 DN 2.427, DN-CP1522-1-02)
function carrierFromSlots(get,sids,sid,first){const raw=get(sid);if(!raw)return{alive:false,crystals:[]};const view=r=>new DataView(r.buffer,r.byteOffset,r.byteLength);let content=0,kind=0,flags=0;
 for(let next=raw[6]|raw[7]<<8,seen=0;next&&seen<64;seen+=1){const child=get(next);if(!child)break;const k=child[18]|child[19]<<8,f=child[20]|child[21]<<8;if(k===154&&(f&0x20)){content=next;kind=k;flags=f;break;}next=child[4]|child[5]<<8;} // 내용물 사슬을 따라 결정 Form을 찾는다.
 const crystals=sids.filter(o=>o>=first&&get(o)&&get(o)[10]===154&&!(get(o)[11]&1)).map(o=>({sid:o,x:view(get(o)).getFloat32(14,true),y:view(get(o)).getFloat32(18,true)})).sort((a,b)=>a.sid-b.sid);
 return{alive:true,x:view(raw).getFloat32(14,true),y:view(raw).getFloat32(18,true),content,kind,flags,crystals};}
// elecpj 서버 쪽 같은 벌프의 운반 상태와 소유자 SP다. 월드 객체와 그 내용물 슬롯 바이트를 복사해 carrierFromSlots로 읽는다. (2026-12-24 DN 2.427)
async function hostCarrier(host,sid,owner){const data=await host.page.evaluate(({sid,owner})=>{const s=window.netstorm._campaignWorld.session(),pool=s.core().pool,objects=s.world().objects(),out={},list=objects.map(o=>o.sid);const add=id=>{if(!id||out[id])return;out[id]=Array.from(pool.slot(id));};
 if(objects.some(o=>o.sid===sid)){add(sid);const raw=pool.slot(sid);for(let next=raw[6]|raw[7]<<8,seen=0;next&&seen<64;seen+=1){add(next);const child=pool.slot(next);next=child[4]|child[5]<<8;}} // 벌프와 내용물 사슬을 복사한다.
 // 바닥 결정(TYPE 154) 객체의 슬롯 바이트를 모은 뒤 SP와 함께 돌려준다.
 for(const o of objects)if(o.object.type===154)add(o.sid);return{slots:out,list,sp:s.sp(owner),first:pool.layout.serverFirst};},{sid,owner});
 const get=id=>data.slots[id]?Uint8Array.from(data.slots[id]):null;return{...carrierFromSlots(get,data.list.filter(id=>data.slots[id]),sid,data.first),sp:data.sp,first:data.first};}
// DN 검사 전용 session-dump 한 번으로 같은 벌프의 운반 상태와 소유자 SP를 읽는다. 덤프가 없으면 null이다. (2026-12-24 DN 2.427)
async function dnCarrier(dn,sid,owner,first){const file=path.join(dn.dir,`carrier-${dnDumpIndex++}.tsv`);dnSend(dn,'1\tsession-dump\t'+file);await until(()=>fs.existsSync(file)||dn.exitCode!==null,20000,100);await sleep(200);if(!fs.existsSync(file))return null;
 const slots=new Map();let sp=null;for(const line of fs.readFileSync(file,'utf8').split(/\r?\n/u)){const c=line.split('\t');if(c[0]==='slot'&&c[2])slots.set(Number(c[1]),Uint8Array.from(Buffer.from(c[2],'hex')));else if(c[0]==='sp'){const bits=new DataView(new ArrayBuffer(4));sp=c.slice(3).map(v=>{bits.setUint32(0,Number(v)>>>0,true);return bits.getFloat32(0,true);});}} // 슬롯 표와 소유자별 SP 행만 읽는다. SP 칸은 float32 비트다(0x45cb2000=6500).
 const cameraFile=file+'.camera',camera=fs.existsSync(cameraFile)?fs.readFileSync(cameraFile,'utf8').trim().split('\t').map(Number):null; // DN 2.427부터 덤프 옆에 쓰는 카메라 원점이다.
 return{...carrierFromSlots(id=>slots.get(id)??null,[...slots.keys()],sid,first),sp:sp?.[owner]??null,camera};}
// elecpj 창의 논리 좌표를 실제 마우스로 누른다. (2026-12-24 DN 2.427)
async function hostMouse(host,point,button='left'){const r=await host.page.evaluate(()=>{const b=window.netstorm.canvas.getBoundingClientRect(),l=window.netstorm._layout;return{left:b.left,top:b.top,sx:b.width/l.logicalWidth,sy:b.height/l.logicalHeight};});const x=r.left+point.x*r.sx,y=r.top+point.y*r.sy;await host.page.mouse.move(x,y);await sleep(250);await host.page.mouse.click(x,y,{button,delay:70});}
// elecpj 화면에서 객체의 적중점과 월드 좌표 투영의 차이(그림 기준점 보정값)다. 화면에 없으면 null이다. (2026-12-24 DN 2.427)
async function hitOffset(host,sid){const hit=await hitPoint(host,sid);if(!hit)return null;const proj=await host.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return window.netstorm._clientGameplay.camera().snapshot().project(raw.getFloat32(14,true),raw.getFloat32(18,true));},sid);return{hit,dx:hit.x-proj.x,dy:hit.y-proj.y};}
// DN-CP1522-1-02: elecpj 서버가 시험 준비로 owner 벌프(결정 적재)를 그 사제 곁에 만들고, actor 창(elecpj 또는 DN)의 실제 입력으로 Drop→Pickup→Drop 한다. 단계마다 두 끝의 내용물 SID·바닥 결정·좌표·SP가 같아질 때까지 실제 프레임을 기다린다. 결과 SP는 준비 직후와 같아야 한다. (2026-12-24 DN 2.427)
async function carrierCross(host,dn,owner,dnActor,dnServer=false){ // dnServer면 DN이 서버(방장)이고 host는 elecpj 참가자 창이다. 시험 준비는 DN 검사 전용 test-carrier 동작으로 한다(2.428).
 await viewRemotePriest(host,owner);await host.page.bringToFront();
 const priest=await host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),sid=s.findPriestParticipation(owner),e=s.world().objects().find(i=>i.sid===sid);return{sid,x:e.object.x,y:e.object.y};},owner);
 const bulfs=()=>host.page.evaluate(owner=>{const app=window.netstorm,s=app._campaignWorld.session(),type=app._gameAssets.typeTable.find('bulf');return s.world().objects().filter(o=>o.object.type===type&&o.object.owner===owner).map(o=>o.sid);},owner);
 let prepared=null;if(dnServer){const before=await bulfs();dnSend(dn,'1\ttest-carrier\t'+owner);await until(async()=>{const fresh=(await bulfs()).filter(sid=>!before.includes(sid));if(fresh.length)prepared={sid:fresh[0],content:(await hostCarrier(host,fresh[0],owner)).content};return Boolean(prepared?.content);},30000,300);} // DN 서버가 만든 벌프가 참가자 월드에 내용물과 함께 도착할 때까지 기다린다.
 else prepared=await host.page.evaluate(({owner,priest})=>{const app=window.netstorm,s=app._campaignWorld.session(),w=s.world(),type=app._gameAssets.typeTable.find('bulf'),sid=w.create(type,0);w.setAssetOwner(sid,owner);w.pop(sid,priest.x-3,priest.y,0);const content=s.createContained(sid,154,0,0x20,0,0);return{sid,type,content};},{owner,priest});
 const tag=(dnServer?'dnserver-':'')+(dnActor?'dn':'host')+'-'+owner,stages=[];report.carrier=report.carrier??[];report.carrier.push({owner,dnActor,dnServer,priest,prepared,stages});
 const same=async(name,accept)=>{let last=null;try{await until(async()=>{const a=await hostCarrier(host,prepared.sid,owner),b=await dnCarrier(dn,prepared.sid,owner,a.first);last={host:a,dn:b};return b&&a.alive&&b.alive&&accept(a)&&accept(b)&&a.content===b.content&&a.x===b.x&&a.y===b.y&&a.sp===b.sp&&JSON.stringify(a.crystals)===JSON.stringify(b.crystals);},40000,500);}catch(error){stages.push({name:name+'-failure',...last});await dnSnap(dn,'carrier-'+tag+'-'+name+'-failure');await host.page.screenshot({path:path.join(host.directory,'carrier-'+tag+'-'+name+'-failure.png')});throw error;}stages.push({name,...last});return last.host;};
 const loaded=await same('prepared',c=>c.content>0&&c.kind===154);
 const bulfPoint=await hitOffset(host,prepared.sid);assert.ok(bulfPoint,'호스트 화면의 벌프 적중');
 // 같은 원본 메뉴를 그리는 elecpj에서 이 벌프 메뉴의 Drop Storm Crystal(0x03000076) 행 번호를 잰다.
 // 상대 소유 벌프의 메뉴에는 Drop 행이 없으므로 DN 입력 경우는 앞선 호스트 소유 경우에서 잰 행 번호를 쓴다.
 let dropRow=report.carrierDropRow;if(!dnActor){const rows=(await measureMenu(host,prepared.sid,bulfPoint.hit,[0]))[0].rows;dropRow=rows.findIndex(row=>row.command===0x03000076);assert.ok(dropRow>=0,'벌프 메뉴의 Drop 행: '+JSON.stringify(rows));report.carrierDropRow=dropRow;stages.push({name:'menu',rows:rows.map(r=>r.command),dropRow});}assert.ok(dropRow>=0,'Drop 행 번호');
 // DN 화면점: DN 덤프 옆 카메라 원점으로 월드 좌표를 x*16-원점x, y*11-원점y로 옮기고, elecpj에서 잰 그림 기준점 보정(적중점-투영)을 더한다.
 const dnPoint=async sid=>{const o=await hitOffset(host,sid);assert.ok(o,'호스트 화면의 대상 적중 '+sid);const at=await host.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{x:raw.getFloat32(14,true),y:raw.getFloat32(18,true)};},sid);const camera=(await dnCarrier(dn,prepared.sid,owner,1))?.camera;assert.ok(camera,'DN 카메라 원점');return{x:Math.round(at.x*16-camera[0]+o.dx),y:Math.round(at.y*11-camera[1]+o.dy)};};
 const drop=async(name,before)=>{for(let attempt=0;attempt<4;attempt+=1){ // 우클릭이 벌프를 벗어나면 행이 없어 건너뛰므로 몇 번 다시 시도한다.
   if(dnActor){const p=await dnPoint(prepared.sid),dy=[0,-6,6,-12][attempt];stages.push({name:name+'-dn-right',attempt,x:p.x,y:p.y+dy});dnSend(dn,'5\tright\tscreen:'+p.x+','+(p.y+dy),'20\tclick-if\t#row:'+dropRow);await sleep(2500);await dnSnap(dn,'carrier-'+tag+'-'+name+'-'+attempt);dnSend(dn,'2\tesc');}
   else{const o=await hitOffset(host,prepared.sid);assert.ok(o,'벌프 화면 적중');await measureMenu(host,prepared.sid,o.hit,[dropRow],{click:true});}
   // Drop이 서버 내용물에 반영될 때까지 최대 8초 확인한다.
   const end=performance.now()+8000;while(performance.now()<end){if((await hostCarrier(host,prepared.sid,owner)).content===0)return;await sleep(300);}}
  throw new Error(name+' 실제 Drop 미반영');};
 await drop('first-drop');const dropped=await same('first-drop',c=>c.content===0&&c.crystals.length>loaded.crystals.length);assert.equal(dropped.sp,loaded.sp,'첫 Drop의 SP 보존');
 const crystal=dropped.crystals.find(item=>!loaded.crystals.some(old=>old.sid===item.sid));assert.ok(crystal,'새 바닥 결정');
 for(let attempt=0;attempt<4;attempt+=1){ // 벌프를 실제 좌클릭으로 고르고 바닥 결정을 눌러 줍는다. Drop 직후 비켜서는 이동이 끝나기를 기다리며 다시 시도한다.
  await sleep(2500);
  if(!await hitPoint(host,crystal.sid)){ // 벌프가 결정 위에 서서 가리면, 벌프를 골라 옆 땅으로 실제 이동시킨 뒤 다음 시도에서 줍는다.
   const at=await hostCarrier(host,prepared.sid,owner),[dx,dy]=[[0,3],[3,0],[0,-3],[-3,0]][attempt],ground={x:at.x+dx,y:at.y+dy};stages.push({name:'pickup-uncover',attempt,from:{x:at.x,y:at.y},ground});
   if(dnActor){const u=await dnPoint(prepared.sid),camera=(await dnCarrier(dn,prepared.sid,owner,1)).camera;dnSend(dn,'5\tclick\tscreen:'+u.x+','+u.y);await sleep(1500);const gx=Math.round(ground.x*16-camera[0]+8),gy=Math.round(ground.y*11-camera[1]+5);dnSend(dn,'5\tpointer\t0,'+gx+','+gy,'10\tclick\tscreen:'+gx+','+gy);}
   else{const u=await hitOffset(host,prepared.sid);await hostMouse(host,u.hit);await sleep(800);const g=await host.page.evaluate(p=>window.netstorm._clientGameplay.camera().snapshot().project(p.x,p.y),ground);await hostMouse(host,{x:g.x+8,y:g.y+5});}
   await sleep(4000);continue;}
  if(dnActor){const u=await dnPoint(prepared.sid),g=await dnPoint(crystal.sid);stages.push({name:'pickup-dn',attempt,unit:u,goal:g});dnSend(dn,'5\tclick\tscreen:'+u.x+','+u.y);await sleep(1500);dnSend(dn,'5\tpointer\t0,'+g.x+','+g.y,'10\tclick\tscreen:'+g.x+','+g.y);}
  else{const u=await hitOffset(host,prepared.sid);await hostMouse(host,u.hit);await until(()=>host.page.evaluate(sid=>window.netstorm._campaignWorld.selected()===sid,prepared.sid),10000,100);const g=await hitOffset(host,crystal.sid);assert.ok(g,'바닥 결정 화면 적중');await hostMouse(host,g.hit);}
  // 줍기가 서버 내용물에 반영될 때까지 최대 8초 확인하고, 되면 재시도를 끝낸다.
  const end=performance.now()+8000;let done=false;while(performance.now()<end&&!done){done=(await hostCarrier(host,prepared.sid,owner)).content>0;if(!done)await sleep(300);}if(done)break;}
 const picked=await same('pickup',c=>c.content>0&&c.kind===154&&!c.crystals.some(item=>item.sid===crystal.sid));assert.equal(picked.sp,loaded.sp,'Pickup의 SP 보존');
 await drop('second-drop');const final=await same('second-drop',c=>c.content===0&&c.crystals.length>picked.crystals.length);assert.equal(final.sp,loaded.sp,'두 번째 Drop의 SP 보존');
 await dnSnap(dn,'carrier-'+tag+'-after');await host.page.screenshot({path:path.join(host.directory,'carrier-'+tag+'-after.png')});assert.equal(dn.exitCode,null,'벌프 검사 뒤 DN 생존');
}
// R6-02(2026-12-24 DN 2.430): elecpj 서버가 시험 준비로 사제에 치유 주문(TYPE 116, 플래그 1)을 붙이고, 소유자 창의 실제 우클릭 메뉴 Cast 행(0x0300011a)으로 시전해 서버의 주문 객체 생성·SP 차감·내용물 반납을 본다. 먼저 elecpj 자기 사제로 Cast 행 번호를 재고, DN 사제는 그 번호를 DN 자동 입력 "#row:N"으로 누른다.
async function spellCross(host,dn,state){
 const dnOwner=state.owner===1?2:1,stages=[];report.spell={stages};
 const look=owner=>host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),sid=s.findPriestParticipation(owner),first=s.core().pool.layout.serverFirst;return{sid,content:s.priests().carrier.findContained(sid,1,116,0),sp:s.sp(owner),spells:s.world().objects().filter(o=>o.sid>=first&&o.object.type===116).map(o=>o.sid)};},owner);
 const give=owner=>host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),sid=s.findPriestParticipation(owner);return{content:s.createContained(sid,116,0,1,0,0),cost:s.hitPoints().typeCostUnits(116)};},owner);
 // 1) elecpj 자기 사제: Cast 행 번호를 재고 실제로 시전한다.
 await viewRemotePriest(host,state.owner);let me=await look(state.owner);const mine=await give(state.owner);await until(async()=>(await look(state.owner)).content>0,10000,200);
 const point=await hitPoint(host,me.sid);assert.ok(point,'elecpj 사제 화면 적중');const rows=(await measureMenu(host,me.sid,point,[0]))[0].rows,castRow=rows.findIndex(r=>r.command===0x0300011a);assert.ok(castRow>=0,'사제 메뉴 Cast 행: '+JSON.stringify(rows.map(r=>r.command)));
 const before=await look(state.owner);await measureMenu(host,me.sid,point,[castRow],{click:true});
 const hostSeen=new Set();await until(async()=>{const now=await look(state.owner);now.spells.forEach(v=>hostSeen.add(v));return now.sp===before.sp-mine.cost&&hostSeen.size>before.spells.length;},15000,200).catch(async error=>{stages.push({name:'host-cast-failure',castRow,cost:mine.cost,before,now:await look(state.owner),seen:[...hostSeen]});await host.page.screenshot({path:path.join(host.directory,'spell-host-failure.png')});throw error;});stages.push({name:'host-cast',castRow,cost:mine.cost,before,after:await look(state.owner),seen:[...hostSeen]}); // 시전 중에는 내용물이 남을 수 있어 SP 차감과 서버 주문 객체 출현으로 본다(E2930 castPreparedSpell과 같은 판정).
 // 2) DN 사제: 같은 준비 뒤 DN 실제 우클릭 → "#row:castRow".
 await viewRemotePriest(host,dnOwner);const dnBefore0=await look(dnOwner);const theirs=await give(dnOwner);await until(async()=>(await look(dnOwner)).content>0,10000,200);const dnBefore=await look(dnOwner);
 for(let attempt=0;attempt<4;attempt+=1){ // 우클릭이 사제를 벗어나면 행이 없어 건너뛰므로 다시 시도한다.
  const o=await hitOffset(host,dnBefore.sid);assert.ok(o,'호스트 화면의 DN 사제 적중');const at=await host.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(sid),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{x:raw.getFloat32(14,true),y:raw.getFloat32(18,true)};},dnBefore.sid);
  const camera=(await dnCarrier(dn,dnBefore.sid,dnOwner,1))?.camera;assert.ok(camera,'DN 카메라 원점');const p={x:Math.round(at.x*16-camera[0]+o.dx),y:Math.round(at.y*11-camera[1]+o.dy+[0,-6,6,-12][attempt])};
  stages.push({name:'dn-right',attempt,...p});dnSend(dn,'5\tright\tscreen:'+p.x+','+p.y);await sleep(2500);await dnSnap(dn,'spell-menu-'+attempt);dnSend(dn,'2\tclick-if\t#row:'+castRow);await sleep(3000);
  const now=await look(dnOwner);if(now.sp<dnBefore.sp)break;dnSend(dn,'2\tesc');await sleep(800);}
 let dnAfter=null;const dnSeen=new Set();await until(async()=>{dnAfter=await look(dnOwner);dnAfter.spells.forEach(v=>dnSeen.add(v));return dnAfter.sp===dnBefore.sp-theirs.cost;},15000,200).catch(()=>{});
 stages.push({name:'dn-cast',cost:theirs.cost,before0:dnBefore0,before:dnBefore,after:dnAfter,seen:[...dnSeen],dnSp:(await dnCarrier(dn,dnBefore.sid,dnOwner,1))?.sp});
 assert.equal(dnAfter.sp,dnBefore.sp-theirs.cost,'DN 시전 SP 차감');assert.equal(dn.exitCode,null,'시전 뒤 DN 생존');
 await dnSnap(dn,'spell-after');await host.page.screenshot({path:path.join(host.directory,'spell-after.png')});
}
// 두 BMP의 지정 영역에서 달라진 픽셀의 경계 상자를 돌려준다. 없으면 null이다. (2026-12-23 E2983)
function bmpDiffBox(first,second,area){const read=file=>{const d=fs.readFileSync(file),off=d.readUInt32LE(10),w=d.readInt32LE(18),h=d.readInt32LE(22),bpp=d.readUInt16LE(28)/8,stride=Math.ceil(w*bpp/4)*4;return(x,y)=>{const row=h>0?h-1-y:y,i=off+row*stride+x*bpp;return d[i]|(d[i+1]<<8)|(d[i+2]<<16);};},a=read(first),b=read(second);let box=null;for(let y=area.top;y<area.bottom;y+=1)for(let x=area.left;x<area.right;x+=1)if(a(x,y)!==b(x,y)){box=box?{left:Math.min(box.left,x),top:Math.min(box.top,y),right:Math.max(box.right,x),bottom:Math.max(box.bottom,y)}:{left:x,top:y,right:x,bottom:y};}return box;}
// BMP의 지정 화면 영역에서 빨간 화소 수를 세어 배치 불가 표시를 판정하는 함수다.
function bmpRed(file){const d=fs.readFileSync(file),off=d.readUInt32LE(10),w=d.readInt32LE(18),h=Math.abs(d.readInt32LE(22)),bpp=d.readUInt16LE(28)/8,stride=Math.ceil(w*bpp/4)*4;let n=0;for(let y=30;y<590;y+=2)for(let x=90;x<800;x+=2){const row=d.readInt32LE(22)>0?h-1-y:y,i=off+row*stride+x*bpp,b=d[i],g=d[i+1],r=d[i+2];if(r>200&&g<40&&b<40)n++;}return n;}

try{
 // 서로 다른 빈 포트 세 개를 모은다.
 const selected=new Set();while(selected.size<3)selected.add(await choosePort());
 // 모은 포트를 대기실, elecpj 게임, DN 게임 포트로 나눠 기록한다.
 const [port,elecGamePort,dnGamePort]=[...selected];report.ports={port,elecGamePort,dnGamePort};
 elecHost:if(role==='elec-host'){ // 시작 전 상실 사례는 판정 뒤 break elecHost로 나머지 전투 흐름을 건너뛴다.
  // elecpj 방장 앱을 띄운다.
  const host=await launch('Host',port);
  await host.page.evaluate((value)=>{const current=window.netstorm;current._gameData.setInt('gameServerPort',value);current._interpretClientStateOptions();if(current._clientGameplay.gameServerPort().value!==value)throw new Error('LAN 게임 포트 해석 불일치');},elecGamePort);
  await connect(host);await click(host.page,'Host Local Battle');await until(async()=>Boolean((await lobbyState(host.page)).participants.length));await observe(host,'host-lobby');
  // DN 참가자를 로컬 서버 설정으로 띄운다.
  const dn=dnStart('DnPeer',['--test-peer-port',String(elecGamePort),'--set','passedDiags=1;WelcomeGiven=1;gameServerPort='+dnGamePort+';lanLobbyPort='+port+';lanServerAddress=127.0.0.1'],path.join(output,'dn-follow.txt'));
  await sleep(14000);dnSend(dn,'5\tesc','30\tesc');await sleep(3000);await dnSnap(dn,'dn-menu');
  dnSend(dn,'5\tclick\tscreen:362,264');await sleep(3000);
  if(process.env.CROSS_SEED_FORT)dnSend(dn,'40\tclick\tscreen:40,579'); // 시드 Fort가 있으면 Multiplayer가 이름 창 없이 Fort로 들어가므로 이름 입력·OK를 건너뛴다(그대로 두면 Fort 안 클릭이 된다).
  else dnSend(dn,'5\ttext\tdnguest','20\tclick\tscreen:370,335','40\tclick\tscreen:40,579');
  await sleep(4000);await dnSnap(dn,'dn-lan');
  dnSend(dn,'5\tclick\t#row:1');
  if(dnMod!==elecMod){await sleep(5000);await dnSnap(dn,'dn-refused');report.refused=await lobbyState(host.page);await host.page.screenshot({path:path.join(host.directory,'refused.png')});assert.equal(report.refused.participants.length,1,'모드가 다른 DN 참가자 거부');assert.equal(dn.exitCode,null,'거부 뒤 DN 생존');dnSend(dn,'3\tquit');await until(()=>dn.exitCode!==null,30000,200);report.dnExit=dn.exitCode;await quit(host);break elecHost;} // 모드가 다르면 대기실에서 거부한다. (2026-12-25)
  await until(async()=>(await lobbyState(host.page)).participants.length===2,60000,250);await observe(host,'two-player-host');await dnSnap(dn,'dn-lobby');
  if(process.env.CROSS_PRESTART_LOSS==='1'){ // DN-CP1526-1-02(2026-12-24 DN 2.419): 방장이 Start를 누른 직후(시작 완료 전) 강제 종료되면 DN이 부분 적재 복구 파일을 쓰지 않고 기존 사용자 자료(Fort·저장)를 보존하는지 본다.
   // 시작 전 상실 사례에서 비교할 DN의 Fort 핵심 자료와 사용자 파일 해시를 남기고 Start를 누른다.
   const fortPath=path.join(dn.user,'CustomMaps','D','MyOnlineGame.fort'),coreBefore=fortCore(fortPath);const before=userFiles(dn.user);await click(host.page,'Start Battle');await sleep(Number(process.env.CROSS_PRESTART_DELAY||900));
   assert.equal(host.child.kill(),true);host.exitResult=await host.exit;host.intentionalTermination=true;report.stages.push({name:'host-killed-before-start',time:Date.now()});
   // DN이 상실을 처리할 시간을 두고 화면을 남긴 뒤 사용자 파일 해시를 다시 읽는다.
   await sleep(25000);await dnSnap(dn,'dn-after-loss');await sleep(5000);await dnSnap(dn,'dn-after-loss-2');const after=userFiles(dn.user);
   // 전후 해시를 비교해 바뀐 파일 목록을 구하고 Fort 핵심 자료를 다시 읽는다.
   const changed=[...new Set([...Object.keys(before),...Object.keys(after)])].filter(file=>before[file]!==after[file]),coreAfter=fortCore(fortPath);report.prestartLoss={before,after,changed,coreBefore,coreAfter,dnExit:dn.exitCode};
   assert.equal(dn.exitCode,null,'DN 생존');assert.ok(!changed.some(file=>/state\.dat$/iu.test(file)),'시작 전 상실 뒤 복구 파일 생성·변경 없음: '+changed.join(','));assert.equal(coreAfter,coreBefore,'현재 Fort 통계(CoreData 앞10BYTE) 보존');
   break elecHost;
  }
  if(process.env.CROSS_DN_TYPE_AT_START==='1'){dnSend(dn,'5\tkey\tenter','10\ttext\tdntyping');await sleep(1500);await dnSnap(dn,'dn-typing-before-start');} // NB12(DN-MP-12, 2026-12-24): DN이 대기실 채팅 줄에 입력하던 중 방장이 전투를 시작해도 DN이 곧바로 나가지 않아야 한다.
  await click(host.page,'Start Battle');
  if(process.env.CROSS_DN_START_SHOTS==='1'){for(let shot=0;shot<24;shot+=1){await dnSnap(dn,`dn-start-${String(shot).padStart(2,'0')}`);await sleep(250);}} // DN-MP-03-02(2026-12-24 DN 2.421): 일반 시작 직후 DN 진행 안내를 촘촘히 남긴다.
  // 방장이 전투 준비 상태(State 14)가 될 때까지 기다린다.
  let state=null;await until(async()=>{state=await battleState(host.page);return state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting&&state.owner>0;},90000,250);
  report.stages.push({app:'Host',name:'battle-ready-host',...state});await host.page.screenshot({path:path.join(host.directory,'battle.png')});
  await sleep(8000);await dnSnap(dn,'dn-battle');await host.page.screenshot({path:path.join(host.directory,'battle-later.png')});if(dnMod)await checkMods(host,dn);
  if(process.env.CROSS_CHAT==='1'){ // 양쪽에서 채팅 한 줄씩 보내고 상대 화면을 본다. elecpj 글자는 GameAgentHost처럼 IME 조합 사건으로 넣는다.
   // elecpj 화면에 IME 조합 사건(입력 불가면 키 입력)으로 글자를 넣는 함수다.
   const compose=text=>host.page.evaluate(text=>{ /* global CompositionEvent */ const c=window.netstorm.canvas;c.focus();if(window.netstorm._clientNativeInputEnabled){c.dispatchEvent(new CompositionEvent('compositionstart',{bubbles:true}));c.dispatchEvent(new CompositionEvent('compositionend',{bubbles:true,data:text}));return 'ime';}return 'keys';},text);
   await host.page.bringToFront();report.chatMode=await compose('');await host.page.keyboard.press('Enter');await sleep(2000);await host.page.keyboard.type('elecpjhello',{delay:80});await sleep(800);await host.page.screenshot({path:path.join(host.directory,'chat-typed.png')});await host.page.keyboard.press('Enter');await sleep(1500);
   dnSend(dn,'5\tkey\tenter');await sleep(3000);dnSend(dn,'5\ttext\tdnhello');await sleep(2000);await dnSnap(dn,'dn-chat-typed');dnSend(dn,'5\tkey\tenter');await sleep(3000);
   await dnSnap(dn,'dn-chat');await host.page.screenshot({path:path.join(host.directory,'chat.png')});
  }
  if(process.env.CROSS_DN_BUILD==='1'){ // elecpj 서버 아래에서 DN 참가자가 바람 신전을 짓고 elecpj 월드에 DN 소유 서버 SID 신전이 생기는지 본다.
   // DN 참가자의 소유자 번호로, 방장 소유자가 1이면 2이고 아니면 1이다.
   const dnOwner=state.owner===1?2:1;
   // 서버 SID를 가진 지정 소유자의 바람 신전(TYPE 123)과 건설 중 여부를 읽는 함수다.
   const temples=()=>host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),pool=s.core().pool,first=pool.layout.serverFirst;return s.world().objects().filter(({sid,object})=>sid>=first&&object.type===123&&object.owner===owner).map(({sid,object})=>({sid,x:object.x,y:object.y,building:Boolean(pool.slot(sid)[40]&1)}));},dnOwner);
   const before=await temples();report.dnPriestStart=await host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(s.findPriestParticipation(owner)),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{x:raw.getFloat32(14,true),y:raw.getFloat32(18,true)};},dnOwner); // DN 화면 (408,296)에 있던 사제의 월드 위치다(이후 DN 화면 좌표 환산 기준).
   dnSend(dn,'5\tright\tscreen:408,296','20\tclick\tscreen:460,319','20\tclick\tscreen:635,319','20\tclick\tscreen:670,323');await sleep(3000);
   // 고정 후보를 차례로 가리켜 DN에서 불가 표시가 없는 자리에 신전을 놓는다.
   let placed=null;for(const [x,y] of [[520,390],[300,250],[520,240],[300,380],[560,320],[260,320],[410,440],[420,190]]){dnSend(dn,'5\tpointer\t0,'+x+','+y,'5\tpointer\t0,'+(x+2)+','+(y+2));await sleep(1500);const f=path.join(dn.dir,'cand.bmp');if(fs.existsSync(f))fs.rmSync(f);await dnSnap(dn,'cand');const red=bmpRed(f);report.stages.push({name:'dn-candidate',x,y,red});if(red<20){dnSend(dn,'5\tclick\tscreen:'+(x+2)+','+(y+2));placed={x,y};break;}}
   if(!placed)placed=await dnPlace(dn,{x:408,y:296},'temple'); // 고정 후보가 모두 막히면 사제 주변 고리로 찾는다(섬 배치가 실행마다 다름, 2026-12-23 E2983).
   // DN이 놓은 신전이 elecpj 월드에 생길 때까지 기다린다.
   assert.ok(placed,'DN 신전 배치 위치');let after=[];await until(async()=>{after=await temples();return after.length>before.length;},30000,500);
   // DN-CP1529-1-02(2026-12-24 DN 2.418): 건설 중 같은 서버 SID 신전의 HP를 elecpj 서버(raw+26 DWORD)와 DN session-dump 슬롯에서 함께 표본으로 남긴다. 표본 시각은 한 프레임 안팎 어긋날 수 있다.
   const newSid=after.find(t=>!before.some(b=>b.sid===t.sid))?.sid,hpSamples=[],dnHp=sid=>dnSlotHp(dn,sid),hostHp=sid=>hostSlotHp(host,sid);
   // 완공까지 1초마다 elecpj와 DN의 신전 HP를 표본으로 남긴다.
   let done=null;await until(async()=>{if(newSid){const h=await hostHp(newSid),d=await dnHp(newSid);if(d)hpSamples.push({host:h.hp,hostBuilding:h.building,dn:d.hp,dnBuilding:d.building});}const list=await temples();done=list.find(t=>!t.building);return Boolean(done);},120000,1000);
   // 완공 뒤 elecpj 서버와 DN의 신전 HP가 같은지 확인한다.
   if(newSid){await new Promise(r=>setTimeout(r,1500));const h=await hostHp(newSid),d=await dnHp(newSid);report.dnBuildHp={sid:newSid,samples:hpSamples,final:{host:h,dn:d}};assert.ok(d&&h.hp===d.hp,'완공 뒤 elecpj 서버·DN HP 일치: '+JSON.stringify({h,d}));}
   report.dnBuild={before,after,done,hostSpOfDn:await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),dnOwner)};await dnSnap(dn,'dn-after-build');
  }
  if(process.env.CROSS_DN_BUILD==='1'&&process.env.CROSS_DN_WORKSHOP==='1')await dnWorkshopProduction(host,dn,state);
  if(process.env.CROSS_ACID_HOST==='1'){ // NB15(DN-MP-12, 2026-12-24): elecpj 방장이 Rain 기술(145·76)을 배워 Rain 신전·워크샾에서 발전기·애시드 바리케이드 두 개를 실제 생산·배치하고, DN 참가자 덤프에서 같은 SID 바리케이드의 그림 프레임이 바뀌는지(원격 회전) 본다. NETSTORM_LAN_TEST_ACID=1과 함께 쓴다.
   // elecpj 방장에게 Rain 기술(145·76)을 배우게 한다.
   const owner=state.owner;await host.page.evaluate(types=>{const s=window.netstorm._campaignWorld.session();for(const type of types)s.learnNewTechnology(type);},[145,76]);
   await sleep(1500);await host.page.bringToFront();for(let n=0;n<6;n+=1){const open=await host.page.evaluate(()=>Boolean(window.netstorm._mainMenu.dialog));report.stages.push({name:'acid-tech-dialog',n,open});if(!open)break;await host.page.keyboard.press('Enter');await sleep(800);} // 기술 습득 안내 창을 닫는다.
   for(let n=0;n<3;n+=1){dnSend(dn,'5\tkey\tf9');await sleep(1500);dnSend(dn,'5\tclick\tscreen:400,290');await sleep(1500);dnSend(dn,'5\tclick\tscreen:540,358');await sleep(1500);dnSend(dn,'5\tclick\tscreen:650,377');await sleep(3000);} // DN 참가자가 F9 → 방장 → Send Money → 금액으로 세 번 송금해 생산 자금을 댄다(CROSS_MONEY와 같은 DN 좌표).
   report.acidSp=await host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),owner);
   // Rain 신전과 워크샾을 짓는다.
   await buildAltar(host,host,owner,'temple');const workshop=await buildAltar(host,host,owner,'workshop');
   // 워크샾에서 Rain 제네레이터를 생산해 배치한다.
   const generatorType=await produceFromWorkshop(host,workshop,owner,'rainBattery');const generator=await placeProduction(host,host,owner,generatorType);
   // 애시드 바리케이드 두 개를 생산해 배치한다.
   const fenceType=await produceFromWorkshop(host,workshop,owner,'rainFence');const first=await placeProduction(host,host,owner,fenceType),second=await placeProduction(host,host,owner,fenceType,first);
   // 지정 객체의 현재 그림 프레임을 읽는 함수다.
   const frameOf=sid=>host.page.evaluate(sid=>window.netstorm._campaignWorld.session().world().objects().find(e=>e.sid===sid)?.object.frame??null,sid);
   // 바리케이드별로 elecpj 프레임과 DN 슬롯 바이트를 모을 저장소다.
   const hostFrames={[first.sid]:new Set(),[second.sid]:new Set()},dnBytes={[first.sid]:[],[second.sid]:[]};
   for(let round=0;round<20;round+=1){ // 약 20초 동안 elecpj 프레임과 DN 슬롯 바이트를 함께 표본한다.
    // 두 바리케이드의 elecpj 프레임을 모으고 DN 덤프에서 같은 SID 슬롯 줄을 읽는다.
    for(const sid of [first.sid,second.sid]){hostFrames[sid].add(await frameOf(sid));await dnCarrier(dn,sid,owner,1);const file=fs.readdirSync(dn.dir).filter(f=>f.startsWith('carrier-')&&f.endsWith('.tsv')).sort((a,b)=>fs.statSync(path.join(dn.dir,a)).mtimeMs-fs.statSync(path.join(dn.dir,b)).mtimeMs).at(-1);const line=fs.readFileSync(path.join(dn.dir,file),'utf8').split(/\r?\n/u).find(l=>l.startsWith('slot\t'+sid+'\t'));dnBytes[sid].push(line?line.split('\t')[2]:null);}
    await sleep(700);}
   // 표본 16진 문자열들에서 값이 바뀐 바이트 위치와 값 종류 수를 구하는 함수다.
   const changing=seq=>{const pos=new Map();const s=seq.filter(Boolean);for(const a of s)for(let i=0;i<a.length;i+=2){const k=i/2,v=a.slice(i,i+2);if(!pos.has(k))pos.set(k,new Set());pos.get(k).add(v);}return [...pos].filter(([,v])=>v.size>1).map(([k,v])=>({byte:k,values:v.size}));};
   report.acid={generator,first,second,hostFrames:Object.fromEntries(Object.entries(hostFrames).map(([k,v])=>[k,[...v]])),dnChanging:Object.fromEntries(Object.entries(dnBytes).map(([k,v])=>[k,changing(v)])),dnSamples:Object.fromEntries(Object.entries(dnBytes).map(([k,v])=>[k,v.filter(Boolean).length]))};
   await dnSnap(dn,'acid-dn');await host.page.screenshot({path:path.join(host.directory,'acid-host.png')});assert.equal(dn.exitCode,null,'애시드 관찰 뒤 DN 생존');
  }
 // elecpj 서버 아래 DN 참가자의 워크샾 건설·생산·배치. (EL-9-87·DN-MP-02-03)
  if(process.env.CROSS_SACRIFICE==='1')await sacrificeCross(host,dn,state.owner); // EL-CP1564-1(2026-12-25 E3017): 준비한 제단에 실제 입력으로 사제를 바친다.
  if(process.env.CROSS_DN_SPELL==='1')await spellCross(host,dn,state); // R6-02(2.430): DN 사제 주문 Cast의 실제 창 확인.
  if(process.env.CROSS_DN_CARRIER==='1'){ // DN-CP1522-1-02(2026-12-24 DN 2.427): 호스트 소유(elecpj 입력·DN 관측)와 DN 소유(DN 입력·elecpj 서버 처리) 벌프의 Drop→Pickup→Drop.
   report.carrierDnOwner=state.owner===1?2:1;if(!report.dnPriestStart)report.dnPriestStart=await host.page.evaluate(owner=>{const s=window.netstorm._campaignWorld.session(),slot=s.core().pool.slot(s.findPriestParticipation(owner)),raw=new DataView(slot.buffer,slot.byteOffset,slot.byteLength);return{x:raw.getFloat32(14,true),y:raw.getFloat32(18,true)};},report.carrierDnOwner); // 아직 움직이지 않은 DN 사제의 시작 위치다.
   await carrierCross(host,dn,state.owner,false);await carrierCross(host,dn,report.carrierDnOwner,true);
  }
  if(process.env.CROSS_MONEY==='1'){ // elecpj 호스트가 게임 메뉴 Players → DN 참가자 → 송금을 누르고 양쪽 SP를 본다.
   // 지정 소유자의 SP를 읽는 함수다.
   const sp=o=>host.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),o);const dnOwner=state.owner===1?2:1;
   // 송금 전 양쪽 SP를 elecpj에서 읽어 둔다.
   const before={host:await sp(state.owner),dnOnHost:await sp(dnOwner)};
   await host.page.bringToFront();await host.page.locator('[data-netstorm="game-menu-button"]').click();
   // 게임 메뉴 바의 토큰과 항목 이름을 읽는다.
   const bar=await host.page.evaluate(()=>{const m=window.netstorm._campaignProduction.ui.gameMenu();return{token:m.token(),rows:m.labels(m.token())};});
   // Players 하위 메뉴를 열고 항목 이름을 읽는다.
   const players=await clickGameMenuRow(host.page,bar.token,bar.rows.indexOf('Players'));const labels=await host.page.evaluate(t=>window.netstorm._campaignProduction.ui.gameMenu().labels(t),players);
   // DN 참가자(dnguest) 행을 찾아 누른다.
   const dnRow=labels.findIndex(v=>v.includes('dnguest'));report.money={labels};await clickGameMenuRow(host.page,players,dnRow);
   await sleep(800);
   // 열려 있는 메뉴들의 행 수와 하위 메뉴 구성을 읽는다.
   const popup=await host.page.evaluate(()=>{const root=window.netstorm._clientGump,out=[];for(const t of root.createState().entries){const n=t&&root.node(t);if(n?.items&&n.itemCount)out.push({token:t,count:n.itemCount,name:n.constructor?.name,command:n.command,object:n.object,children:n.items.slice(0,n.itemCount).map(i=>i.childId?1:0)});}return out;});
   // Send Money 하위를 가진 7행 플레이어 메뉴를 골라낸다.
   report.money.menus=popup;const target=popup.filter(m=>m.count===7&&m.children[4]===1&&m.children.reduce((a,c)=>a+c,0)===1).at(-1);assert.ok(target,'플레이어 창 메뉴(7행, Send Money 하위)');
   // 송금 금액 하위 메뉴를 열고 화면을 남긴다.
   const amounts=await clickPriestMenuRow(host.page,target.token,4);assert.ok(amounts,'송금 금액 하위 메뉴');await host.page.screenshot({path:path.join(host.directory,'money-amounts.png')});
   report.money.amountCount=await host.page.evaluate(t=>window.netstorm._clientGump.node(t).itemCount,amounts);await clickPriestMenuRow(host.page,amounts,0);
   await sleep(4000);report.money.after={host:await sp(state.owner),dnOnHost:await sp(dnOwner)};report.money.before=before;await dnSnap(dn,'dn-after-money');await host.page.screenshot({path:path.join(host.directory,'after-money.png')});
   // DN 참가자가 F9 플레이어 목록 → 호스트 → Send Money → Send 700을 누른다(800×600 좌표, DN끼리 확인한 위치).
   dnSend(dn,'5\tkey\tf9');await sleep(1500);dnSend(dn,'5\tclick\tscreen:400,290');await sleep(1500);await dnSnap(dn,'dn-money-popup');dnSend(dn,'5\tclick\tscreen:540,358');await sleep(1500);await dnSnap(dn,'dn-money-amounts');dnSend(dn,'5\tclick\tscreen:650,377');
   await sleep(4000);report.money.afterDn={host:await sp(state.owner),dnOnHost:await sp(dnOwner)};await dnSnap(dn,'dn-after-money2');await host.page.screenshot({path:path.join(host.directory,'after-money2.png')});
  }
  if(process.env.CROSS_BUILD==='1'){ // elecpj 호스트가 신전을 짓고 DN 참가자 월드에 같은 SID·TYPE·좌표가 생기는지 본다.
   // elecpj 방장이 신전을 짓는다.
   const built=await buildAltar(host,host,state.owner,'temple');
   // 지은 신전의 슬롯에서 TYPE과 좌표를 읽는다.
   const local=await host.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session().core().pool.slot(sid),v=new DataView(s.buffer,s.byteOffset,s.byteLength);return{type:s[10],x:v.getFloat32(14,true),y:v.getFloat32(18,true)};},built.sid);
   await sleep(4000);report.crossBuild={sid:built.sid,local};await dnSnap(dn,'dn-after-build');
   // DN 미니맵(좌하단 80×80이 256칸 지도)을 눌러 호스트 신전 칸으로 화면을 옮겨 본다.
   for(const [name,dx,dy] of [['mm-a',0,0]]){const mx=Math.round(local.x*80/256)+dx,my=520+Math.round(local.y*80/256)+dy;dnSend(dn,'5\tclick\tscreen:'+mx+','+my);await sleep(2500);await dnSnap(dn,'dn-view-'+name);report.crossBuild.minimap={mx,my};}
  }
  // elecpj의 플레이어 기록에서 사용 중인 소유자의 플래그와 이름을 읽는다.
  report.hostPlayers=await host.page.evaluate(()=>{const rows=window.netstorm._clientPlayers.records(),out=[];for(let o=1;o<9;o++){const r=rows.subarray(o*180,o*180+180),v=new DataView(r.buffer,r.byteOffset,180);const end=r.indexOf(0,8);out.push({owner:o,flags:v.getUint32(0x50,true),sub:v.getUint32(0x2c,true),name:String.fromCharCode(...r.subarray(8,end<0?40:Math.min(end,40)))});}return out.filter(x=>x.flags);});
  if(process.env.CROSS_TAKEOVER==='1'){
   const file=path.join(host.user,'Saves','!state.dat');await until(()=>fs.existsSync(file)&&fs.statSync(file).size===976,60000,250);await sleep(12000); // 정기 복구 저장이 한 번 더 지나도록 기다린다.
   const original=await takeoverState(host.page);report.stages.push({name:'cross-original-host',...original});
   assert.equal(host.child.kill(),true);host.exitResult=await host.exit;host.intentionalTermination=true;
   await until(()=>{try{process.kill(host.pid,0);return false;}catch(error){return error.code==='ESRCH';}},10000,50);
   await sleep(15000);report.dnAliveAfterKill=dn.exitCode===null;await dnSnap(dn,'dn-after-host-kill');assert.equal(dn.exitCode,null,'DN 참가자 인수 중 종료');
   // 같은 사용자 자료로 호스트를 다시 띄우고 복구 질문에 Yes를 누른다.
   const resumed=await launch('Host',port,true);await click(resumed.page,'Yes');
   // 인수 복구 중 바뀐 전투 상태를 차례로 담는 목록이다.
   const history=[];
   try{await until(async()=>{const value=await battleState(resumed.page);if(JSON.stringify(history.at(-1))!==JSON.stringify(value))history.push(value);return value.phase===14&&value.next===0&&value.loaded&&value.ready&&!value.connecting;},120000,200);}
   catch(error){report.stages.push({name:'cross-resume-failure',history});await resumed.page.screenshot({path:path.join(resumed.directory,'resume-failure.png')});await dnSnap(dn,'dn-resume-failure');throw error;}
   // 복구 뒤 5초 지난 상태를 읽어 보고서에 남긴다.
   await sleep(5000);const restored=await takeoverState(resumed.page);report.stages.push({app:resumed.name,name:'cross-resume-ready',history,restored});
   assert.equal(restored.owner,original.owner);assert.equal(restored.sp,original.sp);assert.equal(restored.role,'LanClient');
   await resumed.page.screenshot({path:path.join(resumed.directory,'resume-ready.png')});await dnSnap(dn,'dn-after-resume');
   report.dnAlive=dn.exitCode===null;dnSend(dn,'3\tquit');await until(()=>dn.exitCode!==null,30000,200);report.dnExit=dn.exitCode;await quit(resumed);
  }else{report.dnAlive=dn.exitCode===null;dnSend(dn,'3\tquit');await until(()=>dn.exitCode!==null,30000,200);report.dnExit=dn.exitCode;await quit(host);}
 }
 if(role==='dn-host'){
  // DN을 방장으로 로컬 서버 설정과 함께 띄운다.
  const dn=dnStart('DnHost',['--set','passedDiags=1;WelcomeGiven=1;gameServerPort='+dnGamePort+';lanLobbyPort='+port+';lanServerAddress=127.0.0.1'],path.join(output,'dn-follow.txt'));
  await sleep(14000);dnSend(dn,'5\tesc','30\tesc');await sleep(3000);await dnSnap(dn,'dn-menu');
  dnSend(dn,'5\tclick\tscreen:362,264');await sleep(3000);dnSend(dn,'5\ttext\tdnhost','20\tclick\tscreen:370,335','40\tclick\tscreen:40,579');await sleep(4000);await dnSnap(dn,'dn-lan');
  dnSend(dn,'5\tclick\t#row:0');await sleep(3000);await dnSnap(dn,'dn-hosting');
  // DN 방장에 접속할 elecpj 참가자 앱을 띄운다.
  const peer=await launch('Peer',port);
  await peer.page.evaluate((value)=>{const current=window.netstorm;current._gameData.setInt('gameServerPort',value);current._interpretClientStateOptions();if(current._clientGameplay.gameServerPort().value!==value)throw new Error('LAN 게임 포트 해석 불일치');},elecGamePort);
  await connect(peer);await click(peer.page,'Join Local Battle');
  await until(async()=>(await lobbyState(peer.page)).participants.length===2,60000,250);await observe(peer,'two-player-peer');await dnSnap(dn,'dn-lobby');
  dnSend(dn,'5\tclick\tStart Battle');
  // 참가자가 전투 준비 상태(State 14)가 될 때까지 기다린다.
  let state=null;await until(async()=>{state=await battleState(peer.page);return state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting&&state.owner>0;},90000,250);
  report.stages.push({app:'Peer',name:'battle-ready-peer',...state});
  await sleep(8000);await dnSnap(dn,'dn-battle');await peer.page.screenshot({path:path.join(peer.directory,'battle-later.png')});if(dnMod)await checkMods(peer,dn);
  if(process.env.CROSS_BUILD==='1'){ // DN 호스트가 바람 신전을 짓고 elecpj 참가자 월드에 DN 소유 신전이 생기는지 본다.
   // 지정 소유자의 신전(TYPE 120~123) 객체를 슬롯에서 읽는 함수다.
   const temples=()=>peer.page.evaluate(owner=>{const pool=window.netstorm._campaignWorld.session().core().pool,out=[];for(let sid=5;sid<pool.capacity;sid++){const s=pool.slot(sid);if(s[11]&1)continue;const v=new DataView(s.buffer,s.byteOffset,s.byteLength);if(s[10]>=120&&s[10]<=123)out.push({sid,type:s[10],x:v.getFloat32(14,true),y:v.getFloat32(18,true)});}return out;},state.owner);
   // DN이 짓기 전의 DN 소유 신전 목록이다.
   const before=await temples();
   dnSend(dn,'5\tright\tscreen:408,296','20\tclick\tscreen:460,319','20\tclick\tscreen:635,319','20\tclick\tscreen:670,323');await sleep(3000);
   // 고정 후보를 차례로 가리켜 DN에서 불가 표시가 없는 자리에 신전을 놓는다.
   let placed=null;for(const [x,y] of [[520,390],[300,250],[520,240],[300,380],[560,320],[260,320],[410,440],[420,190]]){dnSend(dn,'5\tpointer\t0,'+x+','+y,'5\tpointer\t0,'+(x+2)+','+(y+2));await sleep(1500);const f=path.join(dn.dir,'cand.bmp');if(fs.existsSync(f))fs.rmSync(f);await dnSnap(dn,'cand');const red=bmpRed(f);report.stages.push({name:'dn-candidate',x,y,red});if(red<20){dnSend(dn,'5\tclick\tscreen:'+(x+2)+','+(y+2));placed={x,y};break;}}
   // DN이 놓은 신전이 elecpj 월드에 생길 때까지 기다린다.
   assert.ok(placed,'DN 신전 배치 위치');let after=[];await until(async()=>{after=await temples();return after.length>before.length;},30000,500);
   await sleep(15000);await dnSnap(dn,'dn-after-build');await peer.page.screenshot({path:path.join(peer.directory,'after-dn-build.png')});report.crossBuild={before,after};
   // elecpj 참가자도 신전을 짓는다. 서버는 DN이므로 완공·SP 차감은 DN 서버가 받아 되돌려 준 결과다.
   const peerTemple=await buildAltar(peer,peer,state.owner,'temple');const sp=await peer.page.evaluate(o=>window.netstorm._campaignWorld.session().sp(o),state.owner);
   report.crossBuild.peerTemple={...peerTemple,sp};await sleep(3000);await dnSnap(dn,'dn-after-peer-build');
  }
  if(process.env.CROSS_PRODUCE==='1'){ // DN 서버 아래에서 elecpj 참가자가 신전·워크샾을 짓고 유닛을 생산·배치한다(서버 SID로 완료돼야 한다).
   // elecpj 참가자가 신전과 워크샾을 짓고 유닛을 생산한다.
   await buildAltar(peer,peer,state.owner,'temple');const workshop=await buildAltar(peer,peer,state.owner,'workshop');const type=await produceFromWorkshop(peer,workshop,state.owner);
   await placeProduction(peer,peer,state.owner,type);report.produce={workshop,type,state:await buildingState(peer.page,state.owner,type)};await peer.page.screenshot({path:path.join(peer.directory,'produced.png')});await dnSnap(dn,'dn-after-produce');
  }
  if(process.env.CROSS_DN_GOLEM==='1'){ // R6-02(2026-12-24 DN 2.432): AI 없는 LAN에서 DN 서버가 test-object로 골렘(133)·간헐천(122)을 사제 곁에 만들고, DN 실제 좌클릭(골렘)→클릭(간헐천)으로 채집을 지시해 골렘이 결정(154)을 싣는지 본다.
   // DN 소유자 번호와, DN 출력에서 test-object가 만든 SID를 읽는 함수를 정한다.
   const dnOwner=state.owner===1?2:1;const stdoutSid=(type)=>{const out=fs.readdirSync(dn.dir).filter(f=>f.startsWith('stdout-')).map(f=>fs.readFileSync(path.join(dn.dir,f),'latin1')).join('\n');const m=[...out.matchAll(new RegExp('test-object\\t'+dnOwner+','+type+'[^\\t]*\\t\\d+\\t(\\d+)','gu'))].at(-1);return m?Number(m[1]):0;};
   // DN에게 골렘(133)을 만들게 하고 SID가 출력될 때까지 기다린다.
   dnSend(dn,'1\ttest-object\t'+dnOwner+',133,-3,0');let golem=0;await until(()=>{golem=stdoutSid(133);return Boolean(golem);},20000,300);
   // DN에게 간헐천(122)을 만들게 하고 SID가 출력될 때까지 기다린다.
   dnSend(dn,'1\ttest-object\t'+dnOwner+',122,-3,5'+(process.env.CROSS_DN_GEYSER_SP?','+process.env.CROSS_DN_GEYSER_SP:''));let geyser=0;await until(()=>{geyser=stdoutSid(122);return Boolean(geyser);},20000,300);
   await sleep(3000);await viewRemotePriest(peer,dnOwner);
   // DN 덤프에서 지정 SID의 위치, 카메라, 내용물 상태를 읽는 함수다.
   const read=async sid=>{const d=await dnCarrier(dn,sid,dnOwner,1);const file=fs.readdirSync(dn.dir).filter(f=>f.startsWith('carrier-')&&f.endsWith('.tsv')).sort((a,b)=>fs.statSync(path.join(dn.dir,a)).mtimeMs-fs.statSync(path.join(dn.dir,b)).mtimeMs).at(-1);const lines=fs.readFileSync(path.join(dn.dir,file),'utf8').split(/\r?\n/u);const slot=id=>{const l=lines.find(x=>x.startsWith('slot\t'+id+'\t'));return l?Buffer.from(l.split('\t')[2],'hex'):null;};const b=slot(sid);if(!b)return null;const child=b.readUInt16LE(6),c=child?slot(child):null;return{x:b.readFloatLE(14),y:b.readFloatLE(18),child,childKind:c?c.readUInt16LE(18):0,sp:d?.sp,camera:d?.camera};};
   // 객체의 DN 좌표를 화면 픽셀로 바꾸고 elecpj의 선택 적중 오프셋을 더하는 함수다.
   const screenOf=async(sid,fallbackDy)=>{const st=await read(sid);const o=await hitOffset(peer,sid).catch(()=>null);return{x:Math.round(st.x*16-st.camera[0]+(o?o.dx:0)),y:Math.round(st.y*11-st.camera[1]+(o?o.dy:fallbackDy)),hit:Boolean(o)};};
   // 채집 시험 단계 기록을 만들고 시작 시점의 골렘·간헐천 상태를 담는다.
   const stages=[];report.golem={golem,geyser,stages};stages.push({name:'start',golem:await read(golem),geyser:await read(geyser)});
   // 골렘 클릭과 간헐천 클릭을 결정이 실릴 때까지 최대 세 번 시도한다.
   for(let attempt=0;attempt<3;attempt+=1){
    // 골렘과 간헐천의 현재 화면 클릭 점을 구한다.
    const u=await screenOf(golem,-10),g=await screenOf(geyser,-6);stages.push({name:'click',attempt,u,g});
    dnSend(dn,'5\tclick\tscreen:'+u.x+','+u.y);await sleep(1500);dnSend(dn,'5\tpointer\t0,'+g.x+','+g.y,'10\tclick\tscreen:'+g.x+','+g.y);
    // 2초 간격으로 최대 10번 골렘을 읽어 결정(154)을 실었는지 확인한다.
    let loaded=false;for(let k=0;k<10&&!loaded;k+=1){await sleep(2000);const st=await read(golem);stages.push({name:'sample',attempt,k,...st});loaded=st?.childKind===154;}
    if(loaded)break;}
   await dnSnap(dn,'golem-after');report.golem.loaded=stages.some(s=>s.childKind===154);assert.equal(dn.exitCode,null,'골렘 지시 뒤 DN 생존');
  }
  if(process.env.CROSS_DN_MOVE_TYPE){ // R6-02(2026-12-24 DN 2.434): DN 서버가 test-object로 지정 TYPE(예: 146 비 벌룬)을 만들고, DN 실제 좌클릭(객체)→클릭(남쪽 6칸 땅)으로 이동을 지시해 좌표 변화를 본다.
   // DN 소유자, 시험 TYPE, DN 출력에서 만든 객체 SID를 읽는 함수를 정한다.
   const dnOwner=state.owner===1?2:1,type=Number(process.env.CROSS_DN_MOVE_TYPE);const outSid=()=>{const out=fs.readdirSync(dn.dir).filter(f=>f.startsWith('stdout-')).map(f=>fs.readFileSync(path.join(dn.dir,f),'latin1')).join('\n');const m=[...out.matchAll(new RegExp('test-object\\t'+dnOwner+','+type+'[^\\t]*\\t\\d+\\t(\\d+)','gu'))].at(-1);return m?Number(m[1]):0;};
   // DN에게 시험 TYPE 객체를 만들게 하고 SID가 나오면 화면을 그쪽으로 옮긴다.
   dnSend(dn,'1\ttest-object\t'+dnOwner+','+type);let sid=0;await until(()=>{sid=outSid();return Boolean(sid);},20000,300);await sleep(3000);await viewRemotePriest(peer,dnOwner);
   // DN 덤프에서 객체의 좌표, 카메라, 생존 여부를 읽는 함수다.
   const read=async()=>{const d=await dnCarrier(dn,sid,dnOwner,1);return{x:d?.x,y:d?.y,camera:d?.camera,alive:d?.alive};};
   // 객체의 시작 위치에서 클릭할 화면점과 남쪽 6칸 목적지 화면점을 구한다.
   const st0=await read(),o=await hitOffset(peer,sid).catch(()=>null);const u={x:Math.round(st0.x*16-st0.camera[0]+(o?o.dx:0)),y:Math.round(st0.y*11-st0.camera[1]+(o?o.dy:-10))},g={x:Math.round(st0.x*16-st0.camera[0]+8),y:Math.round((st0.y+6)*11-st0.camera[1]+5)};
   // 이동 시험 기록을 시작 상태로 만들어 보고서에 연결한다.
   const stages=[{name:'start',...st0,u,g,hit:Boolean(o)}];report.move={type,sid,stages};
   dnSend(dn,'5\tclick\tscreen:'+u.x+','+u.y);await sleep(1500);dnSend(dn,'5\tpointer\t0,'+g.x+','+g.y,'10\tclick\tscreen:'+g.x+','+g.y);
   // 2초 간격으로 10번 객체 위치를 표본한다.
   for(let k=0;k<10;k+=1){await sleep(2000);stages.push({name:'sample',k,...await read()});}
   await dnSnap(dn,'move-after');report.move.moved=stages.slice(1).some(s=>s.alive&&(Math.abs(s.x-st0.x)>0.5||Math.abs(s.y-st0.y)>0.5));assert.equal(dn.exitCode,null,'이동 지시 뒤 DN 생존');
  }
  if(process.env.CROSS_DN_OBJECTS){ // R6-02(2026-12-24 DN 2.431): DN 서버가 검사 전용 test-object로 지정 TYPE(예: 146 비 벌룬, 150 성장형 아이스 타워)을 만들고, 60초 동안 두 끝의 같은 SID 상태(TYPE·좌표·앞 48바이트)를 표본으로 남겨 정기 처리가 종료 없이 도는지 본다.
   // DN 소유자 번호를 정하고 시험 객체 기록 목록을 준비한다.
   const dnOwner=state.owner===1?2:1;report.objects=[];
   // elecpj 월드에 있는 SID의 슬롯 바이트를 16진 문자열로 읽고, 없으면 null인 함수다.
   const peerSlot=sid=>peer.page.evaluate(sid=>{const s=window.netstorm._campaignWorld.session(),pool=s.core().pool;if(!s.world().objects().some(o=>o.sid===sid))return null;return Array.from(pool.slot(sid),b=>b.toString(16).padStart(2,'0')).join('');},sid);
   for(const entry of process.env.CROSS_DN_OBJECTS.split(',')){const [type,dx,dy]=entry.split(':').map(Number); // "TYPE[:dx:dy]" 목록이다(2.435에서 오프셋 추가).
    // DN에게 지정 TYPE(오프셋 선택)의 객체를 만들게 한다.
    dnSend(dn,'1\ttest-object\t'+dnOwner+','+type+(Number.isFinite(dx)?','+dx+','+dy:''));let sid=0;
    await until(async()=>{const out=fs.readdirSync(dn.dir).filter(f=>f.startsWith('stdout-')).map(f=>fs.readFileSync(path.join(dn.dir,f),'latin1')).join('\n');const m=[...out.matchAll(new RegExp('test-object\\t'+dnOwner+','+type+'[^\\t]*\\t\\d+\\t(\\d+)','gu'))].at(-1);sid=m?Number(m[1]):0;return Boolean(sid);},30000,300); // DN이 표준 출력에 남긴 SID로 추적한다(만든 직후 다른 TYPE으로 바뀔 수 있음).
    // 5초 간격으로 12번 DN과 elecpj의 같은 SID 상태를 표본으로 모은다.
    const samples=[];for(let n=0;n<12;n+=1){await dnCarrier(dn,sid,dnOwner,1);const file=fs.readdirSync(dn.dir).filter(f=>f.startsWith('carrier-')&&f.endsWith('.tsv')).sort((a,b)=>fs.statSync(path.join(dn.dir,a)).mtimeMs-fs.statSync(path.join(dn.dir,b)).mtimeMs).at(-1);const line=fs.readFileSync(path.join(dn.dir,file),'utf8').split(/\r?\n/u).find(l=>l.startsWith('slot\t'+sid+'\t'));samples.push({t:n*5,dn:line?line.split('\t')[2]:null,peer:await peerSlot(sid)});await sleep(5000);}
    await dnSnap(dn,'object-'+type);report.objects.push({type,sid,samples,dnAlive:dn.exitCode===null});assert.equal(dn.exitCode,null,'시험 객체 '+type+' 뒤 DN 생존');
   }
  }
  if(process.env.CROSS_DN_CARRIER==='1'){ // DN-CP1522-1-03(2026-12-24 DN 2.428): DN 서버 아래 elecpj 소유(elecpj 입력)·DN 소유(DN 입력) 벌프의 Drop→Pickup→Drop.
   report.carrierDnOwner=state.owner===1?2:1;await carrierCross(peer,dn,state.owner,false,true);await carrierCross(peer,dn,report.carrierDnOwner,true,true);
  }
  if(process.env.CROSS_TAKEOVER==='1'){
   // DN의 복구 저장(!state.dat, 976바이트)이 생길 때까지 기다리고 한 번 더 저장될 시간을 둔다.
   const file=path.join(dn.user,'Saves','!state.dat');await until(()=>fs.existsSync(file)&&fs.statSync(file).size===976,60000,250);await sleep(12000);
   await peer.page.evaluate(()=>{window.__lanTakeoverWorld=window.netstorm._campaignWorld;});
   // DN을 중단하기 전 elecpj 참가자의 상태를 남긴다.
   const before=await takeoverState(peer.page);report.stages.push({name:'cross-peer-before',...before});
   dn.child.kill();await until(()=>dn.exitCode!==null,15000,100);report.dnKilled=dn.exitCode;
   // DN 중단 뒤 인수 과정의 상태 변화를 담는 목록과 마지막 상태다.
   const history=[];let after=null;
   try{await until(async()=>{const value=await takeoverState(peer.page);if(JSON.stringify(history.at(-1))!==JSON.stringify(value))history.push(value);after=value;return value.sameWorld&&value.phase===14&&value.next===0&&value.role==='LanHost'&&value.listener&&value.own9&&value.ready;},120000,200);}
   catch(error){report.stages.push({name:'cross-takeover-failure',history});throw error;}
   report.stages.push({name:'cross-takeover',history,after});await peer.page.screenshot({path:path.join(peer.directory,'takeover.png')});
   // DN 호스트를 같은 사용자 루트로 다시 띄운다. 넘겨받은 서버는 elecpj 참가자의 게임 포트에서 듣는다.
   const dn2=dnStart('DnHost',['--test-peer-port',String(elecGamePort),'--set','passedDiags=1;WelcomeGiven=1;startupStateCheck=1;gameServerPort='+dnGamePort+';lanLobbyPort='+port+';lanServerAddress=127.0.0.1'],path.join(output,'dn-follow2.txt'));
   await sleep(13000);await dnSnap(dn2,'dn-question');dnSend(dn2,'5\tclick\tscreen:375,342');
   if(process.env.CROSS_DN_START_SHOTS==='1'){for(let shot=0;shot<24;shot+=1){await dnSnap(dn2,`dn-reconnect-${String(shot).padStart(2,'0')}`);await sleep(250);}} // DN-MP-03-02(2026-12-24 DN 2.421): 저장 재접속 직후 DN 진행 안내를 촘촘히 남긴다.
   // elecpj의 플레이어 기록에서 사용 중인 소유자와 플래그를 읽는 함수다.
   const players=()=>peer.page.evaluate(()=>{const rows=window.netstorm._clientPlayers.records(),out=[];for(let o=1;o<9;o++){const v=new DataView(rows.buffer,rows.byteOffset+o*180,180);out.push({owner:o,flags:v.getUint32(0x50,true)});}return out.filter(x=>x.flags);});
   await sleep(20000);report.playersAfterResume=await players();await dnSnap(dn2,'dn-after-resume');await peer.page.screenshot({path:path.join(peer.directory,'after-dn-resume.png')});
   report.dn2Alive=dn2.exitCode===null;assert.equal(dn2.exitCode,null,'재접속한 DN 종료');
   dnSend(dn2,'3\tquit');await until(()=>dn2.exitCode!==null,30000,200);report.dnExit=dn2.exitCode;await quit(peer);
  }else{report.dnAlive=dn.exitCode===null;dnSend(dn,'3\tquit');await until(()=>dn.exitCode!==null,30000,200);report.dnExit=dn.exitCode;await quit(peer);}
 }
 if(role==='elec-host-cpp'||role==='cpp-host'){ // cpppj 한 창과 elecpj 한 창의 11.01 LAN 대기실 교차(신호 파일로 맞춘다)
  // cpppj 쪽을 구동하는 Python 도구를 역할에 맞춰 띄운다.
  const cppDir=path.join(output,'Cpp');spawn('python',['-X','utf8',path.join(root,'tools/cpp-lan-side.py'),cppDir,role==='cpp-host'?'host':'bot',String(port),String(dnGamePort)],{stdio:'ignore'});
  // cpppj 도구가 쓴 status.json을 읽고 아직 없으면 null을 돌려주는 함수다.
  const cppStatus=()=>{try{return JSON.parse(fs.readFileSync(path.join(cppDir,'status.json'),'utf8'));}catch{return null;}};
  report.apps.push({name:'Cpp',dn:true});
  if(role==='elec-host-cpp'){
   // elecpj 방장을 띄우고 게임 포트를 설정해 해석 결과를 확인한다.
   const host=await launch('Host',port);await host.page.evaluate(v=>{window.netstorm._gameData.setInt('gameServerPort',v);window.netstorm._interpretClientStateOptions();if(window.netstorm._clientGameplay.gameServerPort().value!==v)throw new Error('LAN 게임 포트 해석 불일치');},elecGamePort);
   await connect(host);await click(host.page,'Host Local Battle');await until(async()=>(await lobbyState(host.page)).participants.length===2,120000,500);await observe(host,'two-player-host');
   // Start를 눌러 elecpj 방장이 전투 준비 상태가 될 때까지 기다린다.
   await click(host.page,'Start Battle');let state=null;await until(async()=>{state=await battleState(host.page);return state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting&&state.owner>0;},90000,250);
   report.stages.push({app:'Host',name:'battle-ready-host',...state});await until(()=>['battle','error'].includes(cppStatus()?.stage),120000,500);report.cpp=cppStatus();await host.page.screenshot({path:path.join(host.directory,'battle-later.png')});
   fs.writeFileSync(path.join(cppDir,'quit.flag'),'');await until(()=>fs.existsSync(path.join(cppDir,'exit.txt')),60000,500);report.cppExit=fs.readFileSync(path.join(cppDir,'exit.txt'),'utf8');await quit(host);
  }else{
   await until(()=>cppStatus()?.stage==='lobby',120000,500);
   // elecpj 참가자를 띄우고 게임 포트를 설정해 해석 결과를 확인한다.
   const peer=await launch('Peer',port);await peer.page.evaluate(v=>{window.netstorm._gameData.setInt('gameServerPort',v);window.netstorm._interpretClientStateOptions();if(window.netstorm._clientGameplay.gameServerPort().value!==v)throw new Error('LAN 게임 포트 해석 불일치');},elecGamePort);
   await connect(peer);await click(peer.page,'Join Local Battle');await until(async()=>(await lobbyState(peer.page)).participants.length===2,120000,500);await observe(peer,'two-player-peer');
   // start.flag를 만들어 cpppj 방장에게 시작을 알리고 elecpj의 전투 준비를 기다린다.
   fs.writeFileSync(path.join(cppDir,'start.flag'),'');let state=null;await until(async()=>{state=await battleState(peer.page);return state.phase===14&&state.next===0&&state.loaded&&state.ready&&!state.connecting&&state.owner>0;},120000,250);
   report.stages.push({app:'Peer',name:'battle-ready-peer',...state});await until(()=>['battle','error'].includes(cppStatus()?.stage),120000,500);report.cpp=cppStatus();await peer.page.screenshot({path:path.join(peer.directory,'battle-later.png')});
   fs.writeFileSync(path.join(cppDir,'quit.flag'),'');await until(()=>fs.existsSync(path.join(cppDir,'exit.txt')),60000,500);report.cppExit=fs.readFileSync(path.join(cppDir,'exit.txt'),'utf8');await quit(peer);
  }
  assert.equal(report.cpp?.stage,'battle','cpppj 전투 진입');
 }
 // elecpj 앱마다 페이지 오류와 콘솔 오류가 없는지 확인한다.
 for(const app of report.apps)if(!app.dn){assert.deepEqual(app.errors,[]);assert.deepEqual(app.consoleErrors,[]);}
 report.ok=true;
// 실패하면 오류를 기록하고 살아 있는 앱 화면을 남긴다.
}catch(error){report.error=error.stack??String(error);process.exitCode=1;for(const app of report.apps)if(app.page&&!app.page.isClosed())await app.page.screenshot({path:path.join(app.directory,'failure.png')}).catch(()=>{});}
finally{
 for(const state of dnChildren)if(state.exitCode===null)state.child.kill(); // 남은 DN 창을 닫는다.
 // 남은 elecpj 앱을 종료하고 직렬화할 수 없는 핸들을 보고서에서 지운다.
 for(const app of report.apps){if(app.child?.exitCode===null)app.child.kill();if(app.exit)await app.exit;await app.browser?.close().catch(()=>{});delete app.child;delete app.browser;delete app.page;delete app.exit;}
 fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify({output,ok:report.ok,error:report.error,stages:report.stages.map(s=>({app:s.app,name:s.name,participants:s.participants?.length,phase:s.phase,ready:s.ready})),hostPlayers:report.hostPlayers,crossBuild:report.crossBuild,chatText:report.chatText,dnBuild:report.dnBuild,produce:report.produce,cpp:report.cpp,cppExit:report.cppExit,dnExit:report.dnExit}));
}
