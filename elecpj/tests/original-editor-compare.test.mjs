// 원본 10.78 편집기가 직접 저장한 Fort와 Electron 편집기 저장본의 객체 기록을 대조한다(EL-8-01·02, 2026-12-18 E2790).
// fixtures/original-editor-2790: original-geyser.fort(원본 편집기에서 간헐천을 놓고 Save as), original-geyser-spell-reopened.fort(그 저장본을 다시 열어 회복 주문을 놓고 Save as),
// electron-geyser.fort(같은 맵·같은 순서로 Electron 편집기가 Save as 직후 쓴 파일).
import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { createFortTypes } from '../../webpj/www/assets/type-flags.js';
import { parseFort } from '../../webpj/www/assets/fort.js';

// 고정 파일을 읽어 영역0의 객체를 TYPE·소유자 목록으로 만든다(위치는 놓은 곳이 달라 비교하지 않는다).
const types = createFortTypes(realCaptureAssets().table);
// 고정 Fort 파일을 읽어 영역 0 객체의 타입:소유자 문자열을 정렬해 돌려준다.
function objects(name) {
    const fort = parseFort(new Uint8Array(fs.readFileSync(fileURLToPath(new URL('./fixtures/original-editor-2790/' + name, import.meta.url)))), types);
    return fort.territories[0].chunks.flatMap(chunk => chunk.objects.map(object => `${object.type}:${object.owner}`)).sort();
}

test('원본과 Electron의 Save as 직후 간헐천 기록은 같은 TYPE·소유자 1이다', () => {
    assert.deepEqual(objects('original-geyser.fort'), ['122:1', '158:1']);
    assert.deepEqual(objects('electron-geyser.fort'), objects('original-geyser.fort'));
});

test('원본은 다시 연 맵에서 간헐천 소유자를 0으로 중립화해 저장하고 회복 주문은 1로 저장한다', () => {
    assert.deepEqual(objects('original-geyser-spell-reopened.fort'), ['116:1', '122:0', '158:1']);
});
