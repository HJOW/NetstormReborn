// 실제 Electron 창에서 튜토리얼 선택 직후 진행 창과 미션 진입 순서를 확인한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';

// 모든 설정·결과는 지정한 새 사용자 폴더에 격리한다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'), require=createRequire(path.join(root,'package.json'));
const {_electron:electron}=createRequire(path.join(root,'../webpj/package.json'))('playwright'), {OptionsFileStore}=require('./main/options-file-store.js');
const output=path.resolve(process.argv[2]||path.join(root,'out','mission-loading-'+Date.now())),user=path.join(output,'UserData');
if(fs.existsSync(output))throw new Error('새 결과 폴더 필요');fs.mkdirSync(output,{recursive:true});
// 앱 핸들과, 렌더러 오류 및 미션 진입 순서 추적을 모으는 결과 객체이다.
let application;const report={errors:[],trace:[]};

// 실제 메뉴 버튼의 논리 위치를 현재 창 좌표로 바꿔 누른다.
async function clickLabel(page,label){
 const point=await page.evaluate(text=>{const app=window.netstorm,p=app._mainMenu.controlPoint(text),rect=app.canvas.getBoundingClientRect();if(!p)throw new Error('메뉴 항목 없음: '+text);return {x:rect.left+p.x*rect.width/app._layout.logicalWidth,y:rect.top+p.y*rect.height/app._layout.logicalHeight};},label);
 await page.mouse.click(point.x,point.y,{delay:60});
}
try{
 new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{language:1,welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0}}));
 application=await electron.launch({executablePath:require('electron'),args:[root],env:{...process.env,NETSTORM_USER_DATA:user},timeout:60000});
 // 실행한 앱의 첫 게임 창이다. 대기 시간을 60초로 늘리고 페이지 오류를 모은다.
 const page=await application.firstWindow();page.setDefaultTimeout(60000);page.on('pageerror',error=>report.errors.push(error.message));
 await enterMainMenu(page);await clickLabel(page,'Campaign');await clickLabel(page,'Early Missions');
 // 메뉴에서 Tutorial1을 시작하는 항목의 표시 문구를 찾는다. 없으면 검사가 실패한다.
 const label=await page.evaluate(()=>window.netstorm._mainMenu.dialog.menu.items.find(item=>item.command?.name==='MissionBegin'&&item.command.argument==='Tutorial1')?.label);assert.ok(label);
 await page.evaluate(()=>{const app=window.netstorm,render=app._render.bind(app),begin=app._beginCampaignFromDialog.bind(app);window.missionStartTrace=[];app._render=now=>{if(app._missionStartPending&&app._mainMenu.dialog===app._missionLoadingWindow)window.missionStartTrace.push('draw');return render(now);};app._beginCampaignFromDialog=name=>{window.missionStartTrace.push('begin');return begin(name);};});
 await clickLabel(page,label);await page.waitForFunction(()=>window.netstorm?._campaignDisplayActive()&&window.netstorm._clientGuide.current()?.runtime.gate.started===1);
 report.trace=await page.evaluate(()=>window.missionStartTrace.slice(0,2));assert.deepEqual(report.trace,['draw','begin']);assert.deepEqual(report.errors,[]);await page.screenshot({path:path.join(output,'tutorial.png')});
}catch(error){report.failure=error.stack??String(error);process.exitCode=1;}
finally{if(application)await application.close();fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify(report,null,2));}
