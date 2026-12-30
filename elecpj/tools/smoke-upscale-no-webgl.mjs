// 별도 Electron 프로세스의 실제 WebGL2 비활성 시작·복구를 검사한다.
// 사용: node elecpj/tools/smoke-upscale-no-webgl.mjs <새 결과 폴더>. 실행 전 AGENTS.md의 창 실행 확인/호스트 예외를 적용한다.
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';

// 제품과 자동화 장치를 실제 설치 위치에서 읽으며 결과는 새 extracted 폴더에만 쓴다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const require=createRequire(path.join(root,'../webpj/package.json')),{_electron:electron}=require('playwright');
const hostRequire=createRequire(path.join(root,'package.json')),executablePath=hostRequire('electron'),{OptionsFileStore}=hostRequire('./main/options-file-store.js');
const output=path.resolve(process.argv[2]??'');
if(!process.argv[2]||fs.existsSync(output))throw new Error('새 결과 폴더가 필요합니다');
// 결과 폴더를 만들고 1920x1080 확대 설정을 저장한 사용자 자료를 준비한다.
fs.mkdirSync(output,{recursive:true});const user=path.join(output,'UserData'),store=new OptionsFileStore(user);
store.setItem('netstorm.settings',JSON.stringify({version:1,values:{language:1,welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0}}));store.setDisplay(1920,1080,true);

// 실제 메뉴 항목의 현재 좌표를 마우스로 누른다.
async function clickLabel(page,label) {
    const point=await page.evaluate(text=>{const app=window.netstorm,p=app._mainMenu.controlPoint(text),r=app.canvas.getBoundingClientRect();if(!p)throw new Error('단추 없음: '+text);return{x:r.left+p.x*r.width/app._layout.logicalWidth,y:r.top+p.y*r.height/app._layout.logicalHeight};},label);
    await page.mouse.click(point.x,point.y);
}

// 첫 문서부터 Chromium 명령행으로 3D API를 비활성화하고 실제 현재 상태만 읽는다.
const report={output,errors:[],consoleErrors:[],external:[],result:{},ok:false};let application,child;
try {
    application=await electron.launch({executablePath,args:['--disable-webgl','--disable-3d-apis','--disable-gpu','--disable-software-rasterizer',root],env:{...process.env,NETSTORM_USER_DATA:user},timeout:60000});
    child=application.process();
    // WebGL을 끈 앱의 창에 대기 시간을 정하고 오류와 외부 요청 수집을 건다.
    const page=await application.firstWindow();page.setDefaultTimeout(90000);page.on('pageerror',error=>report.errors.push(error.stack??error.message));page.on('console',message=>{if(message.type()==='error')report.consoleErrors.push(message.text());});page.on('request',request=>{if(/^https?:/iu.test(request.url()))report.external.push(request.url());});
    await enterMainMenu(page);
    report.result.startup=await page.evaluate(()=>({display:window.netstormHost.display.read(),selected:window.netstorm._presenter.output.selected,state:window.netstorm._presenter.output.state,stored:window.netstormHost.display.readUpscale(),webgl:Boolean(document.createElement('canvas').getContext('webgl2'))}));
    assert.deepEqual(report.result.startup,{display:{width:1280,height:720},selected:false,state:'unsupported',stored:false,webgl:false});
    // WebGL 없는 상태에서 FSR 1.0 메뉴 항목의 선택·활성 상태를 읽는다.
    await clickLabel(page,'Options');const disabled=await page.evaluate(()=>window.netstorm._mainMenu.popup.levels[0].list.items.map(item=>item.spec).find(item=>item.label==='FSR 1.0 Upscaling'));
    assert.equal(disabled.checked,false);assert.equal(disabled.enabled,false);
    await clickLabel(page,await page.evaluate(()=>window.netstorm._resources.translate('Resolution')));
    report.result.menu=await page.evaluate(()=>{const labels=window.netstorm._mainMenu.popup.levels.at(-1).list.items.map(item=>item.spec.label);let denied=false;try{window.netstormHost.display.applyUpscale(1920,1080);}catch{denied=true;}return{count:labels.length,hasLarge:labels.includes('1920 by 1080'),denied};});
    assert.deepEqual(report.result.menu,{count:7,hasLarge:false,denied:true});assert.deepEqual(new OptionsFileStore(user).getDisplay(true),{width:1280,height:720});
    await page.screenshot({path:path.join(output,'menu.png')});assert.deepEqual(report.errors,[]);assert.deepEqual(report.consoleErrors,[]);assert.deepEqual(report.external,[]);report.ok=true;
} catch(error) { report.failure=error.stack??String(error);process.exitCode=1; }
finally { try{if(application)await application.close();}catch(error){report.ok=false;report.failure??=error.stack??String(error);process.exitCode=1;}report.exitCode=child?.exitCode??null;if(child&&report.exitCode!==0){report.ok=false;report.failure??='Electron 종료 코드 오류';process.exitCode=1;}fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify(report,null,2)); }
