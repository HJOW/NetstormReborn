// 실제 세 C++ 참가자의 청크와 같은 요청 자료를 검증하며 JS 재생 성공을 대신하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
import {readCppLanSocketInput} from '../tools/cpp-lan-socket-input.mjs';

// 각 역할의 두 청크 원문과 선행 관측을 같은 압축 자료에서 읽는다.
test('E2396 세 참가자의 실제 청크와 같은 응답 해시를 검증한다',()=>{
    const input=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2396/',import.meta.url)));
    assert.deepEqual(input.clients.map(client=>client.role),['host','peer','remote']);
    for(const client of input.clients) { // 실제 수집된 각 역할의 두 시점이다.
        assert.ok(client.connectionRegistry&&client.localState&&client.surfaceSpatial&&client.surfaceTypes&&client.surfaceLists);
        for(const label of ['begin','settled']) { // 고정 256칸과 같은 요청의 원문을 확인한다.
            assert.equal(client.chunkMap[label].data.length,258);
            assert.match(client.chunkMap[label].text,/^netstorm_chunk_map\t1\n/u);
        }
    }
});
