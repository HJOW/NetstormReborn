// 결과를 초기 입력으로 대입하지 않도록 같은 실행의 실제 할당 입력/위치/출처를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {parseCppStateAllocationTable,CppStateAllocationTapeSource} from '../tools/cpp-state-allocation-table.mjs';
import {readCppLanSocketInput} from '../tools/cpp-lan-socket-input.mjs';

// 실제 관측 형식을 검사할 최소 시각 파일이며 원본 fixture는 수정하지 않는다.
function timeTape(){
    const bytes=Buffer.alloc(8+4*14);bytes.write('NSTIME02');
    for(let pair=0;pair<3;pair++){ // 경계0/2/1과 그 사이 밀리초 호출을 명시한다.
        const at=8+pair*14,events=[[4,0,1,3],[1,4,4,2],[1,5,4,1]][pair];bytes[at]=events[0];bytes.writeUInt32LE(events[1],at+1);bytes[at+5]=events[2];bytes.writeUInt32LE(events[3],at+6);bytes.writeUInt32LE(1,at+10);
    }
    bytes[8+3*14]=127;return bytes;
}
// 서로 다른 두 호출자/슬롯의 할당 입력이며 초기화된 State나 송신 결과가 아니다.
const text='netstorm_state_allocation\t1\n1\t5\t0\t2\t0\t1\t28\t'+'79'.repeat(28)+'\n2\t5\t0\t2\t0\t2\t28\t'+'a5'.repeat(28)+'\n3\t5\t2\t5\t1\t4294967295\t28\t'+'ff'.repeat(28)+'\nend\t3\n';
// 같은 시각 기록에 명시된 실제 경계다.
const frameTable={rows:[{frame:5,phase:0,offset:1},{frame:5,phase:2,offset:4},{frame:5,phase:1,offset:6}]};
// 파서가 별도 시각을 실행하지 않고 실제 파일 범위를 교차 검증하도록 연결한다.
function parse(value=text){return parseCppStateAllocationTable(Buffer.from(value),{timeTape:timeTape(),frameTable});}

test('State 할당 입력은 같은 위치의 Native 슬롯과 Session 호출을 원시28BYTE로 보존한다',()=>{
    const table=parse();assert.equal(table.calls,3);assert.deepEqual(table.rows.map(row=>[row.site,row.slot,row.data]),[[0,1,'79'.repeat(28)],[0,2,'a5'.repeat(28)],[1,0xffffffff,'ff'.repeat(28)]]);
});

test('State 할당 입력은 부분 마감·열·순번·호출자/슬롯·폭·원시 BYTE 오류를 거부한다',()=>{
    for(const value of [text.slice(0,-1),text.replace('end\t3','end\t2'),text.replace('1\t5','2\t5'),text.replace('0\t1\t28','2\t1\t28'),text.replace('0\t1\t28','0\t9\t28'),text.replace('1\t4294967295','1\t4294967294'),text.replace('\t28\t','\t27\t'),text.replace('79'.repeat(28),'79'.repeat(27)),text.replace('a5'.repeat(28),'A5'.repeat(28)),text.replace('1\t5','01\t5')]){ // 각 독립 실패를 입력 보정 없이 거부한다.
        assert.throws(()=>parse(value),/State/u);
    }
});

test('State 할당 입력은 같은 시각 파일의 프레임·phase·소비 위치를 검증한다',()=>{
    for(const value of [text.replace('1\t5\t0','1\t6\t0'),text.replace('1\t5\t0','1\t5\t2'),text.replace('3\t5\t2\t5','3\t5\t2\t7'),text.replace('2\t5\t0\t2','2\t5\t0\t1')]){ // 다른 실행/역행/없는 시각 위치를 섞지 않는다.
        assert.throws(()=>parse(value),/State/u);
    }
});

test('State 할당 공급원은 실패 시 출력/소비 위치를 유지하고 외부 표 변조를 차단한다',()=>{
    const table=parse(),where={frame:5,phase:0,offset:1},source=new CppStateAllocationTapeSource(table,()=>where),bytes=new Uint8Array(28).fill(0x33);
    table.rows[0].data='00'.repeat(28);source.peek().data='00'.repeat(28);
    assert.throws(()=>source.fill(bytes,0,1),/위치/u);assert.deepEqual(bytes,new Uint8Array(28).fill(0x33));assert.deepEqual(source.progress(),{consumed:0,remaining:3});
    where.offset=2;assert.throws(()=>source.fill(bytes,0,2),/위치/u);assert.throws(()=>source.fill(new Uint8Array(27),0,1),/위치/u);source.fill(bytes,0,1);assert.deepEqual(bytes,new Uint8Array(28).fill(0x79));
    bytes.fill(0);source.fill(bytes,0,2);assert.deepEqual(bytes,new Uint8Array(28).fill(0xa5));assert.throws(()=>source.assertComplete(),/미소비/u);
    where.phase=2;where.offset=5;source.fill(bytes,1,0xffffffff);assert.deepEqual(bytes,new Uint8Array(28).fill(0xff));source.assertComplete();assert.equal(source.peek(),null);assert.throws(()=>source.fill(bytes,1,0xffffffff),/위치/u);
});

test('새 실제 C++ 할당 입력은 같은 실행의 IO/CRT/프레임에 속하고 옛 실행은 부재를 유지한다',()=>{
    const input=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238',import.meta.url)));
    assert.equal(input.manifest.stateAllocation,true);assert.equal(input.manifest.crtClock,true);
    for(const client of input.clients){ // 실제 기록만 공급하고 각 원문 호출 이후 완전 소비를 확인한다.
        assert.ok(client.stateAllocation.calls>0);let where;const source=new CppStateAllocationTapeSource(client.stateAllocation,()=>where);
        for(const row of client.stateAllocation.rows){where=row;const bytes=new Uint8Array(28);source.fill(bytes,row.site,row.slot);assert.equal(Buffer.from(bytes).toString('hex'),row.data);} // 초기화 전 입력 BYTE를 그대로 비교한다.
        source.assertComplete();
    }
    const old=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2233',import.meta.url)));assert.ok(old.clients.every(client=>client.stateAllocation===null));
});

test('State 할당 선언/압축 원문 존재와 실제 원시 해시는 임시 사본에서도 검증한다',t=>{
    const directory=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-state-allocation-')),fixture=path.join(directory,'fixture'); // 이 검사만 소유한 OS 임시 경로다.
    t.after(()=>fs.rmSync(directory,{recursive:true,force:true}));fs.cpSync(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238',import.meta.url)),fixture,{recursive:true});
    const filename=path.join(fixture,'manifest.json'),original=JSON.parse(fs.readFileSync(filename,'utf8')),changed=structuredClone(original);changed.stateAllocation=false;fs.writeFileSync(filename,JSON.stringify(changed));assert.throws(()=>readCppLanSocketInput(fixture),/State/u);
    const damaged=structuredClone(original);damaged.raw.host['state-allocation.tsv'].sha256='0'.repeat(64);fs.writeFileSync(filename,JSON.stringify(damaged));assert.throws(()=>readCppLanSocketInput(fixture),/State/u);
});
