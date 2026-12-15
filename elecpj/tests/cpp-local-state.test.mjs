// 창 없는 실제 C++ Client 상태 관측과 JS owner의 독립 입력을 비교한다.
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientConnectionActivityGlobals} from '../../webpj/www/core/client-connection-activity-globals.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
import {dumpCppLocalState,parseCppLocalState} from '../tools/cpp-local-state.mjs';
import {compareCppLocalState} from '../tools/cpp-local-state-compare.mjs';
import {applyLocalStateInput} from './local-state-input.mjs';

// 독립 C++ 프로브의 초기와 명시 입력 두 응답이다.
const bytes=fs.readFileSync(new URL('./fixtures/local-state-cpp-20261215.tsv',import.meta.url));
const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/local-state-cpp-20261215.tsv.json',import.meta.url),'utf8'));
const marker='netstorm_local_state\t1\n',snapshots=bytes.toString('utf8').split(marker).slice(1).map(part=>marker+part);

// 실제 C++ 수명·토큰 관측을 독립 JS owner의 같은 입력과 비교한다.
test('State·토큰·시계 표본·연결 활동의 원문이 독립 C++ 관측과 같다',()=>{
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(snapshots.length,2);
    const local=new ClientLocalStateGlobals(),activity=new ClientConnectionActivityGlobals(),random=new ClientRandomGlobals();
    assert.equal(dumpCppLocalState(local,activity,random),snapshots[0]);applyLocalStateInput(local,activity,random);
    const first=dumpCppLocalState(local,activity,random);assert.equal(first,snapshots[1]);assert.equal(dumpCppLocalState(local,activity,random),first);
    const rows=parseCppLocalState(first);assert.deepEqual(rows.slice(6,11).map(row=>row[3]),['2','2','2','1','0']);
    assert.equal(rows[8][4],'0');assert.equal(rows[8][5],''); // 길이0의 살아 있는 할당이다.
    assert.equal(rows[16].length,142);assert.equal(rows[18].length,256);
});

// 원문 손상과 구별 가능한 토큰 관계를 검증한다.
test('State 관측은 토큰 불일치·미등록과 빈 소유·폭 손상을 구별한다',()=>{
    const original=snapshots[1];
    assert.throws(()=>parseCppLocalState(original.replace('local_state\t1','local_state\t2')),/판번호/u);
    assert.throws(()=>parseCppLocalState(original.replace('zonePacket\t0\t1\t2','zonePacket\t0\t4\t2')),/토큰/u);
    assert.throws(()=>parseCppLocalState(original.replace('zonePacket\t1\t1\t2','zonePacket\t1\t1\t1')),/관계/u);
    assert.throws(()=>parseCppLocalState(original.replace('clockSamples\t70','clockSamples\t69')),/표본/u);
    assert.throws(()=>dumpCppLocalState({},new ClientConnectionActivityGlobals(),new ClientRandomGlobals()),/owner/u);
});

// 숫자 계산을 수행하지 않는 관측에서도 double 신호 비트가 보존되는지 검사한다.
test('State 시계 관측은 음수0과 신호 NaN의 원래 64비트를 보존한다',()=>{
    const local=new ClientLocalStateGlobals(),activity=new ClientConnectionActivityGlobals(),random=new ClientRandomGlobals(),view=new DataView(new ArrayBuffer(8));
    view.setBigUint64(0,0x7ff0000000000001n,true);local.monitorTime().deadline=view.getFloat64(0,true);activity.heartbeatEnd().bits=0x8000000000000000n;
    const rows=parseCppLocalState(dumpCppLocalState(local,activity,random));assert.equal(rows[13][8],String(0x7ff0000000000001n));assert.equal(rows[13][10],String(0x8000000000000000n));
});

// 다른 프로세스의 토큰 재번호와 실제 소유 관계의 변경을 구별한다.
test('State 비교는 Zone 별칭을 유지하고 연결 Registry 미관측을 알린다',()=>{
    const rows=parseCppLocalState(snapshots[1]).map(row=>row.slice()),map=new Map([['1','101'],['2','202'],['3','303'],['0','0']]);
    for(let i=0;i<5;i+=1) {rows[1+i][34]=map.get(rows[1+i][34]);rows[6+i][2]=map.get(rows[6+i][2]);} // 두 곳에 있는 같은 토큰을 함께 바꾼다.
    const encode=()=>rows.map(row=>row.join('\t')).join('\n')+'\n',same=compareCppLocalState(snapshots[1],encode());
    assert.deepEqual(same.differences,[]);assert.equal(same.unresolved.length,1);
    rows[2][34]='104';rows[7][2]='104';assert.equal(compareCppLocalState(snapshots[1],encode()).differences[0].field,'zone:0:1:same');
    rows[11][31]='0';assert.ok(compareCppLocalState(snapshots[1],encode()).differences.some(item=>item.field==='synchronizationConnection:null'));
});
