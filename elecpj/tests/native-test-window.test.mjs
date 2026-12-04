// 실제 Windows 장치로 자기 자식 정체성 보호와 창 없는 프로세스의 거부를 확인한다. 게임 창은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import path from 'node:path';
import {spawn} from 'node:child_process';
import {readNativeTestWindow,closeNativeTestWindow} from '../tools/native-test-window.mjs';

test('창 검사 도구는 임의 PID 객체와 반납한 자식을 OS 호출 전에 거부한다',{skip:process.platform!=='win32'},()=>{
    assert.throws(()=>readNativeTestWindow({pid:process.pid,exitCode:null}),/ChildProcess/u);assert.throws(()=>closeNativeTestWindow({pid:process.pid,exitCode:null},{}),/ChildProcess/u);
});

test('실제 자식의 시작 시각 변경은 닫지 않고 올바른 정체성의 창 없음도 성공으로 꾸미지 않는다',{skip:process.platform!=='win32'},async()=>{
    const child=spawn(process.execPath,['-e','// 시험 종료까지 대기하는 숨김 Node 자식이다.\nsetInterval(()=>{},1000);'],{windowsHide:true,stdio:'ignore'}),exit=new Promise((resolve,reject)=>{child.once('exit',resolve);child.once('error',reject);}); // 게임/다른 채팅 프로세스와 독립인 자기 대기 자식이다.
    try{const identity=await readNativeTestWindow(child);assert.equal(identity.pid,child.pid);assert.equal(identity.running,true);assert.equal(path.resolve(identity.executable).toLowerCase(),process.execPath.toLowerCase());assert.equal(identity.handle,'0');await assert.rejects(closeNativeTestWindow(child,{...identity,started:String(BigInt(identity.started)+1n)}),/TEST_PROCESS_IDENTITY_CHANGED/u);assert.equal(child.exitCode,null);const result=await closeNativeTestWindow(child,identity);assert.equal(result.accepted,false);assert.equal(child.exitCode,null);assert.throws(()=>closeNativeTestWindow(child,{...identity,pid:child.pid+1}),/정체성 누락/u);}finally{child.kill();await exit;}assert.throws(()=>readNativeTestWindow(child),/ChildProcess/u);
});
