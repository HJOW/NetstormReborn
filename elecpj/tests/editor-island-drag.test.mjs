// 원본40관측의 전체 상태·호출 순서를 직접 재생한다. 실제 World 배치는 별도 Session 접합 검사다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { EditorIslandDragState, handleEditorIslandDrag } from '../../webpj/www/editor/editor-island-drag.js';

// 관측기가 기록한 float32 비트 형식이다.
function bits(value) { const data = new DataView(new ArrayBuffer(4)); data.setFloat32(0, value, true); return data.getUint32(0, true); }
// 줄 끝만 정규화하며 기대 상태/trace를 제품 코드로 만들지 않는다.
function fixture() {
    const text = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-island-drag-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
    assert.equal(crypto.createHash('sha256').update(text).digest('hex'), '883f1a6c1af9e79af2b6485beee69859a96be10d76c4cb7f0fc81825195038d1');
    const rows = text.trimEnd().split('\n').slice(1).map((line) => line.split('\t')); assert.equal(rows.length, 40); return rows;
}
// 명시 입력과 가상 하위의 관측 trace만 구성한다. 카메라/배치 성공을 실제 게임 구동으로 세지 않는다.
function scene(row = fixture()[0]) {
    const state = new EditorIslandDragState(), trace = []; let selection = 5, revision = 77;
    Object.assign(state, { flags: 0xa50300, dirty: 0, drag: +row[4] ? 1 : 0, sourceIndex: 88 }); state.record.set([9, 3, 0, 37, 41, 43]);
    // Native 수집기에 공급한 원문126BYTE 입력이다.
    for (let byte = 0; byte < 126; byte += 1) state.choices[byte] = (byte * 7 + 3) & 255;
    const hooks = {
        closeSerial: () => 777, killParent: () => { trace.push('killParent'); }, pushParent: () => { trace.push('push'); },
        assertion: (text) => { assert.equal(text, 'dragIsland == NULL'); trace.push('assert:5087'); },
        image: (index) => { trace.push('image:' + index); return +row[6] ? 17 : 0; }, selection: () => selection,
        recordIndex: (index) => { trace.push('index:' + index); return 3; },
        createDrag: (image) => { assert.equal(image, 17); trace.push('new', 'construct'); return 1; },
        adjustDrag: () => { trace.push('adjust'); }, killDrag: () => { trace.push('killDrag'); }, size: () => [Math.fround(+row[7]), Math.fround(+row[8])],
        attachDrag: (drag, x, y) => { trace.push('attach:' + bits(x) + ':' + bits(y)); },
        parentBounds: () => { trace.push('bounds:parent'); return [0, 0, 432, 412]; }, listBounds: () => { trace.push('bounds:list'); return [0, 0, 20, 300]; }, mapBounds: () => { trace.push('bounds:map'); return [100, 100, 324, 324]; },
        mapSize: () => [14, 14], drop: (record) => { trace.push('can:6:' + ((record[0] | record[1] << 8 | record[2] << 16) >>> 0)); if (!+row[5]) return false; record[1] &= 0xfd; trace.push('add:' + Buffer.from(record).toString('hex') + ':4:1:1:15:15:1'); return true; },
        camera: (x, y) => { trace.push('camera:' + bits(x) + ':' + bits(y)); }, releaseImage: (image) => { assert.equal(image, 17); trace.push('releaseImage', 'freeImage'); },
        remove: (index) => { trace.push('remove:' + index); }, clearSelectionAndUpdate: () => { selection = -1; trace.push('update:0'); }, incrementRevision: () => { revision += 1; },
    };
    return { state, hooks, trace, revision: () => revision, setSelection: (value) => { selection = value; }, run: (event = { code: +row[1], x: +row[2], y: +row[3] }) => handleEditorIslandDrag(state, event, hooks) };
}

test('섬 드래그 부모는 원본40관측의 상태·좌표 float 비트·부분 효과·호출 순서와 같다', () => {
    // 같은 입력의 두 x87 관측도 독립 행으로 확인한다.
    for (const row of fixture()) {
        const s = scene(row), result = s.run(); assert.equal(result, Boolean(+row[10]), row[0]); assert.equal(s.state.flags, +row[11]); assert.equal(s.state.dirty, +row[12]); assert.equal(Boolean(s.state.drag), row[13] === 'True'); assert.equal(s.state.sourceIndex, +row[14]); assert.equal(Buffer.from(s.state.record).toString('hex'), row[15]); assert.equal(s.revision(), +row[16]); assert.equal(s.trace.join(';') || '-', row[17], row[0]);
    }
});

test('공유 flags는 콜백의 현재 쓰기를 보존하고 다음 목록 선택도 효과 뒤 다시 읽는다', () => {
    const s = scene(), flags = { value: 0xa50300 }; s.state.sharedFlags = flags;
    s.hooks.killDrag = () => { flags.value |= 0x40; s.state.sharedFlags = { value: 0 }; s.setSelection(7); };
    s.hooks.releaseImage = () => { s.setSelection(9); };
    assert.equal(s.run(), true); assert.equal(flags.value, 0xa50040); assert.equal(s.state.flags, 0xa50300); assert.ok(s.trace.includes('image:7')); assert.ok(s.trace.includes('remove:9')); assert.equal(s.state.sharedFlags.value, 0); assert.equal(s.state.drag, 0); assert.equal(s.revision(), 78);
});

test('충돌과 camera의 늦은 실패는 record의 실제 변경과 drag를 보존한다', () => {
    const collision = scene(); collision.hooks.drop = () => false;
    assert.equal(collision.run(), false); assert.equal(collision.state.record[2], 0x32); assert.equal(collision.state.drag, 1); assert.equal(collision.state.flags, 0xa50300); assert.equal(collision.revision(), 77); assert.ok(!collision.trace.includes('killDrag'));
    const stopped = scene(), failure = new Error('카메라 중단'); stopped.hooks.camera = () => { throw failure; };
    assert.throws(() => stopped.run(), (error) => error === failure); assert.equal(stopped.state.record[1], 1); assert.equal(stopped.state.record[2], 0x32); assert.equal(stopped.state.drag, 1); assert.equal(stopped.state.flags, 0xa50300); assert.equal(stopped.state.dirty, 0); assert.equal(stopped.revision(), 77);
});

test('뗌·다른 명령·dirty 통지는 미선택 장치를 요구하지 않고 닫기만 선택된 부모를 호출한다', () => {
    const state = new EditorIslandDragState(); state.drag = 1; state.dirty = 0;
    assert.equal(handleEditorIslandDrag(state, { code: 0x80010000, x: 150, y: 180 }, {}), false); assert.equal(handleEditorIslandDrag(state, { code: 123, x: 0, y: 0 }, {}), false);
    assert.equal(handleEditorIslandDrag(state, { code: 0x02000003, x: 0, y: 0 }, {}), false); assert.equal(state.dirty, 1);
    assert.equal(handleEditorIslandDrag(state, { code: 0x0200002c, x: 778, y: 0 }, { closeSerial: () => 777 }), true);
    assert.throws(() => handleEditorIslandDrag(state, { code: 0x0200002c, x: 777, y: 0 }, { closeSerial: () => 777 }), /미연결/u);
});

test('잘못된 선택 ID는 이미 생성한 drag를 보존하고 조정/부착을 실행하지 않는다', () => {
    const s = scene(); s.state.drag = 0; s.hooks.recordIndex = () => 21;
    assert.throws(() => s.run({ code: 0x02000004, x: 0, y: 1 }), /실제21행/u); assert.equal(s.state.drag, 1); assert.equal(s.state.sourceIndex, 21); assert.ok(!s.trace.includes('adjust')); assert.deepEqual([...s.state.record], [9, 3, 0, 37, 41, 43]);
});

test('경계와 지도 크기의 반환 값 사본은 뒤의 size/drop 효과가 원본 배열을 바꾸어도 보존된다', () => {
    const s = scene(), bounds = [100, 100, 324, 324], size = [14, 14]; let camera;
    s.hooks.mapBounds = () => bounds; s.hooks.size = () => { bounds[0] = 0; bounds[1] = 0; return [32, 48]; };
    s.hooks.mapSize = () => size; s.hooks.drop = () => { size[0] = 1; size[1] = 2; return true; }; s.hooks.camera = (x, y) => { camera = [x, y]; };
    assert.equal(s.run(), true); assert.equal(s.state.record[2], 0x32); assert.deepEqual(camera, [112, 112]);
});
