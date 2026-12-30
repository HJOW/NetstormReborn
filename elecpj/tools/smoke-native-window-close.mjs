// 디버거/Playwright 연결 없이 실제 제품 창의 정상 종료를 검사한다. Windows 전용이며 자기 PID만 닫는다.
// 사용: node elecpj/tools/smoke-native-window-close.mjs 새_결과폴더. NETSTORM_NATIVE_EXECUTABLE에 배포판 exe, NETSTORM_NATIVE_REPEATS에1~5를 지정한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {createRequire} from 'node:module';
import {fileURLToPath} from 'node:url';
import {readNativeTestWindow,closeNativeTestWindow} from './native-test-window.mjs';

// 제품 실행과 고정 사용자 설정만 빌리고 디버깅 포트/드라이버/Node 옵션은 전달하지 않는다.
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..'),require=createRequire(import.meta.url),{OptionsFileStore}=require('../main/options-file-store.js'),packaged=process.env.NETSTORM_NATIVE_EXECUTABLE,executable=packaged?path.resolve(packaged):require('electron'),output=path.resolve(process.argv[2]||path.join(root,'out','native-close-'+Date.now())),repeats=Number(process.env.NETSTORM_NATIVE_REPEATS||3),report={output,packaged:Boolean(packaged),cases:[],ok:false};
if(process.platform!=='win32'||!Number.isInteger(repeats)||repeats<1||repeats>5)throw new Error('Windows의1~5회 실제 창 검사가 필요합니다.');if(fs.existsSync(output))throw new Error('새 실제 창 결과 폴더가 필요합니다.');fs.mkdirSync(output,{recursive:true});

// 각 반복은 새 프로필·한글/공백 사용자 폴더를 사용한다. 초기 적재 뒤 OS 창 닫기이며 메뉴 진입 증거로 세지 않는다.
async function run(index) {
    const directory=path.join(output,String(index)),user=path.join(directory,'사용자 자료'),record={index,user,stderr:'',stdout:''};report.cases.push(record);new OptionsFileStore(user).setItem('netstorm.settings',JSON.stringify({version:1,values:{welcomeGiven:1,tellTips:0,autoDemo:0,sound:0,music:0,language:1}}));
    const env={...process.env,NETSTORM_USER_DATA:user};delete env.NODE_OPTIONS;const child=spawn(executable,packaged?[]:[root],{env,windowsHide:false,stdio:['ignore','pipe','pipe']}),exited=new Promise((resolve)=>{child.once('exit',(code,signal)=>resolve({code,signal}));child.once('error',(error)=>{record.spawnError=error.message;resolve({code:null,error:error.message});});});record.pid=child.pid;child.stdout.on('data',(text)=>{record.stdout=(record.stdout+text).slice(-32768);});child.stderr.on('data',(text)=>{record.stderr=(record.stderr+text).slice(-32768);});let exitTimer; // 게임 창은 실제 표시하고 조회 helper만 숨긴다.
    try{const until=Date.now()+90000;let identity; // 초기 팔레트 캐시와 실제 창을 관측하고5초 뒤 닫는다. 준비 상태를 주입하지 않는다.
        // 창 핸들과 팔레트 캐시가 생길 때까지 250ms마다 확인하며 최대 90초 기다린다.
        while(Date.now()<until){if(child.exitCode!==null)throw new Error('실제 창 준비 전 종료:'+child.exitCode);identity=await readNativeTestWindow(child);record.lastIdentity=identity;if(identity.running&&identity.handle!=='0'&&fs.existsSync(path.join(user,'Cache','!color.dat')))break;await new Promise((resolve)=>setTimeout(resolve,250));}
        assert.ok(identity?.running&&identity.handle!=='0'&&fs.existsSync(path.join(user,'Cache','!color.dat')),'실제 창/팔레트 캐시 준비');assert.equal(path.resolve(identity.executable).toLowerCase(),executable.toLowerCase());await new Promise((resolve)=>setTimeout(resolve,5000));record.beforeClose=await readNativeTestWindow(child);const at=performance.now();record.close=await closeNativeTestWindow(child,identity);assert.equal(record.close.accepted,true);record.exit=await Promise.race([exited,new Promise((resolve,reject)=>{exitTimer=setTimeout(()=>reject(new Error('디버거 없는 실제 창 정상 종료30초 초과')),30000);})]);record.closeMs=performance.now()-at;assert.equal(record.exit.code,0);assert.ok(!/DevTools listening|Debugger listening/u.test(record.stderr));record.ok=true;
    }catch(error){record.error=error.stack??String(error);record.ok=false;throw error;}finally{clearTimeout(exitTimer);if(child.exitCode===null)child.kill();await exited;fs.mkdirSync(directory,{recursive:true});fs.writeFileSync(path.join(directory,'report.json'),JSON.stringify(record,null,2),'utf8');}
}

// 매번 앞선 자기 프로세스의 실제 반납을 끝낸 뒤 다음 새 프로필을 실행한다.
try{for(let index=1;index<=repeats;index++){await run(index);console.log(JSON.stringify(report.cases.at(-1)));}report.ok=true;}catch(error){report.error=error.stack??String(error);process.exitCode=1;}finally{fs.writeFileSync(path.join(output,'report.json'),JSON.stringify(report,null,2),'utf8');console.log(JSON.stringify({output,ok:report.ok,error:report.error}));}
