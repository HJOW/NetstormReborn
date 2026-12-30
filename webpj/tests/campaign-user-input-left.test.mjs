import test from 'node:test';
import assert from 'node:assert/strict';
import { CampaignUserInput } from '../www/core/campaign-user-input.js';
import { InputCode } from '../www/core/input-queue.js';

// 일반 웹 우클릭은 기존 SID를 반환하고 편집은 명시 장치가 실제 메뉴를 맡으며 같은 사건을 이중 전달하지 않는다.
test('우클릭은 웹 기본 SID·편집 미연결 진단을 유지하고 명시 호스트 메뉴에만 한 번 전달한다', () => {
    let editor = false, paused = false, mode = 0, picked = 77; const calls = [], cursor = { snapToGrid: {}, placement: {}, handleInput: () => false };
    const world = { session: () => ({ cursor: () => cursor, editor: () => editor, core: () => ({ ownerMode: { challenge: false } }), playerKnown: () => true }), cursorRotationMode: () => 0,
        inputMode: () => mode, specialSelection: () => 0, pick: (...args) => { calls.push(['pick', ...args]); return picked; }, highlight: (value) => calls.push(['highlight', value]), resetSelection: () => calls.push(['reset']) };
    const config = { readInt: () => ({ value: 0 }) }, event = { code: InputCode.rightButton, x: 12, y: 34 }, effects = { paused: () => paused };
    const ordinary = new CampaignUserInput(world, config, effects); assert.equal(ordinary.event(event), 77); assert.deepEqual(calls.splice(0), [['pick', 12, 34, 0]]);
    editor = true; assert.throws(() => ordinary.event(event), /웹 제외 편집 객체 메뉴 미연결/); calls.length = 0;
    const host = new CampaignUserInput(world, config, { ...effects, editorObjectMenu: (...args) => { calls.push(['menu', ...args]); return 999; } });
    assert.equal(host.event(event), null); assert.deepEqual(calls.splice(0), [['pick', 12, 34, 0], ['menu', 77, event]]);
    paused = true; assert.equal(host.event(event), null); assert.deepEqual(calls, []); paused = false;
    assert.equal(host.event({ ...event, code: InputCode.rightButton | InputCode.release }), null); assert.deepEqual(calls, []);
    mode = 2; assert.equal(host.event(event), null); assert.deepEqual(calls.splice(0), [['highlight', 0], ['reset']]);
    mode = 0; picked = 0; assert.equal(host.event(event), null); assert.deepEqual(calls.splice(0), [['pick', 12, 34, 0], ['reset']]);
});

// 게임 커서가 필요한데 Session이 설치 전(cursorReady false)이면 설정·커서·선택을 건드리지 않고 사건을 소비만 한다(메타 접속 중 진행 창 단추 누름, 2026-12-23 E2968).
test('설치 전 Session에서는 좌·우 누름을 소비만 하고 커서를 읽지 않는다', () => {
    const calls = [], world = { session: () => ({ cursorReady: () => false, cursor: () => { throw new Error('설치 전 실제 커서 요청'); } }), cursorRotationMode: () => 0, inputMode: () => 0, specialSelection: () => 0, pick: (...args) => { calls.push(['pick', ...args]); return 5; } };
    const config = { readInt: (name) => { calls.push(['read', name]); return { value: 0 }; } }, input = new CampaignUserInput(world, config, { paused: () => false });
    assert.equal(input.event({ code: InputCode.leftButton, x: 1, y: 2 }), null); assert.equal(input.event({ code: InputCode.rightButton, x: 1, y: 2 }), null); assert.deepEqual(calls, []);
    // 설치가 끝나면(cursorReady true) 같은 사건이 원래대로 커서 설정을 읽는다.
    const cursor = { snapToGrid: {}, placement: {}, handleInput: () => true }, ready = new CampaignUserInput({ ...world, session: () => ({ cursorReady: () => true, cursor: () => cursor, cursorDropSettings: () => ({ lockDepth: 0 }) }) }, config, { paused: () => false });
    assert.equal(ready.event({ code: InputCode.leftButton, x: 1, y: 2 }), null); assert.deepEqual(calls.splice(0), [['read', 'cursorSnapToGrid'], ['read', 'cursorShowCannotPlace']]);
});

// 이동 모드의 후보 조회는 Shift 여부와 관계없이 먼저 일어나며 Ctrl 권한은 선택에 전달된다.
test('이동 모드 좌클릭은 후보 조회 뒤 Shift 선택 또는 이동을 분배한다', () => {
    const calls = [], cursor = { snapToGrid: {}, placement: {}, handleInput: () => false };
    let mode = 2, special = 1;
    const world = {
        session: () => ({ cursor: () => cursor }), cursorRotationMode: () => 0,
        inputMode: () => mode, specialSelection: () => special,
        pick: (...args) => { calls.push(['pick', ...args]); return 77; },
        extendSelection: (...args) => calls.push(['extend', ...args]),
        moveSelected: (x, y, destination) => { calls.push(['move', x, y]); destination(-2, 3); },
        selectFromPointer: (...args) => calls.push(['select', ...args]),
    };
    const input = new CampaignUserInput(world, { readInt: () => ({ value: 0 }) }, {
        paused: () => false, queue: { pushCommand: (...args) => calls.push(['queue', ...args]) },
    });
    input.event({ code: (InputCode.leftButton | InputCode.control | InputCode.shift) >>> 0, x: 12, y: 34 });
    assert.deepEqual(calls.splice(0), [['pick', 12, 34, 1], ['extend', 77, 1]]);
    mode = 5; special = 0;
    input.event({ code: (InputCode.leftButton | InputCode.control) >>> 0, x: 56, y: 78 });
    assert.deepEqual(calls.splice(0), [['pick', 56, 78, 0], ['move', 56, 78], ['queue', 0x02000044, -2, 3]]);
    mode = 0;
    const event = { code: (InputCode.leftButton | InputCode.control) >>> 0, x: 0, y: 0 };
    input.event(event); assert.deepEqual(calls.splice(0), [['pick', 0, 0, 0], ['select', 77, 0, true, event]]);
    mode = 1; assert.throws(() => input.event(event), /웹 제외 편집\/항해/);
});

// 편집 모드1만 호스트에 넘기며 뗌/정지/활성 커서와 항해 모드6의 기존 경계를 유지한다.
test('객체 취득 좌클릭은 명시 호스트만 한 번 호출하고 웹 기본값·항해·입력 우선순위를 보존한다', () => {
    let mode = 1, paused = false, held = false; const calls = [], cursor = { snapToGrid: {}, placement: {}, handleInput: () => held }; // 외부 입력 장치 상태만 제공하고 부모의 분배를 검사한다.
    const world = { session: () => ({ cursor: () => cursor }), cursorRotationMode: () => 0, inputMode: () => mode }, config = { readInt: () => ({ value: 0 }) }, event = { code: InputCode.leftButton | InputCode.control | InputCode.shift, x: 12, y: 34 }; // 수정키를 제거하거나 사건 사본을 만들지 않아야 한다.
    assert.throws(() => new CampaignUserInput(world, config, { paused: () => false }).event(event), /웹 제외 편집\/항해/u);
    const host = new CampaignUserInput(world, config, { paused: () => paused, editorTakeObject: (current) => { calls.push(current); return 999; } }); // 반환 SID를 일반 선택으로 이중 전달하지 않는다.
    assert.equal(host.event(event), null); assert.deepEqual(calls.splice(0), [event]);
    assert.equal(host.event({ ...event, code: event.code | InputCode.release }), null); paused = true; assert.equal(host.event(event), null); paused = false; held = true; assert.equal(host.event(event), null); held = false; assert.deepEqual(calls, []);
    mode = 6; assert.throws(() => host.event(event), /웹 제외 편집\/항해/u); assert.deepEqual(calls, []);
    mode = 1; const failure = new Error('실제 취득 하위 중단'); // 실패를 일반 선택이나 성공값으로 바꾸지 않는다.
    const broken = new CampaignUserInput(world, config, { paused: () => false, editorTakeObject: () => { throw failure; } }); assert.throws(() => broken.event(event), (error) => error === failure);
});

// 11.01 방향키 카메라 이동(cpppj 1328): 활성 조각 회전이 먼저이고, 남은 ←↑→↓ 누름만 카메라 장치에 32픽셀씩 보낸다. 뗌·정지는 보내지 않는다. (2026-11-23 WB04-E1291)
test('방향키: 조각 회전이 먼저 소비하고 남은 누름만 32픽셀 카메라 이동이며 뗌·정지는 거부된다', () => {
    const moves = []; let held = false, paused = false;
    const cursor = { snapToGrid: {}, placement: {}, handleInput: (event) => held && (event.code === 0x250000 || event.code === 0x270000) };
    const world = { session: () => ({ cursor: () => cursor }), cursorRotationMode: () => 0 };
    const input = new CampaignUserInput(world, { readInt: () => ({ value: 0 }) }, { paused: () => paused, queue: { pushCommand: () => {} }, cameraKey: (dx, dy) => moves.push([dx, dy]) });
    const ARROWS = { left: 0x250000, up: 0x260000, right: 0x270000, down: 0x280000 };
    // 조각을 들지 않은 상태에서 네 방향키 사건을 차례로 넣는다.
    for (const code of Object.values(ARROWS)) input.event({ code, x: 0, y: 0 });
    assert.deepEqual(moves.splice(0), [[-32, 0], [0, -32], [32, 0], [0, 32]], '조각이 없으면 네 방향 모두 카메라');
    held = true;
    input.event({ code: ARROWS.left, x: 0, y: 0 }); input.event({ code: ARROWS.right, x: 0, y: 0 });
    assert.deepEqual(moves, [], '조각을 든 ←/→ 는 회전이 소비한다');
    input.event({ code: ARROWS.up, x: 0, y: 0 }); input.event({ code: ARROWS.down, x: 0, y: 0 });
    assert.deepEqual(moves.splice(0), [[0, -32], [0, 32]], '조각을 들어도 ↑/↓ 는 카메라');
    held = false;
    input.event({ code: (ARROWS.right | InputCode.release) >>> 0, x: 0, y: 0 }); assert.deepEqual(moves, [], '키 뗌은 움직이지 않는다');
    paused = true; input.event({ code: ARROWS.right, x: 0, y: 0 }); assert.deepEqual(moves, [], '정지 중에는 움직이지 않는다');
    paused = false;
    // 수정키가 섞인 가상 키 코드(Shift 등)도 키 번호가 같으면 같은 방향이다(cpppj 는 `code & 0x03ffffff` 로 판정).
    input.event({ code: (ARROWS.right | InputCode.shift) >>> 0, x: 0, y: 0 }); assert.deepEqual(moves.splice(0), [[32, 0]]);
    // 장치가 없으면 조용히 건너뛰지 않고 오류이다.
    const bare = new CampaignUserInput(world, { readInt: () => ({ value: 0 }) }, { paused: () => false, queue: { pushCommand: () => {} } });
    assert.throws(() => bare.event({ code: ARROWS.left, x: 0, y: 0 }), /방향키 카메라 장치 미연결/);
});
