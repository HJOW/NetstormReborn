// R 파일 기록의 실제 사용자 경로/바이너리 형식·열기 실패·부분 쓰기를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';

// main 전용 owner이며 renderer API로 공개하지 않는다.
const {RootPacketRecord}=createRequire(import.meta.url)('../main/root-packet-record.js');
// 시험이 직접 만든 절대 임시 경로만 재귀 정리한다. OS 임시 루트/다른 세션은 지우지 않는다.
function temporary(t) {
    const prefix=path.join(os.tmpdir(),'netstorm-e1642-'),root=fs.mkdtempSync(prefix);assert.ok(path.resolve(root).startsWith(path.resolve(prefix)));t.after(()=>fs.rmSync(root,{recursive:true,force:true}));return root;
}
// 현재 Connection/Clock 입력이다. 기대 바이트는 아래에서 별도로 해독한다.
function values() { return{clock:{wall:123.25,frameNumber:0x87654321},connection:{address:Uint8Array.of(2,0,0,1,127,2,3,4,...Array(12).fill(0)),sender:0xfedcba98},packet:Uint8Array.of(1,0x21,5,0,9,88,99)}; }

test('실제 기록은 생성/닫힘에 IO 없이 사용자 Diagnostics leaf에21BYTE 접두·선언 본문만 쓴다',t=>{
    const root=temporary(t),{clock,connection,packet}=values(),owner=new RootPacketRecord({root,clock});assert.equal(fs.existsSync(path.join(root,'Diagnostics')),false);owner.write(null,null,null,0);owner.open('..\\다른 경로\\패킷.rec\0ignored');owner.write(true,connection,packet,65535);clock.wall=-0;clock.frameNumber=4;connection.sender=3;owner.write(false,connection,packet,0);owner.close();owner.close();
    const file=fs.readFileSync(path.join(root,'Diagnostics','패킷.rec'));assert.equal(file.length,52);assert.equal(file[0],1);assert.equal(file.readDoubleLE(1),123.25);assert.equal(file.readUInt32LE(9),0x87654321);assert.deepEqual([...file.subarray(13,17)],[127,2,3,4]);assert.equal(file.readUInt32LE(17),0xfedcba98);assert.deepEqual([...file.subarray(21,26)],[1,0x21,5,0,9]);assert.equal(file[26],0);assert.ok(Object.is(file.readDoubleLE(27),-0));assert.equal(file.readUInt32LE(35),4);assert.equal(file.readUInt32LE(43),3);
    owner.open('패킷.rec');owner.close();assert.equal(fs.statSync(path.join(root,'Diagnostics','패킷.rec')).size,0);assert.deepEqual(fs.readdirSync(root),['Diagnostics']);
});

test('fopen 실패는 enabled1/NULL이며 다음 open/검증 실패는 먼저 이전 파일을 닫는다',t=>{
    const root=temporary(t),{clock}=values(),owner=new RootPacketRecord({root,clock});fs.mkdirSync(path.join(root,'Diagnostics','occupied'),{recursive:true});assert.doesNotThrow(()=>owner.open('occupied'));assert.throws(()=>owner.write(true,null,null,0),/NULL FILE/u);owner.close();assert.doesNotThrow(()=>owner.write(true,null,null,0));
    owner.open('old.rec');assert.throws(()=>owner.open('..'),/파일 이름/u);assert.throws(()=>owner.open('folder/'),/파일 이름/u);assert.throws(()=>owner.open('folder\\'),/파일 이름/u);assert.doesNotThrow(()=>owner.write(true,null,null,0));assert.equal(fs.statSync(path.join(root,'Diagnostics','old.rec')).size,0);
    fs.writeFileSync(path.join(root,'block'),'x');const blocked=new RootPacketRecord({root:path.join(root,'block'),clock});assert.throws(()=>blocked.open('x.rec'));assert.doesNotThrow(()=>blocked.write(true,null,null,0));
});

test('실제 짧은 헤더/선언 오류는 이미 쓴21BYTE 접두를 남기고 잘못된 주소는 쓰기 전에 거부한다',t=>{
    const root=temporary(t),{clock,connection,packet}=values(),owner=new RootPacketRecord({root,clock});t.after(()=>owner.close());const filename=path.join(root,'Diagnostics','partial.rec');owner.open('partial.rec');assert.throws(()=>owner.write(true,connection,new Uint8Array(3),0),/필드 물리/u);assert.equal(fs.statSync(filename).size,21);packet[2]=100;assert.throws(()=>owner.write(true,connection,packet,5),/선언\/물리/u);assert.equal(fs.statSync(filename).size,42);connection.address=new Uint8Array(7);assert.throws(()=>owner.write(true,connection,packet,0),/필드 물리/u);assert.equal(fs.statSync(filename).size,42);
});

test('기록은 원문의 여섯 쓰기·현재 getter·무시한 실패와 같은 Bind owner를 보존한다',()=>{
    const{clock,connection,packet}=values(),events=[],config={},transport={};let writes=0;
    const io={mkdirSync:()=>events.push('mkdir'),openSync:()=>{events.push('open');return 0;},closeSync:()=>events.push('close'),writeSync:(fd,bytes)=>{assert.equal(fd,0);events.push([...bytes]);writes++;if(writes===1){clock.wall=9.5;clock.frameNumber=7;connection.address[4]=99;connection.sender=6;}if(writes===2)throw new Error('write IO');return 0;}};
    const owner=new RootPacketRecord({root:path.resolve('unused'),clock,io});owner.bind(config,transport);assert.deepEqual(events,[]);config.openRecord('record');transport.record(false,connection,packet,0);assert.equal(writes,6);assert.deepEqual(events[2],[0]);assert.equal(Buffer.from(events[3]).readDoubleLE(),9.5);assert.deepEqual(events[4],[7,0,0,0]);assert.deepEqual(events[5],[127,2,3,4]);assert.deepEqual(events[6],[6,0,0,0]);assert.deepEqual(events[7],[1,0x21,5,0,9]);assert.equal(events.length,8);owner.close();assert.equal(events[8],'close');
});
