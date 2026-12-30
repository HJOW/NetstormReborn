// 독립 C++ 관측과 실제 JS Client 연결 소유자를 결합한 재생 관측 검사다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientConnectionActivityGlobals} from '../../webpj/www/core/client-connection-activity-globals.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
import {ClientConnectionGlobals} from '../../webpj/www/core/client-connection-globals.js';
import {parseCppLocalState} from '../tools/cpp-local-state.mjs';
import {parseCppConnectionRegistry} from '../tools/cpp-connection-registry.mjs';
import {compareCppRuntimeJoinedObservations} from '../tools/cpp-runtime-joined-observation.mjs';
import {applyLocalStateInput} from './local-state-input.mjs';
import {applyConnectionRegistryInput} from './connection-registry-input.mjs';

// 두 독립 C++ 프로브의 최초·명시 입력을 읽으며 실제 LAN 동시 관측으로 취급하지 않는다.
const stateMarker='netstorm_local_state\t1\n',registryMarker='netstorm_connection_registry\t1\n';
const states=fs.readFileSync(new URL('./fixtures/local-state-cpp-20261215.tsv',import.meta.url),'utf8').split(stateMarker).slice(1).map(part=>stateMarker+part);
const registries=fs.readFileSync(new URL('./fixtures/connection-registry-cpp-20261215.tsv',import.meta.url),'utf8').split(registryMarker).slice(1).map(part=>registryMarker+part);
// 탭·줄바꿈 형식의 덤프 글로 행 배열을 되돌리는 함수이다.
const encode=rows=>rows.map(row=>row.join('\t')).join('\n')+'\n';

// 같은 실제 owner를 두 번 읽으며 없는 관측과 잘못된 결선을 구별한다.
test('실제 Client 소유자는 같은 State·Registry 관계와 미해결 물리를 보존한다',()=>{
    const local=new ClientLocalStateGlobals(),app={_clientLocal:local,_clientConnectionActivity:new ClientConnectionActivityGlobals(),_clientRandom:new ClientRandomGlobals(),_clientConnections:new ClientConnectionGlobals(local)};
    assert.equal(compareCppRuntimeJoinedObservations(app,{},'begin'),null);
    assert.throws(()=>compareCppRuntimeJoinedObservations(app,{},'bad'),/시점/u);
    const initial={localState:{begin:{text:states[0]}},connectionRegistry:{begin:{text:registries[0]}}};
    let result=compareCppRuntimeJoinedObservations(app,initial,'begin');
    assert.deepEqual(result.stateDifferences,[]);assert.equal(result.registryDifferences,0);assert.deepEqual(result.unresolved,[]);
    applyLocalStateInput(local,app._clientConnectionActivity,app._clientRandom);applyConnectionRegistryInput(app._clientConnections);
    const state=parseCppLocalState(states[1]).map(row=>row.slice()),registry=parseCppConnectionRegistry(registries[1]);
    state[11][31]=registry[4][2]; // 두 독립 C++ fixture를 결합한 합성 관계이며 실제 LAN 입력이 아니다.
    const fixture={localState:{settled:{text:encode(state)}},connectionRegistry:{settled:{text:registries[1]}}};
    result=compareCppRuntimeJoinedObservations(app,fixture,'settled');
    assert.deepEqual(result.stateDifferences,[]);assert.equal(result.registryDifferences,0);
    assert.ok(result.unresolved.some(item=>item.kind==='buffer-content'));
    assert.ok(result.unresolved.some(item=>item.kind==='unregistered-connection'));
    app._clientRandom.gameMode^=1;assert.ok(compareCppRuntimeJoinedObservations(app,fixture,'settled').stateDifferences.length>0);
    assert.throws(()=>compareCppRuntimeJoinedObservations(app,{connectionRegistry:fixture.connectionRegistry},'settled'),/원문 누락/u);
});
