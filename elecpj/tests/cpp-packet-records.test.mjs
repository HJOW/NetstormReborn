// 실제 C++ FILE 관측으로 기록 파서를 검증하며 잘린 원문을 완성 패킷으로 오인하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { parseCppPacketRecords, nativeBeginPackets } from '../tools/cpp-packet-records.mjs';

// 독립 C++ 기록기가 출력한 원래 두 패킷과 부분 쓰기 자료다.
const rows = new Map(fs.readFileSync(new URL('./fixtures/client-packet-record-cpp-20261204.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => { const row = line.split('\t'); return [row[0], row]; }));

test('C++ 21바이트 기록 파서는 실제 FILE의 방향·프레임·주소·signed sender·본문을 보존한다', () => {
    const bytes = Buffer.from(rows.get('two')[1], 'hex'), before = Buffer.from(bytes), actual = parseCppPacketRecords(bytes);
    assert.equal(actual.length, 2);
    assert.deepEqual(actual.map(row => ({ ...row, packet: row.packet.toString('hex') })), [
        { offset: 0, outgoing: true, wallBits: '4608308318706860032', frame: 2, address: 0x0501a8c0, sender: -7, packet: '0127070080ff00' },
        { offset: 28, outgoing: false, wallBits: '13836183955189006336', frame: 0xffffffff, address: 0x0100007f, sender: 11, packet: '01270400' },
    ]);
    assert.deepEqual(nativeBeginPackets(actual), []); assert.deepEqual(bytes, before);
    actual[0].packet.fill(0); assert.deepEqual(bytes, before); // 반환 사본 변경은 원래 FILE 바이트를 바꾸지 않는다.
});

test('실제 C++ 부분 fwrite와 잘린 기록·잘못된 방향은 완성 원문으로 수용하지 않는다', () => {
    // CPP 자체가 부분 접두를 보존한 두 실패 관측이다.
    for (const name of ['partial', 'short']) assert.throws(() => parseCppPacketRecords(Buffer.from(rows.get(name)[2], 'hex')), /C\+\+ 패킷 기록/u);
    const bytes = Buffer.from(rows.get('two')[1], 'hex'), invalid = Buffer.from(bytes); invalid[0] = 2;
    assert.throws(() => parseCppPacketRecords(invalid), /방향/u);
    assert.throws(() => parseCppPacketRecords(bytes.subarray(0, bytes.length - 1)), /부족|범위/u);
    assert.throws(() => parseCppPacketRecords(null), TypeError);
    assert.deepEqual(parseCppPacketRecords(new Uint8Array()), []);
});

test('독립 x86 LoginBegin 관측은 비영 시작/전투 시드와 Zone 여섯 바이트를 구분한다', () => {
    // 원본 실행 관측의 첫 송신29h를 사용하며 후보 코드로 기대 패킷을 만들지 않는다.
    const source = fs.readFileSync(new URL('../../cpppj/tests/fixtures/mission-login-x86.tsv', import.meta.url), 'utf8');
    const match = /S,1,(01292200[0-9a-f]{60})(?:;|\r?\n)/u.exec(source);
    assert.ok(match);
    const [packet] = nativeBeginPackets([{ packet: Buffer.from(match[1], 'hex'), outgoing: true }]);
    assert.equal(packet.owner, 1); assert.equal(packet.zoneAddress, '818283848586');
    assert.equal(packet.beginSeed, 0x12345678); assert.equal(packet.battleSeed, 0x87654321);
});

test('실제 C++ 세 창의 시작 패킷은 호스트 송신과 자기/두 피어 수신에서 전체 바이트가 같다', () => {
    // 실제 기록 파일의 SHA와 호스트/피어의 독립 관측을 함께 확인한다.
    const folder = new URL('./fixtures/cpp-lan-packets-e2194/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8')), clients = {};
    // 파일을 원래 기록 순서대로 해석하며 어느 패킷도 삭제하거나 합치지 않는다.
    for (const role of ['host', 'peer', 'remote']) {
        const bytes = fs.readFileSync(new URL(role + '.dat', folder)), records = parseCppPacketRecords(bytes);
        assert.equal(createHash('sha256').update(bytes).digest('hex'), manifest.files[role + '.dat']);
        clients[role] = { records, begin: nativeBeginPackets(records) };
    }
    assert.deepEqual(Object.values(clients).map(client => client.records.length), [275, 116, 114]);
    const sent = clients.host.begin.filter(row => row.outgoing);
    assert.deepEqual(sent.map(row => row.owner), [1, 2, 3]);
    // 로컬 loopback까지 포함한 세 수신을 각각 대응 송신과 전체34바이트로 대조한다.
    for (const [index, role] of ['host', 'peer', 'remote'].entries()) {
        const received = clients[role].begin.filter(row => !row.outgoing);
        assert.equal(received.length, 1); assert.equal(received[0].owner, index + 1);
        assert.equal(received[0].packet, sent[index].packet);
        assert.equal(received[0].beginSeed, 0); assert.equal(received[0].battleSeed, 0);
    }
});
