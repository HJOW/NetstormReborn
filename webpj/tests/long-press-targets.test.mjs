// 실제 공통 Gump 트리와 Netstorm의 읽기 전용 대상 판정을 CPP1452에 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm, AppState } from '../www/netstorm.js';
import { ClientGumpRoot } from '../www/ui/client-gump-root.js';
import { ButtonGumpNode } from '../www/ui/button-gump.js';
import { Settings } from '../www/platform/settings.js';
import { decideLongPress } from '../www/platform/long-press-right-click.js';
import { InputCode } from '../www/core/input-queue.js';

// 입력 실행은 즉시 실패시키고 실제 노드·수명·좌표 장치만 준비한다.
function uiScene() {
    const root = new ClientGumpRoot(300, 200, () => 0, () => {}); // 조회할 실제 Client 소유자다.
    root.bindTextRelease(token => token === 9000);
    return root;
}
// 실제 등록·부착을 사용해 기본 배경 또는 파생 버튼을 만든다.
function node(root, { button = false, parent = 1, x = 10, y = 10, width = 100, height = 60, flags = 0x201 } = {}) {
    const forbidden = () => assert.fail('대상 조회가 입력을 실행함'); // 입력 부작용 검출기다.
    let token; // 실제 등록 토큰이다.
    if (button) {
        token = root.allocateDerived(new ButtonGumpNode(), forbidden, (current, destroy) => root.lifetime().deleteScalar(current, destroy));
        root.factory().construct(token, 0, width, height, flags);
    } else token = root.createBase(0, width, height, flags, forbidden);
    root.attach(token, x, y, parent, 1); return token;
}
// 조회에 바뀌면 안 되는 현재 등록·캡처·노드 필드를 비교한다.
function snapshot(root, token) { return JSON.stringify({ count: root.createState().count, focus: root.lifetimeState().focus, dialog: root.lifetimeState().currentDialog, node: root.node(token) }); }

// 자식 배경을 지나 실제 부모 도움말을 찾고 노드/캡처/등록을 바꾸지 않는다.
test('LongPress UI: 자식 배경 아래 실제 도움말·오른쪽 끝 제외·조회 무변경', () => {
    const root = uiScene(), parent = node(root, { button: true }); // 원래 도움말 버튼이다.
    root.node(parent).alternateTextPointer = 9000;
    node(root, { parent, x: 0, y: 0, width: 100, height: 60, flags: 1 });
    root.collection().bounds(parent); // 원문 Bounds와 같은 지연 위치 캐시를 먼저 계산한다.
    const before = snapshot(root, parent), target = root.longPressAt({ x: 20, y: 20 }); // 같은 실제 자식 우선 조회다.
    assert.deepEqual(target, { present: true, rightEffect: true, excluded: false, token: parent, serial: root.node(parent).serial });
    assert.equal(snapshot(root, parent), before); assert.equal(root.longPressAt({ x: 110, y: 20 }).present, false);
    root.dispose();
});
// 비활성 버튼은 도움말 문자열이 있어도 원래 왼쪽 입력 시점을 유지한다.
test('LongPress UI: 비활성 버튼은 현재 buttonFlags로 거부', () => {
    const root = uiScene(), token = node(root, { button: true }); // 같은 노드의 활성 상태만 바꾼다.
    root.node(token).alternateTextPointer = 9000; root.node(token).buttonFlags = 1;
    assert.equal(root.longPressAt({ x: 20, y: 20 }).rightEffect, false);
    root.node(token).buttonFlags = 0; assert.equal(root.longPressAt({ x: 20, y: 20 }).rightEffect, true); root.dispose();
});
// 오른쪽 도움말이 없는 실제 자식 버튼은 부모 도움말로 전파하지 않는다.
test('LongPress UI: 자식 버튼이 부모 도움말을 차단', () => {
    const root = uiScene(), parent = node(root), child = node(root, { button: true, parent, x: 0, y: 0, width: 20, height: 20 }); // 실제 겹친 UI다.
    root.node(parent).alternateTextPointer = 9000;
    assert.deepEqual(root.longPressAt({ x: 15, y: 15 }), { present: true, rightEffect: false, excluded: false, token: child, serial: root.node(child).serial }); root.dispose();
});
// 자식 우선 조회는 표시/삭제 관문과 부모 밖 자식 통과 비트를 원문처럼 읽는다.
test('LongPress UI: 숨김·삭제 자식 제외와 부모 밖 통과', () => {
    const root = uiScene(), parent = node(root), container = node(root, { parent, x: 0, y: 0, width: 5, height: 5, flags: 0x21 }); // 자식을 부모 밖까지 조회하는 실제 노드다.
    const child = node(root, { parent: container, x: 10, y: 0, width: 20, height: 20 }); // 부모 밖 도움말이다.
    root.node(child).alternateTextPointer = 9000;
    assert.equal(root.longPressAt({ x: 25, y: 15 }).token, child);
    root.node(child).flags &= ~1; assert.equal(root.longPressAt({ x: 25, y: 15 }).rightEffect, false);
    root.node(child).flags |= 1 | 0x10000; assert.equal(root.longPressAt({ x: 25, y: 15 }).rightEffect, false);
    root.node(child).flags &= ~0x10000; root.dispose();
});
// 모달이 열려 있으면 뒤 UI/월드를 선택하지 않는다.
test('LongPress UI: 현재 모달 밖은 UI가 있으나 오른쪽 대상 없음', () => {
    const root = uiScene(), back = node(root), dialog = node(root, { x: 150, y: 80, width: 60, height: 40 }); // 같은 현재 트리의 뒤 도움말과 모달이다.
    root.node(back).alternateTextPointer = 9000; root.input().addDialog(dialog);
    assert.deepEqual(root.longPressAt({ x: 20, y: 20 }), { present: true, rightEffect: false, excluded: false, token: 0, serial: 0 }); root.dispose();
});
// 파생 조회는 자식보다 먼저 끌기 제외를 보고 실제 오른쪽 이미지 조회를 버튼 관문보다 먼저 본다.
test('LongPress UI: 파생 제외·생산 조회 우선순위·반납 후 접근 거부', () => {
    const root = uiScene(), token = node(root, { button: true }), child = node(root, { parent: token, x: 0, y: 0 }); // 실제 부모·자식이다.
    root.node(child).alternateTextPointer = 9000; root.bindLongPressTarget(token, { excluded: true });
    assert.equal(root.longPressAt({ x: 25, y: 25 }).excluded, true);
    root.remove(child); root.node(token).buttonFlags = 1; root.bindLongPressTarget(token, { rightTarget: () => true });
    assert.equal(root.longPressAt({ x: 25, y: 25 }).rightEffect, true);
    root.bindLongPressTarget(token, null); assert.equal(root.longPressAt({ x: 25, y: 25 }).rightEffect, false);
    root.remove(token); assert.throws(() => root.bindLongPressTarget(token, {}), /조회 장치/u); root.dispose();
});
// 손상된 형제 순환은 입력 실행 없이 원문1000회 한도에서 거부한다.
test('LongPress UI: 손상된 자식 링크의 방문 한도', () => {
    const root = uiScene(), parent = node(root), child = node(root, { parent, flags: 1 }); // 오른쪽 효과 없는 자식이다.
    root.node(child).next = child;
    assert.throws(() => root.longPressAt({ x: 25, y: 25 }), /순환\/한도/u);
    root.node(child).next = 0; root.dispose();
});

// 월드의 조회 인자와 실행 금지를 관측하는 입력 허브 장면이다. World Pick 자체는 기존 독립 검사 범위다.
function worldScene() {
    const app = new Netstorm(), calls = []; // 실제 허브와 읽기 호출 기록이다.
    app._state = AppState.MAIN_MENU; app._layout = { visible: true }; app._settings = new Settings();
    app._clientGameplay = { cursor: { lockDepth: 1, preview: 0 } }; app._gameClock = { paused: () => false }; app._campaignUserInput = {};
    app._campaignWorld = { connecting: false, session: () => ({ connectionCallbackActive: () => false, editor: () => false }), mapView: () => ({ left: 10, top: 10, right: 100, bottom: 100 }), inputMode: () => 0, specialSelection: () => 0,
        pick: (...args) => { calls.push(args); return 42; } };
    return { app, calls, event: { code: InputCode.leftButton, x: 20, y: 30 } };
}
// 정확한 지도 범위와 원래 우클릭의 동일 Pick 인자를 쓴다.
test('LongPress 월드 조회: 같은 Pick·지도 밖 제외·Ctrl 강제 조건', () => {
    const { app, calls, event } = worldScene(); // 읽기 경계의 독립 입력이다.
    assert.equal(decideLongPress(app._longPressFacts(event)).reason, 'objectTarget'); assert.deepEqual(calls, [[20, 30, 0]]);
    calls.length = 0; assert.equal(app._longPressFacts({ ...event, x: 100 }).surface, 'none'); assert.deepEqual(calls, []);
    app._longPressFacts({ ...event, code: event.code | InputCode.control }); assert.deepEqual(calls.pop(), [20, 30, 0]);
    app._campaignWorld.specialSelection = () => 1; app._longPressFacts({ ...event, code: event.code | InputCode.control }); assert.deepEqual(calls.pop(), [20, 30, 1]);
    app._campaignWorld.specialSelection = () => 0; app._campaignWorld.session = () => ({ connectionCallbackActive: () => false, editor: () => true });
    app._longPressFacts({ ...event, code: event.code | InputCode.control }); assert.deepEqual(calls.pop(), [20, 30, 1]);
});
// 조각과 선택 모드에서는 Pick 없이 실제 원래 관문 사실을 반환한다.
test('LongPress 월드 조회: 조각·선택 모드·다른 버튼과 입력 큐 무변경', () => {
    const { app, calls, event } = worldScene(); // 현재 누름의 물리 상태만 바꾼다.
    app._clientGameplay.cursor = { lockDepth: 0, preview: 71 }; assert.equal(decideLongPress(app._longPressFacts(event)).reason, 'pieceHeld');
    assert.deepEqual(calls, []); app._clientGameplay.cursor.preview = 0; app._campaignWorld.inputMode = () => 5;
    assert.equal(decideLongPress(app._longPressFacts(event)).reason, 'selectionTarget'); assert.deepEqual(calls, []);
    app._input.pointer.buttons = 3; assert.equal(decideLongPress(app._longPressFacts(event)).reason, 'otherButton'); assert.equal(app._clientInputQueue.empty, true);
});
// 꺼짐은 대상 조회를 생략하며 보류 문맥 재검사는 강제 enabled로 다음 누름 설정을 분리할 수 있다.
test('LongPress 월드 조회: 꺼짐·정지·모달은 Pick을 실행하지 않음', () => {
    const { app, calls, event } = worldScene(); // 같은 허브의 현재 설정/문맥이다.
    app._settings.set('longPressRightClick', 0); assert.equal(app._longPressFacts(event).enabled, false); assert.deepEqual(calls, []);
    assert.equal(app._longPressFacts(event, { enabled: true }).pickedObject, true); calls.length = 0;
    app._settings.set('longPressRightClick', 1); app._gameClock.paused = () => true; assert.equal(app._longPressFacts(event).surface, 'none');
    app._gameClock.paused = () => false; app._mainMenu = { dialog: {} }; assert.equal(app._longPressFacts(event).surface, 'none'); assert.deepEqual(calls, []);
});
// 실제 모달/정지 중에도 오른쪽 효과 있는 UI가 먼저 선택된다.
test('LongPress 허브 조회: 실제 UI 우선·토큰/serial·캡처 보존', () => {
    const { app, calls, event } = worldScene(), root = uiScene(), token = node(root); // 실제 Gump와 월드 조회 경계를 같이 둔다.
    root.node(token).alternateTextPointer = 9000; app._clientGump = root; app._gameClock.paused = () => true; root.input().addDialog(token);
    const facts = app._longPressFacts(event), before = snapshot(root, token); // 실제 모달 내부 UI다.
    assert.equal(facts.uiToken, token); assert.equal(facts.uiSerial, root.node(token).serial); assert.equal(decideLongPress(facts).reason, 'uiTarget');
    root.input().capture(token); assert.equal(decideLongPress(app._longPressFacts(event)).reason, 'captured'); assert.equal(root.lifetimeState().focus, token);
    root.lifetimeState().focus = 0; assert.equal(snapshot(root, token), before); assert.deepEqual(calls, []); root.dispose();
});
