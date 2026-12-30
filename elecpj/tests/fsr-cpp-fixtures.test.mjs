// C++ FSR 비교 입력의 출처와 실제 RGBA 결과를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import crypto from 'node:crypto';
import fs from 'node:fs';

// 기록된 소스와 출력의 SHA-256을 다시 계산한다.
const hash = data => crypto.createHash('sha256').update(data).digest('hex');
// 소스의 CRLF/LF는 같은 내용으로 보되 RGBA 바이트에는 적용하지 않는다.
const sourceHash = text => hash(Buffer.from(text.replace(/\r\n/gu, '\n'), 'utf8'));
// C++ FSR 비교 자료의 폴더와 그 manifest이다.
const directory = new URL('./fixtures/fsr-cpp-2111/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', directory), 'utf8'));

test('C++ FSR 기준 그림은 기록된 소스·크기·방향과 색을 보존한다', () => {
    // 기준기를 만든 실제 소스가 바뀌면 오래된 출력을 새 기준으로 오인하지 않는다.
    for (const [name, expected] of Object.entries(manifest.sources)) { const text = fs.readFileSync(new URL('../../' + name, import.meta.url), 'utf8'); assert.equal(sourceHash(text), expected, name); assert.equal(sourceHash(text.replace(/\r?\n/gu, '\r\n')), expected, name + ' CRLF'); }
    assert.deepEqual(manifest.input, [8, 6]); assert.deepEqual(manifest.output, [48, 36]); assert.equal(manifest.sharpnessStops, 0.2);
    const images = {};
    // 네 파일의 길이·해시·불투명 알파를 각각 확인한다.
    for (const [name, expected] of Object.entries(manifest.cases)) { const bytes = fs.readFileSync(new URL(name + '.rgba', directory)); assert.equal(bytes.length, 48 * 36 * 4); assert.equal(hash(bytes), expected); for (let index = 3; index < bytes.length; index += 4) assert.equal(bytes[index], 255); images[name] = bytes; }
    const at = (image, x, y) => [...image.subarray((y * 48 + x) * 4, (y * 48 + x) * 4 + 3)];
    assert.ok(at(images.flat, 24, 18).every((value, index) => Math.abs(value - [127, 31, 191][index]) <= 2));
    assert.ok(at(images.quadrants, 2, 2)[0] > 200); assert.ok(at(images.quadrants, 45, 2)[0] < 40); assert.ok(at(images.quadrants, 2, 33)[1] < 40); assert.notDeepEqual(at(images.gradient, 2, 2), at(images.gradient, 45, 33));
});
