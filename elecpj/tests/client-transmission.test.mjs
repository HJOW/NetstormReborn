// Native Client 장기 3장치(방송·대상 판정·대상 mutable 송신)를 CPP 공개 관측과 대조한다. (2026-12-09 WB04-E1836)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { makeClientTransmissionDevices } from '../../webpj/www/core/raw-client-transmission.js';

// 지정 소유자를 활성 플레이어로 표시하는 함수이다.
const ACTIVE = (records, owner) => { records[owner * 180 + 0x50] = 1; };

// 전송 시험용 기록·연결표·관측 장치를 갖춘 장면을 만드는 함수이다.
function scene() {
    const s = { trace: '', records: new Uint8Array(9 * 180), battleOwner: 1, transceivers: [], nodes: {}, sources: {}, sent: [] };
    s.registry = {
        cleanup: () => ({ transceivers: s.transceivers }),
        node: token => s.nodes[token],
        sendDirect: (token, packet) => { s.sent.push(['direct', token, packet]); },
        sendMutableNative: (target, packet, players, assertion) => { s.sent.push(['mutable', target, packet, players === s.records, typeof assertion]); },
    };
    s.packetSources = { resolve: node => s.sources[node] ?? null };
    s.devices = makeClientTransmissionDevices({
        records: s.records,
        battleOwner: () => s.battleOwner,
        registry: s.registry,
        packetSources: s.packetSources,
        assertDisplay: (expression, file, line) => { s.trace += `assert:${expression}:${file}:${line};`; },
    });
    return s;
}

test('Client 방송은 활성·연결·비로컬 대상에게 같은 버퍼로 순서대로 보낸다', () => {
    const s = scene();
    ACTIVE(s.records, 1); ACTIVE(s.records, 2); ACTIVE(s.records, 3); ACTIVE(s.records, 5);
    s.transceivers[2] = 101; s.transceivers[3] = 102; s.transceivers[5] = 103;
    s.nodes[101] = 'n2'; s.nodes[102] = 'n3'; s.nodes[103] = 'n5';
    s.sources.n2 = { id: 2 }; s.sources.n3 = { id: 3 }; s.sources.n5 = { id: 5 };
    const packet = new Uint8Array([7, 7, 7]);
    s.devices.broadcast(packet);
    // 1은 로컬 제외, 4·6·7·8은 비활성이라 건너뛴다.
    assert.deepEqual(s.sent, [['direct', 101, packet], ['direct', 102, packet], ['direct', 103, packet]]);
});

test('Client 방송은 비활성·무연결·로컬을 건너뛰고 Source 미공개를 거부한다', () => {
    const s = scene();
    ACTIVE(s.records, 4);
    s.transceivers[4] = 104; s.nodes[104] = 'n4';
    assert.throws(() => s.devices.broadcast(new Uint8Array([1])), /Squid방송의선택된실제Source수명미공개/);
    assert.deepEqual(s.sent, []);
});

test('Client 방송은 Player 물리 범위를 벗어나면 거부한다', () => {
    const s = scene();
    s.records = new Uint8Array(100);
    s.devices = makeClientTransmissionDevices({
        records: s.records, battleOwner: () => 1, registry: s.registry, packetSources: s.packetSources,
        assertDisplay: () => {},
    });
    assert.throws(() => s.devices.broadcast(new Uint8Array([1])), /Squid방송의현재Player물리범위/);
});

test('Client 대상 판정은 범위 밖 거짓·활성 비트·물리 범위를 그대로 본다', () => {
    const s = scene();
    ACTIVE(s.records, 2);
    assert.equal(s.devices.connected(0), false);
    assert.equal(s.devices.connected(9), false);
    assert.equal(s.devices.connected(2), true);
    assert.equal(s.devices.connected(3), false);
    const short = scene();
    short.records = new Uint8Array(100);
    short.devices = makeClientTransmissionDevices({
        records: short.records, battleOwner: () => 1, registry: short.registry, packetSources: short.packetSources,
        assertDisplay: () => {},
    });
    assert.throws(() => short.devices.connected(1), /Squid대상의현재Player물리범위/);
});

test('Client 대상 송신은 token이 있으면 Source 수명을 확인하고 backend를 한 번 실행한다', () => {
    const s = scene();
    s.transceivers[3] = 103; s.nodes[103] = 'n3'; s.sources.n3 = { id: 3 };
    const packet = new Uint8Array([9]);
    s.devices.send(3, packet);
    assert.equal(s.sent.length, 1);
    assert.equal(s.sent[0][0], 'mutable');
    assert.equal(s.sent[0][1], 3);
    assert.equal(s.sent[0][2], packet);
    assert.equal(s.sent[0][3], true);
    assert.equal(s.sent[0][4], 'function');
});

test('Client 대상 송신은 Source 미공개와 빈 연결을 구분한다', () => {
    const s = scene();
    s.transceivers[3] = 103; s.nodes[103] = 'n3';
    assert.throws(() => s.devices.send(3, new Uint8Array([1])), /Squid대상송신의실제Source수명미공개/);
    assert.deepEqual(s.sent, []);
    s.devices.send(4, new Uint8Array([2]));
    assert.equal(s.sent.length, 1);
    assert.equal(s.sent[0][0], 'mutable');
});

test('Client 전송 장치 계약이 빠지면 만들 때 거부한다', () => {
    const s = scene();
    assert.throws(() => makeClientTransmissionDevices({}), /Client 장기 전송 장치/);
    assert.throws(() => makeClientTransmissionDevices({
        records: s.records, battleOwner: () => 1, registry: s.registry, packetSources: {}, assertDisplay: () => {},
    }), /Client 장기 전송 장치/);
});
