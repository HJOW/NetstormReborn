// 실제 자산과 Client Gump 저장소에서 현재 카운터를 다시 읽는 관측을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {observeJsGumpCounters} from '../tools/gump-report.mjs';

test('실제 Client Gump 관측은 같은 현재 생성 상태를 읽는다',(t)=>{
 const {app}=netstormEditorClientScene(t),state=app._clientGump.createState(),before={count:state.count,serial:state.serial};
 assert.deepEqual(observeJsGumpCounters(app),before);assert.deepEqual({count:state.count,serial:state.serial},before);
});
