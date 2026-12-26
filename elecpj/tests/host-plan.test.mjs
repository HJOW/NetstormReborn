// 호스트 41단위(WB04-E1510의 37단위 + 2026-12-24 E3000 재기준선의 CPP 검사 전용 진단 4단위. 인트로 영상 5단위는 2026-12-26 E3035에서 제외를 풀고 적응으로 다시 판정)의 정적 적응/제외 판정과 미구현 단계 표시가 누락되지 않는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { parseTsv, ELEC_MAP_PATH } from '../tools/port-map-seed.mjs';

test('호스트 판정은 모든 행에 있고 미래 구현을 완료로 표시하지 않는다', () => {
    const rows = parseTsv(fs.readFileSync(ELEC_MAP_PATH, 'utf8')).filter((row) => row.class === 'host');
    assert.equal(rows.length, 41);
    // 판정 근거·출처를 각 행에 남기고 skip만으로 실제 구현을 가정하지 않는다.
    for (const row of rows) {
        assert.match(row.note, /(?:WB04-E1510|E3000|E3035): (?:adapt|skip)/u, row.cpp);
        assert.match(row.base, /^[0-9a-f]{7,40}$/u, row.cpp);
        if (row.status === 'todo') assert.match(row.note, /adapt 계획 EL-/u, row.cpp);
        if (row.status === 'adapt') assert.ok(row.elec.length > 0, row.cpp);
        if (row.status === 'skip') assert.match(row.note, /skip:/u, row.cpp);
    }
});
