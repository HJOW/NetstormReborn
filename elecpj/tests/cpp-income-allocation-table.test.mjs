// 수입 관측 원문과 같은 위치의 입력 공급을 실제 결과와 구분한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { parseCppIncomeAllocationTable, CppIncomeAllocationTapeSource } from '../tools/cpp-income-allocation-table.mjs';

// 두 관측 호출이 같은 프레임 내에서 다른 시각 위치를 사용하는 합성 원문이다.
const text = 'netstorm_income_allocation\t1\n1\t5\t0\t2\t00010203aabbccdd\n2\t5\t2\t5\tffeeddccbbaa9988\nend\t2\n';
// 각 호출 이전에 관측된 동일 실행의 프레임 경계다.
const frameTable = { rows: [{ frame: 5, phase: 0, offset: 1 }, { frame: 5, phase: 2, offset: 4 }] };
// 테스트마다 원문을 같은 경계에 대조한다.
function parse(value = text) { return parseCppIncomeAllocationTable(Buffer.from(value), { frameTable }); }

// 같은 관측의 여섯 시각 호출과 정상 마감을 가진 합성 테이프다.
function timeTape() {
    const bytes = Buffer.alloc(8 + 4 * 14); bytes.write('NSTIME02');
    for (let pair = 0; pair < 3; pair++) { // 실제 경계와 그 뒤 호출 수를 그대로 기록한다.
        const at = 8 + pair * 14, events = [[4, 0, 1, 3], [1, 4, 4, 2], [1, 5, 4, 1]][pair];
        bytes[at] = events[0]; bytes.writeUInt32LE(events[1], at + 1); bytes[at + 5] = events[2]; bytes.writeUInt32LE(events[3], at + 6); bytes.writeUInt32LE(1, at + 10);
    }
    bytes[8 + 3 * 14] = 127; return bytes;
}

test('수입 관측은 최초 8바이트와 두 호출 위치를 보존한다', () => {
    const table = parse(); assert.equal(table.calls, 2); assert.deepEqual(table.rows.map(row => row.data), ['00010203aabbccdd', 'ffeeddccbbaa9988']);
});

test('수입 관측은 부분 기록과 순번·폭·프레임·시각 역행을 거부한다', () => {
    for (const input of [text.slice(0, -1), text.replace('end\t2', 'end\t1'), text.replace('1\t5', '01\t5'), text.replace('1\t5', '2\t5'), text.replace('aabbccdd', 'AABBCCDD'), text.replace('aabbccdd', 'aabbcc'), text.replace('1\t5\t0', '1\t6\t0'), text.replace('2\t5\t2\t5', '2\t5\t2\t1')]) { // 각 손상을 별개로 거부한다.
        assert.throws(() => parse(input), /수입/u);
    }
});

test('수입 공급은 위치 오류 시 바이트와 소비 순번을 보존한다', () => {
    const table = parse(), where = { frame: 5, phase: 0, offset: 1 }, source = new CppIncomeAllocationTapeSource(table, () => where), bytes = new Uint8Array(8).fill(0x33);
    table.rows[0].data = '00'.repeat(8); source.peek().data = '00'.repeat(8);
    assert.throws(() => source.fill(bytes), /위치/u); assert.deepEqual([...bytes], Array(8).fill(0x33)); assert.deepEqual(source.progress(), { consumed: 0, remaining: 2 });
    where.offset = 2; assert.throws(() => source.fill(new Uint8Array(7)), /위치/u); source.fill(bytes); assert.equal(Buffer.from(bytes).toString('hex'), '00010203aabbccdd');
    assert.throws(() => source.assertComplete(), /미소비/u); where.phase = 2; where.offset = 5; source.fill(bytes); assert.equal(Buffer.from(bytes).toString('hex'), 'ffeeddccbbaa9988'); source.assertComplete();
    assert.equal(source.peek(), null); assert.throws(() => source.fill(bytes), /위치/u);
});

test('프레임 전 실제 위치와 정상 마감한 빈 기록은 구별한다', () => {
    const initial = 'netstorm_income_allocation\t1\n1\t0\t4294967295\t0\t0000000000000000\nend\t1\n';
    assert.equal(parse(initial).rows[0].phase, 0xffffffff);
    assert.equal(parse('netstorm_income_allocation\t1\nend\t0\n').calls, 0);
    assert.throws(() => parse(initial.replace('1\t0\t4294967295', '1\t1\t4294967295')), /수입/u);
});

test('동일 시각 테이프의 호출 수를 벗어나는 입력은 거부한다', () => {
    assert.equal(parseCppIncomeAllocationTable(Buffer.from(text), { timeTape: timeTape(), frameTable }).calls, 2);
    assert.throws(() => parseCppIncomeAllocationTable(Buffer.from(text.replace('2\t5\t2\t5', '2\t5\t2\t99')), { timeTape: timeTape(), frameTable }), /수입/u);
});
