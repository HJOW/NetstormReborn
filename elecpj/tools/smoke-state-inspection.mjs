// 실제 배포 창에서 부분 적재 프로필의 조회/질문/No/Yes Apply를 구분한다. 원본 프로필은 복사 후 해시로 보존을 확인한다.
// 사용: node elecpj/tools/smoke-state-inspection.mjs <배포 폴더> <새 결과 폴더> <CPP host/user 프로필> [Fort이름]
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {createHash} from 'node:crypto';
import {launchPackagedTest} from './packaged-test-session.mjs';
import {enterMainMenu} from '../../tools/testing/enter-main-menu.mjs';
import {clickAiUiLabel,waitForAiUi} from '../../tools/testing/ai-production-ui.mjs';
import {writeLanRecoveryRecord,lanRecoveryDigest} from '../src/network/lan-recovery-store.js';
// 명시한 입력과 기존 증거를 덮지 않는 결과 폴더다. 출력이 입력 안이면 재귀 복사를 금지한다.
const [directoryInput,outputInput,sourceInput,fortName='Nativehost']=process.argv.slice(2);
if(!directoryInput||!outputInput||!sourceInput||!/^[A-Za-z0-9_-]+$/u.test(fortName))throw new Error('배포/새 결과/입력 프로필과 ASCII Fort 이름을 지정하세요.');
// 배포 폴더, 결과 폴더, 입력 프로필의 절대 경로이다.
const directory=path.resolve(directoryInput),output=path.resolve(outputInput),source=path.resolve(sourceInput);
if(output===source||output.startsWith(source+path.sep)||fs.existsSync(output))throw new Error('입력 밖의 새 결과 경로가 필요합니다.');
// 입력의 모든 일반 파일을 읽기만 하고 링크/특수 파일을 사본으로 우회하지 않는다.
function fingerprints(root){const result={};const visit=(folder)=>{for(const entry of fs.readdirSync(folder,{withFileTypes:true})){const full=path.join(folder,entry.name),status=fs.lstatSync(full);if(status.isSymbolicLink())throw new Error('프로필 링크 입력 금지');if(status.isDirectory())visit(full);else{if(!status.isFile())throw new Error('프로필 일반 파일 필요');result[path.relative(root,full).replaceAll('\\','/')]=createHash('sha256').update(fs.readFileSync(full)).digest('hex');}}};visit(root);return result;}
// 기존 Fort 섹션 길이만 따라 CoreData의 실제 앞10BYTE를 읽는다. 게임 통계 계산/검증을 대신하지 않는다.
function diskCore(file){const data=fs.readFileSync(file);assert.equal(data[0],0x46);let at=2;for(let index=0;index<4;index++){const length=data.readUInt16LE(at);assert.ok(length>=2&&at+length<=data.length);if(index===3)return Array.from(data.subarray(at+2,at+12));at+=length;}throw new Error('CoreData 섹션 누락');}
// 입력 프로필의 파일 지문과 Fort의 Core 기대값, 저장소 클래스를 준비한다.
const original=fingerprints(source),expected=diskCore(path.join(source,'CustomMaps','D',fortName+'.fort')),{OptionsFileStore}=createRequire(import.meta.url)('../main/options-file-store.js');
// 결과 폴더를 만들고 검사 보고서와 앱, 페이지 핸들을 준비한다.
fs.mkdirSync(output);const report={directory,source,fortName,expected,sourceBefore:original,cases:[],normalExits:0,fullReconnectVerified:false};let application,page;
try{
    // 실제 입력 복사본 네 개는 부분 적재/영어 No/한국어 No/영어 Yes를 각각 독립 프로세스로 실행한다.
    for(const mode of [{id:'partial',language:'english',action:null},{id:'no-en',language:'english',action:'no'},{id:'no-ko',language:'korean',action:'no'},{id:'yes-apply',language:'english',action:'yes'}]){
        // 경우별로 입력 프로필을 복사하고 상태 파일 경로를 정한다.
        const folder=path.join(output,mode.id),user=path.join(folder,'UserData'),native=path.join(user,'Saves','!state.dat');fs.mkdirSync(folder);fs.cpSync(source,user,{recursive:true,errorOnExist:true});
        new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0}}));
        // 이번 경우의 오류 기록을 만들고 복사한 프로필로 배포 게임을 띄운다.
        const current={...mode,errors:[],warnings:[],externalHttp:[]};report.cases.push(current);application=await launchPackagedTest(directory,user);page=await application.firstWindow();
        page.on('pageerror',(error)=>current.errors.push(error.stack??error.message));page.on('console',(message)=>{if(message.type()==='error')current.errors.push(message.text());if(message.type()==='warning')current.warnings.push(message.text());});page.on('request',(request)=>{if(/^https?:/iu.test(request.url()))current.externalHttp.push(request.url());});
        await page.goto('netstorm-app://game/index.html?title=1&fixed=25&mute&aspect=4:3&lang='+mode.language);await enterMainMenu(page);
        await page.evaluate(()=>{const app=window.netstorm,network=app.platform.extensions.invoke('network.client',()=>{throw new Error('실제 Client 미연결');},app),recovery=network.lanRecovery();window.stateInspectionCalls=[];
            // 원래 두 메서드를 그대로 실행하고 호출 전후의 현재 Core/반환만 관측한다.
            for(const name of ['inspectSaved','readSaved']){const call=recovery[name].bind(recovery);recovery[name]=(...args)=>{const before=app._clientCoreData.current?Array.from(app._clientCoreData.current):null,result=call(...args);window.stateInspectionCalls.push({name,result,before,after:app._clientCoreData.current?Array.from(app._clientCoreData.current):null});return result;};}
        });
        // 상태 파일에 90초 전 시각과 부분 적재 값을 써 넣어 복구 대상으로 만든다.
        if(mode.action){const image=Uint8Array.from(fs.readFileSync(native)),view=new DataView(image.buffer),stamp=await page.evaluate(()=>Math.floor(window.netstorm._gameClock.wallSeconds())-90);view.setInt32(264,stamp,true);view.setUint32(272+68,1,true);view.setUint32(272+86+68,1,true);fs.writeFileSync(native,image);
            writeLanRecoveryRecord(native,{kind:1,nonce:new Uint8Array(16).fill(7),nativeBytes:976,nativeHash:lanRecoveryDigest(image),capsule:new Uint8Array(0)});current.stamp=stamp;current.restoreCore=Array.from(image.subarray(272+76,272+86));} // 질문 표시용 참가자/시각만 입력하고 원문 복원 Core0은 유지한다.
        // 질문에 답하기 전 상태 파일과 복구 기록 파일의 내용을 보관한다.
        const beforeNative=fs.readFileSync(native),beforeRecord=fs.readFileSync(native+'.lan');
        await page.evaluate((name)=>{const app=window.netstorm;app._gameData.set('startupStateCheck',1);app._gameData.set('lastMultiplayerFort',name);},fortName);await clickAiUiLabel(page,'Multiplayer');await waitForAiUi(page,()=>Boolean(window.netstorm._campaignWorld));await page.evaluate(()=>window.netstorm.stepFixedFrames(10));
        current.beforeAction=await page.evaluate(()=>{const app=window.netstorm;return{core:Array.from(app._clientCoreData.current),fort:app._clientFort.current(),dialog:app._mainMenu.dialog?.content?.styleText??'',buttons:app._mainMenu.dialog?.buttons?.map((button)=>button.label)??[],calls:window.stateInspectionCalls};});
        assert.deepEqual(current.beforeAction.core,expected);assert.equal(current.beforeAction.fort,fortName);assert.ok(current.beforeAction.calls.some((call)=>call.name==='inspectSaved'));assert.ok(current.beforeAction.calls.every((call)=>call.name==='inspectSaved'&&JSON.stringify(call.before)===JSON.stringify(call.after)));assert.deepEqual(fs.readFileSync(native),beforeNative);assert.deepEqual(fs.readFileSync(native+'.lan'),beforeRecord);
        await page.screenshot({path:path.join(folder,'before-action.png')});
        if(mode.action){assert.equal(current.beforeAction.buttons.length,2);await clickAiUiLabel(page,current.beforeAction.buttons[mode.action==='yes'?0:1]);
            current.afterAction=await page.evaluate(()=>({core:Array.from(window.netstorm._clientCoreData.current),calls:window.stateInspectionCalls}));
            if(mode.action==='no'){assert.deepEqual(current.afterAction.core,expected);assert.ok(current.afterAction.calls.every((call)=>call.name==='inspectSaved'));assert.equal(fs.existsSync(native),false);assert.equal(fs.existsSync(native+'.lan'),false);}
            else{const applied=current.afterAction.calls.filter((call)=>call.name==='readSaved');assert.equal(applied.length,1);assert.deepEqual(applied[0].before,expected);assert.deepEqual(applied[0].after,current.restoreCore);assert.deepEqual(fs.readFileSync(native),beforeNative);assert.deepEqual(fs.readFileSync(native+'.lan'),beforeRecord);} // 실제 Yes의 Apply 선택만 검증한다. 두 참가자의 정상 재접속 완료는 여기서 검증하지 않는다.
            await page.screenshot({path:path.join(folder,'after-action.png')});
        }else assert.equal(current.beforeAction.dialog,'');
        assert.deepEqual(current.errors,[]);assert.deepEqual(current.externalHttp,[]);await application.close();application=null;report.normalExits++;current.normalExit=0;
    }
    report.sourceAfter=fingerprints(source);assert.deepEqual(report.sourceAfter,original);report.passed=true;console.log(JSON.stringify({passed:true,cases:report.cases.length,normalExits:report.normalExits,fullReconnectVerified:false}));
}finally{if(application)await application.close().catch((error)=>{report.cleanupError=error.message;});fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2)+'\n');}
