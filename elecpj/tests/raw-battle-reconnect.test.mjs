// RawBattleReconnect의 자동/복구 후보 선택과 상태/next 쓰기를 검사한다. 월드/소켓을 만들지 않는다. (2026-12-09 WB04-E1871)
import test from 'node:test';
import assert from 'node:assert/strict';
import { reconnectBattle } from '../src/network/raw-battle-reconnect.js';

// 이 시험이 만드는 Player9행만 사용한다. 실제 전투 파일/소켓은 사용하지 않는다.
function players(rows = {}) {
    const bytes = new Uint8Array(9 * 180);
    const view = new DataView(bytes.buffer);
    // 소유자별 행의 subscriber, 플래그, 주소를 180바이트 간격 참가자 기록에 써 넣는다.
    for (const [ownerText, row] of Object.entries(rows)) {
        const owner = Number(ownerText);
        view.setUint32(owner * 180 + 0x2c, row.subscriber ?? 0, true);
        view.setUint32(owner * 180 + 0x50, row.flags ?? 0, true);
        if (row.address !== undefined) {
            const encoded = new TextEncoder().encode(row.address);
            bytes.set(encoded.subarray(0, 29), owner * 180 + 0x30);
            bytes[owner * 180 + 0x30 + Math.min(encoded.length, 29)] = 0;
        }
    }
    return bytes;
}
// 현재 이름과 이전 이름을 각각 64바이트 NUL 종료 버퍼로 만든다.
function names(handle = 'handle', previous = 'previous') {
    const encode = (text) => { const bytes = new Uint8Array(64); const encoded = new TextEncoder().encode(text); bytes.set(encoded.subarray(0, 63)); return bytes; };
    return { handle: encode(handle), previousHandle: encode(previous) };
}
// 같은 현재 상태 블록과 선택된 실제 효과를 빌리며 호출 순서를 기록한다.
function scene(overrides = {}) {
    const { handle, previousHandle } = names(overrides.handle, overrides.previous);
    const calls = [];
    const record = (name, body) => (...args) => { calls.push(name); return body(...args); };
    const hooks = {
        battleFinished: record('battleFinished', () => false),
        closeAll: record('closeAll', () => {}),
        readSaved: record('readSaved', () => {}),
        takeServer: record('takeServer', () => {}),
        deleteSaved: record('deleteSaved', () => {}),
        setHandle: record('setHandle', () => {}),
        gamePort: record('gamePort', () => 6801),
        localSp: record('localSp', () => 194162.0),
        checking: record('checking', () => false),
        assertion: record('assertion', () => {}),
        serialAlive: record('serialAlive', () => false),
        tellNotRestart: record('tellNotRestart', () => 55),
        log: record('log', () => {}),
        remoteSelected: record('remoteSelected', () => {}),
        ...overrides.hooks,
    };
    if (overrides.noRemoteSelected) delete hooks.remoteSelected;
    const globals = {
        state: { current: new Uint32Array(36), next: new Uint32Array(36) },
        abortPending: 0,
        scriptBreak: { value: 0 },
        sourceType: { value: 99 },
        mySubscriber: { value: overrides.mySubscriber ?? 1 },
        restoreOwner: overrides.restoreOwner ?? 9,
        restoreSubscriber: overrides.restoreSubscriber ?? 9,
        previousHandle,
        handle,
        noRestartSerial: { value: overrides.noRestartSerial ?? 7 },
        players: () => overrides.playerBytes ?? players(),
    };
    return { globals, hooks, calls };
}

test('중단 관문은 파일 읽기 전에 거짓으로 끝나고 상태를 건드리지 않는다', (t) => {
    void t;
    const s = scene();
    s.globals.abortPending = 1;
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.deepEqual(s.calls, []);
    assert.equal(s.globals.scriptBreak.value, 0);
    assert.equal(s.globals.state.next[0], 0);
});

test('전투 종료 관문은 닫기/읽기 전에 거짓으로 끝난다', (t) => {
    void t;
    const s = scene({ hooks: { battleFinished: () => true } });
    // 같은 기록 hooks를 쓰되 종료 판정만 바꾼다.
    const calls = [];
    s.hooks.battleFinished = () => { calls.push('battleFinished'); return true; };
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.deepEqual(calls, ['battleFinished']);
    assert.equal(s.globals.scriptBreak.value, 0);
});

test('서버가 없으면 원인을 쓰고 next3으로 끝난다', (t) => {
    void t;
    const s = scene();
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.deepEqual(s.calls, ['battleFinished', 'closeAll', 'readSaved']);
    assert.equal(s.globals.scriptBreak.value, 1);
    assert.equal(s.globals.sourceType.value, 0);
    assert.equal(s.globals.state.next[0], 3);
});

test('서버가 둘이면 next3으로 끝난다', (t) => {
    void t;
    const s = scene({ playerBytes: players({ 1: { flags: 8 }, 2: { flags: 8 } }) });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.equal(s.globals.state.next[0], 3);
});

test('단일 서버·단일 참가·일치 subsriber의 자동 인수는 현재15 인계로 끝난다', (t) => {
    void t;
    const s = scene({ mySubscriber: 2, playerBytes: players({ 1: { subscriber: 1, flags: 8 }, 2: { subscriber: 2, flags: 1 } }) });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.equal(s.globals.state.current[0], 15);
    assert.ok(s.calls.includes('takeServer'));
    assert.equal(s.globals.state.next[0], 0);
});

test('복구 입력의 자기 후보는 진단 관문을 거쳐 현재15 인계로 끝난다', (t) => {
    void t;
    const seen = [];
    const s = scene({
        mySubscriber: 2, restoreOwner: 1, restoreSubscriber: 9,
        playerBytes: players({ 1: { subscriber: 1, flags: 9 }, 2: { subscriber: 2, flags: 1 } }),
        hooks: { checking: () => true, assertion: (expression, line) => seen.push([expression, line]) },
    });
    assert.equal(reconnectBattle(true, s.globals, s.hooks), false);
    assert.deepEqual(seen, [['!reloadFile', 0xf24]]);
    assert.equal(s.globals.state.current[0], 15);
    assert.ok(s.calls.includes('takeServer'));
});

test('진단이 꺼져 있으면 주장 없이 현재15 인계로 끝난다', (t) => {
    void t;
    const seen = [];
    const s = scene({
        mySubscriber: 2, restoreOwner: 1, restoreSubscriber: 9,
        playerBytes: players({ 1: { subscriber: 1, flags: 9 }, 2: { subscriber: 2, flags: 1 } }),
        hooks: { assertion: () => seen.push('assertion') },
    });
    assert.equal(reconnectBattle(true, s.globals, s.hooks), false);
    assert.deepEqual(seen, []);
    assert.equal(s.globals.state.current[0], 15);
});

test('원격 후보 선택은 복구 슬롯·이름·next7과 통지를 함께 작성한다', (t) => {
    void t;
    const notified = [];
    const s = scene({
        mySubscriber: 1, restoreOwner: 9, restoreSubscriber: 9, handle: 'new', previous: 'oldname',
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' }, 2: { subscriber: 2, flags: 1, address: 'peer1' } }),
        hooks: {
            setHandle: (name) => notified.push(['setHandle', name]),
            log: (line) => notified.push(['log', line]),
            remoteSelected: (owner, subscriber) => notified.push(['remote', owner, subscriber]),
        },
    });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), true);
    assert.equal(s.globals.mySubscriber.value, 9);
    assert.equal(new TextDecoder().decode(s.globals.handle.subarray(0, 8)), 'oldname\0');
    assert.deepEqual(notified[0], ['setHandle', 'oldname']);
    assert.equal(s.globals.state.next[0], 7);
    assert.equal(s.globals.state.next[31], 6801);
    assert.equal(s.globals.state.next[33], 1);
    assert.equal(s.globals.state.next[34], 194162);
    const nextBytes = new Uint8Array(s.globals.state.next.buffer, s.globals.state.next.byteOffset, s.globals.state.next.byteLength);
    assert.equal(new TextDecoder().decode(nextBytes.subarray(0x54, 0x54 + 6)), 'peer1\0');
    assert.ok(notified[1][1].includes('peer1'));
    assert.deepEqual(notified[2], ['remote', 2, 2]);
    assert.equal(s.globals.sourceType.value, 99);
});

test('선택 통지가 없어도 원격 next7을 작성한다', (t) => {
    void t;
    const s = scene({
        noRemoteSelected: true, mySubscriber: 1, restoreSubscriber: 9,
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' }, 2: { subscriber: 2, flags: 1, address: 'peer1' } }),
    });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), true);
    assert.equal(s.globals.state.next[0], 7);
});

test('제외 비트 후보를 건너뛰고 다음 후보를 선택한다', (t) => {
    void t;
    const notified = [];
    const s = scene({
        mySubscriber: 1, restoreSubscriber: 9,
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' }, 2: { subscriber: 2, flags: 1 | 0x200, address: 'bad' }, 3: { subscriber: 3, flags: 1, address: 'peer3' } }),
        hooks: { remoteSelected: (owner, subscriber) => notified.push([owner, subscriber]) },
    });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), true);
    assert.deepEqual(notified, [[3, 3]]);
});

test('살아 있는 안내는 자동 후보 없음에서 파일을 지우지 않는다', (t) => {
    void t;
    const s = scene({
        playerBytes: players({ 1: { subscriber: 1, flags: 8 } }),
        hooks: { serialAlive: () => true, tellNotRestart: () => assert.fail('죽지 않은 안내 생성'), deleteSaved: () => assert.fail('살아 있는 안내 삭제') },
    });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.ok(!s.calls.includes('deleteSaved'));
});

test('죽은 안내는 새 안내를 만들고 파일을 지운다', (t) => {
    void t;
    const s = scene({ noRestartSerial: 7, playerBytes: players({ 1: { subscriber: 1, flags: 8 } }) });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), false);
    assert.equal(s.globals.noRestartSerial.value, 55);
    assert.ok(s.calls.includes('deleteSaved'));
});

test('수동 후보 없음은 안내 없이 파일을 지운다', (t) => {
    void t;
    const s = scene({
        restoreOwner: 1,
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' } }),
        hooks: { serialAlive: () => assert.fail('수동 serial 조회'), tellNotRestart: () => assert.fail('수동 안내 생성') },
    });
    assert.equal(reconnectBattle(true, s.globals, s.hooks), false);
    assert.ok(s.calls.includes('deleteSaved'));
});

test('비정상 소수 SP는 next34에 0으로 절삭한다', (t) => {
    void t;
    const s = scene({
        mySubscriber: 1, restoreSubscriber: 9,
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' }, 2: { subscriber: 2, flags: 1, address: 'peer1' } }),
        hooks: { localSp: () => Number.NaN },
    });
    assert.equal(reconnectBattle(false, s.globals, s.hooks), true);
    assert.equal(s.globals.state.next[34], 0);
});

test('계약 위반은 부분 효과를 보존한 채 거부한다', (t) => {
    void t;
    const s = scene();
    assert.throws(() => reconnectBattle(false, { ...s.globals, players: () => new Uint8Array(10) }, s.hooks), /물리 범위/);
    const noTakeover = scene({ mySubscriber: 2, playerBytes: players({ 1: { subscriber: 1, flags: 8 }, 2: { subscriber: 2, flags: 1 } }) });
    noTakeover.hooks.takeServer = null;
    assert.throws(() => reconnectBattle(false, noTakeover.globals, noTakeover.hooks), /실제 장치 미연결/);
    const badState = scene();
    badState.globals.state.next = new Uint32Array(3);
    assert.throws(() => reconnectBattle(false, badState.globals, badState.hooks), /36DWORD/);
    const badPort = scene({
        mySubscriber: 1, restoreSubscriber: 9,
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' }, 2: { subscriber: 2, flags: 1, address: 'peer1' } }),
        hooks: { gamePort: () => 0x100000000 },
    });
    assert.throws(() => reconnectBattle(false, badPort.globals, badPort.hooks), /DWORD 범위/);
    const noNul = scene({
        mySubscriber: 1, restoreSubscriber: 9, handle: 'new', previous: 'ok',
        playerBytes: players({ 1: { subscriber: 1, flags: 9, address: 'down' }, 2: { subscriber: 2, flags: 1, address: 'peer1' } }),
    });
    noNul.globals.previousHandle = new Uint8Array(64).fill(120); // NUL 없는 이전 이름은 복사 범위에서 거부한다.
    assert.throws(() => reconnectBattle(false, noNul.globals, noNul.hooks), /물리 범위/);
});
