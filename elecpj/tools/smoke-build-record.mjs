// 실제 Electron 캠페인 1-1의 Ctrl+F6과 합성 레이블을 격리된 사용자 디렉터리에서 검사한다.
// 사용: node elecpj/tools/smoke-build-record.mjs <새 결과 디렉터리>. 별도 창 실행은 AGENTS.md 확인 규칙을 따른다.
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
// 제품 루트와 기존 경로를 덮지 않는 독립 결과 위치다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),output=path.resolve(process.argv[2]??path.join(root,'..','extracted',`build-record-smoke-${Date.now()}`));
if(fs.existsSync(output))throw new Error('새 결과 경로가 필요합니다');fs.mkdirSync(output,{recursive:true});
// 저장소에 설치된 Playwright와 실제 Electron 실행 파일을 빌린다.
const require=createRequire(path.join(root,'../webpj/package.json')),{_electron:electron}=require('playwright'),executablePath=createRequire(path.join(root,'package.json'))('electron');
// 관찰한 오류와 결과를 종료 뒤 JSON으로 남긴다.
const report={ok:false,errors:[]};let app,child,page;
// 화면의 실제 안내 버튼을 원래 좌표로 누른다.
async function clickLabel(label){const point=await page.evaluate(text=>{const a=window.netstorm,p=a._mainMenu.controlPoint(text),r=a.canvas.getBoundingClientRect();if(!p)throw new Error('버튼 없음');return{x:r.left+p.x*r.width/a._layout.logicalWidth,y:r.top+p.y*r.height/a._layout.logicalHeight};},label);await page.mouse.click(point.x,point.y);}
try {
 // Node 실행용 환경 변수를 뺀 격리 환경으로 Electron을 실행한다.
 const environment={...process.env,NETSTORM_USER_DATA:path.join(output,'UserData')};delete environment.ELECTRON_RUN_AS_NODE;delete environment.NODE_OPTIONS;
 app=await electron.launch({executablePath,args:[root],env:environment,timeout:60000});child=app.process();page=await app.firstWindow();
 page.on('pageerror',error=>report.errors.push(error.message));page.on('console',message=>{if(message.type()==='error')report.errors.push(message.text());});
 await page.waitForFunction(()=>window.netstorm?.state==='clickToStart',null,{timeout:90000});
 await page.evaluate(()=>window.netstorm.platform.storage.setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0}})));
 await page.goto('netstorm-app://game/index.html?title=1&lang=english');await page.waitForFunction(()=>window.netstorm?.state==='clickToStart');await page.locator('canvas').click();
 await page.waitForFunction(()=>window.netstorm.state==='mainMenu',null,{timeout:60000});
 assert.equal(await page.evaluate(()=>window.netstorm.state),'mainMenu');await page.evaluate(()=>window.netstorm._beginCampaignFromDialog('TheWarBegins'));
 await page.waitForFunction(()=>window.netstorm._campaignDisplayActive()&&Boolean(window.netstorm._mainMenu.dialog?.buttons?.length),null,{timeout:60000});
 assert.equal(await page.evaluate(()=>window.netstorm._campaignDisplayActive()),true);await clickLabel(await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons[0].label));
 await page.waitForTimeout(250);
 // 연속 안내는 실제 버튼으로 닫고 정지 전환이 끝나기를 기다린다.
 for(let attempt=0;attempt<12;attempt+=1){const state=await page.evaluate(()=>({dialog:Boolean(window.netstorm._mainMenu.dialog),buttons:window.netstorm._mainMenu.dialog?.buttons?.map(button=>button.label)??[],paused:window.netstorm._gameClock.paused()}));if(!state.dialog&&!state.paused)break;if(!state.buttons.length){await page.waitForTimeout(500);continue;}await clickLabel(state.buttons[0]);await page.waitForTimeout(250);}
 // 대화창 뒤 남은 사용자 정지는 Pause 키로 해제한다.
 if(await page.evaluate(()=>window.netstorm._gameClock.paused())){await page.keyboard.press('Pause');await page.waitForTimeout(500);}
 // 원래 특수 권한이 없는 테스트 계정에서 권한 관문만 인위적으로 켠다.
 await page.evaluate(()=>{window.netstorm._clientGameplay.player.special=1;});report.before=await page.evaluate(()=>({paused:window.netstorm._gameClock.paused(),dialog:Boolean(window.netstorm._mainMenu.dialog),modal:window.netstorm._campaignInputDialogOpen(),special:window.netstorm._clientGameplay.player.special,guide:Boolean(window.netstorm._clientGuide?.current()?.runtime.tutorial),hidden:document.hidden,hiddenPause:window.netstorm._hiddenGamePause,scriptPause:window.netstorm._campaignMissionGate?.scriptPaused}));await page.keyboard.press('Control+F6');report.queued=await page.evaluate(()=>window.netstorm._clientInputQueue.peek());await page.waitForTimeout(250);
 report.started=await page.evaluate(()=>({recording:window.netstorm._clientGameplay.cursor.recording,recorder:window.netstorm._clientGameplay.cursor.recorder}));assert.deepEqual(report.started,{recording:1,recorder:1});
 // 유닛/다리를 배치하지 않고 같은 파일의 개발 레이블 장치만 직접 호출한다.
 await page.evaluate(()=>window.netstorm._campaignGameplayServices().developerRecordLabel('test'));await page.keyboard.press('Control+F6');await page.waitForTimeout(250);
 report.stopped=await page.evaluate(()=>window.netstorm._clientGameplay.cursor.recording);assert.equal(report.stopped,0);
 // 생성된 기록 파일을 읽어 레이블 한 줄의 서식이 맞는지 확인한다.
 const file=path.join(output,'UserData','Captures','BuildRecords','d','0.rec');report.record=fs.readFileSync(file,'latin1');assert.match(report.record,/^RLtest \(-10000\.000000, -10000\.000000\) canon=-1 rotation=-1 delta=0\.000000\r\n$/u);
 assert.deepEqual(report.errors,[]);report.ok=true;
}catch(error){report.failure=error.stack??String(error);process.exitCode=1;}
finally{try{if(app)await app.close();}catch(error){report.ok=false;report.failure??=error.stack??String(error);process.exitCode=1;}report.exitCode=child?.exitCode??null;if(child&&report.exitCode!==0){report.ok=false;report.failure??='Electron 종료 코드 오류';process.exitCode=1;}fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify(report,null,2));}
