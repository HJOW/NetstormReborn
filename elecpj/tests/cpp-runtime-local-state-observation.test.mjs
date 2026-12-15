// 원래 실제 owner를 쓰며 없는 입력과 미해결 token을 구별한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientConnectionActivityGlobals} from '../../webpj/www/core/client-connection-activity-globals.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
import {compareCppRuntimeLocalStateObservations} from '../tools/cpp-runtime-local-state-observation.mjs';
import {applyLocalStateInput} from './local-state-input.mjs';

// 실제 C++ 프로브의 최초와 명시 입력이다.
const marker='netstorm_local_state\t1\n',parts=fs.readFileSync(new URL('./fixtures/local-state-cpp-20261215.tsv',import.meta.url),'utf8').split(marker),first=marker+parts[1],second=marker+parts[2];

// 관측이 없을 때 성공 배열을 합성하지 않고 실제 값을 대조한다.
test('같은 State 관측은 미수집·차이·동기화 미해결을 구분한다',()=>{
    const app={_clientLocal:new ClientLocalStateGlobals(),_clientConnectionActivity:new ClientConnectionActivityGlobals(),_clientRandom:new ClientRandomGlobals()};
    assert.equal(compareCppRuntimeLocalStateObservations(app,{},'begin'),null);
    assert.throws(()=>compareCppRuntimeLocalStateObservations(app,{},'bad'),/시점/u);
    const fixture={localState:{begin:{text:first},settled:{text:second}}};
    let result=compareCppRuntimeLocalStateObservations(app,fixture,'begin');assert.deepEqual(result.differences,[]);assert.deepEqual(result.unresolved,[]);
    applyLocalStateInput(app._clientLocal,app._clientConnectionActivity,app._clientRandom);
    result=compareCppRuntimeLocalStateObservations(app,fixture,'settled');assert.deepEqual(result.differences,[]);assert.equal(result.unresolved.length,1);
    app._clientRandom.gameMode^=1;assert.ok(compareCppRuntimeLocalStateObservations(app,fixture,'settled').differences.length>0);
});
