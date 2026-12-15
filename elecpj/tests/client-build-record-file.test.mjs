// 고정 사용자 경계의 건설 기록 쓰기·읽기·대여 수명을 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';

// 실제 호스트 파일 장치를 검사한다.
const {BuildReplayFile,makeBuildReplayHandler}=createRequire(import.meta.url)('../main/build-replay-file.js');

// 자기 전용 임시 루트만 반납하는 테스트 장면을 만든다.
function scene(t) {
    const parent=fs.realpathSync(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-build-record-'));
    t.after(()=>{const actual=fs.realpathSync(root);if(path.dirname(actual)!==parent||!path.basename(actual).startsWith('netstorm-build-record-'))throw new Error('시험 임시 루트 불일치');fs.rmSync(actual,{recursive:true,force:true});});
    return {root,directory:path.join(root,'Captures','BuildRecords','d'),file:new BuildReplayFile(root)};
}

// 번호의 빈칸을 배타 생성하고 Windows 텍스트 변환과 기존 재생을 함께 검증한다.
test('기존 기록은 보존하고 첫 빈 번호에 실제 파일을 기록한다',(t)=>{
    const {root,directory,file}=scene(t);fs.mkdirSync(directory,{recursive:true});fs.writeFileSync(path.join(directory,'0.rec'),'old');fs.writeFileSync(path.join(directory,'2.rec'),'later');
    const record=file.startRecord();assert.equal(record.number,1);
    assert.throws(()=>file.appendRecord('wrong',Uint8Array.of(1)),/번호 불일치/u);
    assert.equal(file.appendRecord(record.token,Uint8Array.of(65,10,66,13,10)),true);
    assert.throws(()=>file.stopRecord('wrong'),/번호 불일치/u);assert.equal(file.stopRecord(record.token),true);
    assert.equal(fs.readFileSync(path.join(directory,'0.rec'),'utf8'),'old');assert.equal(fs.readFileSync(path.join(directory,'2.rec'),'utf8'),'later');
    assert.deepEqual([...fs.readFileSync(path.join(directory,'1.rec'))],[65,13,10,66,13,13,10]);
    const reader=new BuildReplayFile(root);assert.deepEqual([...reader.loadLatest()],[108,97,116,101,114]);
});

// 사용자 루트의 상위 폴더가 아직 없어도 고정 경로만 생성한다.
test('새 사용자 루트의 빠진 부모를 만들고 기록한다',(t)=>{
    const {root}=scene(t),nested=path.join(root,'new','user','Netstorm'),file=new BuildReplayFile(nested),record=file.startRecord();
    assert.equal(record.displayName,path.join(nested,'Captures','BuildRecords','d','0.rec'));
    assert.equal(file.appendRecord(record.token,Uint8Array.of(65,10)),true);assert.equal(file.stopRecord(record.token),true);
    assert.deepEqual([...fs.readFileSync(record.displayName)],[65,13,10]);
});

// 실제 파일 쓰기 실패를 보고하더라도 보고 장치 실패가 후속 기록을 막지 않는다.
test('파일 오류 보고 실패가 원본 기록 반환을 덮지 않는다',(t)=>{
    const {root}=scene(t),messages=[],io={...fs,writeSync:()=>{throw new Error('쓰기 실패');}};
    const file=new BuildReplayFile(root,{io,onWriteError:(error)=>{messages.push(error.message);throw new Error('보고 실패');}}),record=file.startRecord();
    file.appendRecord(record.token,new Uint8Array(4096).fill(120));assert.equal(file.appendRecord(record.token,Uint8Array.of(121)),false);
    assert.deepEqual(messages,['쓰기 실패']);assert.equal(file.stopRecord(record.token),true);
});

// 오류 보고의 재진입도 이전 기록 버퍼를 정리한 뒤에만 호출한다.
test('쓰기 오류 보고가 같은 기록을 닫아도 이후 상태가 깨지지 않는다',(t)=>{
    const {root}=scene(t),io={...fs,writeSync:()=>{throw new Error('쓰기 실패');}};let file,token,closed=false;
    file=new BuildReplayFile(root,{io,onWriteError:()=>{closed=file.stopRecord(token);}});token=file.startRecord().token;
    file.appendRecord(token,new Uint8Array(4096).fill(120));assert.equal(file.appendRecord(token,Uint8Array.of(121)),false);
    assert.equal(closed,true);assert.throws(()=>file.appendRecord(token,Uint8Array.of(1)),/번호 불일치/u);
    const next=file.startRecord();assert.equal(next.number,1);file.stopRecord(next.token);
});

// 실제 쓰기 중 부분 성공과 닫기 뒤 대여 거부를 검증한다.
test('부분 쓰기를 이어서 기록하고 종료 시 남은 대여를 반납한다',(t)=>{
    const {root,directory}=scene(t);let calls=0;const io={...fs,writeSync:(descriptor,bytes,offset,length)=>{calls+=1;return fs.writeSync(descriptor,bytes,offset,Math.min(length,2));}};
    const file=new BuildReplayFile(root,{io}),record=file.startRecord();assert.equal(record.number,0);file.appendRecord(record.token,Uint8Array.of(1,2,3,4,5));assert.equal(calls,0);
    file.dispose();assert.equal(calls,3);assert.deepEqual([...fs.readFileSync(path.join(directory,'0.rec'))],[1,2,3,4,5]);assert.throws(()=>file.appendRecord(record.token,Uint8Array.of(1)),/번호 불일치/u);
});

// IPC는 신뢰된 문서의 정확한 명령만 허용한다.
test('기록 IPC는 정해진 인수와 같은 대여만 허용한다',(t)=>{
    const {file}=scene(t),handler=makeBuildReplayHandler({getFile:()=>file,isTrustedSender:event=>event.trusted});
    const bad={trusted:false};handler(bad,{op:'startRecord'});assert.equal(bad.returnValue.ok,false);
    const open={trusted:true};handler(open,{op:'startRecord'});assert.equal(open.returnValue.ok,true);const token=open.returnValue.value.token;
    const append={trusted:true};handler(append,{op:'appendRecord',token,bytes:Uint8Array.of(65,10)});assert.equal(append.returnValue.ok,true);
    const close={trusted:true};handler(close,{op:'stopRecord',token});assert.equal(close.returnValue.ok,true);
    const extra={trusted:true};handler(extra,{op:'startRecord',path:'outside'});assert.equal(extra.returnValue.ok,false);
});

// 잘못된 부모와 쓰기 오류를 빈 기록의 성공으로 넘기지 않는다.
test('부모 링크와 실제 쓰기 오류를 구분한다',(t)=>{
    const {root,directory}=scene(t);fs.mkdirSync(directory,{recursive:true});
    const badParent={...fs,lstatSync:name=>name===directory?{isDirectory:()=>true,isSymbolicLink:()=>true}:fs.lstatSync(name)};
    assert.throws(()=>new BuildReplayFile(root,{io:badParent}).startRecord(),/디렉터리 종류/u);
    const badWrite={...fs,writeSync:()=>0},file=new BuildReplayFile(root,{io:badWrite}),record=file.startRecord();
    assert.equal(file.appendRecord(record.token,Uint8Array.of(1)),true);
    assert.throws(()=>file.appendRecord(record.token,new Uint8Array(4097)),/BYTE 범위/u);
    assert.equal(file.stopRecord(record.token),false);
});

// 실패한 fprintf 반환을 소비하지 않는 원본 경계와 다음 기록의 지속을 구분한다.
test('flush 실패 뒤에도 다음 논리 기록을 받아 같은 경계에서 실패한다',(t)=>{
    const {root}=scene(t),io={...fs,writeSync:()=>{const error=new Error('쓰기 거부');error.code='EBADF';throw error;}};
    const file=new BuildReplayFile(root,{io}),record=file.startRecord(),line=Uint8Array.from([...new Uint8Array(99).fill(120),10]),failures=[];
    for(let index=1;index<=85;index+=1) { // 실제 CRT 오류 관측과 같은 각 100BYTE 호출이다.
        if(!file.appendRecord(record.token,line)) failures.push(index);
    }
    assert.deepEqual(failures,[41,82]);assert.equal(file.stopRecord(record.token),false);
});

// 실패가 난 flush 뒤 새 버퍼가 없다면 fclose는 별도로 성공할 수 있다.
test('이전 flush 오류와 빈 버퍼의 종료 반환은 독립적이다',(t)=>{
    const {root}=scene(t),io={...fs,writeSync:()=>0},file=new BuildReplayFile(root,{io}),record=file.startRecord();
    file.appendRecord(record.token,new Uint8Array(4096).fill(120));assert.equal(file.appendRecord(record.token,Uint8Array.of(121)),false);
    assert.equal(file.stopRecord(record.token),true);
});

// 일부를 실제로 쓴 뒤 오류가 나면 남은 입력을 같은 호출에서 다시 쓰지 않는다.
test('부분 쓰기 뒤 실패는 이미 쓴 바이트와 다음 기록을 분리한다',(t)=>{
    const {root,directory}=scene(t);let calls=0;
    const io={...fs,writeSync:(descriptor,bytes,offset,length)=>{calls+=1;if(calls===1)return fs.writeSync(descriptor,bytes,offset,Math.min(length,3));if(calls===2)throw new Error('부분 쓰기 뒤 실패');return fs.writeSync(descriptor,bytes,offset,length);}};
    const file=new BuildReplayFile(root,{io}),record=file.startRecord(),target=path.join(directory,'0.rec');
    file.appendRecord(record.token,new Uint8Array(4096).fill(120));assert.equal(file.appendRecord(record.token,Uint8Array.of(121)),false);
    assert.deepEqual([...fs.readFileSync(target)],[120,120,120]);assert.equal(file.appendRecord(record.token,Uint8Array.of(122)),true);
    assert.equal(file.stopRecord(record.token),true);assert.deepEqual([...fs.readFileSync(target)],[120,120,120,122]);
});

// Windows CRT의 정확한 논리 버퍼 경계와 개행 변환 뒤 실제 파일 크기를 대조한다.
test('논리 4096바이트 경계는 다음 기록 전까지 남고 닫을 때 비워진다',(t)=>{
    const {directory,file}=scene(t),record=file.startRecord(),target=path.join(directory,'0.rec');
    file.appendRecord(record.token,new Uint8Array(4096).fill(120));assert.equal(fs.statSync(target).size,0);
    file.appendRecord(record.token,Uint8Array.of(121));assert.equal(fs.statSync(target).size,4096);
    file.stopRecord(record.token);assert.equal(fs.statSync(target).size,4097);
    const another=file.startRecord(),second=path.join(directory,'1.rec'),line=Uint8Array.from([...new Uint8Array(99).fill(120),10]);
    const observations=fs.readFileSync(new URL('./fixtures/build-record-file-cpp-20261216/buffer-boundary-observation.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
    for(let index=1;index<=100;index+=1) { // CRT 실제 관측의 100행을 같은 크기로 기록한다.
        file.appendRecord(another.token,line);
        const fields=observations[index-1].split('\t');assert.equal(Number(fields[1]),index);assert.equal(fs.statSync(second).size,Number(fields[3]));
        if(index===40) assert.equal(fs.statSync(second).size,0);
        if(index===41) assert.equal(fs.statSync(second).size,4136);
        if(index===82) assert.equal(fs.statSync(second).size,8273);
    }
    file.stopRecord(another.token);assert.equal(fs.statSync(second).size,10100);
});

// 로그 실패 뒤 새 파일을 먼저 열어 교체하는 원본 순서를 지원한다.
test('기존 기록과 새 기록의 겹친 수명은 독립적으로 닫힌다',(t)=>{
    const {file,directory}=scene(t),first=file.startRecord(),second=file.startRecord();
    assert.equal(first.number,0);assert.equal(second.number,1);assert.throws(()=>file.startRecord(),/한도 초과/u);
    file.appendRecord(first.token,Uint8Array.of(65));file.appendRecord(second.token,Uint8Array.of(66));
    assert.equal(file.stopRecord(first.token),true);file.dispose();
    assert.deepEqual([...fs.readFileSync(path.join(directory,'0.rec'))],[65]);
    assert.deepEqual([...fs.readFileSync(path.join(directory,'1.rec'))],[66]);
});

// 문서 반납의 오류 콜백이 다른 대여를 닫거나 새 대여를 열려 해도 누수를 만들지 않는다.
test('반납 오류의 재진입에서도 다른 대여와 새 열기를 통제한다',(t)=>{
    const {root}=scene(t),io={...fs,writeSync:()=>{throw new Error('쓰기 실패');}};let file,second;const attempts=[];
    file=new BuildReplayFile(root,{io,onWriteError:()=>{if(second){file.stopRecord(second.token);second=null;}try{file.startRecord();}catch(error){attempts.push(error.message);}}});
    const first=file.startRecord();second=file.startRecord();file.appendRecord(first.token,Uint8Array.of(65));file.dispose();
    assert.deepEqual(attempts,['건설 기록 반납 중에는 열 수 없습니다']);
    assert.throws(()=>file.stopRecord(first.token),/번호 불일치/u);assert.equal(file.startRecord().number,2);file.dispose();
});
