// 실제 Electron 창에서 캠페인 ESC → Game → 미션 나가기 → 메인 메뉴와 이후 프레임을 확인한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';

// 설정과 결과를 새 사용자 디렉터리로 격리한다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(path.join(root,'package.json'));
const {_electron:electron}=createRequire(path.join(root,'../webpj/package.json'))('playwright'),{OptionsFileStore}=require('./main/options-file-store.js');
const output=path.resolve(process.argv[2]||path.join(root,'out','mission-leave-'+Date.now())),user=path.join(output,'UserData');
if(fs.existsSync(output))throw new Error('새 결과 폴더 필요');fs.mkdirSync(output,{recursive:true});
// 실행 중인 앱 핸들과 오류·프레임 기록 보고서다.
let application;const report={errors:[],frames:[]};

// 메뉴 대화창의 실제 버튼을 누른다.
async function clickLabel(page,label){const point=await page.evaluate(text=>{const app=window.netstorm,p=app._mainMenu.controlPoint(text),rect=app.canvas.getBoundingClientRect();if(!p)throw new Error('버튼 없음: '+text);return {x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},label);await page.mouse.click(point.x,point.y,{delay:60});}
// 공통 게임 메뉴의 선택 행을 현재 Gump 좌표로 누른다.
async function clickRow(page,token,row){assert.ok(row>=0);const point=await page.evaluate(({token,row})=>{const app=window.netstorm,root=app._clientGump,node=root.node(token),bounds=root.collection().bounds(token),rect=app.canvas.getBoundingClientRect(),horizontal=Boolean(node.menuFlags&0x40000);return {child:node.items[row].childId?root.createState().entries[node.items[row].childId]:0,x:rect.left+(bounds.left+(horizontal?node.itemWidth*(row+0.5):20))*rect.width/app._layout.logicalWidth,y:rect.top+(bounds.top+(horizontal?(bounds.bottom-bounds.top)/2:node.offsets[row]+node.heights[row]/2))*rect.height/app._layout.logicalHeight};},{token,row});await page.mouse.move(point.x,point.y);await page.mouse.click(point.x,point.y,{delay:60});if(point.child)await page.waitForFunction(child=>{const node=window.netstorm._clientGump.node(child);return node&&(node.flags&1)&&!node.expanding;},point.child);return point.child;}
try{
 new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{language:1,welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0}}));
 // 격리된 사용자 폴더로 앱을 띄워 첫 창의 오류를 모은다.
 application=await electron.launch({executablePath:require('electron'),args:[root],env:{...process.env,NETSTORM_USER_DATA:user},timeout:60000});const page=await application.firstWindow();page.setDefaultTimeout(60000);page.on('pageerror',error=>report.errors.push(error.message));
 await enterMainMenu(page);await page.evaluate(()=>window.netstorm._beginCampaignFromDialog('TheWarBegins'));
 await page.waitForFunction(()=>window.netstorm._campaignDisplayActive()&&window.netstorm._clientGuide.current()?.runtime.gate.started===1&&window.netstorm._mainMenu.dialog?.buttons.length>0);
 await clickLabel(page,await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons.at(-1).label));await page.waitForFunction(()=>!window.netstorm._mainMenu.dialog);
 await page.evaluate(()=>{const app=window.netstorm,original=app._reportFrameError.bind(app);window.leaveFrameErrors=[];app._reportFrameError=(error,now)=>{if(window.leaveFrameErrors.length<3)window.leaveFrameErrors.push(error?.stack??String(error));return original(error,now);};});
 await page.keyboard.press('Escape');await page.waitForFunction(()=>window.netstorm._campaignProduction.ui.gameMenu().isOpen());
 // 게임 메뉴의 최상위 토큰과 항목 이름을 읽고 Game 행을 눌러 하위 메뉴 토큰을 얻는다.
 const bar=await page.evaluate(()=>window.netstorm._campaignProduction.ui.gameMenu().token()),labels=await page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token),bar),game=await clickRow(page,bar,labels.findIndex(label=>/Game/u.test(label)));
 // Game 하위 메뉴의 항목 이름을 읽어 미션을 나가는 행(Leave/Abort/Exit)을 누른다.
 const items=await page.evaluate(token=>window.netstorm._campaignProduction.ui.gameMenu().labels(token),game);await clickRow(page,game,items.findIndex(label=>/Leave|Abort|Exit/iu.test(label)));
 await page.waitForFunction(()=>window.netstorm._mainMenu.dialog?.buttons?.length===3);await clickLabel(page,await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons[0].label));
 await page.waitForFunction(()=>!window.netstorm._campaignWorld&&window.netstorm.state==='mainMenu');await page.waitForTimeout(2000);
 report.frames=await page.evaluate(()=>window.leaveFrameErrors);assert.deepEqual(report.frames,[]);assert.deepEqual(report.errors,[]);await clickLabel(page,'Campaign');assert.ok(await page.evaluate(()=>window.netstorm._mainMenu.controlPoint('Early Missions')));
}catch(error){report.failure=error.stack??String(error);process.exitCode=1;}
finally{if(application)await application.close();fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify(report,null,2));}
