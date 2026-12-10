// Client 장기5번의 실제 지연 FIFO·등록 세대 반납/교체와 현재70표본 수신을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { makeClientClockSynchronization } from '../../webpj/www/core/raw-clock-synchronization.js';
import { PacketConnection } from '../../webpj/www/core/raw-packet-dispatch.js';
import { SocketPacketDispatch } from '../src/network/socket-packet-dispatch.js';
import { PacketDelayGlobals, preparePacketDelay } from '../src/network/raw-packet-delay.js';
import { PacketExecutionLedger, PacketExecutionMark } from '../src/network/packet-execution-ledger.js';

test('고정 시간 FIFO는 이전 Session 반납/새 등록 뒤에도 같은 Client 현재 표본에 복사32BYTE를 배송한다', () => {
    const local = new ClientLocalStateGlobals(), data = local.clockSamples(), globals = new PacketDelayGlobals(), ledger = new PacketExecutionLedger(), unused = () => assert.fail('선택하지 않은 실제 장치');
    let wall = 0; globals.wall = () => wall; globals.random = () => 0; // 외부 기한만 검사 입력으로 고정하며 큐의 선택/배송은 실제 본문이 수행한다.
    const connection = new PacketConnection({ sender: 9, execution: new PacketExecutionMark(ledger, ledger.open(7, 'game', true, true)) }), dispatch = new SocketPacketDispatch({ now: () => 1, record: () => {}, terminate: unused, close: unused, release: unused, execution: ledger }), registry = { sendDirect: unused, tokenFor: unused }; // 측정 모드는 실제 수신 데이터만 갱신하므로 송신은 선택되지 않는다.
    preparePacketDelay(connection, globals); const firstLease = dispatch.registrations.bindSession({});
    makeClientClockSynchronization(local, registry, { wallSeconds: () => 40 }, true).attach(dispatch, 17); const first = dispatch.snapshotReceiver(5), packet = new Uint8Array(32), view = new DataView(packet.buffer);
    packet[1] = 5; packet[2] = 32; view.setFloat64(8, 7, true); dispatch.deliverReceiver(5, connection, packet, 0); view.setFloat64(8, 99, true); // 큐가 실제 바이트를 복사했는지 다른 입력으로 구별한다.
    firstLease.detach(); assert.equal(dispatch.snapshotReceiver(5), first); const secondLease = dispatch.registrations.bindSession({});
    makeClientClockSynchronization(local, registry, { wallSeconds: () => 40 }, true).attach(dispatch, 18); assert.notEqual(dispatch.snapshotReceiver(5), first); new DataView(data.samples[0].buffer).setFloat64(8, 7, true);
    wall = 1; assert.equal(connection.delayQueue.pump(connection), 1); assert.equal(data.received, 1); assert.equal(new DataView(data.samples[0].buffer).getFloat64(24, true), 40); assert.equal(new DataView(data.samples[0].buffer).getFloat64(8, true), 7); assert.equal(connection.depth, 0); assert.equal(connection.delayQueue.pending(), 0);
    secondLease.detach(); assert.equal(dispatch.snapshotReceiver(5).nativeEntry, 0x004c1f60);
});
