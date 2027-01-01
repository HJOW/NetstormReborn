// cpppj EditorLocalTransportTests의 원문 입력/고정 기대 순서를 공용 분배기와 실제 내부 큐에 적용한다. 게임 창은 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { EditorLocalTransport } from '../../webpj/www/editor/editor-local-transport.js';
import { PacketConnection } from '../../webpj/www/core/raw-packet-dispatch.js';
import { RawConnectionRegistry } from '../../webpj/www/core/raw-connection-registry.js';
import { PacketRegistrationTable } from '../../webpj/www/core/packet-registration-table.js';

// 원문 타입0x24·version1·길이5·payload77 입력이다. 뒤의 물리와 선언 길이를 별도로 시험한다.
const MESSAGE = Uint8Array.of(1, 0x24, 5, 0, 77);

// 실제 외부 시계/수명 효과와 trace만 관찰한다. 게임 상태나 기대 결과를 계산하지 않는다.
function scene(registry = new RawConnectionRegistry(), table = new PacketRegistrationTable()) {
    const players = new Uint8Array(1620), server = { value: true }, trace = [];
    let now = 100;
    const effects = { records: 0, closes: 0, releases: 0, terminations: 0 };
    const hooks = {
        now: () => ++now,
        record: (node, packet, length) => { assert.equal(length, 5); assert.equal(packet[1], 0x24); effects.records += 1; trace.push(`record:${node.sender}`); },
        terminate: (node) => { effects.terminations += 1; node.flags |= 0x40; trace.push('terminate'); },
        close: (node) => { assert.equal(node.depth, 0); assert.ok(node.flags & 0x40); effects.closes += 1; trace.push('close'); },
        release: () => { effects.releases += 1; trace.push('release'); },
    };
    const wire = new EditorLocalTransport(players, server, hooks, registry, table);
    return { wire, players, server, trace, hooks, effects, registry, table, now: () => now };
}

// 기존 원문 분배기에 수신기와 버전/길이만 등록한다.
function registerMessage(wire, receive) {
    wire.dispatch.register(0x24, receive);
    wire.dispatch.version(0x24, 1, 0);
    wire.dispatch.requireLength(0x24, 5);
}

// 로그인/Player 쓰기 없이 별도 listener·client9·accepted의 초기 시각/주소·합성 통지를 확인한다.
test('Editor 전송: listener→client9→음수 pending 초기화와 고정 주소', () => {
    const { wire, players, now, registry, table } = scene();
    const before = Uint8Array.from(players), connected = [], observer = [];
    const listener = wire.listener, client = wire.client, pending = wire.pending;
    wire.dispatch.register(1, (sender) => connected.push(sender));
    wire.dispatch.observe(1, (sending) => observer.push(sending));
    assert.equal(wire.registry, registry); assert.equal(wire.dispatch.registrations, table); assert.equal(wire.players, players);
    wire.open(6799);
    assert.equal(wire.clientAlive, true); assert.equal(wire.pendingAlive, false); assert.equal(wire.listenerAlive, true);
    assert.deepEqual([listener.received, listener.heartbeat, client.received, client.heartbeat, now()], [101, 102, 103, 104, 104]);
    assert.equal(wire.connection(9), client);
    assert.equal(wire.poll(), 0);
    assert.deepEqual(connected, [0xffffffff, 9]);
    assert.deepEqual(observer, []);
    assert.deepEqual([now(), pending.received, pending.heartbeat, client.received, client.heartbeat], [108, 107, 106, 108, 104]);
    assert.equal(pending.flags, 4); assert.equal(client.flags, 4);
    assert.deepEqual(Array.from(client.address), [20, 0, 26, 143, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 13, 1, 0, 0]);
    assert.deepEqual(players, before);
    assert.ok(wire.ownsConnection(listener) && wire.ownsConnection(client) && wire.ownsConnection(pending));
    wire.closeOwnedConnections();
    wire.open(6800); wire.poll();
    assert.equal(wire.listener, listener); assert.equal(wire.client, client); assert.equal(wire.pending, pending);
    wire.closeOwnedConnections();
});

// pending은 한 번만 받고 그 응답을 같은 Poll의 client9가 소비한다. 송신 직후에는 처리기를 호출하지 않는다.
test('Editor 전송: 비동기 요청/응답의 현재 ID 순회', () => {
    const { wire, trace, effects } = scene();
    let requests = 0, replies = 0;
    wire.open(6801);
    wire.dispatch.observe(0x24, (sending) => trace.push(sending ? 'send' : 'socket'));
    registerMessage(wire, (sender, node, packet) => {
        assert.equal(node.depth, 1); assert.equal(packet[4], 77);
        if (sender === 0xffffffff) { requests += 1; trace.push('request'); assert.equal(wire.send(-1, MESSAGE), true); }
        else { assert.equal(sender, 9); replies += 1; trace.push('reply'); }
    });
    assert.equal(wire.send(-1, MESSAGE), false); assert.equal(wire.send(1, MESSAGE), false);
    assert.ok(wire.send(9, MESSAGE) && wire.send(9, MESSAGE));
    assert.deepEqual([wire.queuedFrames, requests, replies], [2, 0, 0]);
    assert.equal(wire.poll(), 2);
    assert.deepEqual([requests, replies, wire.queuedFrames], [1, 1, 1]);
    assert.deepEqual(trace, ['send', 'send', 'socket', 'record:4294967295', 'request', 'send', 'socket', 'record:9', 'reply']);
    assert.equal(wire.poll(), 2);
    assert.deepEqual([requests, replies, wire.queuedFrames, effects.records], [2, 2, 0, 4]);
    wire.closeOwnedConnections();
});

// 콜백 안의 닫힘은 외곽 depth 복귀까지 미뤄지고 재진입은 큐/대여를 손상시키지 않는다.
test('Editor 전송: 수신 중 종료·중첩 Poll·새 세대 토큰', () => {
    const { wire, effects, registry } = scene();
    wire.open(6799);
    const first = registry.cleanup().transceivers[9];
    registerMessage(wire, (sender, node) => {
        assert.equal(sender, 0xffffffff); assert.equal(node.depth, 1);
        assert.throws(() => wire.poll(), /중첩 폴링/);
        wire.disconnect(-1);
        assert.equal(wire.pendingAlive, true); assert.equal(effects.closes, 0); assert.ok(node.flags & 0x40);
    });
    wire.send(9, MESSAGE);
    assert.equal(wire.poll(), 1);
    assert.deepEqual([wire.pendingAlive, wire.clientAlive, effects.closes, effects.releases], [false, true, 1, 1]);
    wire.closeOwnedConnections(); wire.open(6799);
    assert.ok(registry.cleanup().transceivers[9] > first);
    wire.closeOwnedConnections();
});

// 실제 분배기의 버전 sentinel은 종료 표시만 남기고 다음 외곽 Poll에서 해당 끝을 반납한다.
test('Editor 전송: client 버전 종료와 다음 Poll 반납', () => {
    const { wire, effects } = scene();
    wire.open(6799); wire.poll();
    registerMessage(wire, () => assert.fail('버전 종료 뒤 수신기'));
    wire.dispatch.version(0x24, 2, 8);
    assert.equal(wire.send(-1, MESSAGE), true);
    assert.equal(wire.poll(), 1);
    assert.deepEqual([wire.clientAlive, effects.terminations, effects.closes], [true, 1, 0]);
    assert.ok(wire.client.flags & 0x40);
    assert.equal(wire.poll(), 0);
    assert.deepEqual([wire.clientAlive, effects.closes, effects.releases], [false, 1, 1]);
    wire.closeOwnedConnections();
});

// 실패 전에 이미 큐에 넣은 응답을 보존하고 guard를 반납한다. 실패한 수신 프레임을 다시 실행하지 않는다.
test('Editor 전송: 처리기 실패의 부분 응답과 폴링 대여 반납', () => {
    const { wire } = scene();
    wire.open(6799);
    let replies = 0;
    registerMessage(wire, (sender) => {
        if (sender === 0xffffffff) { wire.send(-1, MESSAGE); throw new Error('처리 실패'); }
        replies += 1;
    });
    wire.send(9, MESSAGE);
    assert.throws(() => wire.poll(), /처리 실패/);
    assert.equal(wire.queuedFrames, 1);
    assert.equal(wire.pending.depth, 0);
    assert.equal(wire.poll(), 1);
    assert.equal(replies, 1);
    wire.closeOwnedConnections();
});

// 고정 caller 바이트와 선언 길이를 구별하고 실제 mutable observer가 필요한 송신만 거부한다.
test('Editor 전송: 선언 길이 소유 복제와 선택 장치 관문', () => {
    const { wire } = scene();
    assert.throws(() => wire.open(0), /포트/);
    assert.throws(() => wire.acceptPending(), /대여/);
    assert.throws(() => wire.receiveOne(9), /대여/);
    wire.open(6799);
    assert.throws(() => wire.open(6800), /수명/);
    assert.throws(() => wire.send(22, MESSAGE), RangeError);
    assert.throws(() => wire.send(9, new Uint8Array(3)), /헤더/);
    const values = [];
    registerMessage(wire, (sender, node, bytes) => values.push(Array.from(bytes)));
    const source = Buffer.from([...MESSAGE, 99]);
    wire.send(9, source); source[4] = 88;
    wire.poll();
    assert.deepEqual(values, [[1, 36, 5, 0, 77]]);
    wire.dispatch.observePacket(0x24, (bytes, sending) => { if (sending) bytes[4] = 42; });
    assert.throws(() => wire.send(9, MESSAGE), /mutable observer/);
    assert.equal(wire.sendMutable(9, Uint8Array.from(MESSAGE)), true);
    wire.poll();
    assert.deepEqual(values[1], [1, 36, 5, 0, 42]);
    wire.closeOwnedConnections();
});

// peer socket 상실은 현재 끝을 자동 반납하지 않고 type2를 한 번만 알린다.
test('Editor 전송: 상대 종료의 type2 단발 통지', () => {
    const { wire } = scene();
    const ended = [];
    wire.dispatch.register(2, (sender) => ended.push(sender));
    wire.open(6799); wire.poll(); wire.disconnect(-1);
    assert.equal(wire.poll(), 0); assert.equal(wire.poll(), 0);
    assert.deepEqual(ended, [9]);
    assert.equal(wire.clientAlive, true);
    assert.equal(wire.send(9, MESSAGE), false);
    assert.deepEqual(ended, [9]);
    wire.closeOwnedConnections();
});

// 무효 client 프레임은 소비되지만 같은 끝의 다음 정상 프레임은 다음 Poll에 남는다.
test('Editor 전송: 무효 client 입력은 현재 끝 반복만 중단', () => {
    const { wire } = scene();
    const received = [];
    registerMessage(wire, (sender, node, bytes) => received.push(bytes[4]));
    wire.open(6799); wire.poll();
    wire.send(-1, Uint8Array.of(1, 0x24, 4, 0)); wire.send(-1, MESSAGE);
    assert.equal(wire.poll(), 1); assert.equal(wire.queuedFrames, 1); assert.deepEqual(received, []);
    assert.equal(wire.poll(), 1); assert.deepEqual(received, [77]);
    wire.closeOwnedConnections();
});

// 마지막 실제 수신 protocol BYTE가 합성 type2에도 보존된다. 두 방향을 독립 수명으로 검사한다.
test('Editor 전송: 양끝의 현재 수신 protocol 보존', () => {
    // 방향별로 새 실제 전송을 생성해 서로의 socket 종료 효과를 섞지 않는다.
    for (const closeClient of [false, true]) {
        const { wire } = scene(), ended = [];
        registerMessage(wire, () => {});
        wire.dispatch.register(2, (sender, node, bytes) => ended.push([sender, Array.from(bytes)]));
        wire.open(6799); wire.poll();
        wire.send(closeClient ? 9 : -1, MESSAGE); wire.poll();
        wire.disconnect(closeClient ? 9 : -1); wire.poll(); wire.poll();
        assert.deepEqual(ended, [[closeClient ? 0xffffffff : 9, [1, 2, 4, 0]]]);
        wire.closeOwnedConnections();
    }
});

// Native 개별 종료의 음수 범위 자연 반환이 실제 두 끝을 보존한다.
test('Editor 전송: 음수 종료 경계와 이미 선택한 depth0', () => {
    const { wire, hooks, effects } = scene();
    wire.open(6799); wire.poll();
    wire.disconnect(-32); wire.disconnect(-100);
    assert.equal(wire.clientAlive && wire.pendingAlive, true);
    const changed = { ...hooks, close: (node) => { effects.closes += 1; node.depth = 7; } };
    wire.rebindHooks(changed);
    wire.disconnect(-1);
    assert.deepEqual([wire.pendingAlive, effects.closes, effects.releases], [false, 1, 1]);
    wire.rebindHooks(hooks); wire.closeOwnedConnections();
});

// 재배치 뒤 같은 pending 끝은 owner Player gate를 읽고 buffered type4를 flush할 때만 보낸다.
test('Editor 전송: 같은 accepted의 owner 재배치·집합 flush', () => {
    const { wire, players, server, registry, hooks } = scene();
    const received = [], observations = [], sent = [];
    wire.rebindHooks({ ...hooks, sent: (node, bytes, length) => sent.push([node.sender, length]) });
    registerMessage(wire, (sender, node, bytes) => received.push([sender, bytes[4]]));
    wire.dispatch.observe(0x24, (sending) => observations.push(sending));
    wire.open(6799); wire.poll();
    server.value = false;
    assert.throws(() => wire.assignConnection(-1, 1), /재배치/);
    server.value = true; wire.assignConnection(-1, 1);
    assert.equal(wire.connection(-1), null); assert.equal(wire.connection(1), wire.pending);
    assert.ok(wire.pending.flags & 2);
    assert.equal(wire.send(1, MESSAGE), false);
    players[180 + 0x50] = 1;
    assert.equal(wire.send(1, MESSAGE), true); assert.equal(wire.queuedFrames, 0);
    registry.flushDirect(registry.tokenFor(wire.pending));
    assert.equal(wire.queuedFrames, 1); assert.deepEqual(received, []);
    assert.equal(wire.poll(), 1);
    assert.deepEqual(received, [[9, 77]]);
    assert.deepEqual(observations, [1, 0]); assert.deepEqual(sent, [[1, 5]]);
    assert.throws(() => wire.flushOne(-1), RangeError);
    wire.closeOwnedConnections();
});

// 같은 Registry의 외부 Source는 자기 종료/소멸자 대응에서 건드리지 않는다. accepted는 실제 첫 빈칸을 사용한다.
test('Editor 전송: 외부 Source 보존·현재 pending 슬롯·dispose', () => {
    const { wire, registry } = scene();
    const external = new PacketConnection(), trace = [];
    const token = registry.track(external, () => trace.push('close'), () => trace.push('release'));
    registry.accept(token);
    wire.open(6799); wire.poll();
    assert.equal(wire.pending.sender, 0xfffffffe); assert.equal(wire.connection(-2), wire.pending);
    assert.deepEqual(registry.receiveDirect(registry.tokenFor(wire.client)), { consumed: false, again: false });
    wire.closeOwnedConnections();
    assert.equal(registry.node(token), external); assert.deepEqual(trace, []);
    assert.throws(() => registry.socketReadiness(token), /준비 장치 미연결/);
});

// 콜백 안 새 open은 현재 등록 대여가 활동하는 동안 거부한다. 실제 close/free 뒤 새 수명을 만들 수 있다.
test('Editor 전송: Session 등록 활동 관문과 자기 별칭 반납', () => {
    const { wire, table, registry } = scene();
    wire.open(6799); wire.poll();
    const token = registry.tokenFor(wire.client);
    wire.dispose();
    assert.equal(registry.owns(token), false); assert.equal(registry.cleanup().transceivers[9], 0);
    assert.equal(wire.clientAlive, true);
    assert.throws(() => wire.open(6799), /수명/);
    const another = scene();
    const lease = another.table.bindSession({}), pin = lease.pin();
    lease.detach();
    assert.throws(() => another.wire.open(6799), /수명/);
    pin.release(); another.wire.open(6799); another.wire.closeOwnedConnections();
    assert.equal(table.connectionCallbackActive(), false);
});

// 기본004e2f00이 실제 공유 버퍼를 보내며 수락 끝을 이미 지난 현재 Poll에서 동기 우회하지 않는다.
test('Editor 전송: 기본 type1의 실제 초기 패킷 전송과 다음 pending 순회', () => {
    const { wire, registry } = scene(), received = [];
    registerMessage(wire, (sender, node, bytes) => received.push([sender, bytes[4]]));
    registry.storeConnectPacket(9, MESSAGE, wire.dispatch);
    const copy = registry.cleanup().buffers[9];
    wire.open(6799);
    assert.equal(wire.poll(), 0);
    assert.equal(registry.cleanup().buffers[9], 0);
    assert.throws(() => registry.release(copy), /free 장치 누락/);
    assert.deepEqual(received, []); assert.equal(wire.queuedFrames, 1);
    assert.equal(wire.poll(), 1); assert.deepEqual(received, [[0xffffffff, 77]]);
    wire.closeOwnedConnections();
});
