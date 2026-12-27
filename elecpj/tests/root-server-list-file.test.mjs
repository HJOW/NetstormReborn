// 실제 임시 파일에서 원문 EOF 중복·긴 줄 소비·raw BYTE/LF·읽기 실패/부분 쓰기와 설치 파일 보존을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';
import {RootServerList} from '../src/root/server-list.js';

// main의 실제 동기 파일 부모를 사용한다. DOM/renderer/게임은 실행하지 않는다.
const {RootServerListFiles}=createRequire(import.meta.url)('../main/root-server-list-file.js'),{RootSharedFileStorage}=createRequire(import.meta.url)('../main/root-shared-file-storage.js');
// 임시 설치 입력과 사용자 Saves를 분리한다. 정리 대상은 mkdtemp가 돌려준 이 시험의 절대 경로뿐이다.
function scene(t,files=new RootServerListFiles()) {
    const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-root-list-')),installed=path.join(root,'installed.dat'),saved=path.join(root,'Saves','rootservers.dat'),options={rootServersChecksum:0},names={format:(parts)=>{assert.deepEqual(parts,[{kind:-2,text:'..'},{kind:-2,text:'d'},{kind:-3,text:'rootservers.dat'}]);return '..\\d\\rootservers.dat';}},storage={workingFile:(name)=>{assert.equal(name,'..\\d\\rootservers.dat');return fs.existsSync(saved)?saved:installed;},writableFile:(name)=>{assert.equal(name,'rootservers.dat');fs.mkdirSync(path.dirname(saved),{recursive:true});return saved;}},list=new RootServerList(options,names,storage,files);
    t.after(()=>{const resolved=path.resolve(root),temporary=path.resolve(os.tmpdir());if(path.dirname(resolved)!==temporary||!path.basename(resolved).startsWith('netstorm-root-list-'))throw new Error('시험 임시 루트 정리 범위');fs.rmSync(resolved,{recursive:true,force:true});});return{root,installed,saved,options,list};
}
// 실효 UTF-8 행을 출력용으로만 해석한다. 저장/검사는 raw BYTE가 기준이다.
const text=(list,index)=>Buffer.from(list.entry(index)).toString('utf8');

test('실제 binary 파일의 개행 없는 마지막 BYTE 중복·내부CR·긴 줄 소비와 raw 상위BYTE를 보존한다',(t)=>{
    const{list,installed}=scene(t),input=Buffer.concat([Buffer.from('one\r\ntwo\rdiscard\n'+'A'.repeat(300)+'\nafter\n'),Buffer.from([255,128])]);fs.writeFileSync(installed,input);list.add('old',true);list.reload();assert.equal(list.count(),5);assert.equal(text(list,0),'one');assert.equal(text(list,1),'two');assert.equal(list.entry(2).length,256);assert.equal(text(list,3),'after');assert.deepEqual([...list.entry(4)],[255,128,128]);assert.deepEqual(fs.readFileSync(installed),input);
});

test('실제 사용자 Saves 저장·재읽기는 설치 입력을 보존하고 LF가 이미 있는 행을 그대로 쓴다',(t)=>{
    const{list,installed,saved}=scene(t),original=Buffer.from('installed\n');fs.writeFileSync(installed,original);list.flags=0;list.add('한글');list.add('has\ninside');list.add(Uint8Array.of(255,0,66));list.save();assert.deepEqual(fs.readFileSync(saved),Buffer.concat([Buffer.from('한글\nhas\ninside'),Buffer.from([255,10])]));assert.deepEqual(fs.readFileSync(installed),original);list.flags=7;list.reload();assert.equal(text(list,0),'한글');assert.equal(text(list,1),'has');assert.deepEqual([...list.entry(2)],[105,110,115,105,100,101,255]);
});

test('부재/조회 실패는 현재 표를 비우며 실제 열기/읽기 오류는 앞선 행과 close를 보존한다',(t)=>{
    const{list,installed,options}=scene(t);list.add('old',true);list.reload();assert.equal(list.count(),0);assert.equal(options.rootServersChecksum,0);fs.mkdirSync(installed);assert.throws(()=>list.reload());assert.equal(list.count(),0);
    const events=[],input=Buffer.from('first\nnext'),fault={statSync:()=>({}),openSync:()=>7,readSync:(file,buffer)=>{const offset=events.filter((entry)=>entry==='read').length;events.push('read');if(offset>=8)throw new Error('read IO');buffer[0]=input[offset];return 1;},closeSync:(file)=>events.push(['close',file])},broken=scene(t,new RootServerListFiles(fault));broken.list.add('old',true);assert.throws(()=>broken.list.reload(),/read IO/u);assert.equal(broken.list.count(),1);assert.equal(text(broken.list,0),'first');assert.equal(broken.options.rootServersChecksum,0);assert.deepEqual(events.at(-1),['close',7]);
});

test('쓰기 실패/부분 반환을 재시도하지 않고 다음 원문 쓰기와 close를 계속한다',(t)=>{
    const events=[],fault={openSync:(name,mode)=>{assert.equal(mode,'w+');return 9;},writeSync:(file,bytes,at,length)=>{events.push([...bytes.subarray(at,at+length)]);if(events.length===1)throw new Error('write IO');return length?1:0;},closeSync:(file)=>events.push(['close',file])},{list}=scene(t,new RootServerListFiles(fault));list.add('aa');list.add('bb\ncc');list.save();assert.deepEqual(events,[[97,97],[10],[98,98,10,99,99],['close',9]]);
});

// 원문이 만든 역슬래시 이름을 두 OS의 경로 규칙으로 각각 찾는다. 실제 파일은 만들지 않고 존재 조회만 기록한다. (2026-12-28 E3041)
test('서버 저장소는 원문의 역슬래시 경로를 Linux에서도 Saves와 자료 폴더의 파일로 찾는다',()=>{
    // 사용자 파일이 없는 경우의 설치 자료 후보까지 두 규칙에서 같은 자리를 가리켜야 한다.
    for(const [paths,root] of [[path.posix,'/game'],[path.win32,'C:\\game']]){
        const asked=[],storage=new RootSharedFileStorage(root,paths.join(root,'d'),paths.join(root,'user'),{paths,moduleDirectory:root,fs:{statSync(file){asked.push(file);throw Object.assign(new Error('부재'),{code:'ENOENT'});}}});
        assert.equal(storage.workingFile('d\\rootservers.dat'),paths.join(root,'d','rootservers.dat'));assert.deepEqual(asked,[paths.join(root,'user','Saves','rootservers.dat')]);
        storage.dataDirectory('.\\d\\');assert.equal(storage.dataFile('news.txt'),paths.join(root,'d','news.txt'));
    }
});
