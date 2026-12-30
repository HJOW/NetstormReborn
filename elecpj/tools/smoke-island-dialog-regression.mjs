// Electron 실제 새 맵의 자동 섬 창과 메뉴 재열기를 격리된 사용자 자료로 검사한다.
// 사용: node elecpj/tools/smoke-island-dialog-regression.mjs <결과 폴더> [압축 해제 배포판]. 창 실행 전 AGENTS.md 규칙을 따른다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {launchPackagedTest} from './packaged-test-session.mjs';

// 실제 제품 Electron과 검사 전용 저장 경로를 선택한다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(path.join(root,'../webpj/package.json')),{_electron:electron}=require('playwright');
const output=path.resolve(process.argv[2]),user=path.join(output,'UserData'),packageDirectory=process.argv[3];
// 단계와 오류를 모으는 보고서와 앱·화면 변수다.
const report={stages:[],errors:[],consoleErrors:[],output};let app,page;
// 한글·와이드도 같은 실제 제품 UI에서 검사할 수 있다.
const query=process.env.NETSTORM_ISLAND_QUERY==='korean-wide'?'lang=korean&aspect=16:9':'lang=english&aspect=4:3';
fs.mkdirSync(output,{recursive:true});
// 메인 메뉴가 실제 배치한 버튼을 물리 포인터로 누른다.
async function clickLabel(label){
 await page.waitForFunction(label=>Boolean(window.netstorm?._mainMenu.controlPoint(label)),label);
 const point=await page.evaluate(label=>{const app=window.netstorm,p=app._mainMenu.controlPoint(label),rect=app.canvas.getBoundingClientRect();return {x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},label);
 await page.mouse.click(point.x,point.y,{delay:60});
}
// 현재 게임 메뉴의 실제 행과 표시 좌표를 따라 누른다.
async function clickMenuRow(token,row){
 const point=await page.evaluate(({token,row})=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),bounds=root.collection().bounds(token),rect=app.canvas.getBoundingClientRect(),horizontal=(node.menuFlags&0x40000)!==0;
  return {child:node.items[row].childId?root.createState().entries[node.items[row].childId]:0,x:rect.left+(bounds.left+(horizontal?node.itemWidth*(row+0.5):20))*rect.width/app._layout.logicalWidth,y:rect.top+(bounds.top+(horizontal?(bounds.bottom-bounds.top)/2:node.offsets[row]+node.heights[row]/2))*rect.height/app._layout.logicalHeight};},{token,row});
 await page.mouse.move(point.x,point.y);await page.mouse.click(point.x,point.y,{delay:60});
 if(point.child)await page.waitForFunction(token=>{const node=window.netstorm._clientGump.node(token);return node&&(node.flags&1)&&!node.expanding;},point.child);
 return point.child;
}
// 실제 섬 창과 21개 후보가 준비되고 표시 영역에 들어왔는지 확인한다.
async function observe(stage){
 await page.waitForFunction(()=>{const root=window.netstorm._clientGump,node=root.node(root.lifetimeState().currentDialog);return node?.vtable===0x50d308&&node.ready&&root.node(node.layout.list).count===21;});
 const result=await page.evaluate(()=>{const app=window.netstorm,root=app._clientGump,node=root.node(root.lifetimeState().currentDialog),bounds=root.collection().bounds(root.lifetimeState().currentDialog),done=root.collection().bounds(node.layout.done),rect=app.canvas.getBoundingClientRect();const body=root.node(node.layout.tell).body,end=body.indexOf(0),text=new TextDecoder('utf-8').decode(body.subarray(0,end));return {bounds,text,flags:node.flags,choices:root.node(node.layout.list).count,done:{x:rect.left+(done.left+done.right)*0.5*rect.width/app._layout.logicalWidth,y:rect.top+(done.top+done.bottom)*0.5*rect.height/app._layout.logicalHeight}};});
 assert.ok(result.flags&1);assert.ok(result.bounds.right>result.bounds.left&&result.bounds.bottom>result.bounds.top);assert.match(result.text,query.startsWith('lang=korean')?/새 섬을 추가/u:/overview/u);report.stages.push({stage,...result});await page.screenshot({path:path.join(output,stage+'.png')});return result;
}
// 현재 게임 메뉴에서 실제 Edit의 Add Island를 선택한다.
async function openIslandFromMenu(){
 await page.locator('[data-netstorm="game-menu-button"]').click();await page.waitForFunction(()=>window.netstorm._campaignProduction.ui.gameMenu().isOpen());
 const bar=await page.evaluate(()=>{const menu=window.netstorm._campaignProduction.ui.gameMenu();return {token:menu.token(),labels:menu.labels(menu.token())};});const editLabel=await page.evaluate(()=>window.netstorm._menuLabel('Edit'));const editIndex=bar.labels.indexOf(editLabel);assert.ok(editIndex>=0);const edit=await clickMenuRow(bar.token,editIndex);
 const labels=await page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token),edit),index=labels.indexOf('Add Island');assert.ok(index>=0);await clickMenuRow(edit,index);
}
// 같은 창의 Done을 물리 포인터로 눌러 지연 삭제 완료를 기다린다.
async function closeDialog(value){await page.mouse.click(value.done.x,value.done.y,{delay:60});await page.waitForFunction(()=>window.netstorm._clientGump.lifetimeState().currentDialog===0);}
try{
 app=packageDirectory?await launchPackagedTest(packageDirectory,user):await electron.launch({executablePath:createRequire(path.join(root,'package.json'))('electron'),args:[root],env:{...process.env,NETSTORM_USER_DATA:user},timeout:60000});
 page=await app.firstWindow();page.setDefaultTimeout(120000);page.on('pageerror',error=>report.errors.push(error.stack??error.message));page.on('console',message=>{if(message.type()==='error')report.consoleErrors.push(message.text());});
 await page.waitForFunction(()=>window.netstorm?.state==='clickToStart');await page.evaluate(()=>window.netstorm.platform.storage.setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0}})));
 await page.goto('netstorm-app://game/index.html?'+query);await page.waitForFunction(()=>window.netstorm?.state==='clickToStart');await page.locator('canvas').click();await page.waitForFunction(()=>window.netstorm?.state==='mainMenu');
 await clickLabel('Edit');await page.waitForFunction(()=>window.netstorm?._mainMenu.dialog?.menu?.items?.some(item=>item.command?.name?.toLowerCase()==='readfort'));await clickLabel(query.startsWith('lang=korean')?'새 지도 만들기':'Create New Map');await page.waitForFunction(()=>window.netstorm._campaignInputDialogOpen()!==0);
 await page.keyboard.press('Home');await page.keyboard.down('Shift');await page.keyboard.press('End');await page.keyboard.up('Shift');await page.keyboard.type('IslandDialogCheck',{delay:35});await page.keyboard.press('Enter');
 await page.waitForFunction(()=>window.netstorm._campaignWorld?.session().loaded&&window.netstorm._clientLocal.state().phase[0]===4);
 // 새 맵에서 자동으로 뜬 섬 창을 관찰하고 닫는다.
 const initial=await observe('new-auto');await closeDialog(initial);
 // 메뉴에서 섬 창을 다시 열어 관찰하고 닫는다.
 await openIslandFromMenu();const reopened=await observe('new-menu');await closeDialog(reopened);
 // 신규 편집을 저장하지 않고 종료한 뒤 실제 목록에서 기존 TEST01을 고른다.
 await page.locator('[data-netstorm="game-menu-button"]').click();await page.waitForFunction(()=>window.netstorm._campaignProduction.ui.gameMenu().isOpen());
 // 게임 메뉴에서 현지화된 Game 라벨을 찾아 하위 메뉴를 연다.
 const bar=await page.evaluate(()=>{const menu=window.netstorm._campaignProduction.ui.gameMenu();return {token:menu.token(),labels:menu.labels(menu.token())};});const gameLabel=await page.evaluate(()=>window.netstorm._menuLabel('Game'));const game=await clickMenuRow(bar.token,bar.labels.indexOf(gameLabel));
 // Main Menu를 고르고 저장 안 함(No)을 눌러 World가 없어질 때까지 기다린다.
 const rows=await page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token),game);await clickMenuRow(game,rows.indexOf('Main Menu'));await clickLabel('No');await page.waitForFunction(()=>!window.netstorm._campaignWorld);
 // Edit 목록이 열리기를 기다리고 찾을 행의 화면 좌표 변수를 준비한다.
 await clickLabel('Edit');await page.waitForFunction(()=>window.netstorm?._mainMenu.dialog?.menu?.items?.some(item=>item.command?.name?.toLowerCase()==='readfort'));let point=null;
 for(let pageIndex=0;pageIndex<30;pageIndex+=1){ // 실제 페이지를 넘기며 고정 기존 맵의 표시 좌표를 조회한다.
  // 목록 페이지에서 TEST01 행과 화면 좌표를 찾고, 없으면 다음 페이지로 넘길 정보를 읽는다.
  const current=await page.evaluate(()=>{const app=window.netstorm,menu=app._mainMenu.dialog.menu,items=menu.items,text=item=>item?.fragments.map(fragment=>String.fromCharCode(...fragment.bytes)).join('');
   const target=items.find(item=>item.command?.name?.toLowerCase()==='readfort'&&item.command.argument.toLowerCase()==='test01');let point=null;
   if(target){menu.controlPoint(text(target));const column=menu.columns.find(value=>value.items.includes(target)),index=column.items.indexOf(target),bounds=column.bounds(),rect=app.canvas.getBoundingClientRect();point={x:rect.left+(bounds.left+bounds.right)*0.5*rect.width/app._layout.logicalWidth,y:rect.top+(column.y+(column.offsets[index]+column.heights[index]*0.5)*column.scale)*rect.height/app._layout.logicalHeight};}
   return {point,next:text(items.find(item=>item.command?.name?.toLowerCase()==='scrollmaplist'&&Number(item.command.argument)>0))};});
  if(current.point){point=current.point;break;}if(!current.next)break;await clickLabel(current.next);
 }
 assert.ok(point,'기존 TEST01 목록 행');await page.mouse.click(point.x,point.y,{delay:60});await page.waitForFunction(()=>window.netstorm._campaignWorld?.session().loaded&&window.netstorm._clientLocal.state().phase[0]===4&&window.netstorm._clientFort.current().toLowerCase()==='test01');
 // 기존 맵에서도 섬 창을 열어 닫고 오류 로그가 없는지 확인한다.
 await openIslandFromMenu();const existing=await observe('existing-menu');await closeDialog(existing);assert.deepEqual(report.errors,[]);assert.deepEqual(report.consoleErrors,[]);
}catch(error){report.failure=error.stack??String(error);process.exitCode=1;if(page&&!page.isClosed())await page.screenshot({path:path.join(output,'failure.png')}).catch(()=>{});console.error(report.failure);}
finally{fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');if(app)await app.close().catch(error=>{console.error(error);process.exitCode=1;});}
