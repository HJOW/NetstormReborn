// CPP 현재 목록 관측과 실제 사용자 파일/보호 preload/초기화·배포 자산을 함께 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import {createHash} from 'node:crypto';
import {createRequire} from 'node:module';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {loadClientRootServerList,saveClientRootServerList} from '../src/network/root-server-list-disk.js';
import * as codec from '../src/host/options-codec.js';
import {stageApplication} from '../tools/package.mjs';
// 같은 실제 main 장치와 고정 저장 정책이다. renderer에는 require/Node를 공개하지 않는다.
const require=createRequire(import.meta.url),{ClientRootServerListFile,makeClientRootServerListHandler,MAX_ROOT_SERVER_BYTES}=require('../main/client-root-server-list.js'),{OptionsFileStore}=require('../main/options-file-store.js'),hex=(value)=>Buffer.from(value).toString('hex');
// 고유 임시 범위만 정리한다. 사용자/원본/다른 채팅의 경로는 생성/삭제하지 않는다.
function fixture(t) { const parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-client-list-')),user=path.join(root,'사용자'),data=path.join(root,'설치'),saved=path.join(user,'Saves','!rootservers.dat');fs.mkdirSync(data);t.after(()=>{assert.equal(path.dirname(root),parent);assert.ok(path.basename(root).startsWith('netstorm-client-list-'));fs.rmSync(root,{recursive:true,force:true});});return{root,user,data,saved}; }
// 실제 sandbox preload 코드의 제한 API만 실행한다. sendSync는 구조화 복사 후 같은 main handler를 호출한다.
function preload(handler) { let host;const calls=[];vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js',import.meta.url),'utf8'),{require:()=>({contextBridge:{exposeInMainWorld:(name,value)=>{assert.equal(name,'netstormHost');host=value;}},ipcRenderer:{sendSync:(channel,request)=>{calls.push(channel);assert.equal(channel,'netstorm:root-servers');const event={trusted:true};handler(event,structuredClone(request));return structuredClone(event.returnValue);}}}),console});return{host,calls}; }

test('CPP 실제16관측의 목록 교체/지연 체크섬·signed 값·79BYTE 부분검색과 이름 출력이 같다',()=>{
    const raw=fs.readFileSync(new URL('./fixtures/client-server-list-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-server-list-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=raw.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t')),g=new ClientLanNsInfoGlobals(),endpoint=new Uint8Array(80).fill(0xaa),title=new Uint8Array(80).fill(0xbb),subscriber={value:123};assert.equal(rows.length,16);assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.sha256);
    // 같은 현재 BYTE 전체를 그대로 비교한다. 기대값은 CPP 독립 실행 결과에서만 읽는다.
    const snapshot=(name,failed=false)=>assert.deepEqual(['client-list',name,String(g.serverListChecksum),String(g.servers.length),g.servers.map((row)=>Buffer.from(row,'latin1').toString('hex')+',').join(''),hex(g.serverName),hex(endpoint),hex(title),String(subscriber.value),String(Number(failed)),[g.current,g.zone,g.passedDiags,g.rootServerBroadcastPort,g.leaveMenuCommand,g.kickoffCommand,g.sortOptionsCommand,g.setOptionCommand,g.excludeTypeCommand,g.restoreTypeCommand].join(',')],rows.find((row)=>row[1]===name),'CPP 실제 '+name);
    snapshot('ctor');assert.ok(g.rosterOrder.every((value)=>value===0));g.loadServerNames(new Uint8Array(Buffer.from('AbC:1;First;9\r\nxxHOSTyy;Second;12\n\nraw\x80;d\xff;-3\0tail\n','latin1')));snapshot('load');g.upsertServer('HOST;Changed;21',true);snapshot('kept');g.upsertServer('HOST;Changed;21',false);snapshot('changed');g.upsertServer('New;Third;77',false);snapshot('append');g.upsertServer('NEW;Third;77',true);snapshot('duplicate');g.setServerValue(0,0xffffffff);snapshot('signed');g.upsertServer('',false);snapshot('empty');g.upsertServer('A'.repeat(84)+';'+'B'.repeat(84)+';42',false);snapshot('wide');g.readServerFields(3,endpoint,title,subscriber);snapshot('read-valid');g.readServerFields(-1,endpoint,title,subscriber);g.setServerValue(999,1);snapshot('read-invalid');g.serverSelection=3;g.resolveServerName();snapshot('name');g.serverSelection=-1;g.resolveServerName(()=>'LAN\0tail');snapshot('lan');assert.throws(()=>g.resolveServerName(()=>'x'.repeat(80)),RangeError);snapshot('lan-wide',true);assert.throws(()=>g.loadServerNames(new Uint8Array(257).fill(120)),RangeError);snapshot('bad-load',true);g.recalculateServerChecksum();snapshot('checksum');
});

test('같은 실제 파일은 사용자→설치 !목록→설치 기본 목록 순서로 읽고 빈 사용자 파일도 유지한다',(t)=>{
    const s=fixture(t),file=new ClientRootServerListFile(s.user,s.data),old=Buffer.from('old;name;1\r\n'),newer=Buffer.from('new;name;2\n');assert.equal(fs.existsSync(s.user),false);assert.equal(file.load(),null);assert.equal(fs.existsSync(s.user),false);fs.writeFileSync(path.join(s.data,'rootservers.dat'),old);assert.deepEqual(file.load(),new Uint8Array(old));fs.writeFileSync(path.join(s.data,'!rootservers.dat'),newer);assert.deepEqual(file.load(),new Uint8Array(newer));fs.mkdirSync(path.dirname(s.saved),{recursive:true});fs.writeFileSync(s.saved,Buffer.alloc(0));assert.equal(file.load().length,0);const g=new ClientLanNsInfoGlobals();g.servers=['keep'];loadClientRootServerList({nsInfoGlobals:()=>g},{rootServers:{load:()=>null}});assert.deepEqual(g.servers,['keep']);loadClientRootServerList({nsInfoGlobals:()=>g},{rootServers:{load:()=>file.load()}});assert.deepEqual(g.servers,[]);assert.deepEqual(fs.readFileSync(path.join(s.data,'!rootservers.dat')),newer);
});

test('실제 preload/현재 Client 파일명 고리·NUL/LF·상위BYTE 왕복은 사용자 파일만 쓰고 설치를 보존한다',(t)=>{
    const s=fixture(t),installed=path.join(s.data,'!rootservers.dat'),original=Buffer.from('original;name;3\r\n');fs.writeFileSync(installed,original);const file=new ClientRootServerListFile(s.user,s.data),handler=makeClientRootServerListHandler({getFile:()=>file,isTrustedSender:(event)=>event.trusted}),p=preload(handler),g=new ClientLanNsInfoGlobals(),trace=[],client={nsInfoGlobals:()=>g,gameDirectory:()=>{trace.push('game');return'game';},configuration:()=>({substituteLocal:(text)=>{assert.equal(text,'{DataDir}');trace.push('data');return'data';}}),files:()=>({fileNameOwner:()=>({format:(parts)=>{trace.push('format');assert.deepEqual(parts,[{kind:-2,text:'game'},{kind:-2,text:'data'},{kind:-3,text:'!rootservers.dat'}]);return'logical';}})})};assert.equal(Object.isFrozen(p.host.rootServers),true);assert.deepEqual(Object.keys(p.host.rootServers),['load','save']);assert.equal(p.host.rootServers.path,undefined);loadClientRootServerList(client,p.host);assert.deepEqual(g.servers,['original;name;3']);g.servers=['one\r\n','two\nline','three\0ignored','raw\x80;\xff;1'];assert.equal(saveClientRootServerList(client,p.host),true);assert.deepEqual(trace,['game','data','format']);const expected=Buffer.from('one\r\ntwo\nlinethree\nraw\x80;\xff;1\n','latin1');assert.deepEqual(fs.readFileSync(s.saved),expected);assert.deepEqual(p.host.rootServers.load(),new Uint8Array(expected));assert.deepEqual(fs.readFileSync(installed),original);assert.equal(p.calls.length,3);
});

test('출처/연산/경로/비BYTE/크기 거부는 파일 장치 선택 전에 실패하고 실제 읽기 오류는 fallback으로 숨기지 않는다',(t)=>{
    // 거부해야 할 서버 목록 요청들을 하나씩 보내 확인한다.
    const s=fixture(t);let selections=0;const file=new ClientRootServerListFile(s.user,s.data),handler=makeClientRootServerListHandler({getFile:()=>{selections++;return file;},isTrustedSender:(event)=>event.trusted});for(const [trusted,args] of [[false,[{op:'load'}]],[true,[]],[true,[{op:'read',path:'x'}]],[true,[{op:'load',path:'x'}]],[true,[{op:'save',rows:['가']}]], [true,[{op:'save',rows:['x'.repeat(MAX_ROOT_SERVER_BYTES)]}]]]){const event={trusted};handler(event,...args);assert.equal(event.returnValue.ok,false);}assert.equal(selections,0);assert.equal(fs.existsSync(s.user),false);const error=Object.assign(new Error('실제 권한 거부'),{code:'EACCES'}),broken=new ClientRootServerListFile(s.user,s.data,{io:{...fs,lstatSync:(name)=>{if(name===s.saved)throw error;return fs.lstatSync(name);}}});assert.throws(()=>broken.load(),(value)=>value===error);const p=preload(makeClientRootServerListHandler({getFile:()=>broken,isTrustedSender:()=>true}));assert.throws(()=>p.host.rootServers.load(),/실제 권한 거부/u);
});

test('짧은 쓰기/실제 write 실패도 다음 원문 행을 시도하며 부분 파일을 보존하고 descriptor를 반납한다',(t)=>{
    const s=fixture(t);let writes=0,closed=0;const file=new ClientRootServerListFile(s.user,s.data,{io:{...fs,writeSync:(fd,bytes)=>{writes++;if(writes===1)return 0;if(writes===2)throw new Error('실제 쓰기 실패');return fs.writeSync(fd,bytes);},closeSync:(fd)=>{closed++;return fs.closeSync(fd);}}});assert.equal(file.save(['first','second']),false);assert.equal(writes,4);assert.equal(closed,1);assert.deepEqual(fs.readFileSync(s.saved),Buffer.from('second\n'));assert.equal(new ClientRootServerListFile(s.user,s.data,{io:{...fs,openSync:()=>{throw new Error('실제 열기 실패');}}}).save(['later']),false);assert.deepEqual(fs.readFileSync(s.saved),Buffer.from('second\n'));
});

test('전체 초기화 뒤 같은 저장 관문은 늦은 서버 목록 게시를 막고 !목록을 되살리지 않는다',(t)=>{
    const s=fixture(t),file=new ClientRootServerListFile(s.user,s.data),store=new OptionsFileStore(s.user,{codec}),p=preload(makeClientRootServerListHandler({getFile:()=>file,isTrustedSender:()=>!store.isReset()}));assert.equal(store.isReset(),false);assert.equal(p.host.rootServers.save(['live;name;3']),true);store.resetAll();assert.equal(store.isReset(),true);assert.equal(fs.existsSync(s.saved),false);assert.throws(()=>p.host.rootServers.save(['late;name;4']),/호출자/u);assert.equal(fs.existsSync(s.saved),false);
});

test('읽기 전용 파일과 실제 사용자 Saves junction을 따라 쓰지 않고 원래 BYTE를 보존한다',(t)=>{
    const s=fixture(t),file=new ClientRootServerListFile(s.user,s.data);assert.equal(file.save(['keep']),true);fs.chmodSync(s.saved,0o444);assert.equal(file.save(['replace']),false);assert.deepEqual(fs.readFileSync(s.saved),Buffer.from('keep\n'));fs.chmodSync(s.saved,0o666);fs.unlinkSync(s.saved);fs.rmdirSync(path.dirname(s.saved));const target=path.join(s.root,'다른-저장소');fs.mkdirSync(target);fs.writeFileSync(path.join(target,'!rootservers.dat'),'untouched');fs.symlinkSync(target,path.dirname(s.saved),process.platform==='win32'?'junction':'dir');assert.throws(()=>file.load(),/디렉터리/u);assert.throws(()=>file.save(['escaped']),/디렉터리/u);assert.equal(fs.readFileSync(path.join(target,'!rootservers.dat'),'utf8'),'untouched');
});

test('새 배포 스테이지의 외장 Client 시작 목록은 원본 BYTE와 같고 웹 자산에는 추가하지 않는다',(t)=>{
    const s=fixture(t),stage=stageApplication(s.root),original=fs.readFileSync(new URL('../../assets/original-maps/d/!rootservers.dat',import.meta.url));assert.deepEqual(fs.readFileSync(path.join(stage.data,'d','!rootservers.dat')),original);assert.equal(fs.existsSync(new URL('../../webpj/www/data/d/!rootservers.dat',import.meta.url)),false);assert.ok(fs.readFileSync(path.join(stage.application,'main','client-root-server-list.js'),'utf8').includes('class ClientRootServerListFile'));
});
