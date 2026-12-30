// 실제 저장된 편집 Fort의 간헐천 필드와 10.78 타입의 소유자 초기화 플래그를 읽는다.
// 사용: node elecpj/tools/inspect-editor-geyser.mjs <검사할 .fort>.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { createFortTypes, TypeFlag2 } from '../../webpj/www/assets/type-flags.js';
import { parseFort } from '../../webpj/www/assets/fort.js';

// 웹과 cpppj가 공유하는 실제 원본 자산의 타입 테이블로 검사한다.
if (!process.argv[2]) throw new Error('검사할 Fort가 필요합니다.');
// 간헐천(122번) 타입의 flags2를 함께 꺼낸 Fort 타입 표이다.
const types = createFortTypes(realCaptureAssets().table), flags = types.records[122].flags2 >>> 0;
// 검사 대상 Fort를 해석한 결과와 찾은 간헐천 목록이다.
const fort = parseFort(new Uint8Array(fs.readFileSync(process.argv[2])), types), rows = [];
// 각 영역과 공통 청크의 간헐천 저장 필드만 읽으며 파일은 수정하지 않는다.
for (const [section, data] of [...fort.territories.map((value, index) => [`territory-${index}`, value]), ['chaff', fort.chaff]]) {
    // 청크마다 타입 122인 객체의 위치, 소유자, 프레임을 모은다.
    for (const chunk of data.chunks ?? []) for (const object of chunk.objects) if (object.type === 122) rows.push({ section, type: object.type, owner: object.owner ?? null, position: object.position, frame: object.frame ?? null });
}
assert.ok(rows.length, '저장된 간헐천이 없습니다.'); assert.ok((flags & TypeFlag2.ownerClearedMask) !== 0, '간헐천 소유자 초기화 플래그');
console.log(JSON.stringify({ flags2: flags, ownerClearedMask: TypeFlag2.ownerClearedMask >>> 0, intersection: (flags & TypeFlag2.ownerClearedMask) >>> 0, rows }, null, 2));
