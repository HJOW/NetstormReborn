// elecpj 이식 대응표 도구(tools/port-map-seed.mjs)의 규칙과 현재 대응표가 원천(webpj 제외 행·cpppj 로컬 서버)과 맞는지 검사한다.
// 사용(elecpj 폴더에서): `npm test` 또는 `node --test tests/port-map.test.mjs`.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { ELEC_MAP_PATH, WEBPJ_MAP_PATH, compareRows, expectedRows, formatTsv, loadExpected, mergeRows, parseTsv, rootServerUnits, webSplitUnits } from '../tools/port-map-seed.mjs';

test('로컬 서버 단위는 이름별 대표 파일 하나이며 자원 파일은 뺀다', () => {
    const units = rootServerUnits(['Clock.cpp', 'Clock.h', 'Random.h', 'Detail.inc', 'ProductVersion.rc', 'main.cpp']);
    assert.deepEqual(units.map((unit) => unit.cpp), ['cpppj/src/root/Clock.cpp', 'cpppj/src/root/Detail.inc', 'cpppj/src/root/Random.h', 'cpppj/src/root/main.cpp']);
});

test('webpj 제외 분류만 elecpj 분류로 옮기고 사람 기록은 합칠 때 보존한다', () => {
    const webpjMapText = ['# 주석', 'cpp\tclass\tweb\tbase\tstatus\tnote', 'a.cpp\texclude-mp\t\t\t-\t[x]', 'b.cpp\tport\tw.js\t1\tport\t', 'c.cpp\texclude-legacy\t\t\t-\t'].join('\n');
    const expected = expectedRows({ webpjMapText, rootFiles: [] });
    assert.deepEqual(expected.map((row) => [row.cpp, row.class, row.status]), [['a.cpp', 'mp', 'todo'], ['c.cpp', 'legacy', '-']]);
    const merged = mergeRows(expected, [{ cpp: 'a.cpp', class: 'mp', elec: 'm.js', base: 'abc', status: 'port', note: '메모' }, { cpp: 'gone.cpp', class: 'edit', elec: '', base: '', status: 'todo', note: '' }]);
    assert.equal(merged[0].status, 'port');
    assert.equal(merged.at(-1).cpp, 'gone.cpp');
    assert.deepEqual(parseTsv(formatTsv(merged)), merged.map((row) => ({ cpp: row.cpp, class: row.class, elec: row.elec, base: row.base, status: row.status, note: row.note })));
});

// 웹 몫은 port 지만 LAN 분기가 남은 분할 단위(③ 원천)의 선택 규칙을 검사한다. (2026-12-04 사용자 결정: UberReconnect.inc 추적 추가)
test('분할 단위는 webpj 에서 제외 분류가 아닌 행만 web-split 으로 더하고 제외 분류·없는 단위는 건너뛴다', () => {
    const webpjMapText = ['cpp\tclass\tweb\tbase\tstatus\tnote', 'u.inc\tport\tw.js\t1\tport\t', 'x.cpp\texclude-mp\t\t\t-\t'].join('\n');
    const units = webSplitUnits(webpjMapText, [{ cpp: 'u.inc', class: 'mp' }, { cpp: 'x.cpp', class: 'mp' }, { cpp: 'gone.inc', class: 'mp' }]);
    assert.deepEqual(units, [{ cpp: 'u.inc', class: 'mp', source: 'web-split' }]);
    const rows = expectedRows({ webpjMapText: fs.readFileSync(WEBPJ_MAP_PATH, 'utf8'), rootFiles: [] });
    const reconnect = rows.find((row) => row.cpp === 'cpppj/src/client/UberReconnect.inc');
    assert.deepEqual([reconnect?.class, reconnect?.status, reconnect?.note], ['mp', 'todo', '[web-split]']);
});

test('현재 elecpj 대응표가 원천과 일치한다', () => {
    const current = parseTsv(fs.readFileSync(ELEC_MAP_PATH, 'utf8'));
    assert.deepEqual(compareRows(loadExpected(), current), { missing: [], extra: [], classChanged: [] });
});
