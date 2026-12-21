// 창 없이 실제 C++ 연결 등록소 관측과 JS owner의 독립 입력을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';
import {dumpCppConnectionRegistry,parseCppConnectionRegistry} from '../tools/cpp-connection-registry.mjs';
import {compareCppConnectionRegistry} from '../tools/cpp-connection-registry-compare.mjs';
import {applyConnectionRegistryInput} from './connection-registry-input.mjs';

// 독립 C++ 프로브의 최초와 명시 입력을 원래 바이트로 읽는다.
const bytes=fs.readFileSync(new URL('./fixtures/connection-registry-cpp-20261215.tsv',import.meta.url));
const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/connection-registry-cpp-20261215.tsv.json',import.meta.url),'utf8'));
const marker='netstorm_connection_registry\t1\n',snapshots=bytes.toString('utf8').split(marker).slice(1).map(part=>marker+part);

// 처음과 구별되는 모든 노드 입력이 실제 C++ 관측과 같은지 확인한다.
test('연결 Registry의 전체 표와 노드가 독립 C++ 원문과 같다',()=>{
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(snapshots.length,2);
    const registry=new RawConnectionRegistry();assert.equal(dumpCppConnectionRegistry(registry),snapshots[0]);
    applyConnectionRegistryInput(registry);const observed=dumpCppConnectionRegistry(registry);
    assert.equal(observed,snapshots[1]);assert.equal(dumpCppConnectionRegistry(registry),observed);
    const rows=parseCppConnectionRegistry(observed);assert.equal(rows[14][4],'2');assert.equal(rows[30][4],'1');assert.equal(rows[59][4],'2');
});

// 무효한 버전과 동일 토큰의 모순된 생존 관측을 거부한다.
test('연결 관측은 버전·물리·공유 관계의 손상을 거부한다',()=>{
    const original=snapshots[1];assert.throws(()=>parseCppConnectionRegistry(original.replace('connection_registry\t1','connection_registry\t4')),/판번호/u); // 판 2는 열13(지연 큐 대기 수), 판 3은 열14(대기 항목 내용)를 더한 유효 판이며 알 수 없는 판 4를 거부한다.
    const rows=parseCppConnectionRegistry(original).map(row=>row.slice());rows[59][5]='0';
    assert.throws(()=>parseCppConnectionRegistry(rows.map(row=>row.join('\t')).join('\n')+'\n'),/공유/u);
    rows[59][5]='-';assert.throws(()=>parseCppConnectionRegistry(rows.map(row=>row.join('\t')).join('\n')+'\n'),/물리/u);
});

// 양측 토큰 번호를 변경해도 NULL과 alias 및 노드 내용은 각각 판정한다.
test('연결 비교는 token 재번호를 허용하고 alias 변경과 미관측 buffer를 알린다',()=>{
    const rows=parseCppConnectionRegistry(snapshots[1]).map(row=>row.slice());
    const remap=token=>token==='0'?token:String((Number(token)+7)>>>0);
    for(const row of [rows[1],rows[3]]) for(let i=1;i<row.length;i+=1) row[i]=remap(row[i]); // 연결 토큰 표다.
    rows[4][2]=remap(rows[4][2]);
    for(let i=5;i<60;i+=1) rows[i][3]=remap(rows[i][3]); // 노드 목록도 같은 관계로 바꾼다.
    const changed=rows.map(row=>row.join('\t')).join('\n')+'\n',result=compareCppConnectionRegistry(snapshots[1],changed);
    assert.equal(result.differences,0);assert.ok(result.unresolved.some(item=>item.kind==='buffer-content'));assert.ok(result.unresolved.some(item=>item.kind==='unregistered-connection'));
    const registry=new RawConnectionRegistry();applyConnectionRegistryInput(registry);const view=registry.cleanup();view.pending[2]=view.pending[1];
    assert.ok(compareCppConnectionRegistry(snapshots[1],dumpCppConnectionRegistry(registry)).differences>0);
    registry.node(view.pending[1]).delayQueue={}; // 소유 큐의 내부가 이 관측에 없음을 확인한다.
    assert.ok(compareCppConnectionRegistry(snapshots[1],dumpCppConnectionRegistry(registry)).unresolved.some(item=>item.kind==='delay-queue-content'));
});

// 양쪽에서 같은 미등록 노드라도 그 대상의 물리는 미관측으로 남긴다.
test('미등록 노드는 별칭 일치만으로 물리 일치로 판정하지 않는다',()=>{
    const result=compareCppConnectionRegistry(snapshots[1],snapshots[1]);
    assert.equal(result.differences,0);
    assert.ok(result.unresolved.some(item=>item.kind==='unregistered-connection'&&item.slot===25));
});

// 판 2는 열13에 지연 큐 대기 수를 더하며 두 쪽이 모두 판 2이고 대기 수가 0이면 큐가 있어도 미해결로 남기지 않는다. (2026-12-22 WB EL-9-51)
test('연결 관측 판 2는 지연 큐 대기 수를 비교하고 0이면 미해결에서 뺀다', () => {
    const registry=new RawConnectionRegistry();applyConnectionRegistryInput(registry);
    const first=dumpCppConnectionRegistry(registry);assert.ok(first.startsWith('netstorm_connection_registry\t1\n')); // 기본은 기존 13열이다.
    const token=registry.view?.()?.pending?.[1]??[...registry.cleanup().pending].find(Boolean);
    registry.node(token).delayQueue={pending:()=>0,snapshot:()=>[]};
    const counted=dumpCppConnectionRegistry(registry,2);assert.ok(counted.startsWith('netstorm_connection_registry\t2\n'));
    const same=compareCppConnectionRegistry(counted,counted);assert.equal(same.differences,0);assert.deepEqual(same.unresolved.filter(item=>item.kind==='delay-queue-content'),[]);
    registry.node(token).delayQueue={pending:()=>2};
    const busy=dumpCppConnectionRegistry(registry,2),difference=compareCppConnectionRegistry(counted,busy);
    assert.ok(difference.differences>0); assert.ok(compareCppConnectionRegistry(busy,busy).unresolved.some(item=>item.kind==='delay-queue-content'));
    assert.throws(()=>dumpCppConnectionRegistry(registry,4),/판번호/u);
});

// 판 3은 대기 항목 내용(sender·타입·deadline 비트·packet)까지 비교하며 내용이 같으면 미해결에서 뺀다. (2026-12-22 WB EL-9-51)
test('연결 관측 판 3은 지연 큐 대기 항목 내용을 비교한다', () => {
    const registry=new RawConnectionRegistry();applyConnectionRegistryInput(registry);
    const token=[...registry.cleanup().pending].find(Boolean),entry=(packet,deadline=1.5)=>({sender:7,selectedType:3,deadline,packet:Uint8Array.from(packet)});
    registry.node(token).delayQueue={pending:()=>1,snapshot:()=>[entry([1,2,3,4])]};
    const base=dumpCppConnectionRegistry(registry,3);assert.ok(base.startsWith('netstorm_connection_registry\t3\n'));
    assert.match(base,/\t1\t7:3:3ff8000000000000:01020304\n/u); // deadline 1.5의 IEEE 비트와 packet hex다.
    const same=compareCppConnectionRegistry(base,base);assert.equal(same.differences,0);assert.deepEqual(same.unresolved.filter(item=>item.kind==='delay-queue-content'),[]);
    registry.node(token).delayQueue={pending:()=>1,snapshot:()=>[entry([1,2,3,5])]};
    assert.ok(compareCppConnectionRegistry(base,dumpCppConnectionRegistry(registry,3)).differences>0); // packet 한 바이트 차이를 잡는다.
    registry.node(token).delayQueue={pending:()=>1,snapshot:()=>[entry([1,2,3,4],2.5)]};
    assert.ok(compareCppConnectionRegistry(base,dumpCppConnectionRegistry(registry,3)).differences>0); // deadline 차이를 잡는다.
});
