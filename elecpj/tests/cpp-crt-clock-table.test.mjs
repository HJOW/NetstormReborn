// CRT 호출은 게임 시각을 소비하지 않고 같은 실제 위치에서만 원문 값을 공급해야 한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseCppCrtClockTable, CppCrtClockTapeSource } from '../tools/cpp-crt-clock-table.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';

// 종류/경계를 명시한 짧은 원시 시각 파일이며 실제 대조 fixture를 수정하지 않는다.
function timeTape() {
    const bytes = Buffer.alloc(8 + 4 * 14); bytes.write('NSTIME02');
    for (let pair = 0; pair < 3; pair++) { // 경계0/2/1과 밀리초 세 호출을 원래 쌍 형식으로 쓴다.
        const at = 8 + pair * 14, events = [[4, 0, 1, 3], [1, 4, 4, 2], [1, 5, 4, 1]][pair];
        bytes[at] = events[0]; bytes.writeUInt32LE(events[1], at + 1); bytes[at + 5] = events[2]; bytes.writeUInt32LE(events[3], at + 6); bytes.writeUInt32LE(1, at + 10);
    }
    bytes[8 + 3 * 14] = 127; return bytes;
}
// 관측 형식의 정확한 정상 마감/정수 반환 세 건이다.
const text = 'netstorm_crt_clock\t1\n1\t5\t0\t2\t17\n2\t5\t0\t2\t18\n3\t5\t2\t5\t-1\nend\t3\n';
// 기존 시각 기록과 같은 경계 위치이며 시계를 실행하는 장치가 아니다.
const frameTable = { rows: [{ frame: 5, phase: 0, offset: 1 }, { frame: 5, phase: 2, offset: 4 }, { frame: 5, phase: 1, offset: 6 }] };
// UTF-8 원문과 독립 검증용 위치 표를 묶는다.
function parse(value = text) { return parseCppCrtClockTable(Buffer.from(value), { timeTape: timeTape(), frameTable }); }

test('별도 CRT 관측은 같은 시각 위치의 여러 호출과 signed 반환을 손실 없이 읽는다', () => {
    const table = parse(); assert.equal(table.calls, 3); assert.deepEqual(table.rows.map(row => row.value), [17, 18, -1]);
    assert.deepEqual(table.rows.map(row => row.offset), [2, 2, 5]);
});

test('CRT 관측은 부분/잘못된 종료·열·정수·순번·역행을 거부한다', () => {
    for (const value of [text.slice(0, -1), text.replace('end\t3', 'end\t2'), text.replace('end\t3', 'bad\t3'), text.replace('1\t5', '2\t5'), text.replace('\t17\n', '\t17\textra\n'), text.replace('\t17\n', '\t01\n'), text.replace('\t18\n', '\t2147483648\n'), text.replace('2\t5\t0\t2', '2\t5\t0\t1')]) { // 각각 독립된 잘못된 입력이며 소비 위치를 보정하지 않는다.
        assert.throws(() => parse(value), /CRT/u);
    }
});

test('CRT 관측의 실제 프레임·phase와 전체 시각 파일 범위를 교차 검증한다', () => {
    for (const value of [text.replace('1\t5\t0', '1\t6\t0'), text.replace('1\t5\t0', '1\t5\t2'), text.replace('3\t5\t2\t5', '3\t5\t2\t7'), text.replace('1\t5\t0', '1\t5\t3')]) { // 게임 시각을 재생하지 않고도 잘못 섞인 위치를 거부한다.
        assert.throws(() => parse(value), /CRT/u);
    }
});

test('CRT 공급원의 위치 불일치는 소비하지 않고 표/peek 외부 변조도 차단한다', () => {
    const table = parse(), where = { frame: 5, phase: 0, offset: 1 }, source = new CppCrtClockTapeSource(table, () => where);
    table.rows[0].value = 999; source.peek().value = 888;
    assert.throws(() => source.clock(), /위치/u); assert.deepEqual(source.progress(), { consumed: 0, remaining: 3 });
    where.offset = 2; assert.equal(source.clock(), 17); assert.equal(source.clock(), 18); assert.throws(() => source.assertComplete(), /미소비/u);
    where.phase = 2; where.offset = 5; assert.equal(source.clock(), -1); source.assertComplete(); assert.equal(source.peek(), null); assert.throws(() => source.clock(), /위치/u);
});

test('새 실제 세 C++ 실행의 CRT175호출은 같은 IO/시각/프레임에 속하고 옛 실행에는 추가되지 않는다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2233', import.meta.url)));
    assert.equal(input.manifest.crtClock, true); assert.deepEqual(input.clients.map(client => client.crtClock.calls), [57, 64, 54]);
    for (const client of input.clients) { // 반환값을 게임 시각이나 결과 패킷으로 대체하지 않고 관측된 위치에서 순서대로 공급한다.
        let where; const source = new CppCrtClockTapeSource(client.crtClock, () => where);
        for (const row of client.crtClock.rows) { where = row; assert.equal(source.clock(), row.value); } // 각 원문 위치를 읽기 경계에 제공해 실제 반환값만 소비한다.
        source.assertComplete();
    }
    for (const capture of ['e2226', 'e2229']) { // 부팅/CRT 자료가 없던 실행은 원래 부재를 유지한다.
        const old = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-' + capture, import.meta.url)));
        assert.ok(old.clients.every(client => client.crtClock === null));
    }
});

test('새 CRT 입력의 선언 부재와 원시 해시 불일치는 임시 사본에서도 거부한다', t => {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-crt-input-')), fixture = path.join(directory, 'fixture');
    t.after(() => fs.rmSync(directory, { recursive: true, force: true })); // 이 검사에서 만든 OS 임시 사본만 반납한다.
    fs.cpSync(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2233', import.meta.url)), fixture, { recursive: true });
    const filename = path.join(fixture, 'manifest.json'), original = fs.readFileSync(filename, 'utf8'), manifest = JSON.parse(original);
    manifest.crtClock = false; fs.writeFileSync(filename, JSON.stringify(manifest)); assert.throws(() => readCppLanSocketInput(fixture), /CRT/u);
    const changed = JSON.parse(original); changed.raw.host['crt-clock.tsv'].sha256 = '0'.repeat(64); fs.writeFileSync(filename, JSON.stringify(changed)); assert.throws(() => readCppLanSocketInput(fixture), /CRT/u);
});
