// 별도 실제 C++ 세 창의 첫 Ready 입력 후 호출자를 보존한다. 전체 재생 입력의 값으로 섞지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs';

// 같은 실행의 정상 결과/원시 스택과 실제 링크 기호만 담은 독립 자료다.
const folder = new URL('./fixtures/cpp-lan-ready-callers-e2235/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8'));
// 이미지 밖 Windows 스택이 마지막 게임 기호로 오인되지 않게 실제 코드 범위만 분류한다.
function contains(row, text) { return row.stack.some(frame => BigInt('0x' + frame.address) < 0x1000000n && frame.name.includes(text)); }
// 구체 하위 호출을 바깥 Client/타이머보다 먼저 선택하며 미분류는 거부한다.
function family(row) {
    const patterns = [['health', '?PollConnectionHealth@o@'], ['activity', '?Receive@RawConnectionActivity@'], ['progress', '?Show@HtmlWindowFactory@'], ['timer', '?Run@RawMissionLoginTimer@'], ['ambient', '?StepAmbientSound@'], ['html.destroy', '?Destruct@HtmlWindowGump@'], ['text.idle', '?Idle@TextEntryGump@'], ['save.poll', '?PollSavedStateWrite@'], ['completion', '?Frame@RawBattleCompletion@'], ['wait', '?WaitPresentation@'], ['draw', '?Frame@Client@']];
    for (const [name, marker] of patterns) if (contains(row, marker)) return name; // 실제 이 호출의 가장 구체적인 몸체를 고른다.
    throw new Error('미분류 C++ Ready 후반 호출자');
}

test('실제 세 첫 Ready 프레임은 저장 뒤 종료 판정의 독립 시각 한 번을 실행한다', () => {
    assert.equal(manifest.capture, 'E2235'); assert.deepEqual(manifest.selection, { state: 14, phase: 2, frame: 'first' });
    for (const [name, expected] of Object.entries(manifest.files)) { // 같은 정상 실행의 파일 해시/크기를 개별 검증한다.
        const bytes = fs.readFileSync(new URL(name, folder)); assert.equal(bytes.length, expected.bytes); assert.equal(createHash('sha256').update(bytes).digest('hex'), expected.sha256);
    }
    const symbols = fs.readFileSync(new URL('symbols.tsv', folder), 'utf8'), result = JSON.parse(fs.readFileSync(new URL('result.json', folder), 'utf8'));
    assert.equal(result.passed, true); assert.equal(result.exeSha256, manifest.exeSha256); assert.deepEqual(manifest.modes.map(mode => mode.calls), [10, 11, 10]);
    for (const mode of manifest.modes) { // 다른 실행/역할의 조회를 시간 재생에 추가하지 않고 원래 순서만 검사한다.
        assert.equal(mode.exitCode, 0); assert.equal(result.exitCodes[mode.role], 0);
        const rows = parseCppTitleCallers(fs.readFileSync(new URL(mode.file, folder), 'utf8'), symbols), [begin, end] = mode.frameBoundaries;
        assert.deepEqual([begin[0], end[0], begin[2], end[2], begin[10], end[10]], ['2', '1', String(mode.frame), String(mode.frame), '14', '14']);
        assert.equal(rows.length, mode.calls); assert.ok(rows.every(row => row.kind === 1)); assert.equal(rows[0].offset, Number(begin[1]) + 1); assert.equal(rows.at(-1).offset + 1, Number(end[1]));
        const expected = ['health', mode.role === 'host' ? 'timer' : 'activity', 'progress', 'ambient', 'html.destroy', 'text.idle'];
        if (mode.role === 'peer') expected.push('text.idle');
        expected.push('save.poll', 'completion', 'wait', 'draw'); assert.deepEqual(rows.map(family), expected);
    }
});
