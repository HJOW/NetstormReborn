// 별도 C++ LAN 실행의 전투 1380프레임 호출자 접두를 기록 그대로 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs';

// 원시 호출자와 같은 실행의 프레임 경계·실제 링커 기호를 함께 읽는다.
const folder = new URL('./fixtures/cpp-lan-late-callers-e2249/', import.meta.url);
const manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8'));

// 게임 이미지 내부에서 관측된 가장 구체적인 호출자의 몸체를 구별한다.
function family(row) {
    const patterns = [
        ['health', '?PollConnectionHealth@o@'], ['ambient', '?StepAmbientSound@'],
        ['text', '?Idle@TextEntryGump@'], ['warning', '?Idle@WarningMessages@'],
        ['save', '?PollSavedStateWrite@'], ['completion', '?Frame@RawBattleCompletion@'],
        ['wait', '?WaitPresentation@'], ['frame', '?Frame@Client@'],
    ];
    for (const [label, marker] of patterns) { // 현재 스택에 실제 포함된 함수만 분류한다.
        if (row.stack.some(item => BigInt('0x' + item.address) < 0x1000000n && item.name.includes(marker))) return label;
    }
    throw new Error('분류하지 않은 실제 C++ 시각 호출자');
}

test('별도 실제 전투 프레임의 호출자 접두는 보존된 프레임 경계와 링커에 일치한다', () => {
    assert.equal(manifest.capture, 'E2249');
    assert.equal(manifest.passed, true);
    assert.deepEqual(manifest.selection, { state: 14, frame: 1380, phase: 2, limit: 11 });
    assert.deepEqual(manifest.exitCodes, { host: 0, peer: 0, remote: 0 });
    for (const [name, expected] of Object.entries(manifest.files)) { // 원래 자료의 바이트를 별도로 확인한다.
        const data = fs.readFileSync(new URL(name, folder));
        assert.equal(data.length, expected.bytes);
        assert.equal(createHash('sha256').update(data).digest('hex'), expected.sha256);
    }
    const symbols = fs.readFileSync(new URL('symbols.tsv', folder), 'utf8');
    const expectations = {
        peer: ['health', 'ambient', 'text', 'warning', 'save', 'completion', 'wait', 'wait', 'wait', 'wait', 'wait'],
        remote: ['health', 'ambient', 'text', 'save', 'completion', 'wait', 'wait', 'wait', 'wait', 'wait', 'wait'],
    };
    for (const [role, expected] of Object.entries(expectations)) { // 역할별 원래 프레임과 접두를 혼합하지 않는다.
        const rows = parseCppTitleCallers(fs.readFileSync(new URL(role + '.callers.tsv', folder), 'utf8'), symbols);
        const [capture, before, after] = manifest.roles[role];
        assert.deepEqual([capture[0], before[0], after[0]], ['0', '2', '1']);
        assert.ok([capture, before, after].every(row => row[2] === '1380' && row[10] === '14'));
        assert.equal(rows.length, 11);
        assert.equal(rows[0].offset, Number(before[1]) + 1);
        assert.ok(rows.at(-1).offset < Number(after[1]));
        assert.ok(rows.every(row => row.kind === 1));
        assert.deepEqual(rows.map(family), expected);
    }
});
