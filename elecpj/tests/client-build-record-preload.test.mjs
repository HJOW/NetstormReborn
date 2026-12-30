// preload가 정해진 불투명 대여와 바이트만 전송하는지 실제 파일 장치로 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import {createRequire} from 'node:module';
// 시험 대상인 건설 기록 파일 클래스와 IPC 처리기이다.
const {BuildReplayFile,makeBuildReplayHandler}=createRequire(import.meta.url)('../main/build-replay-file.js');

// 가짜 IPC의 직렬화 경계와 원래 main 핸들러·실제 임시 파일을 사용한다.
test('제한된 preload 기록 대여는 실제 main 파일로 왕복한다',(t)=>{
    const parent=fs.realpathSync(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-preload-'));
    t.after(()=>{const actual=fs.realpathSync(root);if(path.dirname(actual)!==parent||!path.basename(actual).startsWith('netstorm-preload-'))throw new Error('시험 임시 루트 불일치');fs.rmSync(actual,{recursive:true,force:true});});
    const file=new BuildReplayFile(root),calls=[];let exposed;
    const handler=makeBuildReplayHandler({getFile:()=>file,isTrustedSender:()=>true});
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js',import.meta.url),'utf8'),{require:()=>({contextBridge:{exposeInMainWorld:(_name,value)=>{exposed=value;}},ipcRenderer:{sendSync:(channel,...args)=>{calls.push([channel,...args]);const event={};handler(event,...structuredClone(args));return structuredClone(event.returnValue);}}}),console});
    assert.ok(Object.isFrozen(exposed.buildReplay));const lease=exposed.buildReplay.startRecord();
    assert.equal(exposed.buildReplay.appendRecord(lease.token,Uint8Array.of(65,10)),true);assert.equal(exposed.buildReplay.stopRecord(lease.token),true);
    assert.deepEqual([...exposed.buildReplay.loadLatest()],[65,10]);assert.deepEqual(calls.map(call=>call[1]?.op??'load'),['startRecord','appendRecord','stopRecord','load']);
    assert.throws(()=>exposed.buildReplay.stopRecord(lease.token),/번호 불일치/u);file.dispose();
});
