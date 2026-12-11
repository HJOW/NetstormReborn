// CPP 순수 판정·사건열 사례를 같은 입력 코드와 시간 경계로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { LongPressTracker, decideLongPress, LONG_PRESS_MOVE_TOLERANCE } from '../www/platform/long-press-right-click.js';
import { InputCode as C } from '../www/core/input-queue.js';

// 월드와 UI의 공통 물리 입력 사실이다. 각 사례는 한 조건만 바꾼다.
const world = () => ({ enabled: true, physical: true, surface: 'world' });
// UI 좌표의 공통 물리 입력 사실이다.
const ui = () => ({ enabled: true, physical: true, surface: 'ui' });
// 동일한 원본 DWORD 사건을 signed 좌표와 함께 표현한다.
const event = (code, x, y) => ({ code: code >>> 0, x, y });
// 보류 여부와 진단 사유를 한 번에 검사한다.
const decision = (facts, hold, reason) => assert.deepEqual(decideLongPress(facts), { hold, reason });

// LongPress 일반 관문: 설정·출처·다른 버튼·조각·캡처를 먼저 본다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 일반 관문: 설정·출처·다른 버튼·조각·캡처를 먼저 본다', () => {
    const facts = { ...world(), pickedObject: true }; // 기준 대상 객체다.
    decision(facts, true, 'objectTarget');
    for (const [field, value, reason] of [['enabled', false, 'disabled'], ['physical', false, 'synthetic'], ['otherButtonDown', true, 'otherButton'], ['pieceHeld', true, 'pieceHeld'], ['captured', true, 'captured']]) decision({ ...facts, [field]: value }, false, reason); // 앞선 관문 하나로 즉시 통과가 결정된다.
    decision({ ...ui(), uiRightEffect: true, pieceHeld: true }, false, 'pieceHeld');
});
// LongPress 월드: 빈 땅·선택 모드·정지·모달·지도 밖의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 월드: 빈 땅·선택 모드·정지·모달·지도 밖', () => {
    decision(world(), false, 'notTarget');
    decision({ ...world(), pickedObject: true }, true, 'objectTarget');
    for (const inputMode of [1, 2, 5, 6]) decision({ ...world(), inputMode }, true, 'selectionTarget'); // 모든 선택 모드의 오른쪽 취소다.
    decision({ ...world(), pickedObject: true, paused: true }, false, 'paused');
    decision({ ...world(), pickedObject: true, modal: true }, false, 'modal');
    decision({ ...world(), surface: 'none', pickedObject: true }, false, 'notTarget');
});
// LongPress 편집: 같은 월드 사실과 Ctrl 강제 Pick 결과를 사용한다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 편집: 같은 월드 사실과 Ctrl 강제 Pick 결과를 사용한다', () => {
    decision(world(), false, 'notTarget'); decision({ ...world(), pickedObject: true }, true, 'objectTarget');
});
// LongPress 메타: 객체와 항해 위치이며 일반 월드에 항해 사실을 적용하지 않는다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 메타: 객체와 항해 위치이며 일반 월드에 항해 사실을 적용하지 않는다', () => {
    decision({ ...world(), surface: 'meta' }, false, 'notTarget');
    decision({ ...world(), surface: 'meta', pickedObject: true }, true, 'objectTarget');
    decision({ ...world(), surface: 'meta', metaSailMenu: true }, true, 'sailTarget');
    decision({ ...world(), metaSailMenu: true }, false, 'notTarget');
});
// LongPress UI: 오른쪽 효과·끌기 제외·정지와 모달 안 도움말의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress UI: 오른쪽 효과·끌기 제외·정지와 모달 안 도움말', () => {
    decision(ui(), false, 'notTarget');
    decision({ ...ui(), uiRightEffect: true }, true, 'uiTarget');
    decision({ ...ui(), uiRightEffect: true, uiExcluded: true }, false, 'excludedUi');
    decision({ ...ui(), uiRightEffect: true, paused: true }, true, 'uiTarget');
    decision({ ...ui(), uiRightEffect: true, modal: true }, true, 'uiTarget');
});
// LongPress 꺼짐: 원래 누름 시점·좌표·수정 키·뗌을 보존한다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 꺼짐: 원래 누름 시점·좌표·수정 키·뗌을 보존한다', () => {
    const tracker = new LongPressTracker(); // 원본과 같은 즉시 전달 상태다.
    assert.deepEqual(tracker.leftDown(10, 20, C.control, 5, { hold: false }, 1.5), [event(C.leftButton | C.control, 10, 20)]);
    assert.equal(tracker.active(), false); assert.deepEqual(tracker.tick(100), []); assert.deepEqual(tracker.move(200, 300), []);
    assert.deepEqual(tracker.leftUp(200, 300, C.shift), [event(C.leftButton | C.release | C.shift, 200, 300)]);
});
// LongPress 짧은 클릭: 원래 누름과 현재 뗌을 차례로 복원한다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 짧은 클릭: 원래 누름과 현재 뗌을 차례로 복원한다', () => {
    const tracker = new LongPressTracker(); // 최초 수정 키와 뗌 수정 키를 다르게 준다.
    assert.deepEqual(tracker.leftDown(10, 20, C.control, 10, { hold: true }, 1.5), []);
    assert.equal(tracker.pending(), true); assert.deepEqual(tracker.tick(11.499), []); assert.deepEqual(tracker.move(18, 12), []);
    assert.deepEqual(tracker.leftUp(18, 12, 0), [event(C.leftButton | C.control, 10, 20), event(C.leftButton | C.release, 18, 12)]);
    assert.equal(tracker.active(), false);
});
// LongPress 시간: 다섯 기한 경계에서 정확히 한 번만 우클릭한다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 시간: 다섯 기한 경계에서 정확히 한 번만 우클릭한다', () => {
    for (const seconds of [1, 1.5, 2, 2.5, 3]) { // 실제 옵션의 모든 시간을 고정 단조 초로 검사한다.
        const tracker = new LongPressTracker(); // 각 기한의 독립 누름이다.
        assert.deepEqual(tracker.leftDown(11, 22, C.alt | C.shift, 0, { hold: true }, seconds), []);
        assert.deepEqual(tracker.tick(seconds - 0.000001), []);
        assert.deepEqual(tracker.tick(seconds), [event(C.rightButton | C.alt | C.shift, 11, 22), event(C.rightButton | C.release | C.alt | C.shift, 11, 22)]);
        assert.equal(tracker.hidesLeft(), true); assert.equal(tracker.pending(), false); assert.deepEqual(tracker.tick(seconds + 100), []);
        assert.deepEqual(tracker.move(100, 200), []); assert.deepEqual(tracker.cancel(), []); assert.deepEqual(tracker.leftUp(100, 200, 0), []); assert.equal(tracker.active(), false);
    }
});
// LongPress 이동: 각 축8은 허용하고9·signed32 극단 차이는 취소한다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 이동: 각 축8은 허용하고9·signed32 극단 차이는 취소한다', () => {
    assert.equal(LONG_PRESS_MOVE_TOLERANCE, 8);
    for (const delta of [-9, 9]) for (const vertical of [false, true]) { // 두 축·두 방향을 독립 누름으로 검사한다.
        const tracker = new LongPressTracker(); // 취소 뒤 같은 누름을 다시 보류하지 않는다.
        tracker.leftDown(0, 0, 0, 0, { hold: true }, 1.5);
        assert.deepEqual(tracker.move(vertical ? 0 : delta, vertical ? delta : 0), [event(C.leftButton, 0, 0)]);
        assert.equal(tracker.hidesLeft(), false); assert.deepEqual(tracker.tick(10), []); assert.equal(tracker.leftUp(0, 0, 0).length, 1);
    }
    const extreme = new LongPressTracker(); // 뺄셈을32비트로 감으면 놓치는 극단 이동이다.
    extreme.leftDown(-2147483648, 0, 0, 0, { hold: true }, 1.5); assert.equal(extreme.move(2147483647, 0).length, 1);
});
// LongPress 취소: 문맥·다른 버튼·포커스 취소는 최초 누름을 한 번만 낸다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 취소: 문맥·다른 버튼·포커스 취소는 최초 누름을 한 번만 낸다', () => {
    const tracker = new LongPressTracker(); // 브라우저 문맥 취소 호출이 사용하는 같은 경계다.
    tracker.leftDown(10, 20, C.shift, 0, { hold: true }, 1.5);
    assert.deepEqual(tracker.cancel(), [event(C.leftButton | C.shift, 10, 20)]);
    assert.deepEqual(tracker.cancel(), []); assert.deepEqual(tracker.tick(10), []); assert.equal(tracker.leftUp(30, 40, 0).length, 1);
    assert.deepEqual(tracker.leftDown(30, 40, 0, 20, { hold: true }, 1.5), []); assert.equal(tracker.pending(), true);
});
// LongPress 폴링: 보류/변환 동안 왼쪽 누름·지난 눌림만 숨긴다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 폴링: 보류/변환 동안 왼쪽 누름·지난 눌림만 숨긴다', () => {
    const physical = (C.leftButton | C.pressedSince | C.outside) >>> 0, tracker = new LongPressTracker(); // 실제 Client 폴링 DWORD다.
    assert.equal(tracker.filterPoll(physical), physical); tracker.leftDown(0, 0, 0, 0, { hold: true }, 1.5);
    assert.equal(tracker.filterPoll(physical), (C.leftButton | C.release | C.outside) >>> 0);
    assert.equal(tracker.filterPoll(C.rightButton | C.pressedSince), C.rightButton | C.pressedSince);
    tracker.tick(1.5); assert.ok(tracker.filterPoll(physical) & C.release);
    tracker.leftUp(0, 0, 0); assert.equal(tracker.filterPoll(physical), physical);
});
// LongPress 제외: 합성·조각·빈 땅·끌기 UI는 즉시 왼쪽 누름을 낸다의 순수 판정 또는 사건열 계약을 검사한다.
test('LongPress 제외: 합성·조각·빈 땅·끌기 UI는 즉시 왼쪽 누름을 낸다', () => {
    for (const reason of ['synthetic', 'pieceHeld', 'notTarget', 'excludedUi']) { // 판정 거부는 상태기계에서 원래 사건열로 이어진다.
        const tracker = new LongPressTracker(); // 사유별 독립 물리 누름이다.
        assert.deepEqual(tracker.leftDown(1, 2, 0, 0, { hold: false, reason }, 1.5), [event(C.leftButton, 1, 2)]);
        assert.equal(tracker.active(), false); assert.deepEqual(tracker.tick(10), []);
    }
});
