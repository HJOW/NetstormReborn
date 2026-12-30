// 기록기와 실제 파일 장치가 같은 번호별 스트림을 교체하고 기록하는지 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {BuildRecorder} from '../src/editor/build-recorder.js';
// 기록기와 함께 시험할 실제 파일 장치 클래스이다.
const {BuildReplayFile}=createRequire(import.meta.url)('../main/build-replay-file.js');

// 첫 로그 예외 뒤 새 파일이 먼저 열리고 이전 FILE이 반납된다.
test('실제 두 파일 수명과 로그 실패 뒤 재시작을 이어서 보존한다',(t)=>{
    const parent=fs.realpathSync(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-recorder-'));
    t.after(()=>{const actual=fs.realpathSync(root);if(path.dirname(actual)!==parent||!path.basename(actual).startsWith('netstorm-recorder-'))throw new Error('시험 임시 루트 불일치');fs.rmSync(actual,{recursive:true,force:true});});
    const files=new BuildReplayFile(root),cursor={recorder:0,recording:0},state={lastBuildRecordTime:0,buildRecord:null};let logs=0,time=1;
    const device={open:()=>files.startRecord(),append:(lease,bytes)=>files.appendRecord(lease.token,bytes),close:lease=>files.stopRecord(lease.token)};
    const recorder=new BuildRecorder(cursor,{state,gameTime:()=>time,device,log:()=>{if(logs++===0)throw new Error('로그 실패');}});
    assert.throws(()=>recorder.key(0x10750000,{paused:false,special:true}),/로그 실패/u);assert.equal(cursor.recording,0);
    assert.equal(recorder.key(0x10750000,{paused:false,special:true}),true);time=2;recorder.record(1,'tower',1,2,0,3);recorder.label('tag',-10000,-10000);recorder.dispose();
    const base=path.join(root,'Captures','BuildRecords','d');assert.equal(fs.statSync(path.join(base,'0.rec')).size,0);
    assert.match(fs.readFileSync(path.join(base,'1.rec'),'latin1'),/^tower \(1\.000000, 2\.000000\) canon=0 rotation=3 delta=1\.000000\r\nRLtag /u);
    const data=files.loadLatest();assert.ok(data.includes(10));assert.ok(!data.includes(13));files.dispose();
});
