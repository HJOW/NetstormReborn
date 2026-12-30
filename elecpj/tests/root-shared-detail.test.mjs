// CPP 공통 추출139행과 실제 stream·숫자 삽입/실패·C문자열 대여를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';
import {rootSharedCString,readRootSharedInteger,readRootSharedChars,requiredRootSharedInteger,requiredRootSharedChars,insertRootSharedNumber} from '../src/root/shared-files-detail.js';

// 실제 main 파일 장치로 입력을 읽으며 Windows CRT 변환 전의 논리 BYTE를 명시한다.
const {RootTextFileInput}=createRequire(import.meta.url)('../main/root-shared-file-storage.js');
// 모든 입력/결과는 실제 CPP helper/std::istringstream 관측에서 가져온다.
const fixture=fs.readFileSync(new URL('./fixtures/root-shared-detail-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-shared-detail-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t')),hex=(value)=>Buffer.from(value).toString('hex');
// 자기 소유 임시 파일만 만들고 실제 logical get 소비량을 관측한다.
function streams(t) {
    // 바이트를 임시 파일에 써 읽기 stream을 만들고 읽은 양을 관측하며, 종료 때 임시 디렉터리를 지운다.
    const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-shared-detail-'));let serial=0;const inputs=[];t.after(()=>{for(const input of inputs)input.close();const absolute=path.resolve(root);if(!absolute.startsWith(path.resolve(os.tmpdir())+path.sep)||!path.basename(absolute).startsWith('netstorm-shared-detail-'))throw new Error('검사 추출 임시 루트 정리 경계');fs.rmSync(absolute,{recursive:true,force:true});});
    // CPP istringstream은 텍스트 변환 없는 논리 BYTE다. 같은 실제 파일의 raw 모드를 사용한다.
    return(bytes)=>{const file=path.join(root,String(serial++));fs.writeFileSync(file,bytes);const input=new RootTextFileInput(file,fs,'linux'),get=input.get.bind(input);let consumed=0;input.get=()=>{const byte=get();if(byte!==null)consumed++;return byte;};inputs.push(input);return{input,position:()=>consumed};};
}
// CPP 숫자 표 보고의 signed DWORD를 같은 unsigned 저장값으로 해석한다.
const numbers=(value)=>value?value.split(',').map((entry)=>Number(entry)>>>0):[];

test('CPP139행의 연속 int32/char/필수값·eof/fail/소비 위치·실제 bad_alloc 삽입과 같다',(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,139);const create=streams(t),integerInputs=new Map(),charInputs=new Map();
    // 각 stream은 같은 사례의 연속 호출 사이에 현재 상태/출력 참조를 유지한다.
    for(const row of rows){if(row[0]==='integer'){if(!integerInputs.has(row[1]))integerInputs.set(row[1],{...create(Buffer.from(row[2],'hex')),output:{value:0x55aa}});const scene=integerInputs.get(row[1]),ok=readRootSharedInteger(scene.input,scene.output);assert.deepEqual([Number(ok),scene.output.value,Number(scene.input.eof()),Number(scene.input.fail()),scene.position()],row.slice(4).map(Number),row[1]+'/'+row[3]+' integer');}else if(row[0]==='chars'){if(!charInputs.has(row[1]))charInputs.set(row[1],create(Buffer.from(row[2],'hex')));const scene=charInputs.get(row[1]);let value='',status='none';try{const result=readRootSharedChars(scene.input,Number(row[3]));if(result!==null){status='ok';value=hex(result);}}catch(error){assert.match(error.message,/버퍼/u);status='range';}assert.deepEqual([status,value,Number(scene.input.eof()),Number(scene.input.fail()),scene.position()],[row[5],row[6],...row.slice(7).map(Number)],row[1]+'/'+row[4]+' chars');}else if(row[0]==='required'){const scene=create(Buffer.from(row[2],'hex'));let value='',status='ok';try{value=Number(row[1])?hex(requiredRootSharedChars(scene.input,4)):hex(Buffer.from(String(requiredRootSharedInteger(scene.input))));}catch(error){assert.ok(error instanceof RangeError);status='range';}assert.deepEqual([status,value,Number(scene.input.eof()),Number(scene.input.fail()),scene.position()],[row[3],row[4],...row.slice(5).map(Number)],row[1]+'/'+row[2]+' required');}else if(row[0]==='insert'){const values=numbers(row[2]);let attempts=0;const result=insertRootSharedNumber(values,Number(row[3]),(current,entry)=>{if(Number(row[1])>=2){attempts++;throw Object.assign(new Error('actual host allocation failure'),{code:'ENOMEM'});}current.push(entry);});assert.deepEqual([Number(result),values,attempts],[Number(row[4]),numbers(row[5]),Number(row[6])],row[1]+' insert');}}
});

test('기존 정수 출력은 중간 stream fail/범위 오류에서 보존하고 char 실패 접두는 원문대로 반환한다',(t)=>{
    const create=streams(t),a=create(Buffer.from('12345')),peek=a.input.peek.bind(a.input);let observed=0;a.input.peek=()=>{if(observed++>3){a.input.setFail();return null;}return peek();};const output={value:77};assert.equal(readRootSharedInteger(a.input,output),false);assert.equal(output.value,77);assert.equal(a.input.fail(),true);const b=create(Buffer.from('abc\0tail'));assert.equal(Buffer.from(requiredRootSharedChars(b.input,4)).toString(),'abc');assert.equal(b.input.peek(),0);assert.throws(()=>requiredRootSharedChars(b.input,4),/필수 문자열/u);assert.equal(b.input.fail(),true);
});

test('숫자 삽입은 실제 현재 순서/중복과 선택된 ENOMEM만 처리하며 다른 오류를 전파한다',()=>{
    const values=[];assert.equal(insertRootSharedNumber(values,0),true);assert.equal(insertRootSharedNumber(values,-1),true);assert.equal(insertRootSharedNumber(values,-1,()=>{throw new Error('미선택 append');}),false);assert.deepEqual(values,[0,0xffffffff]);assert.equal(insertRootSharedNumber(values,7,()=>{throw Object.assign(new Error('memory IO'),{code:'ENOMEM'});}),false);assert.deepEqual(values,[0,0xffffffff]);assert.throws(()=>insertRootSharedNumber(values,7,()=>{throw new Error('other IO');}),/other IO/u);assert.throws(()=>insertRootSharedNumber(values,7,null),/미연결/u);
});

test('C문자열은 raw 첫NUL 전을 빌리고 string 인자만 UTF-8로 보존한다',()=>{
    const source=Uint8Array.of(255,128,0,77),view=rootSharedCString(source);assert.deepEqual([...view],[255,128]);source[0]=42;assert.equal(view[0],42);assert.deepEqual(Buffer.from(rootSharedCString('한글\0tail')),Buffer.from('한글'));assert.throws(()=>rootSharedCString(null),/BYTE/u);
});
