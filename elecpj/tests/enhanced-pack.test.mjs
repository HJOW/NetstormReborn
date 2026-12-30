// 18차 향상된 에셋 묶음의 해독(enhanced-pack.js)과 메인 검증(enhanced-pack-verify.js)을 형식 명세(DN-UPTOOL-1 3절)대로 만든 묶음으로 검사한다.
// 실제 DN 묶음(DN-ENH-1)이 나오기 전이라 명세의 바이트 배치를 그대로 합성한다. (2026-12-23 E2960 EL-14-01)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { createRequire } from 'node:module';
import { parseEnhancedShapePack, decodeEnhancedShape } from '../src/platform/enhanced-pack.js';

// 시험 대상인 묶음 검증 함수이다.
const { verifyEnhancedPack } = createRequire(import.meta.url)('../main/enhanced-pack-verify.js');

// 명세 3.2절의 NSEP 파일을 만든다. frames: [{ block, frame, xmin, ymin, width, height, payload:number[] }].
function nsep(frames, scale = 2) {
    const header = 16, table = frames.length * 24, payloadBytes = frames.reduce((sum, f) => sum + f.payload.length, 0);
    const bytes = new Uint8Array(header + table + payloadBytes), view = new DataView(bytes.buffer);
    view.setUint32(0, 0x5045534e, true); view.setUint32(4, 1, true); view.setUint32(8, scale, true); view.setUint32(12, frames.length, true);
    let at = header + table;
    frames.forEach((f, index) => {
        const e = header + index * 24; view.setUint16(e, f.block, true); view.setUint16(e + 2, f.frame, true); view.setUint32(e + 4, at, true); view.setUint32(e + 8, f.payload.length, true);
        view.setInt32(e + 12, f.xmin, true); view.setInt32(e + 16, f.ymin, true); view.setUint16(e + 20, f.width, true); view.setUint16(e + 22, f.height, true);
        bytes.set(f.payload, at); at += f.payload.length;
    });
    return bytes;
}
// 2×2 그림: 첫 행은 복사(색 7, 8), 둘째 행은 투명1 + 반복 1개(색 9).
const sample = { block: 3, frame: 5, xmin: -2, ymin: -4, width: 2, height: 2, payload: [5, 7, 8, 0, 1, 1, 2, 9, 0] };

test('향상 셰이프 묶음: 명세의 헤더·항목·행 토큰 RLE를 원본 decode와 같은 모양으로 푼다', () => {
    const pack = parseEnhancedShapePack(nsep([sample])), image = decodeEnhancedShape(pack, 3, 5);
    assert.equal(pack.scale, 2); assert.equal(pack.entries.size, 1);
    assert.deepEqual([image.width, image.height, image.left, image.top], [2, 2, -2, -4]);
    assert.deepEqual([...image.indices], [7, 8, 0, 9]); assert.deepEqual([...image.opacity], [255, 255, 0, 255]);
    assert.equal(decodeEnhancedShape(pack, 3, 6), null); // 없는 프레임은 호출자가 원본을 쓴다.
});

test('향상 셰이프 묶음: 매직·버전·배율·잘린 표·범위 밖 payload·중복 항목·행 폭 초과를 거부한다', () => {
    const good = nsep([sample]);
    const broken = (change) => { const copy = good.slice(); change(new DataView(copy.buffer), copy); return copy; };
    assert.throws(() => parseEnhancedShapePack(broken(v => v.setUint32(0, 0, true))), /매직/u);
    assert.throws(() => parseEnhancedShapePack(broken(v => v.setUint32(4, 2, true))), /버전/u);
    assert.throws(() => parseEnhancedShapePack(broken(v => v.setUint32(8, 1, true))), /배율/u);
    assert.throws(() => parseEnhancedShapePack(broken(v => v.setUint32(12, 99, true))), /잘렸/u);
    assert.throws(() => parseEnhancedShapePack(broken(v => v.setUint32(16 + 8, 999, true))), /payload/u);
    assert.throws(() => parseEnhancedShapePack(nsep([sample, sample])), /중복/u);
    const wide = parseEnhancedShapePack(nsep([{ ...sample, payload: [7, 1, 2, 3, 0, 0] }]));
    assert.throws(() => decodeEnhancedShape(wide, 3, 5), /행 폭/u);
});

// 묶음 폴더와 게임 데이터 폴더를 임시로 만든다.
function packScene(t) {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-enhanced-')), pack = path.join(base, 'pack-2x'), game = path.join(base, 'game');
    fs.mkdirSync(path.join(game, 'd'), { recursive: true }); fs.mkdirSync(pack); t.after(() => fs.rmSync(base, { recursive: true, force: true }));
    const source = Buffer.from('original shapes'), shapes = Buffer.from(nsep([sample]));
    fs.writeFileSync(path.join(game, 'd', '_shapes.shp'), source); fs.writeFileSync(path.join(pack, 'shapes.nsep'), shapes);
    const sha = (bytes) => createHash('sha256').update(bytes).digest('hex');
    const manifest = { formatVersion: 1, scale: 2, sources: [{ path: 'd/_shapes.shp', sha256: sha(source) }], outputs: [{ path: 'shapes.nsep', sha256: sha(shapes), bytes: shapes.length }] };
    const write = (value) => fs.writeFileSync(path.join(pack, 'manifest.json'), JSON.stringify(value));
    write(manifest); return { pack, game, manifest, write };
}

test('향상 묶음 검증: 원천·출력 SHA가 맞으면 사용하고, 하나라도 다르거나 없으면 원본으로 돌아갈 사유를 준다', (t) => {
    const s = packScene(t);
    assert.deepEqual(verifyEnhancedPack(s.pack, s.game), { usable: true, reason: 'ok', scale: 2, outputs: [{ path: 'shapes.nsep', bytes: s.manifest.outputs[0].bytes }], sources: { 'd/_shapes.shp': 'd/_shapes.shp' } });
    // 셰이프가 아닌 원천은 없어도 그 그림만 빠지고 묶음은 쓴다(E3015).
    s.write({ ...s.manifest, sources: [...s.manifest.sources, { path: 'd/bulf.gif', sha256: '00' }] }); assert.deepEqual(Object.keys(verifyEnhancedPack(s.pack, s.game).sources), ['d/_shapes.shp']); s.write(s.manifest);
    fs.appendFileSync(path.join(s.pack, 'shapes.nsep'), Buffer.from([0])); assert.equal(verifyEnhancedPack(s.pack, s.game).reason, 'outputMismatch:shapes.nsep');
    fs.writeFileSync(path.join(s.game, 'd', '_shapes.shp'), 'other edition'); assert.equal(verifyEnhancedPack(s.pack, s.game).reason, 'sourceMismatch:d/_shapes.shp');
    s.write({ ...s.manifest, formatVersion: 2 }); assert.equal(verifyEnhancedPack(s.pack, s.game).reason, 'unsupportedFormat');
    fs.rmSync(path.join(s.pack, 'manifest.json')); assert.equal(verifyEnhancedPack(s.pack, s.game).reason, 'absent');
});

test('향상 묶음 검증: 묶음 밖 경로·절대 경로·역슬래시 출력 경로를 거부한다', (t) => {
    const s = packScene(t);
    // 잘못된 출력 경로를 하나씩 넣어 거부되는지 확인한다.
    for (const bad of ['../escape.nsep', '/abs.nsep', 'C:/x.nsep', 'a\\b.nsep', 'a/./b']) {
        s.write({ ...s.manifest, outputs: [{ ...s.manifest.outputs[0], path: bad }] });
        assert.equal(verifyEnhancedPack(s.pack, s.game).reason, 'invalidOutput', bad);
    }
});
