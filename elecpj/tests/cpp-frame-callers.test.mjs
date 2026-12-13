// 별도 C++ 메뉴/Fort의 입력 후 시각 호출자를 검증한다. E2199 시각/패킷 재생 입력으로 섞지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs';

// 호환 호출자 형식과 같은 진단 실행본의 실제29기호다. 이미지 밖 스택은 호출자 분류에서 사용하지 않는다.
const folder = new URL('./fixtures/cpp-frame-callers-e2209/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8'));
const symbols = fs.readFileSync(new URL('symbols.tsv', folder), 'utf8');

// 실제 이미지 안의 함수 이름만 검사하며 Windows 외부 프레임을 마지막 기호로 오인하지 않는다.
function contains(row, pattern) { return row.stack.some(frame => BigInt('0x' + frame.address) < 0x1000000n && pattern.test(frame.name)); }

// 선택된 소수 실제 호출의 종류를 원문 스택으로 식별한다. 미분류 호출을 빈 성공으로 세지 않는다.
function family(row) {
    const names = [ [/\?Construct@TextEntryGump@/u, 'name.create'], [/\?PollConnectionHealth@o@/u, 'health'], [/\?StepAmbientSound@/u, 'ambient'],
        [/\?Idle@TextEntryGump@/u, 'text.idle'], [/\?RunBattleResourceFrame@/u, 'resources'], [/\?WaitPresentation@/u, 'display.wait'], [/\?Frame@Client@/u, 'display.lastDraw'] ];
    for (const [pattern, name] of names) if (contains(row, pattern)) return name; // 구체 원문 호출자를 바깥 Frame보다 먼저 고른다.
    throw new Error('미분류 C++ 입력 후 시각 호출자');
}

test('C++ 메뉴6/Fort9조회는 실제 경계·해시·연결 감시와 이름 입력/Idle 호출자를 보존한다', () => {
    assert.equal(manifest.capture, 'E2209');
    for (const [file, expected] of Object.entries(manifest.files)) { // 원시 호출자/기호가 같은 실행의 보관본인지 검사한다.
        const bytes = fs.readFileSync(new URL(file, folder)); assert.equal(bytes.length, expected.bytes); assert.equal(createHash('sha256').update(bytes).digest('hex'), expected.sha256);
    }
    for (const mode of manifest.modes) { // 각 첫 Native 상태의 입력2→종료1을 다른 실행/프레임과 합치지 않는다.
        assert.equal(mode.exitCode, 0); const rows = parseCppTitleCallers(fs.readFileSync(new URL(mode.file, folder), 'utf8'), symbols);
        assert.equal(rows.length, mode.calls); assert.ok(rows.every(row => row.kind === 1));
        const [begin, end] = mode.frameBoundaries; assert.deepEqual([begin[0], end[0], begin[9], end[9], begin[10], end[10]], ['2', '1', '0', '0', String(mode.state), String(mode.state)]);
        assert.equal(begin[2], end[2]); assert.equal(rows[0].offset, Number(begin[1]) + 1); assert.equal(rows.at(-1).offset + 1, Number(end[1]));
        assert.equal(rows.filter(row => contains(row, /\?Frame@SceneMusic@/u)).length, 0);
        const expected = mode.state === 3 ? ['health', 'ambient', 'text.idle', 'resources', 'display.wait', 'display.lastDraw']
            : ['name.create', 'health', 'ambient', 'text.idle', 'text.idle', 'text.idle', 'resources', 'display.wait', 'display.lastDraw'];
        assert.deepEqual(rows.map(family), expected);
        if (mode.state === 6) assert.ok(contains(rows[0], /\?ShowHtmlInputDialog@/u));
    }
});

test('C++ 입력 후 호출자의 잘린 구간과 순번 손상을 거부한다', () => {
    const text = fs.readFileSync(new URL('state6.tsv', folder), 'utf8');
    assert.throws(() => parseCppTitleCallers(text.replace(/end\t9\r?\n?$/u, ''), symbols), /마감/u);
    assert.throws(() => parseCppTitleCallers(text.replace(/^2\t/mu, '3\t'), symbols), /순번/u);
});
