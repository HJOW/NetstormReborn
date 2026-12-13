// Canonical 전체 해시 검증 뒤 캡처의 역할별 시간차·연속 범위와 불완전 관측 거부를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { cppFrameWallSeconds, planCppLanFrameOrder } from '../tools/cpp-lan-frame-order.mjs';

// 같은 실행의 전체 시간/프레임·패킷/Session 입력이며 시뮬레이션/창/소켓은 생성하지 않는다.
const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));

test('Remote72 실제 시각까지의 캡처는 Host1641·Peer858을 포함한2556개 완성 프레임이다', () => {
    const plan = planCppLanFrameOrder(input); assert.equal(plan.cutoff, 274684.067); assert.equal(plan.jobs.length, 2556);
    assert.deepEqual([plan.jobs[0].role, plan.jobs[0].frame, plan.jobs.at(-1).role, plan.jobs.at(-1).frame], ['host', 6, 'remote', 72]);
    for (const [index, role] of ['host', 'peer', 'remote'].entries()) { // 각 역할은 원래 프레임/오프셋을 그대로 유지한다.
        const jobs = plan.jobs.filter(job => job.role === role); assert.equal(jobs.length, [1636, 853, 67][index]); assert.equal(jobs.at(-1).frame, [1641, 858, 72][index]);
        assert.ok(jobs.every((job, at) => job.frame === 6 + at && job.beforeInput.offset > job.capture.offset && job.afterFrame.offset > job.beforeInput.offset && job.nextCapture.offset > job.afterFrame.offset));
        assert.ok(jobs.every(job => job.wall === cppFrameWallSeconds(job.capture.wallBits))); assert.equal(jobs.some(job => job.role === 'host' && job.frame === 1669), false);
    }
    assert.ok(plan.jobs.every((job, index) => !index || job.wall >= plan.jobs[index - 1].wall));
    const copy = plan.jobs[0].capture; copy.frame = 9999; assert.equal(input.clients[0].frameTable.rows.find(row => row.phase === 0 && row.frame === 6).frame, 6);
});

test('시각/역할·끝 캡처/중간 경계가 없는 입력이나 잘못된 벽시계는 전역 재생 범위로 만들지 않는다', () => {
    assert.throws(() => planCppLanFrameOrder({ ...input, clockTapeAvailable: false }), /시각\/프레임/u);
    assert.throws(() => planCppLanFrameOrder(input, { stopRole: 'other' }), /선택 범위/u); assert.throws(() => planCppLanFrameOrder(input, { stopFrame: 99999 }), /마지막 실제 캡처/u);
    const host = input.clients[0], rows = host.frameTable.rows.filter(row => !(row.phase === 2 && row.frame === 71)); // 원래 입력은 바꾸지 않고 불완전 사본만 검사한다.
    assert.throws(() => planCppLanFrameOrder({ ...input, clients: [{ ...host, frameTable: { ...host.frameTable, rows } }, ...input.clients.slice(1)] }), /네 경계/u);
    for (const bits of ['-1', '18446744073709551616', '9221120237041090560', '18442240474082181120']) assert.throws(() => cppFrameWallSeconds(bits), /비트|범위/u); // 손상·NaN·음의 무한대는 시각으로 인정하지 않는다.
});

test('첫 Peer Join은 Host853과854 사이이며 이때 아직 미래인 Remote 프레임은 실행 범위에서 제외한다', () => {
    const prefix = planCppLanFrameOrder(input, { stopRole: 'host', stopFrame: 853 }), whole = planCppLanFrameOrder(input);
    assert.equal(prefix.jobs.length, 912); assert.deepEqual(['host', 'peer', 'remote'].map(role => prefix.jobs.filter(job => job.role === role).length), [848, 64, 0]);
    const host853 = whole.jobs.find(job => job.role === 'host' && job.frame === 853), host854 = whole.jobs.find(job => job.role === 'host' && job.frame === 854), peer70 = whole.jobs.find(job => job.role === 'peer' && job.frame === 70);
    assert.ok(host853.wall < peer70.wall && peer70.wall < host854.wall); assert.equal(host853.beforeInput.offset - host853.capture.offset - 1, 1); assert.equal(host854.beforeInput.offset - host854.capture.offset - 1, 3);
    assert.deepEqual([host854.capture.offset, host854.beforeInput.offset], [896313955, 896313959]);
});
