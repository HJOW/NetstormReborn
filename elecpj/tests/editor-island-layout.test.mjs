// 원본 실행 관측184행의 전체 기하 비트·record·색/깊이·가상 호출 순서를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { GumpCreateNode } from '../../webpj/www/ui/gump-create.js';
import { MetaImageGump, MetaImageGumpNode } from '../../webpj/www/ui/meta-image-gump.js';
import { RawImage } from '../../webpj/www/ui/raw-image.js';
import { EditorIslandLayout, EditorIslandLayoutFields } from '../../webpj/www/editor/editor-island-layout.js';
import { ADD_ISLAND_COMMAND, dispatchEditorIslandDialog } from '../../webpj/www/editor/editor-island-dialog.js';

// 원본 uint32 float 비트와 실제 노드 저장값을 서로 변환한다.
function float(value) { const buffer = Buffer.alloc(4); buffer.writeUInt32LE(Number(value) >>> 0); return buffer.readFloatLE(); }
// 원본 trace의 float DWORD 형식이다.
function bits(value) { const buffer = Buffer.alloc(4); buffer.writeFloatLE(value); return buffer.readUInt32LE(); }
// 원본 관측은 줄 끝만 정규화하며 기대값을 제품 코드로 계산하지 않는다.
function fixture() {
    const text = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-island-layout-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n'); // 보호 PE 수집기의 고정 출력이다.
    assert.equal(crypto.createHash('sha256').update(text).digest('hex'), '3721ca05513b30965dbb24f9d2269890b35570ae34eb8718ea277aa35c4ec5cd');
    const rows = text.trimEnd().split('\n').slice(1).map((line) => line.split('\t')); assert.equal(rows.length, 184); return rows;
}

// 자식 가상 효과만 준비하며 크기 측정은 공유 실제 MetaImageGump에 맡긴다.
function scene(row) {
    const root = new GumpCreateNode(), children = Array.from({ length: 8 }, () => new MetaImageGumpNode()), image = new RawImage(), trace = [], fields = new EditorIslandLayoutFields(); // 원문 창/일곱 자식/drag의 같은 저장소다.
    if (Number(row[3]) && Number(row[4])) image.convert({ width: Number(row[3]), height: Number(row[4]), pixels: new Uint8Array(Number(row[3]) * Number(row[4])).fill(7) }, false);
    Object.assign(fields, { image, background: 100, map: 101, done: 102, hidden: 103, title: 104, list: 105, tell: 106, interaction: { drag: 107, record: Uint8Array.from([9, 3, 0x76, 37, 41, 43]) } });
    root.baseWidth = float(row[1]); root.baseHeight = float(row[2]);
    // 부모 생성은 실행하지 않고 관측기의 명시 초기 기하만 준비한다.
    for (let index = 0; index < children.length; index += 1) { children[index].scale = float(row[5]); children[index].baseWidth = [257, 225, 64.5, 11, 128, 77, 96, 32.5][index]; children[index].baseHeight = [257, 225, 24.5, 11, 18.5, 77, 96, 48.25][index]; }
    // 원본 토큰의 관측 라벨이며 가상 효과 뒤에도 같은 노드를 조회한다.
    const node = (token) => token === 1 ? root : children[token - 100] ?? null, label = (token) => token === 1 ? 'root' : token === 107 ? 'drag' : String(token - 100), meta = new MetaImageGump(null, { node });
    // 실제 부착의 관측 효과는 같은 노드 위치와 선택된 현재 기하를 바꾼다.
    const attach = (token, x, y, parent, mode) => {
        trace.push(`attach:${label(token)}:${bits(x)}:${bits(y)}:${parent ? label(parent) : '-'}:${mode}`); node(token).x = x; node(token).y = y;
        if (token === 1 && Number(row[9]) === 1) { root.baseWidth = 500.25; root.baseHeight = 480.75; }
        if (token === 100 && Number(row[9]) === 3) { children[0].baseWidth = 199.25; children[0].baseHeight = 201.75; children[4].baseHeight = 19.25; }
    };
    const hooks = {
        fields: () => fields, node, image: node, resizeImage: (token) => meta.resize(token), baseAttach: attach, attach,
        // 가상 Push 중 바뀐 크기를 뒤의 원문이 다시 읽어야 한다.
        push: (token) => { trace.push(`push:${label(token)}`); if (token === 104 && Number(row[9]) === 2) { children[0].baseWidth = 241.25; children[0].baseHeight = 253.5; children[2].baseHeight = 29.75; } if (token === 107 && Number(row[9]) === 4) { children[7].baseWidth = 33.75; children[7].baseHeight = 51.25; } },
        bounds: () => { trace.push('bounds'); return { left: 100, top: -37, right: 324, bottom: 187 }; }, position: () => { trace.push('position'); return { x: 103, y: -41 }; }, root: () => 1,
        // 충돌 몸체의 입력 DWORD/WORD만 기록하고 원문 관측의 외부 반환을 제공한다.
        canPlace: (record) => { const view = new DataView(record.buffer, record.byteOffset, record.byteLength); trace.push(`can:0:0:14:14:6:${view.getUint32(0, true)}:${view.getUint16(4, true)}`); return Number(row[8]) !== 0; },
    };
    return { root, children, image, fields, trace, hooks, body: new EditorIslandLayout(hooks) };
}

test('원본184행의 두 x87 제어값·배치·이동·현재 가상 기하와 전체 저장 비트/순서가 같다', () => {
    // 관측184행의 전체252BYTE 기하와 실제 record를 각각 대조한다.
    for (const [index, row] of fixture().entries()) {
        const s = scene(row); if (row[0] === 'Attach') s.body.attach(1, 2.25, -3.5, 0, 0); else s.body.motion(1, Number(row[6]), Number(row[7]));
        const geometry = Buffer.alloc(9 * 28); // 창·일곱 자식·드래그의 일곱 float다.
        // 독립 관측과 같은 순서로 전체 저장 비트를 출력한다.
        for (const [i, current] of [s.root, ...s.children].entries()) {
            // 원문 구조체의 scale/base/display/position 필드만 직렬화한다.
            for (const [field, value] of [current.scale, current.baseWidth, current.baseHeight, current.width, current.height, current.x, current.y].entries()) geometry.writeFloatLE(value, i * 28 + field * 4);
        }
        assert.deepEqual([geometry.toString('hex'), Buffer.from(s.fields.interaction.record).toString('hex'), s.children[7].colorMode, s.children[7].depth, s.trace.join(';')], [row[11], row[12], Number(row[13]), Number(row[14]), row[15]], `원본 행${index} ${row[0]} control${row[10]}`);
    }
});

test('배치의 늦은 실패는 측정/크기 접두를 보존하고 다음 가상 효과를 실행하지 않는다', () => {
    const s = scene(fixture()[0]), failure = new Error('기본 부착 중단'); // 원문 효과 실패 지점을 외부 장치로 제공한다.
    s.children[0].baseWidth = 11; s.children[0].baseHeight = 7; // 실패 전에 지도 측정 결과로 덮어써졌는지 구별할 초기값이다.
    s.hooks.baseAttach = () => { throw failure; }; assert.throws(() => s.body.attach(1, 0, 0, 0, 0), (error) => error === failure);
    assert.equal(s.children[1].image, s.image); assert.equal(s.children[0].baseWidth, 257); assert.equal(s.children[0].baseHeight, 257); assert.equal(s.children[1].baseWidth, 225); assert.deepEqual(s.trace, []);
    s.fields.image = null; assert.throws(() => s.body.attach(1, 0, 0, 0, 0), /현재 지도 Image/u);
});

test('충돌 실패는 현재 record/거부 색을 보존하고 범위 밖은 충돌 장치를 요구하지 않는다', () => {
    const s = scene(fixture()[0]), failure = new Error('실제 충돌 중단'); // 미리보기 변경을 성공/롤백으로 숨기지 않는다.
    s.hooks.canPlace = () => { throw failure; }; assert.throws(() => s.body.motion(1, 150, 80), (error) => error === failure);
    assert.equal(s.children[7].colorMode, 1); assert.equal(s.children[7].depth, 0); assert.notEqual(s.fields.interaction.record[2], 0x76); assert.deepEqual(s.trace, ['push:drag', 'bounds']);
    delete s.hooks.canPlace; s.body.motion(1, -500, -500); assert.equal(s.children[7].colorMode, 1); assert.equal(s.children[7].depth, 0xffffff9c);
    s.fields.interaction.drag = 0; let asserted = ''; s.hooks.assertion = (text) => { asserted = text; }; assert.throws(() => s.body.motion(1, 0, 0), RangeError); assert.equal(asserted, 'dragIsland != NULL');
});

test('Add Island는 수정키 누름/뗌을 소비하고 다른 명령·선택되지 않은 생성 장치를 보존한다', () => {
    let called = 0; const create = () => { called += 1; }; // 전용 창 생성/부착의 명시 외부 장치다.
    assert.equal(dispatchEditorIslandDialog({ code: ADD_ISLAND_COMMAND }, create), true); assert.equal(dispatchEditorIslandDialog({ code: ADD_ISLAND_COMMAND | 0x10000000 }, create), true); assert.equal(called, 2);
    assert.equal(dispatchEditorIslandDialog({ code: (ADD_ISLAND_COMMAND | 0x80000000) >>> 0 }), true); assert.equal(dispatchEditorIslandDialog({ code: 123 }), false);
    assert.throws(() => dispatchEditorIslandDialog({ code: ADD_ISLAND_COMMAND }), /실제 전용 창/u); const failure = new Error('창 생성 중단'); assert.throws(() => dispatchEditorIslandDialog({ code: ADD_ISLAND_COMMAND }, () => { throw failure; }), (error) => error === failure);
});
