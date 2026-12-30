// 실제 CPP FILE 관측과 renderer→sandbox preload→main의 사용자 기록/반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import {createRequire} from 'node:module';
import {createHash} from 'node:crypto';
import {ClientPacketRecord} from '../src/network/client-packet-record.js';
import * as codec from '../src/host/options-codec.js';
// 같은 실제 main 장치만 부르며 Node 권한은 sandbox API에 전달하지 않는다.
const require=createRequire(import.meta.url),{ClientPacketRecordFile,ClientPacketRecordFiles,makeClientPacketRecordHandler,MAX_PACKET_BYTES}=require('../main/client-packet-record.js'),{OptionsFileStore}=require('../main/options-file-store.js'),ID='00000000-0000-0000-0000-000000000001',OTHER='00000000-0000-0000-0000-000000000002';
// 자신이 만든 고유 임시 경로만 검증 후 반납한다.
function scope(t) { const parent=path.resolve(os.tmpdir()),root=fs.mkdtempSync(path.join(parent,'netstorm-packet-record-')),user=path.join(root,'사용자'),directory=path.join(user,'Diagnostics');t.after(()=>{assert.equal(path.dirname(root),parent);assert.ok(path.basename(root).startsWith('netstorm-packet-record-'));fs.rmSync(root,{recursive:true,force:true});});return{root,user,directory}; }
// 구조화 복사 경계를 거쳐 실제 preload가 공개한 세 연산만 반환한다.
function bridge(handler) { let host;const calls=[];vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js',import.meta.url),'utf8'),{require:()=>({contextBridge:{exposeInMainWorld:(_name,value)=>{host=value;}},ipcRenderer:{sendSync:(channel,input)=>{assert.equal(channel,'netstorm:packet-record');calls.push(structuredClone(input));const event={trusted:true};handler(event,structuredClone(input));return structuredClone(event.returnValue);}}}),console});return{host,calls}; }
// 실제 입력 행의 고정 x86 필드를 준비한다. 기대 FILE 바이트는 CPP fixture에서 읽는다.
function input(packet=Uint8Array.of(1,39,7,0,128,255,0)) { return{outgoing:true,wall:1.25,number:2,address:0x0501a8c0,sender:-7,packet}; }

test('실제 CPP6관측의 disabled·현재 프레임/WORD·부분 접두·NULL FILE·요청 DWORD가 보호 preload/사용자 파일과 같다',(t)=>{
    const s=scope(t),files=new ClientPacketRecordFiles(s.user);t.after(()=>files.dispose());const b=bridge(makeClientPacketRecordHandler({getFiles:()=>files,isTrustedSender:(event)=>event.trusted})),frame={wall:0,number:0},record=new ClientPacketRecord(frame,b.host.packetRecord),node={address:Uint8Array.of(2,0,0,0,192,168,1,5),sender:-7},rows=[],raw=fs.readFileSync(new URL('./fixtures/client-packet-record-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-packet-record-cpp-20261204.tsv.json',import.meta.url),'utf8')),hex=(name)=>fs.readFileSync(path.join(s.directory,name)).toString('hex');assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.sha256);assert.equal(Object.isFrozen(b.host.packetRecord),true);assert.deepEqual(Object.keys(b.host.packetRecord),['open','write','close']);record.write(true,node,new Uint8Array(),0);rows.push(['disabled',record.requested,+!fs.existsSync(s.user)]);assert.equal(b.calls.length,0);record.requested=7;record.open('../기록.bin\0ignored');frame.wall=1.25;frame.number=0x100000002;record.write(true,node,input().packet,1);frame.wall=-2.5;frame.number=0xffffffff;node.sender=11;node.address.set([127,0,0,1],4);record.write(false,node,Uint8Array.of(1,39,4,0),65535);record.close();rows.push(['two',hex('기록.bin'),record.requested]);record.open('partial.bin');assert.throws(()=>record.write(false,node,Uint8Array.of(1,39,12,0),4),/선언/u);record.close();rows.push(['partial',1,hex('partial.bin')]);record.open('short.bin');assert.throws(()=>record.write(true,node,Uint8Array.of(1,39),7),/WORD/u);record.close();rows.push(['short',1,hex('short.bin')]);fs.mkdirSync(path.join(s.directory,'blocked'));record.open('blocked');assert.deepEqual(record.state(),{enabled:1,file:false});assert.throws(()=>record.write(false,node,input().packet,4),/NULL FILE/u);record.close();record.write(false,node,new Uint8Array(),0);rows.push(['missing',1,record.requested]);assert.throws(()=>record.open('.'),/파일 이름/u);assert.throws(()=>record.write(false,node,input().packet,4),/NULL FILE/u);record.close();rows.push(['invalid',1,1,record.requested]);assert.equal(rows.map((row)=>row.join('\t')).join('\n')+'\n',raw.toString('utf8'));
});

test('disabled도 실제 주소/송신자를 먼저 읽지만 본문/프레임/UUID/파일을 요구하지 않고 요청 DWORD를 보존한다',()=>{
    const order=[],host={open:()=>{throw new Error('미선택 open');},write:()=>{throw new Error('미선택 write');},close:()=>{throw new Error('미선택 close');}},frame={get wall(){throw new Error('미선택 wall');}},record=new ClientPacketRecord(frame,host);record.requested=-1;record.write(true,{get address(){order.push('address');return new Uint8Array(8);},get sender(){order.push('sender');return 9;}},null,0);assert.deepEqual(order,['address','sender']);record.close();assert.equal(record.requested,0xffffffff);assert.deepEqual(record.state(),{enabled:0,file:false});assert.throws(()=>record.write(false,{address:new Uint8Array(7)},null,0),/물리/u);assert.throws(()=>new ClientPacketRecord(null,host),/프레임/u);
});

test('IPC 출처/ID/필드/폭/경로 거부는 실제 파일 장치 선택보다 먼저 실패한다',(t)=>{
    // 신뢰되지 않거나 잘못된 요청들이 파일 장치를 고르기 전에 거부되는지 확인한다.
    const s=scope(t);let selected=0;const handler=makeClientPacketRecordHandler({getFiles:()=>{selected++;return new ClientPacketRecordFiles(s.user);},isTrustedSender:(event)=>event.trusted});for(const [trusted,args] of [[false,[{op:'close',id:ID}]],[true,[]],[true,[{op:'close',id:ID,path:'escape'}]],[true,[{op:'open',id:ID,name:'x:ads'}]],[true,[{op:'open',id:ID,name:'NUL.txt'}]],[true,[{op:'open',id:ID,name:'..'}]],[true,[{op:'close',id:{}}]],[true,[{op:'close',id:'../escape'}]],[true,[{op:'write',id:ID,record:{...input(),packet:new Uint8Array(MAX_PACKET_BYTES+1)}}]],[true,[{op:'write',id:ID,record:{...input(),sender:0x80000000}}]]]){const event={trusted};handler(event,...args);assert.equal(event.returnValue.ok,false);}assert.equal(selected,0);assert.equal(fs.existsSync(s.user),false);
});

test('실제 짧은 fwrite/실패도 나머지 다섯 호출/flush를 계속하고 앞선 부분 파일을 롤백하지 않는다',(t)=>{
    const s=scope(t);let writes=0,flushes=0,closes=0;const file=new ClientPacketRecordFile(s.user,{io:{...fs,writeSync:(fd,bytes)=>{writes++;if(writes===1)return 0;if(writes===2)throw new Error('쓰기 실패');return fs.writeSync(fd,bytes);},fsyncSync:(fd)=>{flushes++;fs.fsyncSync(fd);},closeSync:(fd)=>{closes++;fs.closeSync(fd);}}});assert.equal(file.open('partial.bin'),true);assert.equal(file.write(input()),false);file.close();assert.equal(writes,6);assert.equal(flushes,1);assert.equal(closes,1);assert.equal(fs.readFileSync(path.join(s.directory,'partial.bin')).length,19);const next=new ClientPacketRecordFile(s.user,{io:{...fs,openSync:()=>{throw new Error('열기 실패');}}});assert.equal(next.open('absent.bin'),false);assert.throws(()=>next.write(input()),/NULL FILE/u);
});

test('이전 Client의 늦은 close와 문서 최종 반납은 새 세대 FILE을 혼동하지 않는다',(t)=>{
    const s=scope(t),files=new ClientPacketRecordFiles(s.user);t.after(()=>files.dispose());files.open(ID,'old.bin');files.open(OTHER,'new.bin');files.close(ID);assert.equal(files.write(OTHER,input()),true);files.dispose();assert.throws(()=>files.write(OTHER,input()),/owner/u);assert.equal(fs.readFileSync(path.join(s.directory,'old.bin')).length,0);assert.equal(fs.readFileSync(path.join(s.directory,'new.bin')).length,28);assert.equal(files.close(ID),true);
});

test('읽기 전용 파일과 실제 Diagnostics junction은 기존 BYTE/외부 폴더를 보존한다',(t)=>{
    const s=scope(t),file=new ClientPacketRecordFile(s.user);file.open('keep.bin');file.write(input());file.close();const saved=path.join(s.directory,'keep.bin'),before=fs.readFileSync(saved);fs.chmodSync(saved,0o444);assert.equal(file.open('keep.bin'),false);assert.deepEqual(fs.readFileSync(saved),before);fs.chmodSync(saved,0o666);fs.unlinkSync(saved);fs.rmdirSync(s.directory);const target=path.join(s.root,'다른-진단');fs.mkdirSync(target);fs.writeFileSync(path.join(target,'keep.bin'),'keep');fs.symlinkSync(target,s.directory,process.platform==='win32'?'junction':'dir');assert.throws(()=>file.open('keep.bin'),/디렉터리/u);assert.equal(fs.readFileSync(path.join(target,'keep.bin'),'utf8'),'keep');
});

test('실제 Reset All 뒤 같은 저장 관문은 늦은 패킷 기록 쓰기/재개방을 막는다',(t)=>{
    const s=scope(t),store=new OptionsFileStore(s.user,{codec}),files=new ClientPacketRecordFiles(s.user);t.after(()=>files.dispose());const p=bridge(makeClientPacketRecordHandler({getFiles:()=>files,isTrustedSender:()=>!store.isReset()}));assert.equal(p.host.packetRecord.open(ID,'live.bin'),true);p.host.packetRecord.write(ID,input());store.resetAll();const before=fs.readFileSync(path.join(s.directory,'live.bin'));assert.throws(()=>p.host.packetRecord.write(ID,input()),/호출자/u);assert.throws(()=>p.host.packetRecord.open(OTHER,'late.bin'),/호출자/u);assert.deepEqual(fs.readFileSync(path.join(s.directory,'live.bin')),before);assert.equal(fs.existsSync(path.join(s.directory,'late.bin')),false);
});

test('문서의 FILE owner 상한은 기존 기록을 보존하고 반납한 자리만 다시 연다',(t)=>{
    const s=scope(t),files=new ClientPacketRecordFiles(s.user);t.after(()=>files.dispose());for(let index=0;index<32;index++)assert.equal(files.open(String(index),'owner-'+index+'.bin'),true); // 상한까지 자기 실제 파일만 연다.
    assert.throws(()=>files.open('over','overflow.bin'),/상한/u);assert.equal(fs.existsSync(path.join(s.directory,'overflow.bin')),false);assert.equal(files.write('31',input()),true);files.close('0');assert.equal(files.open('over','replacement.bin'),true);files.dispose();assert.equal(fs.readFileSync(path.join(s.directory,'owner-31.bin')).length,28);
});
