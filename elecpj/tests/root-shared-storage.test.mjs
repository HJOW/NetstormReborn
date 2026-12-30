// CPP 실제 관리 파일36관측과 사용자 경로/stream/쓰기 실패 수명을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import crypto from 'node:crypto';
import {createRequire} from 'node:module';

// 실제 파일은 메인 모듈만 사용하며 renderer에는 Node API를 제공하지 않는다.
const {RootTextFileInput,RootSharedFileStorage}=createRequire(import.meta.url)('../main/root-shared-file-storage.js');
// 실제 CPP stdout과 출처이며 파일/stream 상태 BYTE를 정규화하지 않는다.
const fixture=fs.readFileSync(new URL('./fixtures/root-shared-storage-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-shared-storage-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 검사마다 새로 소유하는 임시 루트만 만들고 검증한 경계 안에서 정리한다.
function scene(t,options={}) {
    const root=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-storage-js-')),working=path.join(root,'cwd'),data=path.join(root,'data'),user=path.join(root,'user'),moduleDirectory=path.join(root,'module');fs.mkdirSync(working);fs.mkdirSync(data);fs.mkdirSync(moduleDirectory);t.after(()=>{const absolute=path.resolve(root),parent=path.resolve(os.tmpdir())+path.sep;if(!absolute.startsWith(parent)||!path.basename(absolute).startsWith('netstorm-storage-js-'))throw new Error('검사 임시 루트 정리 경계');fs.rmSync(absolute,{recursive:true,force:true});});return{root,working,data,user,moduleDirectory,storage:new RootSharedFileStorage(working,data,user,{moduleDirectory,...options})};
}
// binary 입력 작성이며 CRT 텍스트 출력 변환을 섞지 않는다.
function write(file,bytes) { fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,bytes); }
// 경로 보고만 독립 임시 루트에 대한 상대 표기를 사용한다.
const relative=(s,file)=>path.relative(s.root,file).replaceAll('\\','/');
// 실제 byte 전체를 CPP TSV와 같은 hex로 직렬화한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');

test('CPP36관측의 사용자/설치 선택·leaf 관문·실제 저장/텍스트 get 상태가 같다',{skip:process.platform!=='win32'},(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,36);const s=scene(t),observed=[['constructor',Number(fs.existsSync(s.user))]];write(path.join(s.working,'list.txt'),'working');write(path.join(s.data,'news.txt'),'data');observed.push(['select','working',relative(s,s.storage.workingFile('list.txt'))],['select','data',relative(s,s.storage.dataFile('news.txt'))]);write(path.join(s.user,'Saves/news.txt'),'user');observed.push(['select','user',relative(s,s.storage.dataFile('news.txt'))]);s.storage.dataDirectory(path.join(s.root,'other'));observed.push(['select','changed',relative(s,s.storage.dataFile('new.txt'))],['select','nested',relative(s,s.storage.workingFile('sub/list.txt'))]);write(path.join(s.user,'Saves/list.txt'),'override');observed.push(['select','leaf',relative(s,s.storage.workingFile('sub/list.txt'))]);
    // Windows C++의 실제 경로 문법은 같은 Windows 장치에서 대조한다.
    const invalid=['','../x','sub/x','./x','C:\\x','.','..','x/','ok.txt'];for(let index=0;index<invalid.length;index++){let select='ok',output='ok';try{s.storage.dataFile(invalid[index]);}catch{select='invalid';}try{s.storage.writableFile(invalid[index]);}catch{output='invalid';}observed.push(['name',index,select,output]);}
    // 블랙리스트, 채팅 차단 목록, 주소 표를 저장하고 생성된 파일 바이트를 관측에 기록한다.
    const subscribers=[0xffffffff,0,0x80000000,0x7fffffff,55,55];s.storage.saveBlacklist(subscribers);s.storage.saveSubscribers('chatlist.txt',subscribers);for(const name of ['blacklist.txt','chatlist.txt'])observed.push(['saved',name,hex(fs.readFileSync(path.join(s.user,'Saves',name)))]);const addresses=['127.000.000.001','***.001.002.003'].map((text)=>{const bytes=new Uint8Array(16);bytes.set(Buffer.from(text));return bytes;});s.storage.saveAddresses(addresses);observed.push(['saved','ipbanlist.txt',hex(fs.readFileSync(path.join(s.user,'Saves/ipbanlist.txt')))]);addresses[1].fill(88);assert.throws(()=>s.storage.saveAddresses(addresses),/16BYTE/u);observed.push(['invalid-address','range',hex(fs.readFileSync(path.join(s.user,'Saves/ipbanlist.txt')))]);
    const samples=[Buffer.from('abc'),Buffer.from('abc\0tail'),Buffer.from('x\r\ny\rZ\r'),Buffer.from([26,116,97,105,108]),Buffer.from('A'.repeat(29)),Buffer.from('B'.repeat(30)),Buffer.from('C'.repeat(58)),Buffer.alloc(0),Buffer.from([255,128,13,10])];
    // 원문과 같은 최대29BYTE get/NUL 미소비·실제 eof/fail 관문이다.
    for(let index=0;index<samples.length;index++){write(path.join(s.working,'input.txt'),samples[index]);const input=s.storage.openWorking('input.txt');let step=0;while(!input.eof()&&!input.fail()){const bytes=input.getUntil(30,0);observed.push(['text',index,step++,hex(bytes),Number(input.eof()),Number(input.fail())]);}if(input.isOpen())input.close();}
    const missing=s.storage.openWorking('missing.txt');observed.push(['missing',Number(missing.isOpen()),Number(missing.eof()),Number(missing.fail())]);write(path.join(s.moduleDirectory,'server/Admin.server'),'bundled\r\n');const bundled=s.storage.openWorking('Admin.server');observed.push(['server',hex(bundled.getUntil(30,0))]);bundled.close();assert.deepEqual(observed.map((row)=>row.map(String)),rows);
});

test('현재 사용자 파일/조회 실패는 번들로 되돌리지 않고 설치 입력과 생성 없는 경로 선택을 보존한다',(t)=>{
    const s=scene(t);write(path.join(s.working,'Admin.server'),'working');write(path.join(s.moduleDirectory,'server/Admin.server'),'bundled');let input=s.storage.openWorking('Admin.server');assert.equal(Buffer.from(input.getUntil(30)).toString(),'working');input.close();assert.equal(fs.existsSync(s.user),false);write(path.join(s.user,'Saves/Admin.server'),'user');const calls=[],injected={...fs,openSync:(file,mode)=>{calls.push(file);if(file===path.join(s.user,'Saves/Admin.server'))throw Object.assign(new Error('user denied'),{code:'EACCES'});return fs.openSync(file,mode);}},storage=new RootSharedFileStorage(s.working,s.data,s.user,{fs:injected,moduleDirectory:s.moduleDirectory});input=storage.openWorking('Admin.server');assert.equal(input.isOpen(),false);assert.equal(input.fail(),true);assert.deepEqual(calls,[path.join(s.user,'Saves/Admin.server')]);assert.equal(fs.readFileSync(path.join(s.working,'Admin.server'),'utf8'),'working');
    const denied=new RootSharedFileStorage(s.working,s.data,s.user,{moduleDirectory:s.moduleDirectory,fs:{...fs,statSync:()=>{throw Object.assign(new Error('stat denied'),{code:'EACCES'});}}});assert.throws(()=>denied.dataFile('news.txt'),/stat denied/u);assert.throws(()=>denied.openWorking('Admin.server'),/stat denied/u);
});

test('실제 UTF-8 경로와 raw 주소 BYTE·OS별 개행을 보존하고 경로 탈출 생성을 거부한다',(t)=>{
    // UTF-8 경로와 원시 주소 바이트를 보존하며 리눅스 개행으로 저장하는지 확인한다.
    const s=scene(t,{platform:'linux'}),user=path.join(s.root,'사용자 폴더'),storage=new RootSharedFileStorage(s.working,s.data,user,{moduleDirectory:s.moduleDirectory,platform:'linux'});storage.saveSubscribers('한글 목록.txt',[0xffffffff,0x80000000]);assert.equal(fs.readFileSync(path.join(user,'Saves/한글 목록.txt'),'utf8'),'-1\n-2147483648\n');const address=new Uint8Array(16);address.set([255,128,13,10,0,77]);storage.saveAddresses([address]);assert.deepEqual([...fs.readFileSync(path.join(user,'Saves/ipbanlist.txt'))],[255,128,13,10,10]);for(const invalid of ['../escape','sub/file','.','..'])assert.throws(()=>storage.writableFile(invalid),/단일 파일/u);assert.equal(fs.existsSync(path.join(s.root,'escape')),false);assert.equal(fs.existsSync(path.join(s.working,'한글 목록.txt')),false);
});

test('stream read/close 실패는 완료 접두와 fail 상태를 보존하고 두 번 닫지 않는다',(t)=>{
    const s=scene(t),file=path.join(s.working,'broken.txt');write(file,'abcdef');let reads=0,closed=0;const input=new RootTextFileInput(file,{...fs,readSync:(...args)=>{if(reads++===2)throw new Error('read IO');return fs.readSync(...args);},closeSync:(fd)=>{closed++;fs.closeSync(fd);throw new Error('close IO');}});assert.equal(Buffer.from(input.getUntil(30)).toString(),'ab');assert.equal(input.fail(),true);assert.equal(input.eof(),false);assert.equal(input.get(),null);input.close();input.close();assert.equal(input.isOpen(),false);assert.equal(closed,1);
});

test('쓰기 실패/짧은 반환은 stream 실패로 남고 현재 목록 조회·후속 물리 검사와 close를 유지한다',(t)=>{
    // 두 번째 쓰기부터 실패하는 파일 장치를 주입해 stream 실패 뒤의 동작을 확인한다.
    const s=scene(t);let writes=0,closed=0,visited=0;const storage=new RootSharedFileStorage(s.working,s.data,s.user,{platform:'win32',fs:{...fs,writeSync:(fd,bytes,at,length)=>{writes++;if(writes===1)return fs.writeSync(fd,bytes,at,length);throw new Error('write IO');},closeSync:(fd)=>{closed++;fs.closeSync(fd);}}}),values={*[Symbol.iterator](){for(const value of [1,2,3]){visited++;yield value;}}};storage.saveSubscribers('prefix.txt',values);assert.equal(visited,3);assert.equal(writes,2);assert.equal(closed,1);assert.equal(fs.readFileSync(path.join(s.user,'Saves/prefix.txt'),'utf8'),'1\r\n');
    const failed=new RootSharedFileStorage(s.working,s.data,s.user,{fs:{...fs,openSync:()=>{throw new Error('open IO');}}});assert.doesNotThrow(()=>failed.saveBlacklist([1,2]));assert.throws(()=>failed.saveAddresses([new Uint8Array(16).fill(65)]),/16BYTE/u);const short=new RootSharedFileStorage(s.working,s.data,s.user,{fs:{...fs,writeSync:()=>1}});assert.doesNotThrow(()=>short.saveBlacklist([1,2]));
});
