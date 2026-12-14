// 실제 프레임 기한 관측을 시각 경계와 연결하고 손상된 원문을 거부한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { parseCppFrameDeadlines } from '../tools/cpp-frame-deadlines.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { planCppLanFrameOrder } from '../tools/cpp-lan-frame-order.mjs';

// 같은 실행의 두 관측 경계와 서로 다른 원래 double 비트다.
const frames = { rows: [{ phase: 0, offset: 10, frame: 1 }, { phase: 2, offset: 14, frame: 1 }] };
const source = 'netstorm_frame_deadlines\t1\n0\t10\t1\t0\t4607182418800017408\t0\t0\t4294967295\n2\t14\t1\t1\t2\t3\t2\t0\nend\n';

test('기한 관측은 원래 비트와 정확한 프레임 경계를 유지한다', () => {
    const rows = parseCppFrameDeadlines(source, frames);
    assert.equal(rows[0].saveBits, '4607182418800017408'); assert.equal(rows[0].forced, 0xffffffff);
    assert.deepEqual(rows[1], { phase: 2, offset: 14, frame: 1, activityBits: '1', saveBits: '2', captureBits: '3', kind: 2, forced: 0 });
});

test('기한 관측의 다른 경계·잘린 파일·비트 폭 초과를 거부한다', () => {
    assert.throws(() => parseCppFrameDeadlines(source.replace('2\t14\t1', '2\t15\t1'), frames), /프레임/u);
    assert.throws(() => parseCppFrameDeadlines(source.replace('end\n', ''), frames), /마감/u);
    assert.throws(() => parseCppFrameDeadlines(source.replace('4607182418800017408', '18446744073709551616'), frames), /비트 폭/u);
    assert.throws(() => parseCppFrameDeadlines(source.replace('4294967295', '4294967296'), frames), /비트 폭/u);
});

test('실제 E2251 재생 구간은 여섯 저장과 다섯 주변음 기한 전이를 포함한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2251/', import.meta.url)));
    const plan = planCppLanFrameOrder(input, { firstFrame: 70, stopRole: 'remote', stopFrame: 1553 });
    const expected = { host: [2, 2, 0, 0, 0], peer: [2, 2, 0, 1, 0], remote: [1, 2, 0, 1, 0] };
    for (const client of input.clients) { // 실제 재생한 각 역할의 프레임만 선택한다.
        const frames = Array.from({ length: 64 }, (_, index) => index + 6);
        frames.push(...plan.jobs.filter(job => job.role === client.role).map(job => job.frame));
        const changes = [0, 0, 0, 0, 0], fields = ['activityBits', 'saveBits', 'captureBits', 'kind', 'forced'];
        for (const frame of frames) { // 입력 전과 표시 후의 같은 실제 프레임을 비교한다.
            const at = (frame - 2) * 3, before = client.deadlines[at + 1], after = client.deadlines[at + 2];
            assert.equal(before.phase, 2); assert.equal(after.phase, 1);
            for (let index = 0; index < fields.length; index++) changes[index] += Number(before[fields[index]] !== after[fields[index]]); // 변경 횟수만 세고 기한 값은 수정하지 않는다.
        }
        assert.deepEqual(changes, expected[client.role]);
    }
});
