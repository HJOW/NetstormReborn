// 주석과 실제 오류를 구분하는 목록과 현재 소스의 목록 신선도를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { directBoundaries, collectBoundaries, BOUNDARY_FILE } from '../tools/feature-boundaries.mjs';

test('직접 오류 목록은 주석을 세지 않고 템플릿 메시지도 보존한다', () => {
    const source = "// throw new Error('웹 제외 주석');\nthrow new Error('웹 제외 실제');\nthrow new Error(`웹 범위 밖: ${name}`);";
    assert.deepEqual(directBoundaries(source, 'sample.js'), [{ module: 'sample.js', line: 2, expression: "new Error('웹 제외 실제')" }, { module: 'sample.js', line: 3, expression: 'new Error(`웹 범위 밖: ${name}`)' }]);
    assert.deepEqual(directBoundaries(source.replaceAll('\n', '\r\n'), 'sample.js'), directBoundaries(source, 'sample.js'));
});

test('기록한 경계 표지와 직접 오류는 현재 작성 소스와 일치한다', () => {
    assert.deepEqual(JSON.parse(fs.readFileSync(BOUNDARY_FILE, 'utf8')), collectBoundaries());
});
