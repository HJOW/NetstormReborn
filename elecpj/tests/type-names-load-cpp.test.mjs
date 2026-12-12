// 실제 세 Client가 읽은 TypeNames와 C++ 로더가 생성한 변환표를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { nameHash } from '../../webpj/www/assets/type-flags.js';

// 실제 TCP 전투의 여섯 관측에서 C++ 로더의 255바이트 결과를 대조한다.
test('실제 TCP 전투의 TypeNames 변환표는 C++ 로더와 같다', () => {
    const input = JSON.parse(fs.readFileSync(new URL('./fixtures/type-names-load-e2068.json', import.meta.url), 'utf8'));
    const rows = fs.readFileSync(new URL('./fixtures/type-names-load-cpp-e2068.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t'));
    assert.equal(input.format, 1); assert.equal(input.samples.length, 6); assert.equal(rows.length, 6);
    // 각 Client가 실제 선택한 섹션과 이름 및 C++의 위치·깊이·전체 할당을 비교한다.
    for (const [index, value] of input.samples.entries()) {
        const [sample, client, slot, position, end, depth, conversion, table] = rows[index];
        assert.equal(sample, value.sample); assert.equal(Number(client), value.client); assert.equal(Number(slot), value.slot);
        const names = value.typeNames, bytes = Buffer.from(value.typeNamesBytes, 'hex'); assert.equal(names.length, 188); assert.equal(bytes.length, 753); assert.equal(bytes[0], names.length);
        // 저장 hash를 현재 내부 이름과 비교해 fixture의 선택된 입력을 검증한다.
        for (const [type, name] of names.entries()) assert.equal(bytes.readUInt32LE(1 + type * 4), nameHash(name));
        assert.equal(Number(position), 1); assert.equal(Number(end), 753); assert.equal(Number(depth), 0); assert.equal(Number(conversion), 1);
        assert.equal(table, value.conversion); assert.equal(Buffer.from(table, 'hex').length, 255);
    }
});
