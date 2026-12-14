// 실제 장기 소유자의 관측이 초기화/난수/시각을 쓰지 않고 전체 물리를 보존하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { CPP_GAME_AUX_FIELDS, dumpCppComparableClientGlobals, parseCppClientGlobals } from '../tools/cpp-client-globals.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { fileURLToPath } from 'node:url';

test('미초기화 장기 지형/SP 조회는 초기화·시각·난수·할당을 실행하지 않는다', () => {
    const gameplay = new ClientGameplayGlobals(), random = new ClientRandomGlobals(); // 실제 Client 장기 소유자다.
    const sp = new ClientSpGlobals(random, () => assert.fail('관측 중 시각 조회'), () => assert.fail('관측 중 할당')).store(); // 관측이 초기화를 시도하면 실패한다.
    const before = random.game.state, text = dumpCppComparableClientGlobals(gameplay, sp), parsed = parseCppClientGlobals(text); // 원문과 별도 파싱 결과다.
    assert.equal(dumpCppComparableClientGlobals(gameplay, sp), text);
    assert.equal(random.game.state, before); assert.equal(sp.initialized, false); assert.equal(gameplay.terrainStamp().variants, null);
    assert.deepEqual(parsed.terrainVariants, [0]); assert.deepEqual(parsed.spPhysical, [0, 0, 0, 0]);
    assert.deepEqual(parsed.spPools, Array(288).fill(0)); assert.equal(parsed.terrainClassified.length, 255);
});

test('생성된99캐시·255분류·288물리DWORD와 순열은 독립 배열로 전부 보존한다', () => {
    const gameplay = new ClientGameplayGlobals(), random = new ClientRandomGlobals(); // 실제 owner와 난수다.
    const sp = new ClientSpGlobals(random, () => 1234567890, bytes => bytes.fill(0xa5)).store(); // 비영 실제 할당 입력을 명시한다.
    sp.initialize(); sp.set(1, 12345); sp.rotate();
    gameplay.terrainStamp().variants = Int32Array.from({ length: 99 }, (_, index) => index - 49);
    gameplay.terrainBitmaps().classified.set(Uint8Array.from({ length: 255 }, (_, index) => index));
    gameplay.terrainBitmaps().initialized = 1;
    const before = random.game.state, text = dumpCppComparableClientGlobals(gameplay, sp), parsed = parseCppClientGlobals(text); // 초기화 뒤 현재 물리를 관측한다.
    assert.deepEqual(parsed.terrainVariants.slice(1), Array.from(gameplay.terrainStamp().variants));
    assert.deepEqual(parsed.terrainClassified, Array.from(gameplay.terrainBitmaps().classified));
    assert.deepEqual(parsed.spPools, Array.from(sp.pools())); assert.deepEqual(parsed.spPermutation, Array.from(sp.permutation()));
    assert.deepEqual(parsed.spPhysical, [1, sp.offset, sp.trackingOffset, 1]);
    parsed.spPools[0] ^= 1; parsed.terrainVariants[1] = 999; parsed.terrainClassified[0] = 255;
    assert.equal(dumpCppComparableClientGlobals(gameplay, sp), text); assert.equal(random.game.state, before);
    assert.throws(() => parseCppClientGlobals(text.replace('terrainVariants\t1\t', 'terrainVariants\t0\t')), /캐시 길이/u);
    assert.throws(() => parseCppClientGlobals(text.replace('terrainClassified\t0\t', 'terrainClassified\t256\t')), /정수 범위/u);
    assert.throws(() => parseCppClientGlobals(text.replace('spPools\t', 'spPermutation\t')), /행\/폭/u);
    assert.throws(() => parseCppClientGlobals(text.replace('spPhysical\t1\t', 'spPhysical\t2\t')), /필드 범위/u);
    assert.throws(() => parseCppClientGlobals(text.trimEnd()), /줄 형식/u);
});

test('선택한 GameAux 103필드는 C++ 접근 순서와 현재 원문 비트를 보존한다', () => {
    const source = fs.readFileSync(new URL('../tools/lan-scene-oracle/observed-game-aux.cpp', import.meta.url), 'utf8');
    const names = [...source.matchAll(/\/\/ (\w+): 실제 (\w+) 비트다\./gu)].map(match => [match[1], match[2]]); // C++ 관측의 각 접근 순서를 실제 JS 필드 표와 대조한다.
    assert.equal(CPP_GAME_AUX_FIELDS.length, 103); assert.deepEqual(names, CPP_GAME_AUX_FIELDS.map(field => [field.name, field.kind]));
    const gameplay = new ClientGameplayGlobals(), aux = gameplay.gameAux(), random = new ClientRandomGlobals();
    const sp = new ClientSpGlobals(random, () => assert.fail('관측 시 시각 조회')).store();
    aux.resourcePool = -5; aux.writeWideBits('spellDeadline', 0x7ff8000000000001n);
    const positions = aux.lostPosition(); new DataView(positions.buffer, positions.byteOffset).setUint32(0, 0x80000000, true);
    const before = random.game.state, text = dumpCppComparableClientGlobals(gameplay, sp, { gameAux: true }), parsed = parseCppClientGlobals(text);
    const at = name => CPP_GAME_AUX_FIELDS.findIndex(field => field.name === name); // 선택한 원문 필드의 위치만 찾는다.
    assert.equal(parsed.gameAux[at('resourcePool')], '4294967291'); assert.equal(parsed.gameAux[at('spellDeadline')], '9221120237041090561'); assert.equal(parsed.gameAux[at('lostX')], '2147483648');
    assert.equal(random.game.state, before); assert.equal(sp.initialized, false); assert.equal(dumpCppComparableClientGlobals(gameplay, sp, { gameAux: true }), text);
    assert.throws(() => parseCppClientGlobals(text.replace(/gameAux\t/u, 'gameAux\t18446744073709551616\t')), /행\/폭/u);
    assert.throws(() => parseCppClientGlobals(text.replace('9221120237041090561', '18446744073709551616')), /비트 범위/u);
    assert.throws(() => parseCppClientGlobals(text.replace('netstorm_client_globals\t2', 'netstorm_client_globals\t1')), /판번호/u);
});

test('선택한 GameAux 배열은 순서와 중앙 좌표의 원래 비트를 전부 보존한다', () => {
    const gameplay = new ClientGameplayGlobals(), aux = gameplay.gameAux(), random = new ClientRandomGlobals();
    const sp = new ClientSpGlobals(random, () => assert.fail('관측 시 시각 조회')).store(), central = aux.centralPosition();
    aux.missionSettings()[6] = 0xffffffff; aux.worldDecorationTypes[3] = 1234; aux.manoSpellTypes[2] = 5678; aux.typeUse()[255] = 255;
    new DataView(central.buffer, central.byteOffset).setUint32(0, 0x80000000, true); // 음수 0의 비트를 숫자 문자열 변환으로 잃지 않는다.
    const options = { gameAux: true, gameAuxArrays: true }, text = dumpCppComparableClientGlobals(gameplay, sp, options), parsed = parseCppClientGlobals(text);
    assert.deepEqual([parsed.missionSettings.length, parsed.worldDecorationTypes.length, parsed.manoSpellTypes.length, parsed.centralPosition.length, parsed.typeUse.length], [7, 4, 3, 2, 256]);
    assert.deepEqual([parsed.missionSettings[6], parsed.worldDecorationTypes[3], parsed.manoSpellTypes[2], parsed.centralPosition[0], parsed.typeUse[255]], [0xffffffff, 1234, 5678, 0x80000000, 255]);
    assert.equal(dumpCppComparableClientGlobals(gameplay, sp, options), text); assert.equal(sp.initialized, false);
    assert.throws(() => dumpCppComparableClientGlobals(gameplay, sp, { gameAuxArrays: true }), /필드/u);
    assert.throws(() => parseCppClientGlobals(text.replace('typeUse\t', 'typeUse\t256\t')), /행\/폭/u);
    assert.throws(() => parseCppClientGlobals(text.replace('centralPosition\t2147483648', 'centralPosition\t4294967296')), /정수 범위/u);
    assert.throws(() => parseCppClientGlobals(text.replace('netstorm_client_globals\t3', 'netstorm_client_globals\t2')), /판번호/u);
});

test('선택한 송신 관측은 현재 헤더·signed 압축과 버퍼 잔여를 보존한다', () => {
    const gameplay = new ClientGameplayGlobals(), aux = gameplay.gameAux(), random = new ClientRandomGlobals(), tx = aux.squidTransmission;
    const sp = new ClientSpGlobals(random, () => assert.fail('관측 시 시각 조회')).store();
    aux.gunProcessHeader[0] = 254; aux.constructionRequestLength = 65535; aux.pathPacketHeader.packetLength = 0xffffffff;
    tx.compressed.length = 0xffffffff; tx.compress = -1; tx.deletion.sid = 0x87654321; tx.buffer[0] = 1; tx.buffer[2047] = 255;
    const options = { gameAux: true, gameAuxArrays: true, gameAuxWire: true }, text = dumpCppComparableClientGlobals(gameplay, sp, options), parsed = parseCppClientGlobals(text);
    assert.deepEqual([parsed.wireHeaderBytes.length, parsed.wireHeaderValues.length, parsed.transmissionHeaders.length, parsed.transmissionState.length, parsed.transmissionBuffer.length], [24, 9, 18, 9, 2048]);
    assert.deepEqual([parsed.wireHeaderBytes[0], parsed.wireHeaderValues[1], parsed.wireHeaderValues[5], parsed.transmissionHeaders[14], parsed.transmissionState[0], parsed.transmissionState[2], parsed.transmissionBuffer[0], parsed.transmissionBuffer[2047]], [254, 65535, 0xffffffff, 0xffffffff, 0x87654321, 0xffffffff, 1, 255]);
    assert.equal(dumpCppComparableClientGlobals(gameplay, sp, options), text); assert.equal(sp.initialized, false);
    assert.throws(() => dumpCppComparableClientGlobals(gameplay, sp, { gameAuxWire: true }), /배열/u);
    assert.throws(() => parseCppClientGlobals(text.replace('wireHeaderBytes\t254', 'wireHeaderBytes\t256')), /정수 범위/u);
    assert.throws(() => parseCppClientGlobals(text.replace('wireHeaderValues\t0\t65535', 'wireHeaderValues\t0\t65536')), /헤더 폭/u);
    tx.compress = NaN; assert.throws(() => dumpCppComparableClientGlobals(gameplay, sp, options), /압축/u);
});

test('별도 소유자 관측은 원래 폭과 각 독립 값을 검증한다', () => {
    const gameplay = new ClientGameplayGlobals(), random = new ClientRandomGlobals();
    const sp = new ClientSpGlobals(random, () => assert.fail('관측 시 시각 조회')).store();
    const base = dumpCppComparableClientGlobals(gameplay, sp, { gameAux: true, gameAuxArrays: true, gameAuxWire: true });
    const text = base.replace('netstorm_client_globals\t4', 'netstorm_client_globals\t5') + 'ownerValues\t3\t33554489\t6\t6\t4294967295\t49\t90\t1\t5\n';
    assert.deepEqual(parseCppClientGlobals(text).ownerValues, [3, 33554489, 6, 6, 4294967295, 49, 90, 1, 5]);
    assert.throws(() => parseCppClientGlobals(text.replace('\t90\t1\t5\n', '\t256\t1\t5\n')), /헤더 폭/u);
    assert.throws(() => parseCppClientGlobals(text.replace('\t90\t1\t5\n', '\t90\t1\t65536\n')), /헤더 폭/u);
    assert.throws(() => parseCppClientGlobals(text.replace('ownerValues\t3', 'ownerValues\t3\t0')), /행\/폭/u);
});

test('E2259의 세 역할과 두 관측은 같은 실제 요청의 GameAux 원문을 보존한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2259/', import.meta.url)));
    assert.equal(input.manifest.gameAux, true); assert.deepEqual(input.clients.map(client => client.role), ['host', 'peer', 'remote']);
    for (const client of input.clients) { // 서로 다른 역할·시점의 입력을 합치지 않는다.
        assert.ok(client.spAllocation); // 최초 SP 할당도 이 실행의 실제 원문이다.
        for (const label of ['begin', 'settled']) { // 같은 MCP 응답의 추가 전역은 정확히 103개다.
            const globals = client.clientGlobals[label];
            assert.ok(globals.text.startsWith('netstorm_client_globals\t2\n')); assert.equal(globals.data.gameAux.length, 103);
            assert.equal(globals.data.gameAux[CPP_GAME_AUX_FIELDS.findIndex(field => field.name === 'totalCost')], String(client.snapshots[label].dump.rows.get('totals')[1] >>> 0));
        }
    }
});

test('E2261의 여섯 실제 요청은 배열 전체와 같은 요청의 GameAux를 보존한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2261/', import.meta.url)));
    assert.equal(input.manifest.gameAuxArrays, true); assert.deepEqual(input.clients.map(client => client.role), ['host', 'peer', 'remote']);
    for (const client of input.clients) { // 다른 실행이나 역할의 배열을 합성하지 않는다.
        assert.ok(client.spAllocation);
        for (const label of ['begin', 'settled']) { // 같은 요청에 Session과 다섯 배열이 모두 있다.
            const globals = client.clientGlobals[label];
            assert.ok(globals.text.startsWith('netstorm_client_globals\t3\n')); assert.equal(globals.data.gameAux.length, 103);
            assert.deepEqual(['missionSettings', 'worldDecorationTypes', 'manoSpellTypes', 'centralPosition', 'typeUse'].map(name => globals.data[name].length), [7, 4, 3, 2, 256]);
            assert.equal(globals.data.gameAux[CPP_GAME_AUX_FIELDS.findIndex(field => field.name === 'totalCost')], String(client.snapshots[label].dump.rows.get('totals')[1] >>> 0));
        }
    }
});

test('E2264의 여섯 실제 요청은 헤더와 송신 버퍼 전체를 보존한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2264/', import.meta.url)));
    assert.equal(input.manifest.gameAuxWire, true); assert.deepEqual(input.clients.map(client => client.role), ['host', 'peer', 'remote']);
    for (const client of input.clients) { // 각 역할의 자체 SP 최초 입력과 같은 요청만 검사한다.
        assert.ok(client.spAllocation);
        for (const label of ['begin', 'settled']) { // 송신 길이 뒤 버퍼도 누락하지 않는다.
            const globals = client.clientGlobals[label];
            assert.ok(globals.text.startsWith('netstorm_client_globals\t4\n')); assert.equal(globals.data.gameAux.length, 103);
            assert.deepEqual(['wireHeaderBytes','wireHeaderValues','transmissionHeaders','transmissionState','transmissionBuffer'].map(name=>globals.data[name].length), [24, 9, 18, 9, 2048]);
            assert.equal(globals.data.gameAux[CPP_GAME_AUX_FIELDS.findIndex(field => field.name === 'totalCost')], String(client.snapshots[label].dump.rows.get('totals')[1] >>> 0));
        }
    }
});

test('E2267의 여섯 실제 요청은 별도 소유자의 원래 값을 보존한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2267/', import.meta.url)));
    assert.equal(input.manifest.gameAuxOwners, true); assert.deepEqual(input.clients.map(client => client.role), ['host', 'peer', 'remote']);
    for (const client of input.clients) { // 역할별 실제 요청과 SP 최초 할당을 합치지 않는다.
        assert.ok(client.spAllocation);
        for (const label of ['begin', 'settled']) { // 표면과 finder를 서로 덮어쓰지 않고 둘 다 검사한다.
            const globals = client.clientGlobals[label];
            assert.ok(globals.text.startsWith('netstorm_client_globals\t5\n')); assert.equal(globals.data.ownerValues.length, 9);
            assert.equal(globals.data.ownerValues[2], globals.data.ownerValues[3]); // 해당 실제 Native 장면에서 표면은 같은 finder를 빌린다.
            assert.equal(globals.data.gameAux[CPP_GAME_AUX_FIELDS.findIndex(field => field.name === 'totalCost')], String(client.snapshots[label].dump.rows.get('totals')[1] >>> 0));
        }
    }
});
