// CPP LongPressRightClick의 순수 판정·보류 상태기계다. DOM/게임/시계는 호출자가 제공한다.
import { InputCode } from '../core/input-queue.js';

// 최초 누름에서 각 축으로 허용하는 논리 화면 픽셀 수다.
export const LONG_PRESS_MOVE_TOLERANCE = 8;

// 물리 입력·조각·캡처·UI/월드의 현재 사실만 읽고 사건이나 명령을 실행하지 않는다.
export function decideLongPress(facts) {
    if (!facts.enabled) return { hold: false, reason: 'disabled' };
    if (!facts.physical) return { hold: false, reason: 'synthetic' };
    if (facts.otherButtonDown) return { hold: false, reason: 'otherButton' };
    if (facts.pieceHeld) return { hold: false, reason: 'pieceHeld' };
    if (facts.captured) return { hold: false, reason: 'captured' };
    if (facts.surface === 'ui') {
        if (facts.uiExcluded) return { hold: false, reason: 'excludedUi' };
        return facts.uiRightEffect ? { hold: true, reason: 'uiTarget' } : { hold: false, reason: 'notTarget' };
    }
    if (facts.surface === 'world' || facts.surface === 'meta') {
        if (facts.modal) return { hold: false, reason: 'modal' };
        if (facts.paused) return { hold: false, reason: 'paused' };
        if ((facts.inputMode >>> 0) !== 0) return { hold: true, reason: 'selectionTarget' };
        if (facts.pickedObject) return { hold: true, reason: 'objectTarget' };
        if (facts.surface === 'meta' && facts.metaSailMenu) return { hold: true, reason: 'sailTarget' };
    }
    return { hold: false, reason: 'notTarget' };
}

// 단조 초와 논리 좌표를 받아 원본 큐 사건 배열을 반환한다. 폴링도 같은 상태로 필터링한다.
export class LongPressTracker {
    // 대기/왼쪽 전달/보류/우클릭 변환 상태다.
    #state = 'idle';
    // 최초 누름의 signed 좌표·수정 키와 고정된 시작 시각·기한이다.
    #x = 0; #y = 0; #modifiers = 0; #started = 0; #seconds = 0;
    // 최초 좌표와 수정 키의 원래 왼쪽 누름을 새 값으로 만든다.
    #heldDown() { return { code: (InputCode.leftButton | this.#modifiers) >>> 0, x: this.#x, y: this.#y }; }
    // 이전 보류를 먼저 해제하고 이번 누름의 판정·좌표·시각을 고정한다.
    leftDown(x, y, modifiers, nowSeconds, decision, holdSeconds) {
        const events = this.cancel(); // 이전 보류가 있으면 먼저 전달할 사건이다.
        this.#x = x; this.#y = y; this.#modifiers = modifiers; this.#started = nowSeconds; this.#seconds = holdSeconds;
        this.#state = decision.hold ? 'pending' : 'passed';
        if (!decision.hold) events.push(this.#heldDown());
        return events;
    }
    // 각 축8픽셀 초과에서만 보류를 취소한다. signed32 좌표 차이는 JS 정확 정수 범위 안이다.
    move(x, y) {
        if (this.pending() && (Math.abs(x - this.#x) > LONG_PRESS_MOVE_TOLERANCE || Math.abs(y - this.#y) > LONG_PRESS_MOVE_TOLERANCE)) return this.cancel();
        return [];
    }
    // 짧은 클릭은 원래 누름/현재 뗌을, 변환 뒤에는 물리 뗌 소비를 수행한다.
    leftUp(x, y, modifiers) {
        const events = this.pending() ? [this.#heldDown()] : []; // 보류했던 누름을 뗌 바로 앞에 복원한다.
        if (this.#state !== 'fired') events.push({ code: (InputCode.leftButton | InputCode.release | modifiers) >>> 0, x, y });
        this.#state = 'idle'; return events;
    }
    // 문맥/다른 버튼/포커스 취소는 보류 누름을 한 번 내며 이미 변환한 뗌 소비는 유지한다.
    cancel() { if (!this.pending()) return []; this.#state = 'passed'; return [this.#heldDown()]; }
    // 정지한 포인터에서도 프레임 호출로 기한을 확인하며 정확히 한 번 우클릭 누름/뗌을 낸다.
    tick(nowSeconds) {
        if (!this.pending() || nowSeconds - this.#started < this.#seconds) return [];
        this.#state = 'fired';
        const code = (InputCode.rightButton | this.#modifiers) >>> 0; // 최초 수정 키만 보존한다.
        return [{ code, x: this.#x, y: this.#y }, { code: (code | InputCode.release) >>> 0, x: this.#x, y: this.#y }];
    }
    // 보류와 우클릭 뒤 물리 뗌 대기 동안만 왼쪽 누름을 숨긴다.
    hidesLeft() { return this.#state === 'pending' || this.#state === 'fired'; }
    // 매 프레임 시간/물리 상태 검사가 필요한 상태다.
    active() { return this.hidesLeft(); }
    // 문맥 재검사는 기한 도달 전의 보류 중에만 필요하다.
    pending() { return this.#state === 'pending'; }
    // 왼쪽만 release로 보고하고 지난 눌림을 숨긴다. 다른 버튼·수정 키·outside는 보존한다.
    filterPoll(code) { return this.hidesLeft() && (code & 0x00ff0000) === InputCode.leftButton ? ((code | InputCode.release) & ~InputCode.pressedSince) >>> 0 : code; }
}
