// 실제 편집 checkpoint/Session으로 섬 충돌 거부와 지형·Population·Graph·Territory 저장을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { makeSessionEditorIslands } from '../../webpj/www/editor/session-editor-islands.js';
import { ChunkMap } from '../../webpj/www/assets/territory.js';
import { fortTerritoryIslandRecord } from '../../webpj/www/core/raw-island-population.js';

// 기존 파일을 읽고 Native State의 공통 확정 뒤 같은 Session만 공개한다.
function install(s) {
    s.checkpoint.install(s.effects, { value: 0 }, s.files);
    const local = s.owner.localStateGlobals, blocks = local.state(), ui = makeSessionEditorInstallUi(s.owner, s.checkpoint); blocks.current[0] = 1;
    new RawLocalMissionState(blocks, { player: s.owner.playerState }, { logState: () => {}, parentState: () => { ui.prepare(local, s.inputQueue, { hud: () => {}, wallSeconds: () => 0, requestMusic: () => {}, fortPalette: () => {}, islandCount: () => s.owner.islands.count }, () => {}); return LocalMissionParentResult.Commit; } }).run();
    ui.commit(local);
}

// 후보와 클릭 원점은 현재 제품 CanPlace의 실제 결과로만 고른다.
function firstLegalChoice(body, preview, choices) {
    for (let row = 0; row < 21; row += 1) { // 원문21행 순서를 유지한다.
        const record = choices.slice(row * 6, row * 6 + 6);
        for (let y = 0; y < 14; y += 1) { // 화면14×14 원점의 Y nibble이다.
            for (let x = 0; x < 14; x += 1) { // 같은 후보의 X nibble도 실제 검사로 판단한다.
                record[2] = (y << 4) | x; if (body.canPlace(preview, record)) return record;
            }
        }
    }
    throw new Error('실제 섬 드롭 검사의 합법 후보 없음');
}

test('실제 섬 드롭의 충돌 거부는 record/월드/난수/Template를 보존한다', (t) => {
    const s = editorCheckpointScene(t, 'existing');
    try {
        s.session.setSp(1, 0); install(s); const owner = s.owner, body = makeSessionEditorIslands(owner), preview = new ChunkMap(14, 14), choices = new Uint8Array(126); body.buildMap(preview); body.seedChoices(choices);
        // 명시적으로 모두 점유한 독립 미리보기만 만들고 실제 월드는 변경하지 않는다.
        for (const chunk of preview.entries) chunk.island = 0;
        const record = choices.slice(0, 6); record[2] = 0x22; const previous = record.slice(), pool = owner.core.pool.bytes(), islands = owner.islands.bytes.slice(), chunks = structuredClone(owner.chunks.entries), random = owner.random.state, saved = s.files.read(s.file).slice();
        assert.equal(body.drop(preview, record), false); assert.deepEqual(record, previous); assert.deepEqual(owner.core.pool.bytes(), pool); assert.deepEqual(owner.islands.bytes, islands); assert.deepEqual(owner.chunks.entries, chunks); assert.equal(owner.random.state, random); assert.deepEqual(s.files.read(s.file), saved);
        assert.throws(() => body.drop(owner.chunks, record), /독립14/u); s.session.dispose(); assert.throws(() => body.drop(preview, record), /Runtime 미연결|Session|세션|반납/u);
    } finally { s.session.dispose(); }
});

test('실제 합법 드롭은 같은 섬/풀에 지형·거주 구역·사제를 만들고 현재 Territory를 저장한다', (t) => {
    const lost = [], s = editorCheckpointScene(t, 'existing', { unitLost: (sid) => lost.push(sid) });
    try {
        s.session.setSp(1, 0); install(s); const owner = s.owner, body = makeSessionEditorIslands(owner), preview = new ChunkMap(14, 14), choices = new Uint8Array(126); body.buildMap(preview); body.seedChoices(choices);
        const count = owner.islands.count, saved = s.files.read(s.file).slice(), chosen = firstLegalChoice(body, preview, choices);
        assert.ok(chosen); assert.equal(body.drop(preview, chosen), true); assert.equal(owner.islands.count, count + 1); assert.equal(chosen[1] & 2, 0);
        const actual = fortTerritoryIslandRecord(owner.chunks, count), territory = new Uint8Array(120); owner.runtime.readTerritory(1, territory); assert.ok(actual[1] & 8); assert.equal(territory.length, 120); assert.deepEqual(territory.slice(count * 6, count * 6 + 6), actual);
        let residence = false, priest = false; // 단순 개수 대신 새 섬의 실제 TYPE/위치를 확인한다.
        // SID를 모두 훑어 새 섬에 거주 건물과 사제 타입 객체가 놓였는지 확인한다.
        for (let sid = 2; sid < owner.core.pool.capacity; sid += 1) {
            const raw = owner.core.pool.physical(sid); if ((raw[11] & 1) || ![89, 158].includes(raw[10])) continue;
            const [x, y] = owner.core.neighbors.center(sid); if (owner.chunks.at(Math.trunc(x / 16), Math.trunc(y / 16)).island !== count) continue;
            if (raw[10] === 89) residence = true; else priest = true;
        }
        assert.equal(residence, true); assert.equal(priest, true); assert.equal(lost.length, 0); assert.deepEqual(s.files.read(s.file), saved); // Native Fort는 손실 소리를 억제한다(E1216). CPP 비Native helper의1회와 구별하며 전체 파일 snapshot은 Save as가 맡는다.
        assert.equal(s.session.loaded, true);
    } finally { s.session.dispose(); }
});

test('Graph의 늦은 실패는 이미 생성한 실제 섬/Population을 보존하고 Territory 저장을 앞당기지 않는다', (t) => {
    const s = editorCheckpointScene(t, 'existing');
    try {
        s.session.setSp(1, 0); install(s); const owner = s.owner, body = makeSessionEditorIslands(owner), preview = new ChunkMap(14, 14), choices = new Uint8Array(126); body.buildMap(preview); body.seedChoices(choices);
        const record = firstLegalChoice(body, preview, choices), count = owner.islands.count, before = new Uint8Array(120), after = new Uint8Array(120), graph = owner.core.graph, rebuild = graph.rebuild, failure = new Error('실제 Graph 단계 중단'); owner.runtime.readTerritory(1, before);
        graph.rebuild = () => { throw failure; }; // 외부 Graph 장치 실패만 주입하며 그 앞의 Place/지형/Population은 제품을 실행한다.
        try { assert.throws(() => body.drop(preview, record), (error) => error === failure); } finally { graph.rebuild = rebuild; }
        assert.equal(owner.islands.count, count + 1); assert.ok(fortTerritoryIslandRecord(owner.chunks, count)[1] & 8); owner.runtime.readTerritory(1, after); assert.deepEqual(after, before); assert.equal(record[1] & 2, 0);
    } finally { s.session.dispose(); }
});
