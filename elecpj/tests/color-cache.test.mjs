// 실제 사용자 Cache 파일과 renderer 어댑터를 원본9표 관측/짧은 읽기/IPC 권한으로 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
import { createColorMapFiles } from '../src/platform/color-map-files.js';
import { ClientColorSortInput } from '../../webpj/www/core/client-color-sort-input.js';
import { COLOR_SORT_PRIMARY_BYTES } from '../../webpj/www/core/raw-color-sort-primary.js';
import { ColorCacheUnableToOpen } from '../../webpj/www/core/raw-color-map-cache.js';

// 메인 파일 장치와 고정 논리 경로·원본9표의 파일 순서다.
const { ColorCacheFile, makeColorCacheHandler, MAX_CACHE_BYTES } = createRequire(import.meta.url)('../main/color-cache.js');
const LOGICAL_PATH = 'cache/!color.dat';
const FILE_ORDER = [2, 7, 6, 4, 3, 5, 1, 0, 8];

// 생성한 전용 루트만 정리하며 재귀 삭제 전 절대 부모/이름을 확인한다.
function fixture(t) {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-elec-cache-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-elec-cache-')); fs.rmSync(root, { recursive: true, force: true }); });
    const cache = new ColorCacheFile(root); return { root, cache, files: createColorMapFiles({ colorCache: cache }), file: path.join(root, 'Cache', '!color.dat') };
}

test('원본 고정 입력의9표2304바이트를 생성하고 새 인스턴스가 같은 파일을 읽는다', (t) => {
    const { root, files, file } = fixture(t);
    const text = fs.readFileSync(new URL('../../cpppj/tests/fixtures/colorsort-fixed-input-x86.tsv', import.meta.url), 'utf8');
    const row = text.split(/\r?\n/u).map((line) => line.split('\t')).find((line) => line[0] === '639'); assert.ok(row);
    const raw = Buffer.from(row[3], 'hex'), logical = Uint32Array.from({ length: 256 }, (_, index) => raw.readUInt32LE(index * 4));
    const expected = row[6].split(':').map((hex) => Uint8Array.from(Buffer.from(hex, 'hex')));
    const first = new ClientColorSortInput(); first.captureWithPrimary(logical, new Uint8Array(COLOR_SORT_PRIMARY_BYTES).fill(0xa5));
    first.initializeCache(files, LOGICAL_PATH, Number(row[2]), () => {});
    const packed = Buffer.concat(FILE_ORDER.map((index) => Buffer.from(expected[index])));
    assert.equal(packed.length, 2304); assert.deepEqual(fs.readFileSync(file), packed);
    const before = fs.statSync(file).mtimeMs, second = new ClientColorSortInput();
    second.captureWithPrimary(logical, new Uint8Array(COLOR_SORT_PRIMARY_BYTES).fill(0xa5));
    second.initializeCache(createColorMapFiles({ colorCache: new ColorCacheFile(root) }), LOGICAL_PATH, 0, () => {});
    // 다른 빨강 인수에도 재생성 없이 저장한 같은 표를 읽어야 한다.
    for (let index = 0; index < 9; index += 1) assert.deepEqual(second.maps[index], expected[index]);
    assert.equal(fs.statSync(file).mtimeMs, before);
});

test('읽기는 사본이고 생성/추가는 즉시 보이며 부분 파일/닫힘/경로 경계를 지킨다', (t) => {
    const { cache, files, file } = fixture(t);
    assert.equal(files.read(LOGICAL_PATH), null);
    const writer = files.createWriter(LOGICAL_PATH); assert.equal(fs.statSync(file).size, 0);
    const bytes = Uint8Array.from([1, 2, 3]); writer.write(bytes); bytes[0] = 99;
    assert.deepEqual(files.read(LOGICAL_PATH), Uint8Array.from([1, 2, 3]));
    const copy = files.read(LOGICAL_PATH); copy[0] = 99; assert.equal(cache.read()[0], 1);
    writer.close(); writer.close(); assert.throws(() => writer.write(bytes), /닫힌/);
    assert.throws(() => files.read('../!color.dat'), ColorCacheUnableToOpen);
    assert.throws(() => files.createWriter('other/file'), ColorCacheUnableToOpen);
    assert.throws(() => cache.append(new Uint8Array(MAX_CACHE_BYTES + 1)), /올바르지/);
});

test('색표 IPC는 권한·고정 연산/필드/바이트를 확인하고 파일 오류를 miss로 숨기지 않는다', (t) => {
    const { root, cache } = fixture(t), event = {};
    const blocked = makeColorCacheHandler({ cache, isTrustedSender: () => false }); blocked(event, { get op() { return assert.fail('권한보다 먼저 읽으면 안 됨'); } }); assert.equal(event.returnValue.ok, false);
    const allowed = makeColorCacheHandler({ cache, isTrustedSender: () => true });
    allowed(event, { op: 'read', path: '/other' }); assert.equal(event.returnValue.ok, false);
    allowed(event, { op: 'read' }); assert.deepEqual(event.returnValue, { ok: true, value: null });
    allowed(event, { op: 'create' }); assert.equal(event.returnValue.ok, true);
    allowed(event, { op: 'append', bytes: 'not-bytes' }); assert.equal(event.returnValue.ok, false);
    allowed(event, { op: 'append', bytes: Uint8Array.from([9]) }); assert.equal(event.returnValue.ok, true);
    fs.unlinkSync(path.join(root, 'Cache', '!color.dat')); fs.mkdirSync(path.join(root, 'Cache', '!color.dat'));
    allowed(event, { op: 'read' }); assert.equal(event.returnValue.ok, false); assert.match(event.returnValue.error, /종류/);
});
