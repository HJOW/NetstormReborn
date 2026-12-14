// 실제 최초 SP 할당 원문과 초기화 직후 C++·JS 물리를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { parseCppSpAllocation } from '../tools/cpp-sp-allocation-table.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';

// 잘린 자료와 잘못된 할당·시각 위치를 검증할 독립 원문을 만든다.
function synthetic() {
    const tape = Buffer.alloc(36); tape.write('NSTIME02'); tape[8] = 2; tape.writeUInt32LE(1234, 9); tape[13] = 1; tape.writeUInt32LE(55, 14); tape.writeUInt32LE(1, 18); tape[22] = 127;
    const rows = Array.from({ length: 32 }, (_, index) => `allocation\t${index}\t2\t${'00'.repeat(36)}`);
    return { tape, text: ['netstorm_sp_allocation\t1', ...rows, 'initial\t2\t1\t7\t7\t1\t10\t11\t0', `permutation\t${Array.from({ length: 32 }, (_, index) => index).join('\t')}`, `pools\t${Array(288).fill(0).join('\t')}`, 'end\t32\t1', ''].join('\n') };
}

test('SP 최초 할당 파서는 실제 입력과 직후 배열이 같은지 검증한다', () => {
    const { text, tape } = synthetic(), actual = parseCppSpAllocation(text, tape);
    assert.equal(actual.allocations.length, 32); assert.equal(actual.words.length, 288); assert.equal(actual.unixSeconds, 1234); assert.equal(actual.offset, 7);
    assert.throws(() => parseCppSpAllocation(text.replace('end\t32\t1', 'end\t31\t1'), tape), /마감/u);
    assert.throws(() => parseCppSpAllocation(text.replace('allocation\t1\t2', 'allocation\t2\t2'), tape), /행 형식/u);
    assert.throws(() => parseCppSpAllocation(text.replace('allocation\t1\t2', 'allocation\t1\t3'), tape), /시각 위치/u);
    assert.throws(() => parseCppSpAllocation(text.replace(`allocation\t0\t2\t${'00'.repeat(36)}`, `allocation\t0\t2\t01${'00'.repeat(35)}`), tape), /불일치/u);
});

test('E2254 세 실제 할당 입력으로 JS 최초 SP 물리와 난수 상태를 복원한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2254/', import.meta.url)));
    for (const client of input.clients) { // 다른 역할의 시간이나 할당을 섞지 않는다.
        const actual = client.spAllocation, random = new ClientRandomGlobals(); let index = 0, clocks = 0;
        const sp = new ClientSpGlobals(random, () => { clocks++; return actual.unixSeconds; }, bytes => { assert.equal(bytes.length, 36); bytes.set(actual.allocations[index++]); });
        sp.store().initialize();
        assert.equal(index, 32); assert.equal(clocks, 1); assert.equal(sp.store().offset, actual.offset); assert.equal(sp.store().trackingOffset, actual.tracking);
        assert.equal(sp.store().initialized, true); assert.equal(sp.store().firstPoolReady, true); assert.deepEqual([...sp.store().permutation()], Array.from({ length: 32 }, (_, value) => value));
        assert.deepEqual([...sp.store().pools()], actual.words); assert.equal(random.game.state, actual.game); assert.equal(random.crt.state, actual.crt); assert.equal(random.gameMode, actual.mode);
    }
});
