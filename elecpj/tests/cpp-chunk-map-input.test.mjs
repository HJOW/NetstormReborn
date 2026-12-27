// 새 sidecar의 연결/손상 거부만 합성 임시 자료로 검사하며 실제 LAN 관측 완료로 세지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { gunzipSync, gzipSync } from 'node:zlib';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { replayInputHash } from '../tools/cpp-lan-replay-input.mjs';
// Linux·맥에는 python 이름이 없는 배포판이 많아 python3을 부른다. (2026-12-28 E3041)
const PYTHON = process.platform === 'win32' ? 'python' : 'python3';

// 시험이 직접 만든 임시 폴더만 확인한 뒤 재귀 정리한다.
function removeOwnedTemporary(temporary) {
    const resolved = fs.realpathSync(temporary), parent = fs.realpathSync(os.tmpdir());
    if (path.dirname(resolved) !== parent || !path.basename(resolved).startsWith('netstorm-spatial-input-')) throw new Error('공간 시험 임시 경로 오류');
    fs.rmSync(resolved, { recursive: true, force: true });
}

// Python parser·수집·패커는 같은 합성 응답과 선언·손상을 검사한다.
test('Python 청크 수집과 패커는 같은 응답을 보존한다',()=>{
    for(const file of ['chunk-map-parser-python.py','chunk-map-capture-python.py','chunk-map-pack-python.py']) { // 각 독립 검사 결과를 빠짐없이 확인한다.
        const result=spawnSync(PYTHON,['-X','utf8',fileURLToPath(new URL('./'+file,import.meta.url))],{encoding:'utf8',windowsHide:true});
        assert.ifError(result.error);assert.equal(result.status,0,result.stdout+result.stderr);
    }
});

// 청크를 포함한 같은 응답의 열 조각과 손상을 대조한다.
test('청크 입력은 같은 응답 열 조각 해시를 전부 검증한다', () => {
    const temporary = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-spatial-input-')); // 원본 fixture를 수정하지 않는 자기 임시 복사본이다.
    try {
        fs.cpSync(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url), temporary, { recursive: true });
        const manifestPath = path.join(temporary, 'manifest.json'), resultPath = path.join(temporary, 'result.json'), manifest = JSON.parse(fs.readFileSync(manifestPath)), result = JSON.parse(fs.readFileSync(resultPath)); // 기존 실제 입력에 명시 합성 sidecar를 붙이는 직렬화 시험이다.
        const sidecar = Buffer.from('netstorm_gameplay_globals\t1\n' + fs.readFileSync(new URL('./fixtures/gameplay-globals-cpp-20261215.tsv', import.meta.url), 'utf8').split('netstorm_gameplay_globals\t1\n')[1]); // 창 없는 C++ 초기값이며 LAN 관측이 아니다.
        const owners = Buffer.from('netstorm_gameplay_owners\t1\n' + fs.readFileSync(new URL('./fixtures/gameplay-owners-cpp-20261215.tsv', import.meta.url), 'utf8').split('netstorm_gameplay_owners\t1\n')[1]); // 실제 LAN 수집이 아닌 독립 C++ 초기 owner 입력이다.
        const surface = fs.readFileSync(new URL('./fixtures/surface-types-cpp-20261215.tsv',import.meta.url)); // 합성 응답의 독립 C++ 관측이다.
        const spatial = gunzipSync(fs.readFileSync(new URL('./fixtures/surface-spatial-cpp-20261215.tsv.gz',import.meta.url))); // 독립 C++ 풀의 합성 응답이다.
        const stateMarker='netstorm_local_state\t1\n',state=Buffer.from(stateMarker+fs.readFileSync(new URL('./fixtures/local-state-cpp-20261215.tsv',import.meta.url),'utf8').split(stateMarker)[1]); // 독립 C++ 관측이며 실제 LAN 입력은 아니다.
        const registryMarker='netstorm_connection_registry\t1\n',registry=Buffer.from(registryMarker+fs.readFileSync(new URL('./fixtures/connection-registry-cpp-20261215.tsv',import.meta.url),'utf8').split(registryMarker)[1]); // 독립 C++ 초기값이며 같은 LAN 수집은 아니다.
        const listsMarker='netstorm_surface_lists\t1\n',lists=Buffer.from(listsMarker+fs.readFileSync(new URL('./fixtures/surface-lists-cpp-20261215.tsv',import.meta.url),'utf8').split(listsMarker)[1]); // 독립 C++ 최초 관측을 합성 봉투에 넣으며 실제 LAN 입력은 아니다.
        const chunkMarker='netstorm_chunk_map\t1\n',chunk=Buffer.from(chunkMarker+fs.readFileSync(new URL('./fixtures/chunk-map-cpp-20261215.tsv',import.meta.url),'utf8').split(chunkMarker)[1]); // 독립 관측을 합성 봉투에만 사용한다.
        manifest.chunkMap=true;
        manifest.gameplayGlobals = true;manifest.gameplayOwners = true;manifest.surfaceTypes = true;manifest.surfaceSpatial = true;manifest.localState = true;manifest.connectionRegistry = true;manifest.surfaceLists=true;
        for (const role of manifest.roles) for (const label of ['begin', 'settled']) { // 각 요청의 여섯 조각을 고유 결합 해시로 검증한다.
            const name = `${role}.${label}.gameplay.tsv.gz`, packed = gzipSync(sidecar); fs.writeFileSync(path.join(temporary, name), packed); manifest.files[name] = replayInputHash(packed);
            result.clients.find(client => client.role === role)[label].gameplayGlobals = { bytes: sidecar.length, sha256: replayInputHash(sidecar) };
            const ownersName = `${role}.${label}.gameplay-owners.tsv.gz`, packedOwners = gzipSync(owners); // 같은 명시 합성 응답의 네 번째 조각이다.
            fs.writeFileSync(path.join(temporary, ownersName), packedOwners);manifest.files[ownersName] = replayInputHash(packedOwners);
            result.clients.find(client => client.role === role)[label].gameplayOwners = { bytes: owners.length, sha256: replayInputHash(owners) };
            const surfaceName = `${role}.${label}.surface-types.tsv.gz`, packedSurface = gzipSync(surface); // 같은 요청의 마지막 조각이다.
            fs.writeFileSync(path.join(temporary,surfaceName),packedSurface);manifest.files[surfaceName]=replayInputHash(packedSurface);
            result.clients.find(client => client.role === role)[label].surfaceTypes = {bytes:surface.length,sha256:replayInputHash(surface)};
            const spatialName = `${role}.${label}.surface-spatial.tsv.gz`, packedSpatial = gzipSync(spatial); // 같은 요청의 마지막 실제 형식이다.
            fs.writeFileSync(path.join(temporary,spatialName),packedSpatial);manifest.files[spatialName]=replayInputHash(packedSpatial);
            result.clients.find(client => client.role === role)[label].surfaceSpatial = {bytes:spatial.length,sha256:replayInputHash(spatial)};
            const localName=`${role}.${label}.local-state.tsv.gz`,packedLocal=gzipSync(state);fs.writeFileSync(path.join(temporary,localName),packedLocal);manifest.files[localName]=replayInputHash(packedLocal);
            result.clients.find(client=>client.role===role)[label].localState={bytes:state.length,sha256:replayInputHash(state)};
            const registryName=`${role}.${label}.connection-registry.tsv.gz`,packedRegistry=gzipSync(registry);fs.writeFileSync(path.join(temporary,registryName),packedRegistry);manifest.files[registryName]=replayInputHash(packedRegistry);
            result.clients.find(client=>client.role===role)[label].connectionRegistry={bytes:registry.length,sha256:replayInputHash(registry)};
            const listsName=`${role}.${label}.surface-lists.tsv.gz`,packedLists=gzipSync(lists);fs.writeFileSync(path.join(temporary,listsName),packedLists);manifest.files[listsName]=replayInputHash(packedLists);
            result.clients.find(client=>client.role===role)[label].surfaceLists={bytes:lists.length,sha256:replayInputHash(lists)};
            const chunkName=`${role}.${label}.chunk-map.tsv.gz`,packedChunk=gzipSync(chunk);fs.writeFileSync(path.join(temporary,chunkName),packedChunk);manifest.files[chunkName]=replayInputHash(packedChunk);
            result.clients.find(client=>client.role===role)[label].chunkMap={bytes:chunk.length,sha256:replayInputHash(chunk)};
            const session = gunzipSync(fs.readFileSync(path.join(temporary, `${role}.${label}.tsv.gz`))), globals = gunzipSync(fs.readFileSync(path.join(temporary, `${role}.${label}.globals.tsv.gz`))); // 기존 두 원문도 같은 요청 순서로 결합한다.
            manifest.clientGlobalsRequests[role][label].sha256 = replayInputHash(Buffer.concat([session, globals, sidecar, owners, surface, spatial, state, registry, lists, chunk]));
        }
        fs.writeFileSync(resultPath, JSON.stringify(result)); manifest.files['result.json'] = replayInputHash(fs.readFileSync(resultPath)); fs.writeFileSync(manifestPath, JSON.stringify(manifest));
        const loaded = readCppLanSocketInput(temporary); // 압축/원문/응답 해시가 전부 같을 때만 읽는다.
        assert.equal(loaded.clients[2].gameplayGlobals.settled.text, sidecar.toString('utf8'));
        assert.equal(loaded.clients[0].gameplayGlobals.begin.data.gameplayFields.length, 22);
        assert.equal(loaded.clients[2].gameplayOwners.settled.text, owners.toString('utf8'));assert.equal(loaded.clients[0].gameplayOwners.begin.data.gameplayMultiple.length,31);
        assert.equal(loaded.clients[0].surfaceTypes.begin.text,surface.toString('utf8'));assert.equal(loaded.clients[0].surfaceTypes.begin.data.length,2);
        assert.equal(loaded.clients[0].surfaceSpatial.begin.text,spatial.toString('utf8'));assert.equal(loaded.clients[0].surfaceSpatial.begin.data.length,11);
        assert.equal(loaded.clients[0].localState.begin.text,state.toString('utf8'));assert.equal(loaded.clients[0].localState.begin.data.length,26);
        assert.equal(loaded.clients[0].connectionRegistry.begin.text,registry.toString('utf8'));assert.equal(loaded.clients[0].connectionRegistry.begin.data.length,60);
        assert.equal(loaded.clients[0].surfaceLists.begin.text,lists.toString('utf8'));assert.equal(loaded.clients[0].surfaceLists.begin.data.length,11);
        assert.equal(loaded.clients[0].chunkMap.begin.text,chunk.toString('utf8'));assert.equal(loaded.clients[0].chunkMap.begin.data.length,258);
        // 압축 해시를 맞춰도 청크 원문 해시와 내부 형식은 별도로 거부한다.
        const chunkPath=path.join(temporary,'host.begin.chunk-map.tsv.gz'),originalChunk=fs.readFileSync(chunkPath),oldChunkHash=manifest.files['host.begin.chunk-map.tsv.gz'],oldChunkResult=fs.readFileSync(resultPath),oldChunkResultHash=manifest.files['result.json'];
        const oldChunkDeclaration=result.clients.find(client=>client.role==='host').begin.chunkMap,badChunk=Buffer.from(chunk.toString('utf8').replace('netstorm_chunk_map\t1','netstorm_chunk_map\t2')),badChunkPacked=gzipSync(badChunk);
        fs.writeFileSync(chunkPath,badChunkPacked);manifest.files['host.begin.chunk-map.tsv.gz']=replayInputHash(badChunkPacked);fs.writeFileSync(manifestPath,JSON.stringify(manifest));
        assert.throws(()=>readCppLanSocketInput(temporary),/청크 원시 해시/u);
        result.clients.find(client=>client.role==='host').begin.chunkMap={bytes:badChunk.length,sha256:replayInputHash(badChunk)};
        fs.writeFileSync(resultPath,JSON.stringify(result));manifest.files['result.json']=replayInputHash(fs.readFileSync(resultPath));fs.writeFileSync(manifestPath,JSON.stringify(manifest));
        assert.throws(()=>readCppLanSocketInput(temporary),/청크 원문 판번호/u);
        fs.writeFileSync(chunkPath,originalChunk);fs.writeFileSync(resultPath,oldChunkResult);result.clients.find(client=>client.role==='host').begin.chunkMap=oldChunkDeclaration;manifest.files['host.begin.chunk-map.tsv.gz']=oldChunkHash;manifest.files['result.json']=oldChunkResultHash;
        // 압축 해시가 유효해도 원시 해시와 실제 파싱을 각각 확인한다.
        const listsPath=path.join(temporary,'host.begin.surface-lists.tsv.gz'),originalLists=fs.readFileSync(listsPath),oldListsHash=manifest.files['host.begin.surface-lists.tsv.gz'],oldListsResult=fs.readFileSync(resultPath),oldListsResultHash=manifest.files['result.json'];
        const oldListsDeclaration=result.clients.find(client=>client.role==='host').begin.surfaceLists; // 손상 시험 뒤 원래 선언을 복구한다.
        const badLists=Buffer.from(lists.toString('utf8').replace('netstorm_surface_lists\t1','netstorm_surface_lists\t2')),badListsPacked=gzipSync(badLists);
        fs.writeFileSync(listsPath,badListsPacked);manifest.files['host.begin.surface-lists.tsv.gz']=replayInputHash(badListsPacked);fs.writeFileSync(manifestPath,JSON.stringify(manifest));
        assert.throws(()=>readCppLanSocketInput(temporary),/목록 원시 해시/u);
        result.clients.find(client=>client.role==='host').begin.surfaceLists={bytes:badLists.length,sha256:replayInputHash(badLists)};
        fs.writeFileSync(resultPath,JSON.stringify(result));manifest.files['result.json']=replayInputHash(fs.readFileSync(resultPath));fs.writeFileSync(manifestPath,JSON.stringify(manifest));
        assert.throws(()=>readCppLanSocketInput(temporary),/목록 판번호/u);
        fs.writeFileSync(listsPath,originalLists);fs.writeFileSync(resultPath,oldListsResult);result.clients.find(client=>client.role==='host').begin.surfaceLists=oldListsDeclaration;manifest.files['host.begin.surface-lists.tsv.gz']=oldListsHash;manifest.files['result.json']=oldListsResultHash;
        // 유효한 Registry 원문이더라도 같은 요청의 State 칸과 다르면 거부한다.
        const registryPath=path.join(temporary,'host.begin.connection-registry.tsv.gz'),originalPacked=fs.readFileSync(registryPath),badRows=registry.toString('utf8').trimEnd().split('\n').map(line=>line.split('\t'));
        badRows[4][2]='9';badRows[59]=['node','sync','0','9','1',...Array(8).fill('-')];
        const badRaw=Buffer.from(badRows.map(row=>row.join('\t')).join('\n')+'\n'),badPacked=gzipSync(badRaw),oldResult=fs.readFileSync(resultPath),oldHash=manifest.files['host.begin.connection-registry.tsv.gz'],oldResultHash=manifest.files['result.json'];
        fs.writeFileSync(registryPath,badPacked);manifest.files['host.begin.connection-registry.tsv.gz']=replayInputHash(badPacked);result.clients.find(client=>client.role==='host').begin.connectionRegistry={bytes:badRaw.length,sha256:replayInputHash(badRaw)};
        fs.writeFileSync(resultPath,JSON.stringify(result));manifest.files['result.json']=replayInputHash(fs.readFileSync(resultPath));fs.writeFileSync(manifestPath,JSON.stringify(manifest));
        assert.throws(()=>readCppLanSocketInput(temporary),/동기화 토큰 불일치/u);
        fs.writeFileSync(registryPath,originalPacked);fs.writeFileSync(resultPath,oldResult);manifest.files['host.begin.connection-registry.tsv.gz']=oldHash;manifest.files['result.json']=oldResultHash;
        const saved = JSON.stringify(manifest), change = work => { const copy = JSON.parse(saved); work(copy); fs.writeFileSync(manifestPath, JSON.stringify(copy)); }; // 손상마다 정상 선언에서 시작한다.
        change(copy => { copy.surfaceSpatial = false; }); assert.throws(() => readCppLanSocketInput(temporary), /State의 같은 공간/u);
        change(copy => { copy.localState = false; }); assert.throws(() => readCppLanSocketInput(temporary), /Registry의 같은 State/u);
        change(copy => { copy.connectionRegistry = false; }); assert.throws(() => readCppLanSocketInput(temporary), /표면 목록의 같은 Registry/u);
        change(copy => { copy.surfaceLists = false; }); assert.throws(() => readCppLanSocketInput(temporary), /청크의 같은 표면 목록/u);
        change(copy => { copy.chunkMap = false; }); assert.throws(() => readCppLanSocketInput(temporary), /청크 선언/u);
        change(copy => { copy.files['host.begin.chunk-map.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.files['host.begin.surface-lists.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.files['host.begin.connection-registry.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.files['host.begin.local-state.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.files['host.begin.surface-spatial.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.surfaceTypes = false; }); assert.throws(() => readCppLanSocketInput(temporary), /공간의 같은 TYPE 선언/u);
        change(copy => { copy.files['host.begin.surface-types.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.gameplayOwners = false; }); assert.throws(() => readCppLanSocketInput(temporary), /TYPE의 같은 Gameplay 하위 owner 선언/u);
        change(copy => { copy.gameplayGlobals = false; }); assert.throws(() => readCppLanSocketInput(temporary), /Gameplay 선언/u);
        change(copy => { copy.clientGlobalsRequests.host.begin.sha256 = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /동일 MCP 응답/u);
        change(copy => { copy.files['host.begin.gameplay.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.files['host.begin.gameplay-owners.tsv.gz'] = '0'.repeat(64); }); assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
        change(copy => { copy.clientGlobals = false; }); assert.throws(() => readCppLanSocketInput(temporary), /Gameplay의 같은 Client/u);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].gameplayGlobals, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].gameplayOwners, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].surfaceTypes, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].surfaceSpatial, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].localState, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].connectionRegistry, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].surfaceLists, null);
        assert.equal(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247/', import.meta.url))).clients[0].chunkMap, null);
    } finally { removeOwnedTemporary(temporary); }
});
