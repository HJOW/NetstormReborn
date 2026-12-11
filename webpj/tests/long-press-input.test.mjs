// 실제 Netstorm 물리 사건·프레임·폴링 경계가 CPP1452의 보류 사건열과 일치하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm, AppState } from '../www/netstorm.js';
import { ClientGumpRoot } from '../www/ui/client-gump-root.js';
import { Settings } from '../www/platform/settings.js';
import { InputCode as C } from '../www/core/input-queue.js';

// 실제 UI 조회와 큐/폴링은 유지하며 DOM 좌표 장치와 단조 시각만 검사에서 제공한다.
function scene(milliseconds = 1500) {
    const app = new Netstorm(), root = new ClientGumpRoot(200, 160, () => 0, () => {}); // 실제 입력 허브와 Gump 소유자다.
    let now = 0, focused = true; // 테스트가 조절하는 물리 벽시계와 창 활성 상태다.
    app._root = { ownerDocument: { hasFocus: () => focused } }; app._canvas = { focus() {}, setPointerCapture() {}, getBoundingClientRect: () => ({ left: 0, top: 0, width: 200, height: 160 }) };
    app._state = AppState.MAIN_MENU; app._layout = { visible: true, logicalWidth: 200, logicalHeight: 160, devicePixelRatio: 1 };
    app._settings = new Settings(); app._settings.set('longPressRightClickMs', milliseconds); app._clientGump = root; app._clientNativeInputEnabled = true;
    app._clientGameplay = { cursor: { lockDepth: 1, preview: 0 }, selection: { mode: 0 }, world: { editor: 0 } }; app._gameClock = { paused: () => false };
    app._retryAudioOnGesture = () => {}; app._longPressWallSeconds = () => now;
    app._applyCursor = () => {}; app._onFrameAfterConnectionHealth = () => {}; // 입력 뒤 표시/주변음은 이번 입력 경계에서 선택하지 않는다.
    root.bindTextRelease(token => token === 9000);
    const token = root.createBase(0, 80, 60, 0x201, () => assert.fail('큐 소비 전에 입력을 실행함')); // 실제 도움말 UI다.
    root.node(token).alternateTextPointer = 9000; root.attach(token, 10, 10);
    return { app, root, token, time: value => { now = value; }, focus: value => { focused = value; }, close: () => root.dispose() };
}
// 실제 브라우저 사건의 기본 주 포인터다. 덮어쓴 값만 해당 사례의 현재 물리 상태로 바꾼다.
const pointer = (values = {}) => ({ button: 0, buttons: 1, clientX: 20, clientY: 20, pointerId: 1, pointerType: 'mouse', isPrimary: true, ...values });
// 같은 실제 FIFO를 사건 순서대로 소비한다.
function drain(app) { const events = []; while (!app._clientInputQueue.empty) events.push(app._clientInputQueue.pop(false)); return events; } // 원래 큐 소비 순서를 보존한다.
// 원래 DWORD와 signed 좌표로 기대 사건을 표현한다.
const event = (code, x = 20, y = 20) => ({ code: code >>> 0, x, y });

// 보류 폴링은 실제 지난 누름을 소비하고 숨기며 짧은 클릭은 최초/현재 사건을 그대로 복원한다.
test('물리 LongPress: 짧은 클릭·최초 수정 키/좌표·폴링 일치', () => {
    const s = scene(), app = s.app; // 실제 허브의 독립 누름이다.
    app._onPointerDown(pointer({ ctrlKey: true })); assert.deepEqual(drain(app), []);
    assert.equal(app._clientInputPoll.poll(C.leftButton).code, (C.leftButton | C.release) >>> 0);
    s.time(1.499); app._onPointerUp(pointer({ buttons: 0, clientX: 28, clientY: 12, shiftKey: true }));
    assert.deepEqual(drain(app), [event(C.leftButton | C.control), event(C.leftButton | C.release | C.shift, 28, 12)]);
    assert.deepEqual([app._input.pointer.x, app._input.pointer.y, app._input.pointer.buttons], [28, 12, 0]); s.close();
});
// 실제 입력 프레임의 고정 캡처 now는 벽시계 기한에 영향을 주지 않는다.
test('물리 LongPress: 다섯 기한·고정 캡처 시각과 독립인 입력 단계 변환', () => {
    for (const milliseconds of [1000, 1500, 2000, 2500, 3000]) { // 모든 실제 Options 기한이다.
        const s = scene(milliseconds), app = s.app, seconds = milliseconds / 1000; // 같은 실제 입력/폴링 장치다.
        app._onPointerDown(pointer({ altKey: true, shiftKey: true })); s.time(seconds - 0.000001); app._onFrameAfterNetworkPump(1000000000, false); assert.deepEqual(drain(app), []);
        s.time(seconds); app._onFrameAfterNetworkPump(0, false); assert.deepEqual(drain(app), [event(C.rightButton | C.alt | C.shift), event(C.rightButton | C.release | C.alt | C.shift)]);
        assert.equal(app._input.pointer.buttons, 1); assert.equal(app._clientInputPoll.poll(C.leftButton).code, (C.leftButton | C.release) >>> 0);
        assert.equal(app._clientInputPoll.poll(C.rightButton).code, (C.rightButton | C.release) >>> 0);
        s.time(seconds + 10); app._onFrameAfterNetworkPump(1, false); app._onPointerUp(pointer({ buttons: 0 })); assert.deepEqual(drain(app), []);
        assert.equal(app._clientInputPoll.poll(C.leftButton).code, (C.leftButton | C.release) >>> 0); s.close();
    }
});
// RAF 사이에서 기한을 넘겨 뗀 경우도 짧은 클릭으로 바뀌지 않는다.
test('물리 LongPress: 프레임 없는 늦은 뗌과 미소비 pressedSince 제거', () => {
    const s = scene(), app = s.app; // 프레임/폴링 전에 바로 뗀다.
    app._onPointerDown(pointer()); s.time(1.5); app._onPointerUp(pointer({ buttons: 0 }));
    assert.deepEqual(drain(app), [event(C.rightButton), event(C.rightButton | C.release)]);
    assert.equal(app._clientInputPoll.poll(C.leftButton).code, (C.leftButton | C.release) >>> 0); s.close();
});
// 이동 취소는 원래 좌표의 Down을 한 번만 내고 같은 물리 누름을 다시 보류하지 않는다.
test('물리 LongPress: 8픽셀 허용·9픽셀 취소·원래 왼쪽 뗌', () => {
    const s = scene(), app = s.app; // 같은 UI 안에서 이동한다.
    app._onPointerDown(pointer()); app._onPointerMove(pointer({ clientX: 28 })); assert.deepEqual(drain(app), []);
    app._onPointerMove(pointer({ clientX: 29 })); assert.deepEqual(drain(app), [event(C.leftButton)]);
    s.time(10); app._updateLongPress(); app._onPointerUp(pointer({ buttons: 0, clientX: 30 })); assert.deepEqual(drain(app), [event(C.leftButton | C.release, 30, 20)]); s.close();
});
// CPP mousemove는 Tick→Move, Up은 Move→Tick이라 같은 시각의 이동/뗌 경계 순서도 유지한다.
test('물리 LongPress: 만료 시각의 이동과 뗌 처리 순서', () => {
    const moved = scene(); // 기한 뒤 첫 이동은 먼저 오른쪽으로 변환한다.
    moved.app._onPointerDown(pointer()); moved.time(1.5); moved.app._onPointerMove(pointer({ clientX: 32 }));
    assert.deepEqual(drain(moved.app), [event(C.rightButton), event(C.rightButton | C.release)]); moved.close();
    const released = scene(); // 기한 뒤 첫 뗌의 큰 이동은 먼저 취소한다.
    released.app._onPointerDown(pointer()); released.time(1.5); released.app._onPointerUp(pointer({ buttons: 0, clientX: 32 }));
    assert.deepEqual(drain(released.app), [event(C.leftButton), event(C.leftButton | C.release, 32, 20)]); released.close();
});
// 설정은 최초 누름에 고정되고 다음 누름부터 새 값을 사용한다.
test('물리 LongPress: 현재 기한 고정·다음 누름 꺼짐 사건열', () => {
    const s = scene(), app = s.app; // 누른 뒤 설정을 바꾼다.
    app._onPointerDown(pointer()); app._settings.set('longPressRightClick', 0); app._settings.set('longPressRightClickMs', 1000);
    s.time(1); app._updateLongPress(); assert.deepEqual(drain(app), []); s.time(1.5); app._updateLongPress();
    assert.deepEqual(drain(app), [event(C.rightButton), event(C.rightButton | C.release)]); app._onPointerUp(pointer({ buttons: 0 }));
    app._onPointerDown(pointer()); assert.deepEqual(drain(app), [event(C.leftButton)]); s.time(100); app._updateLongPress(); app._onPointerUp(pointer({ buttons: 0 }));
    assert.deepEqual(drain(app), [event(C.leftButton | C.release)]); s.close();
});
// 같은 위치의 UI가 남아 있어도 실제 모드/표시/포커스/모달 문맥 변경은 보류를 취소한다.
test('물리 LongPress: 정지·선택 모드·DPR·크기·포커스·현재 모달 취소', () => {
    for (const change of [s => { s.app._gameClock.paused = () => true; }, s => { s.app._clientGameplay.selection.mode = 1; }, s => { s.app._layout.devicePixelRatio = 2; }, s => { s.app._layout.logicalWidth = 210; }, s => s.focus(false), s => s.root.input().addDialog(s.token), s => s.root.input().capture(s.token)]) { // 각 문맥/캡처를 독립 누름에서 바꾼다.
        const s = scene(); // 실제 UI 대상은 같은 노드를 유지한다.
        s.app._onPointerDown(pointer()); change(s); s.time(2); s.app._updateLongPress();
        assert.deepEqual(drain(s.app), [event(C.leftButton)]); s.app._updateLongPress(); assert.deepEqual(drain(s.app), []); s.close();
    }
});
// 노드 수명 변경은 최초 UI 토큰/serial과 달라 보류를 취소한다.
test('물리 LongPress: 실제 UI 반납/교체 취소', () => {
    const s = scene(); // 최초 대상은 실제 삭제/새 등록을 거친다.
    s.app._onPointerDown(pointer()); s.root.remove(s.token);
    const replacement = s.root.createBase(0, 80, 60, 0x201, () => assert.fail('조회 입력')); // 같은 위치의 다른 실제 노드다.
    s.root.node(replacement).alternateTextPointer = 9000; s.root.attach(replacement, 10, 10);
    s.time(2); s.app._updateLongPress(); assert.deepEqual(drain(s.app), [event(C.leftButton)]); s.close();
});
// 다른 버튼 Down은 이전 보류를 먼저 풀고 현재 원래 사건을 전달한다.
test('물리 LongPress: 다른 버튼 취소·버튼별 눌림 기록 보존', () => {
    const s = scene(), app = s.app; // 두 실제 버튼의 사건 순서다.
    app._onPointerDown(pointer()); app._onPointerDown(pointer({ button: 2, buttons: 3 }));
    assert.deepEqual(drain(app), [event(C.leftButton), event(C.rightButton)]);
    assert.equal(app._clientInputPoll.poll(C.leftButton).code, C.leftButton | C.pressedSince);
    assert.equal(app._clientInputPoll.poll(C.rightButton).code, C.rightButton | C.pressedSince); s.close();
});
// 두 번째 손가락은 주 포인터 좌표/버튼/누름과 보류 상태를 바꾸지 않는다.
test('물리 LongPress: 보조 포인터의 모든 사건 무시', () => {
    const s = scene(), app = s.app, secondary = pointer({ isPrimary: false, pointerId: 2, clientX: 140, clientY: 120, buttons: 0 }); // 다른 손가락이다.
    app._onPointerDown(pointer());
    for (const method of ['_onPointerDown', '_onPointerMove', '_onPointerUp', '_onPointerCancel', '_onPointerLeave', '_onHostPointerMove', '_onClick']) app[method](secondary); // 실제 경계 전체를 확인한다.
    assert.deepEqual([app._input.pointer.x, app._input.pointer.y, app._input.pointer.buttons], [20, 20, 1]);
    s.time(1.5); app._updateLongPress(); assert.deepEqual(drain(app), [event(C.rightButton), event(C.rightButton | C.release)]); s.close();
});
// Chromium의 click은 주 터치에서도 isPrimary가 false이므로 누름의 포인터 ID로 구분한다.
test('물리 LongPress: 주 터치 클릭은 시작하고 보조 터치 클릭은 무시', () => {
    const s = scene(), app = s.app; let activations = 0; // 시작 처리 횟수만 관측한다.
    app._activate = () => { activations += 1; };
    app._onPointerDown(pointer({ pointerType: 'touch', pointerId: 11 }));
    app._onClick(pointer({ pointerType: 'touch', pointerId: 12, isPrimary: false }));
    assert.equal(activations, 0);
    app._onClick(pointer({ pointerType: 'touch', pointerId: 11, isPrimary: false }));
    assert.equal(activations, 1);
    app._onClick(pointer({ pointerId: -1, isPrimary: false })); // 포인터를 수반하지 않는 클릭도 허용한다.
    assert.equal(activations, 2); s.close();
});
// 포인터 취소·포커스 초기화·조합 입력은 최초 Down을 한 번 복원한다.
test('물리 LongPress: pointercancel·clearInput·IME 취소', () => {
    for (const cancel of [s => s.app._onPointerCancel(pointer({ buttons: 0 })), s => s.app._clearInput(), s => s.app._onCompositionStart()]) { // 실제 취소 진입점을 각각 호출한다.
        const s = scene(); // 취소 뒤 다시 시간만 지나도 변환하지 않는다.
        s.app._onPointerDown(pointer()); cancel(s); assert.deepEqual(drain(s.app), [event(C.leftButton)]);
        s.time(3); s.app._updateLongPress(); assert.deepEqual(drain(s.app), []); s.close();
    }
});
// 실제 버튼 상태가 먼저 놓친 뗌을 보정하면 늦은 DOM Up은 중복되지 않는다.
test('물리 LongPress: 보류/변환 뒤 폴링 뗌과 늦은 DOM 중복 억제', () => {
    for (const fired of [false, true]) { // 보류와 이미 오른쪽으로 바뀐 경우를 분리한다.
        const s = scene(), app = s.app; // 원래 물리 Down 기록도 아직 남아 있다.
        app._onPointerDown(pointer()); if (fired) { s.time(1.5); app._updateLongPress(); drain(app); }
        app._input.pointer.buttons = 0; app._updateLongPress();
        assert.deepEqual(drain(app), fired ? [] : [event(C.leftButton), event(C.leftButton | C.release)]);
        app._onPointerUp(pointer({ buttons: 0 })); assert.deepEqual(drain(app), []);
        assert.equal(app._clientInputPoll.poll(C.leftButton).code, (C.leftButton | C.release) >>> 0); s.close();
    }
});
// MOD/MCP/Electron이 넣는 기존 큐 사건은 물리 변환 경계를 거치지 않는다.
test('물리 LongPress: 직접 큐 사건은 보존', () => {
    const s = scene(), app = s.app; // 물리 누름과 독립 큐 사건을 섞는다.
    app._onPointerDown(pointer()); app._clientInputQueue.push(C.leftButton, 70, 80);
    assert.deepEqual(drain(app), [event(C.leftButton, 70, 80)]); assert.equal(app._longPress.pending(), true); s.close();
});

// 실제 DOM 발생 시각은 단조 now와 같은 범위일 때만 채택한다.
test('물리 LongPress 시계: DOM 발생 시각과 비단조/무효 입력 폴백', () => {
    const app = new Netstorm(), stamp = performance.now() - 1; // 같은 실제 performance 시각이다.
    assert.equal(app._longPressWallSeconds({ timeStamp: stamp }), stamp / 1000);
    for (const timeStamp of [-1, NaN, Date.now()]) { // 구형 epoch/무효 사건은 현재 단조 시각을 쓴다.
        const before = performance.now() / 1000, actual = app._longPressWallSeconds({ timeStamp }), after = performance.now() / 1000; // 현재 호출 경계다.
        assert.ok(before <= actual && actual <= after);
    }
});

// 키 누름/뗌과 확정 문자는 원래 Down 복원 뒤 같은 FIFO에 들어간다.
test('물리 LongPress: 키·확정 문자 앞의 취소 순서', () => {
    for (const inject of [app => app._onKeyDown({ code: 'ShiftLeft', key: 'Shift', repeat: false, preventDefault() {} }), app => app._onKeyUp({ code: 'ShiftLeft', key: 'Shift' }), app => app._onClientBeforeInput({ inputType: 'insertText', data: 'A', preventDefault() {} })]) { // 세 실제 입력 진입점을 각각 검사한다.
        const s = scene(); // 보류부터 같은 키/문자 큐로 이어진다.
        s.app._onPointerDown(pointer()); inject(s.app);
        const emitted = drain(s.app); // 실제 전체 사건열이다.
        assert.deepEqual(emitted.shift(), event(C.leftButton)); assert.ok(emitted.length > 0); assert.equal(s.app._longPress.pending(), false); s.close();
    }
});

// 같은 원래 UI 위의 보류라도 다른 위치에 실제 팝업이 열리면 취소한다.
test('물리 LongPress: 실제 팝업 열림과 문맥 참조 반납', () => {
    const s = scene(); // 기존 대상과 겹치지 않는 실제 팝업을 추가한다.
    s.app._onPointerDown(pointer()); const popup = s.root.createBase(0, 20, 20, 0x4001, () => 0); // 같은 Client의 새 팝업이다.
    s.root.attach(popup, 150, 100); s.time(2); s.app._updateLongPress();
    assert.deepEqual(drain(s.app), [event(C.leftButton)]); assert.equal(s.app._longPressContext, null); assert.equal(s.app._longPressOrigin, null); s.close();
});

// 독립 메뉴로 전달하는 좌표도 실제 현재 포인터를 덮지 않고 원래 Down/현재 Up 순서를 유지한다.
test('물리 LongPress: 독립 메뉴의 짧은 클릭 결과와 현재 포인터 보존', () => {
    const s = scene(), clicks = []; // 독립 메뉴의 실제 좌표 전달 경계를 관측한다.
    s.app._mainMenu = { pointerDown: (x, y) => clicks.push(['down', x, y]), pointerUp: (x, y) => clicks.push(['up', x, y]) };
    s.app._onPointerDown(pointer()); assert.deepEqual(clicks, []); s.app._onPointerUp(pointer({ buttons: 0, clientX: 24, clientY: 23 }));
    assert.deepEqual(clicks, [['down', 20, 20], ['up', 24, 23]]); assert.deepEqual([s.app._input.pointer.x, s.app._input.pointer.y], [24, 23]); s.close();
});

// 실제 크기/DPR 적용은 이전 좌표의 Down을 복원한 뒤 새 표시 크기를 게시한다.
test('물리 LongPress: 실제 레이아웃 적용에서 크기/DPR 취소', () => {
    const s = scene(), app = s.app; // 레이아웃 계산에 필요한 실제 표시 입력만 제공한다.
    app._state = AppState.ERROR; app._root.clientWidth = 400; app._root.clientHeight = 300; app._canvas.style = {};
    app._view = () => ({ devicePixelRatio: 2 }); app._applyCursor = () => {}; app._render = () => {};
    app._onPointerDown(pointer()); app._applyLayout();
    assert.deepEqual(drain(app), [event(C.leftButton)]); assert.equal(app._layout.devicePixelRatio, 2); assert.equal(app._longPress.pending(), false); s.close();
});

// 중단된 프레임은 입력을 먼저 실행하지 않고 재개 뒤 같은 프레임의 문맥 변경을 만료보다 먼저 반영한다.
test('물리 LongPress: 프레임 장벽 뒤 Guide 문맥 변경은 만료 전에 취소', () => {
    const s = scene(), app = s.app; // 실제 공통 프레임 진입과 입력 단계다.
    app._mods = { pending: true, beforeInput() {} }; app._startFrameLoop = () => {};
    app._onPointerDown(pointer()); s.time(2); app._onFrame(1000000000); assert.deepEqual(drain(app), []); assert.equal(app._longPress.pending(), true);
    app._mods.pending = false; app._clientGuide = { run: () => { app._gameClock.paused = () => true; } };
    app._onFrameAfterNetworkPump(0, false); assert.deepEqual(drain(app), [event(C.leftButton)]); s.close();
    const resumed = scene(); // 문맥이 유지됐으면 기다린 실제 시간은 초기화하지 않는다.
    resumed.app._onPointerDown(pointer()); resumed.time(3); resumed.app._onFrameAfterNetworkPump(0, false);
    assert.deepEqual(drain(resumed.app), [event(C.rightButton), event(C.rightButton | C.release)]); resumed.close();
});

// WebMCP GameAgentHost는 isPrimary인 합성 PointerEvent를 보내므로 기존 즉시 Down/Up을 보존한다.
test('물리 LongPress: WebMCP DOM 합성 Down/Move/Up은 변환하지 않음', () => {
    const s = scene(), app = s.app; // 기존 도구와 같은 합성 사건 메타데이터다.
    app._onPointerDown(pointer({ isTrusted: false })); assert.deepEqual(drain(app), [event(C.leftButton)]);
    s.time(10); app._onPointerMove(pointer({ isTrusted: false })); app._updateLongPress(); assert.deepEqual(drain(app), []);
    app._onPointerUp(pointer({ isTrusted: false, buttons: 0 })); assert.deepEqual(drain(app), [event(C.leftButton | C.release)]); assert.equal(app._longPress.active(), false); s.close();
});

// 이미 변환한 물리 누름의 Up 소비가 직접 DOM 합성 Up을 삼키지 않는다.
test('물리 LongPress: 변환 중 합성 Up과 실제 Up을 구별', () => {
    const s = scene(), app = s.app; // 같은 큐에 물리/합성 뗌을 섞는다.
    app._onPointerDown(pointer()); s.time(1.5); app._updateLongPress(); drain(app);
    app._onPointerUp(pointer({ isTrusted: false, buttons: 1 })); assert.deepEqual(drain(app), [event(C.leftButton | C.release)]);
    assert.equal(app._longPress.active(), true); app._onPointerUp(pointer({ buttons: 0 })); assert.deepEqual(drain(app), []); s.close();
});
