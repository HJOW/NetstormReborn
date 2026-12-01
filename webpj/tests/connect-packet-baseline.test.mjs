// cpppj RawConnectionRegistry/RawPacketDispatch/PacketRegistrationTable의 공용 접속 통지와 장기 F 수명을 검사한다. 게임 창은 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { PacketRegistrationTable } from '../www/core/packet-registration-table.js';
import { CanonicalPacketReceiver, PacketConnection, RawPacketDispatch } from '../www/core/raw-packet-dispatch.js';
import { RawConnectionRegistry, registerConnectPacketReceiver } from '../www/core/raw-connection-registry.js';

// 필수 Native 장치는 실제 분배/정리 지점에서만 호출된다. 시간은 같은 시험 단위에서 증가한다.
function scene() {
    let time = 0;
    const trace = [];
    const table = new PacketRegistrationTable();
    const dispatch = new RawPacketDispatch({ now: () => ++time, record: () => trace.push('record'), terminate: () => trace.push('terminate'), close: () => trace.push('close'), release: () => trace.push('release') }, table);
    const registry = new RawConnectionRegistry();
    return { trace, table, dispatch, registry };
}

// type10은 가변 길이로 두고 선언 5BYTE와 뒤의 물리를 구별한다.
function packet(value = 7) { return Uint8Array.of(0xff, 10, 5, 0, value, 99); }

// 같은 Registry의 실제 송신 장치를 등록한다. Player active 관문을 우회하는 직접 통지 경로를 사용한다.
function endpoint(registry, send, id = 1) {
    const node = new PacketConnection();
    const token = registry.track(node, () => {}, () => {}, send);
    registry.register(id, token);
    return token;
}

// 관찰기가 바꾼 현재 길이만 복제하고 caller 변경과 분리한다. 노드/버퍼가 같은 토큰 발급기를 쓴다.
test('접속 복제: observer 뒤 실제 길이와 공용 토큰·직접 통지', () => {
    const { registry, dispatch } = scene();
    const sent = [];
    const node = endpoint(registry, (bytes) => sent.push(Array.from(bytes)));
    dispatch.observePacket(10, (bytes, sending) => { assert.equal(sending, 1); bytes[4] = 42; });
    const source = Buffer.from(packet());
    registry.storeConnectPacket(1, source, dispatch);
    const copy = registry.cleanup().buffers[1];
    assert.equal(copy, node + 1);
    assert.equal(registry.owns(copy), false);
    source[4] = 88;
    registerConnectPacketReceiver(dispatch, registry);
    assert.equal(dispatch.snapshotReceiver(1).nativeEntry, 0x004e2f00);
    dispatch.invokeDirect(1, 0xffffffff, null, new Uint8Array(4));
    assert.equal(registry.cleanup().buffers[1], copy);
    dispatch.invokeDirect(1, 1, null, new Uint8Array(4));
    assert.deepEqual(sent, [[255, 10, 5, 0, 42]]);
    assert.equal(registry.cleanup().buffers[1], 0);
    assert.throws(() => registry.release(copy), /free 장치 누락/);
});

// 이전 복제 반납은 새 observer보다 앞서며 실패 뒤 빈 칸과 이미 끝난 앞 효과를 유지한다.
test('접속 복제: 교체 실패·NULL·토큰 소진의 부분 효과', () => {
    const { registry, dispatch } = scene();
    registry.storeConnectPacket(9, packet(), dispatch);
    const old = registry.cleanup().buffers[9];
    dispatch.observePacket(10, () => { assert.equal(registry.cleanup().buffers[9], 0); throw new Error('observer 실패'); });
    assert.throws(() => registry.storeConnectPacket(9, packet(), dispatch), /observer 실패/);
    assert.throws(() => registry.release(old), /free 장치 누락/);
    dispatch.observePacket(10, null);
    registry.storeConnectPacket(9, null, dispatch);
    assert.equal(registry.cleanup().buffers[9], 0);
    registry.nextToken = 0xffffffff;
    registry.storeConnectPacket(9, packet(), dispatch);
    assert.equal(registry.cleanup().buffers[9], 0xffffffff);
    assert.throws(() => registry.storeConnectPacket(9, packet(), dispatch), /토큰 소진/);
    assert.equal(registry.cleanup().buffers[9], 0);
    assert.throws(() => registry.storeConnectPacket(22, packet(), dispatch), RangeError);
});

// 송신 callback이 원래 복제를 반납/교체해도 선택된 바이트는 살아 있고 해제는 현재 칸에 적용된다.
test('접속 통지: callback이 교체한 현재 복제 재조회', () => {
    const { registry, dispatch } = scene();
    let replacement;
    endpoint(registry, (bytes) => {
        registry.storeConnectPacket(1, packet(33), dispatch);
        replacement = registry.cleanup().buffers[1];
        assert.equal(bytes[4], 7);
    });
    registry.storeConnectPacket(1, packet(), dispatch);
    registry.sendConnectPacket(1);
    assert.equal(registry.cleanup().buffers[1], 0);
    assert.throws(() => registry.release(replacement), /free 장치 누락/);
});

// 송신 자체의 예외에는 후속 free/store를 실행하지 않으며 discard는 다른 세대의 칸을 보존한다.
test('접속 통지: 송신 실패·세대별 discard·고아 물리 진단', () => {
    const { registry, dispatch } = scene();
    endpoint(registry, () => { throw new Error('송신 실패'); });
    registry.storeConnectPacket(1, packet(), dispatch);
    const old = registry.cleanup().buffers[1];
    assert.throws(() => registry.sendConnectPacket(1), /송신 실패/);
    assert.equal(registry.cleanup().buffers[1], old);
    registry.storeConnectPacket(1, packet(8), dispatch);
    const current = registry.cleanup().buffers[1];
    registry.discardConnectPacket(1, old);
    registry.discardConnectPacket(-1, current);
    assert.equal(registry.cleanup().buffers[1], current);
    registry.discardConnectPacket(1, current);
    assert.equal(registry.cleanup().buffers[1], 0);
    registry.cleanup().buffers[1] = 123;
    assert.throws(() => registry.sendConnectPacket(1), /복제 버퍼 물리/);
    registry.cleanup().buffers[1] = 0;
});

// 개별 Native 종료와 최종 shutdown이 실제 복제 해제를 공유한다. 기존 사용자 receiver는 그대로 둔다.
test('접속 복제: 종료 부모와 기존 수신기 보존', () => {
    const { registry, dispatch } = scene();
    endpoint(registry, () => {});
    registry.storeConnectPacket(1, packet(), dispatch);
    const first = registry.cleanup().buffers[1];
    registry.disconnect(1);
    assert.equal(registry.cleanup().buffers[1], 0);
    assert.throws(() => registry.release(first), /free 장치 누락/);
    registry.storeConnectPacket(9, packet(), dispatch);
    const second = registry.cleanup().buffers[9];
    registry.shutdownTrackedDevices();
    assert.equal(registry.cleanup().buffers[9], 0);
    assert.throws(() => registry.release(second), /free 장치 누락/);
    dispatch.register(1, () => {});
    const previous = dispatch.registration(1).receive;
    registerConnectPacketReceiver(dispatch, registry);
    assert.equal(dispatch.registration(1).receive, previous);
    assert.throws(() => registerConnectPacketReceiver(dispatch, null), /Registry/);
});

// 저장된 F는 현재 G 및 이미 반납된 Session과 독립이다. baseline은 관찰기/정책도 함께 보존한다.
test('고정 수신기: F 보존과 Session 반환 baseline', () => {
    const { table, dispatch, trace } = scene();
    const lease = table.bindSession({ world: '실제 owner' });
    dispatch.registerCanonicalDirect(10, 0x004e2f00, () => trace.push('F'));
    dispatch.observe(10, (sending) => trace.push(sending));
    dispatch.version(10, 3, 8);
    dispatch.requireLength(10, 17);
    const fixed = dispatch.snapshotReceiver(10);
    const entry = dispatch.registration(10);
    dispatch.persistCanonicalBaseline(10);
    assert.deepEqual([entry.leased, entry.registrationLease], [false, null]);
    dispatch.registerCanonicalDirect(10, 0x00400000, () => trace.push('G'));
    fixed.invoke(1, null, new Uint8Array(4));
    dispatch.invokeDirect(10, 1, null, new Uint8Array(4));
    lease.detach();
    assert.equal(dispatch.registration(10), entry);
    assert.equal(dispatch.snapshotReceiver(10), fixed);
    entry.notifyObserver(new Uint8Array(4), 1);
    dispatch.invokeDirect(10, 1, null, new Uint8Array(4));
    assert.deepEqual(trace, ['F', 'G', 1, 'F']);
    assert.deepEqual([entry.version, entry.mismatch, entry.length, table.connectionCallbackActive()], [3, 8, 17, false]);
    table.bindSession({}).detach();
});

// 일반 closure는 고정 F로 오인하지 않고 nullable/초기화와 반납 중 승격 관문을 유지한다.
test('고정 수신기: 일반 등록·NULL·반납 중 승격 거부', () => {
    const { table, dispatch } = scene();
    assert.equal(dispatch.snapshotReceiver(10), null);
    assert.throws(() => new CanonicalPacketReceiver(0, () => {}), /정체성/);
    dispatch.register(10, () => {});
    assert.throws(() => dispatch.snapshotReceiver(10), /장기 고정본문/);
    assert.throws(() => dispatch.persistCanonicalBaseline(10), /장기 고정 F/);
    dispatch.registerCanonicalDirect(10, 0x004e2f00, () => {});
    const fixed = dispatch.snapshotReceiver(10);
    assert.equal(Object.isFrozen(fixed), true);
    const lease = table.bindSession({});
    const pin = lease.pin();
    lease.detach();
    assert.throws(() => dispatch.persistCanonicalBaseline(10), /반납된 callback/);
    pin.release();
    dispatch.persistCanonicalBaseline(10);
    dispatch.registerDirect(10, () => {});
    assert.equal(dispatch.registration(10).canonicalReceive, null);
    dispatch.registerCanonical(10, fixed);
    dispatch.register(10, null);
    assert.equal(dispatch.registration(10).canonicalReceive, null);
    dispatch.registerCanonical(10, fixed);
    dispatch.registerCanonical(10, null);
    assert.equal(dispatch.snapshotReceiver(10), null);
    dispatch.registerCanonical(10, fixed);
    table.resetCallbacks();
    assert.equal(dispatch.registration(10).canonicalReceive, null);
});
