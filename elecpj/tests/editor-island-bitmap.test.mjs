// 원본 CPU의 bitmap28행·전체 부모12행과 실제 Session의 미변경 경계를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { ChunkMap } from '../../webpj/www/assets/territory.js';
import { TerrainContextGlobals } from '../../webpj/www/core/raw-terrain-context.js';
import { TerrainBitmapState, RawTerrainBitmap } from '../../webpj/www/core/raw-terrain-bitmap.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { buildEditorIslandBitmap, readEditorIslandTexture } from '../../webpj/www/editor/editor-island-bitmap.js';
import { makeSessionEditorIslands } from '../../webpj/www/editor/session-editor-islands.js';
import { buildSessionMetaParticipantImage } from '../src/network/session-meta-participant-image.js';

// 준비된 실제 SHP와 TYPE을 한 번만 읽는다. bitmap 기대값은 원본 관측 파일만 사용한다.
const capture = realCaptureAssets(), assets = new GameAssets(capture.table, capture.database);
// 줄 끝만 정규화하고 독립 fixture의 해시·행 수를 확인한다.
function fixture(name, hash, count) {
    const text = fs.readFileSync(new URL('../../cpppj/tests/fixtures/' + name, import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
    assert.equal(crypto.createHash('sha256').update(text).digest('hex'), hash);
    const rows = text.trimEnd().split('\n').slice(1).map((line) => line.split('\t')); assert.equal(rows.length, count); return rows;
}
// Native 수집기에 공급했던 같은 문자 입력이다. 출력 픽셀을 이 함수로 계산하지 않는다.
function codes(profile) {
    const result = new Uint8Array(65536).fill(0x2e);
    // 실제 입력 영역의 X열 순서를 유지한다.
    for (let x = 0; x < 64; x += 1) {
        // 각 열의 명시 y 패턴을 그대로 재현한다.
        for (let y = 0; y < 64; y += 1) {
            let value = '.';
            if (profile === 1) value = x >= 2 && x < 13 && y >= 2 && y < 11 ? 'x' : x >= 2 && x < 13 && y === 11 ? '=' : '.';
            else if (profile === 2) value = 'x=..Xo'[(x * 7 + y) % 6];
            else if (profile === 3) value = y % 8 === 0 ? 'x' : y % 8 === 1 || y % 8 === 2 ? '=' : '.';
            else if (profile === 4) value = y === 0 ? 'x' : y === 1 ? '=' : '.';
            result[x * 256 + y] = value.charCodeAt(0);
        }
    }
    return result;
}

test('실제 SHP0 bitmap은 원본28행의 전체 픽셀·분류·난수와 같다', () => {
    // 두 x87 제어값을 포함한 원본 관측을 별도 행으로 대조한다.
    for (const row of fixture('island-bitmap-x86.tsv', 'fc10eb07e99800cab63682b7f3d287130a2a38a3cdcb71ddcff546f1f6383d23', 28)) {
        const state = new TerrainBitmapState(), random = new GameRandom(+row[3]), textures = []; let greenCalls = 0;
        state.initialized = +row[5]; state.classified[0x78] = +row[6];
        const body = new RawTerrainBitmap(state, { value: 97 }, { green: () => { greenCalls += 1; return +row[4]; }, texture: (type) => { textures.push(type); return readEditorIslandTexture(assets, type); } });
        const image = body.render(codes(+row[7]), +row[1], +row[2], random);
        assert.equal(image.width, +row[1]); assert.equal(image.height, +row[2]); assert.equal(image.pixels.length, +row[1] * +row[2]);
        assert.equal(image.pixels.length ? Buffer.from(image.pixels).toString('hex') : '-', row[13], row[0]);
        assert.equal(random.state, +row[9]); assert.equal(state.initialized, 1); assert.equal(state.classified[0x78], +row[10]); assert.deepEqual(textures, [102, 97]); assert.equal(greenCalls, +row[5] ? 0 : 1);
    }
});

test('실제 Context·성장·SHP 전체 부모는 원본12행과 전체 픽셀이 같다', () => {
    // offset bounds·owner0/1/8·14×14를 원본 출력과 직접 비교한다.
    for (const row of fixture('island-bitmap-parent-x86.tsv', '5e09783b6f7d6eab409852bb8506b9c9839df57d7081b5d1bd66f53a1947ade1', 12)) {
        const map = new ChunkMap(14, 14), points = +row[6] === 0 ? [] : +row[6] === 1 ? [[2, 2]] : [[2, 2], [3, 2], [2, 3], [3, 3]], state = new TerrainBitmapState(); state.initialized = 1; state.classified[0x78] = 43;
        // 명시 청크 입력만 구성하고 성장/출력은 실제 제품 부모가 수행한다.
        for (const [index, [x, y]] of points.entries()) Object.assign(map.at(x, y), { island: 0, side: String.fromCharCode(65 + index), record: Uint8Array.of(0, 1, 0x22, 37 + index, 0, 0) });
        const before = structuredClone(map.entries), image = buildEditorIslandBitmap(assets, map, +row[1], { left: +row[2], top: +row[3], right: +row[4], bottom: +row[5] }, new TerrainContextGlobals(), state, () => { throw new Error('최초 분류 재조회'); });
        assert.equal(image.width, +row[8]); assert.equal(image.height, +row[9]); assert.equal(Buffer.from(image.pixels).toString('hex'), row[11], row[0]); assert.deepEqual(map.entries, before);
    }
});

// 임시 loaded 쓰기 없이 같은 checkpoint·UI/tail·State 공통 ret를 통해 Session을 공개한다.
function install(s) {
    s.checkpoint.install(s.effects, { value: 0 }, s.files);
    const local = s.owner.localStateGlobals, blocks = local.state(), ui = makeSessionEditorInstallUi(s.owner, s.checkpoint); blocks.current[0] = 1;
    new RawLocalMissionState(blocks, { player: s.owner.playerState }, { logState: () => {}, parentState: () => { ui.prepare(local, s.inputQueue, { hud: () => {}, wallSeconds: () => 0, requestMusic: () => {}, fortPalette: () => {}, islandCount: () => s.owner.islands.count }, () => {}); return LocalMissionParentResult.Commit; } }).run();
    ui.commit(local);
}

test('기존/신규 실제 Session의 지도·후보·shape는 World와 게임 난수를 보존한다', (t) => {
    // 신규 빈 bitmap과 기존 TEST01의 실제 지형을 같은 API에서 확인한다.
    for (const kind of ['existing', 'new']) {
        let greenCalls = 0; const s = editorCheckpointScene(t, kind, { editorIslandGreen: () => { greenCalls += 1; return 43; } }), body = makeSessionEditorIslands(s.owner), preview = new ChunkMap(14, 14);
        try {
            assert.throws(() => body.buildMapImage(preview), /설치 관문/u); install(s);
            const pool = s.owner.core.pool.bytes(), chunks = structuredClone(s.owner.chunks.entries), islands = s.owner.islands.bytes.slice(), seed = s.owner.random.state, file = s.files.read(s.file).slice();
            const map = body.buildMapImage(preview); assert.equal(map.width, 224); assert.equal(map.height, 224); assert.equal(map.pixels.some(Boolean), kind === 'existing');
            const record = Uint8Array.of(0, 1, 0, 37, 0, 0), first = body.buildChoiceImage(record); assert.ok(first.pixels.some(Boolean)); assert.deepEqual(body.buildChoiceImage(record), first); assert.equal(greenCalls, 1);
            // 메타용은 같은 bitmap이지만 편집·Fort 모드 관문을 요구하지 않는다.
            const editor=s.owner.globals.editor,fort=s.owner.core.ownerMode.fort;s.owner.globals.editor=0;s.owner.core.ownerMode.fort=false;
            try { assert.deepEqual(buildSessionMetaParticipantImage(s.owner,record),first);assert.throws(()=>buildSessionMetaParticipantImage(s.owner,new Uint8Array(5)),/6BYTE/u); }
            finally { s.owner.globals.editor=editor;s.owner.core.ownerMode.fort=fort; }
            const mapShape = body.buildMapShape(preview), choiceShape = body.buildChoiceShape(record); assert.equal(mapShape.width(), 224); assert.equal(mapShape.height(), 224); assert.equal(mapShape.bits().length, 0); assert.ok(mapShape.shape().length >= 40); assert.ok(choiceShape.shape().length > 40); assert.ok(choiceShape.width() < 224);
            assert.deepEqual(s.owner.core.pool.bytes(), pool); assert.deepEqual(s.owner.chunks.entries, chunks); assert.deepEqual(s.owner.islands.bytes, islands); assert.equal(s.owner.random.state, seed); assert.deepEqual(s.files.read(s.file), file);
            assert.throws(() => body.buildMapImage(s.owner.chunks), /독립14/u); assert.throws(() => body.buildChoiceMap(record, new ChunkMap(13, 14)), /독립14/u);
            const header = s.owner.templateStorage.headers(), saved = header.slice(20, 24), unchanged = structuredClone(preview.entries); header.fill(0, 20, 24);
            assert.equal(body.managerAvailable(), false); assert.equal(body.buildMapImage(preview), null); assert.deepEqual(preview.entries, unchanged); header.set(saved, 20);
            const choices = new Uint8Array(126); assert.equal(body.seedChoices(choices), true); assert.ok(choices.every((value, index) => index % 6 !== 1 || (value & 1))); const after = s.owner.random.state; assert.equal(body.seedChoices(choices), true); assert.equal(s.owner.random.state, after);
            s.session.dispose(); assert.throws(() => body.buildMapImage(preview), /Runtime 미연결|Session|세션|반납/u); assert.equal(s.owner.gameplayGlobals.terrainBitmaps().classified[0x78], 43);
        } finally { s.session.dispose(); }
    }
});

test('SHP 실패는 이미 끝난 최초 분류를 보존하며 잘못된 bounds/TYPE은 거부한다', () => {
    const state = new TerrainBitmapState(), map = new ChunkMap(14, 14), globals = new TerrainContextGlobals(), failure = new Error('SHP 조회 중단'); let calls = 0;
    const broken = { types: () => { calls += 1; throw failure; } }; // 선택된 실제 texture 조회의 실패 경계다.
    assert.throws(() => buildEditorIslandBitmap(broken, map, 1, { left: 0, top: 0, right: 14, bottom: 14 }, globals, state, () => 43), (error) => error === failure);
    assert.equal(calls, 1); assert.equal(state.initialized, 1); assert.equal(state.classified[0x78], 43); assert.equal(state.classified[0x2e], 0);
    assert.throws(() => buildEditorIslandBitmap(assets, map, 1, { left: -1, top: 0, right: 14, bottom: 14 }, globals, state), /bounds/u); assert.throws(() => readEditorIslandTexture(assets, 69), /TYPE/u);
});
