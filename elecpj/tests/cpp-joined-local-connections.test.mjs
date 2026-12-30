// 별도 C++ 관측의 합성 봉투에서 동기화 칸과 미해결을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {parseCppLocalState} from '../tools/cpp-local-state.mjs';
import {parseCppConnectionRegistry} from '../tools/cpp-connection-registry.mjs';
import {compareCppJoinedLocalConnections} from '../tools/cpp-joined-local-connections.mjs';

// 두 독립 프로브의 명시 입력이며 실제 LAN에서 함께 수집한 값은 아니다.
const stateMarker='netstorm_local_state\t1\n',registryMarker='netstorm_connection_registry\t1\n';
const stateFile=fs.readFileSync(new URL('./fixtures/local-state-cpp-20261215.tsv',import.meta.url),'utf8'),registryFile=fs.readFileSync(new URL('./fixtures/connection-registry-cpp-20261215.tsv',import.meta.url),'utf8');
// 탭·줄바꿈 형식의 덤프 글로 행 배열을 되돌리는 함수이다.
const encode=rows=>rows.map(row=>row.join('\t')).join('\n')+'\n';

// 동일 물리 속 실제 연결만 해석하고 buffer 미관측을 숨기지 않는다.
test('State·Registry 결합은 같은 토큰과 생존 관계를 확인한다',()=>{
    const local=parseCppLocalState(stateMarker+stateFile.split(stateMarker)[2]).map(row=>row.slice()),reg=parseCppConnectionRegistry(registryMarker+registryFile.split(registryMarker)[2]);
    local[11][31]=reg[4][2];const state=encode(local),registry=encode(reg),result=compareCppJoinedLocalConnections(state,registry,state,registry);
    assert.deepEqual(result.stateDifferences,[]);assert.equal(result.registryDifferences,0);assert.equal(result.synchronization.expected.status,'2');assert.equal(result.unresolved[0].kind,'buffer-content');
    local[11][31]='0';assert.throws(()=>compareCppJoinedLocalConnections(encode(local),registry,state,registry),/불일치/u);
});

// 이미 반환된 동기화 노드의 실제 의미는 복원하지 않는다.
test('State·Registry 결합은 미등록 동기화 노드를 미해결로 남긴다',()=>{
    const local=parseCppLocalState(stateMarker+stateFile.split(stateMarker)[2]).map(row=>row.slice()),reg=parseCppConnectionRegistry(registryMarker+registryFile.split(registryMarker)[2]).map(row=>row.slice());
    local[11][31]='3735928559';reg[4][2]='3735928559';reg[59]=['node','sync','0','3735928559','1',...Array(8).fill('-')];
    const result=compareCppJoinedLocalConnections(encode(local),encode(reg),encode(local),encode(reg));
    assert.ok(result.unresolved.some(item=>item.kind==='unregistered-connection'&&item.slot===54));
});
