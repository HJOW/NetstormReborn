// 변경하지 않은 원본166관측의 현재 자료·trace·부분 중단을 기대값 계산 없이 대조한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import test from 'node:test';
import { dispatchEditorSaveGoMain, snapshotCurrentMap, SAVE_GO_MAIN } from '../../webpj/www/editor/editor-save-go-main.js';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';

// 원본 fixture의 개행만 정규화하고 내용/해시는 바꾸지 않는다.
const fixture = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-save-go-main-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
// 명시 하위 중단만 구별하는 시험 표식이다. 제품 예외를 성공으로 바꾸지 않는다.
const STOP = Symbol('SaveGoMain 선택 중단');

test('SaveGoMain 원본166관측의 현재 owner/모드·Template180BYTE·next·trace·중단4건이 같다', () => {
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'), '6dce0bf479869104e0f85809b1c841655f79ea572e1a7486004f3a14b54e177e');
    let compared = 0, stops = 0;
    // 첫12열만 입력으로 설치하고 뒤9열은 실행 완료 후 대조할 때만 읽는다.
    for (const line of fixture.trimEnd().split('\n').slice(1)) {
        const row = line.split('\t'); assert.equal(row.length, 21);
        let owner = Number(row[5]), battle = Number(row[6]), fort = Number(row[7]), normal = true;
        const headers = Buffer.from(row[8], 'hex'), local = new ClientLocalStateGlobals(), next = local.state().next;
        next.fill(0x12345678); next[0] = Number(row[9]);
        const before = next[0], trace = [], calls = { battle: 0, fort: 0 };
        // 기대 trace를 읽지 않고 명시 입력 mutation과 중단만 해당 하위의 실제 호출 시점에 적용한다.
        const effect = (kind, slot) => {
            trace.push(`${kind}Save:${slot}`); const trigger = kind + (++calls[kind]);
            // 입력 주소 변경은 같은 실제 소유자/Template/next 저장소에만 쓴다.
            for (const mutation of row[10] === '-' ? [] : row[10].split(';')) {
                const [when, rawAddress, rawValue] = mutation.split('/'); if (when !== trigger) continue;
                const address = Number(rawAddress), value = Number(rawValue);
                if (address === 0x540cac) owner = value;
                else if (address === 0x594fbc) battle = value;
                else if (address === 0x594fb8) fort = value;
                else if (address === 0x5c8878) next[0] = value;
                else { assert.ok(address >= 0x5c89f0 && address + 4 <= 0x5c89f0 + headers.length); headers.writeUInt32LE(value >>> 0, address - 0x5c89f0); }
            }
            if (row[11].split(';').includes(trigger)) throw STOP;
        };
        const reads = {
            owner: () => { trace.push(`owner:${owner}`); return owner; },
            manager: (slot) => { const value = headers.readUInt32LE(slot * 20); trace.push(`manager:${slot}:${value}`); return value; },
            battle: () => { trace.push(`battle:${battle}`); return battle; },
            fort: () => { trace.push(`fort:${fort}`); return fort; },
        };
        try {
            assert.equal(dispatchEditorSaveGoMain({ code: Number(row[2]), x: Number(row[3]) | 0, y: Number(row[4]) | 0 }, next,
                () => snapshotCurrentMap(reads, { battle: (slot) => effect('battle', slot), fort: (slot) => effect('fort', slot) })), true);
        } catch (error) { assert.equal(error, STOP, row[0]); normal = false; stops += 1; }
        if (normal && next[0] !== before) trace.push(`next:${next[0]}`);
        assert.equal(normal, row[12] === '1', row[0]);
        assert.deepEqual([owner, battle, fort, headers.toString('hex'), next[0], trace.join(';') || '-'], [Number(row[13]), Number(row[14]), Number(row[15]), row[16], Number(row[17]), row[18]], row[0]);
        assert.ok(next.subarray(1).every((value) => value === 0x12345678));
        if (normal) assert.equal(Number(row[19]), 0); assert.ok(Number(row[20]) > 0);
        compared += 1;
    }
    assert.deepEqual([compared, stops], [166, 4]);
});

// 미선택 경계는 요구하지 않고 저장 실패나 잘못된 실제 next 물리는 앞선 효과를 보존한다.
test('SaveGoMain: No·뗌·다른 명령과 선택 경계 실패의 실제 State 블록', () => {
    const local = new ClientLocalStateGlobals(), state = local.state(), bytes = Uint32Array.from(state.next);
    assert.equal(dispatchEditorSaveGoMain({ code: 0x020000ca, y: 1 }, null, null), false);
    assert.equal(dispatchEditorSaveGoMain({ code: SAVE_GO_MAIN | InputCode.release, y: 1 }, null, null), true);
    assert.deepEqual(state.next, bytes);
    state.next[0] = 91;
    assert.throws(() => dispatchEditorSaveGoMain({ code: SAVE_GO_MAIN, y: 1 }, state.next, null), /미연결/);
    assert.equal(state.next[0], 91);
    assert.equal(dispatchEditorSaveGoMain({ code: SAVE_GO_MAIN, x: 1, y: 0 }, state.next, null), true);
    assert.equal(state.next[0], 3);
    assert.doesNotThrow(() => snapshotCurrentMap({ owner: () => 7, manager: (slot) => { assert.equal(slot, 7); return 0; } }, {}));
    let saved = 0;
    assert.throws(() => dispatchEditorSaveGoMain({ code: SAVE_GO_MAIN, y: -1 }, null, () => saved++), /next DWORD/);
    assert.equal(saved, 1);
});
