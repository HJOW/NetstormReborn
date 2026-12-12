// 확대 선택과 지원 장치·파일 저장의 순서 및 실패 복구를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { ElectronUpscaleController } from '../src/platform/upscale-controller.js';

// 같은 입력과 출력 크기로 실제 장치 위임 여부를 관찰한다.
const source = { width: 2, height: 2 }, layout = { canvasWidth: 4, canvasHeight: 4 }, context = { setTransform() {}, drawImage() {} };

test('저장 선택을 복원하고 지원 판정·저장 성공 뒤에만 프레임을 바꾼다', () => {
    const events = []; let stored = false, fail = false, creates = 0;
    const controller = new ElectronUpscaleController({}, { read: () => stored, write: value => { events.push(['write', value]); if (fail) throw new Error('디스크 오류'); stored = value; }, changed: () => events.push('redraw'), create: () => { creates++; return { render: () => ({}), dispose: () => events.push('dispose') }; } });
    assert.equal(controller.selected, false); assert.equal(controller.state, 'unprobed'); assert.equal(controller.present(context, source, layout), false); assert.equal(creates, 0);
    fail = true; assert.throws(() => controller.setSelected(true), /디스크 오류/u); assert.equal(controller.selected, false); assert.equal(stored, false); assert.equal(creates, 1);
    fail = false; assert.equal(controller.setSelected(true), true); assert.equal(controller.selected, true); assert.equal(stored, true); assert.equal(controller.present(context, source, layout), true);
    assert.equal(controller.setSelected(false), true); assert.equal(controller.selected, false); assert.equal(controller.present(context, source, layout), false); assert.equal(stored, false);
    assert.deepEqual(events, [['write', true], ['write', true], 'redraw', ['write', false], 'redraw']); controller.release(); controller.release(); assert.equal(events.at(-1), 'dispose'); assert.throws(() => controller.setSelected(true), /반납/u);
    const restored = new ElectronUpscaleController({}, { read: () => true, write: () => {}, create: () => ({ render: () => ({}), dispose: () => {} }) });
    assert.equal(restored.selected, true); assert.equal(restored.present(context, source, layout), true); restored.release();
});

test('미지원·초기 읽기 오류와 표시 오류는 기존 화면을 보존한다', () => {
    let writes = 0, reports = 0; const unsupported = new ElectronUpscaleController({}, { read: () => false, write: () => { writes++; }, create: () => null });
    assert.equal(unsupported.setSelected(true), false); assert.equal(unsupported.selected, false); assert.equal(writes, 0); assert.equal(unsupported.setSelected(false), true); assert.equal(writes, 1); unsupported.release();
    const failedRead = new ElectronUpscaleController({}, { read: () => { throw new Error('읽기'); }, write: () => {}, report: () => { reports++; throw new Error('진단'); } });
    assert.equal(failedRead.selected, false); assert.equal(reports, 1); failedRead.release();
    const failedDraw = new ElectronUpscaleController({}, { read: () => true, write: () => {}, report: () => { reports++; }, create: () => ({ render: () => { throw new Error('GPU'); }, dispose: () => {} }) });
    assert.equal(failedDraw.present(context, source, layout), false); assert.equal(failedDraw.selected, false); assert.equal(failedDraw.requested, true); assert.equal(failedDraw.state, 'failed'); assert.equal(reports, 2); failedDraw.release();
});

test('해상도 거래가 이미 저장한 선택은 파일을 다시 쓰지 않고 표시기에 반영한다', () => {
    let writes = 0, changes = 0; const output = new ElectronUpscaleController({}, { read: () => false, write: () => { writes++; }, changed: () => { changes++; } });
    output.adoptSelected(true); assert.equal(output.requested, true); assert.equal(output.selected, true); assert.equal(writes, 0); assert.equal(changes, 1);
    assert.throws(() => output.adoptSelected(1), TypeError); output.release(); assert.throws(() => output.adoptSelected(false), /반납/u);
});
