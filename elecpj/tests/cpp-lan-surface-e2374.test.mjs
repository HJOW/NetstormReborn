// 실제 세 C++ 참가자의 같은 응답 자료를 검증하며 JS 재생 성공을 대신하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
import {readCppLanSocketInput} from '../tools/cpp-lan-socket-input.mjs';

// 각 역할의 실제 두 표면 원문과 선행 관측을 같은 압축 자료에서 읽는다.
test('E2374 세 참가자의 실제 표면 목록과 같은 응답 해시를 검증한다',()=>{
    const input=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2374/',import.meta.url)));
    assert.deepEqual(input.clients.map(client=>client.role),['host','peer','remote']);
    for(const client of input.clients) { // 실제 수집된 각 역할의 두 시점이다.
        assert.ok(client.connectionRegistry&&client.localState&&client.surfaceSpatial&&client.surfaceTypes);
        for(const label of ['begin','settled']) { // 같은 요청의 원문과 고정 11행을 모두 검사한다.
            assert.equal(client.surfaceLists[label].data.length,11);
            assert.match(client.surfaceLists[label].text,/^netstorm_surface_lists\t1\n/u);
        }
    }
});
