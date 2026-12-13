// 별도 실제 C++ Host70의 입력 접두 호출자만 검증한다. E2199 전체 시각 재생과 합치지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs';

// 같은 진단 실행본의 선택 프레임·접두 길이·원래 입력·실제 링커 기호다.
const folder = new URL('./fixtures/cpp-lan-host-callers-e2215/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8'));
const text = fs.readFileSync(new URL('host70.tsv', folder), 'utf8'), symbols = fs.readFileSync(new URL('symbols.tsv', folder), 'utf8');

// 이미지 밖 Windows 스택을 마지막 이미지 함수의 호출자로 오인하지 않는다.
function contains(row, pattern) { return row.stack.some(frame => BigInt('0x' + frame.address) < 0x1000000n && pattern.test(frame.name)); }

test('실제 Host70의 두 독립 버튼 기한 예약 뒤에만 LAN Unix 조회가 실행된다', () => {
    assert.equal(manifest.capture, 'E2215'); assert.equal(manifest.exitCode, 0);
    assert.deepEqual([manifest.selection.state, manifest.selection.frame, manifest.selection.prefixLimit], [6, 70, 3]);
    for (const [file, expected] of Object.entries(manifest.files)) { // 같은 실행의 원시 입력/기호/호출자를 바이트로 확인한다.
        const bytes = fs.readFileSync(new URL(file, folder)); assert.equal(bytes.length, expected.bytes); assert.equal(createHash('sha256').update(bytes).digest('hex'), expected.sha256);
    }
    const input = JSON.parse(fs.readFileSync(new URL('input.json', folder), 'utf8')), args = input.request.params.arguments, response = JSON.parse(input.result.content[0].text);
    assert.deepEqual(args.actions, [{ op: 'click', arg: 'Host Local Battle' }]); assert.equal(input.result.isError, false); assert.equal(response.frame - args.wait_frames, 70);
    const rows = parseCppTitleCallers(text, symbols), [begin, end] = manifest.frameBoundaries;
    assert.deepEqual([begin[0], end[0], begin[2], end[2], begin[10], end[10]], ['2', '1', '70', '70', '6', '6']);
    assert.deepEqual(rows.map(row => row.kind), [1, 1, 2]); assert.equal(rows[0].offset, Number(begin[1]) + 1); assert.ok(rows.at(-1).offset < Number(end[1])); // 명시3조회 접두이며 전체 프레임 종료로 바꾸지 않는다.
    for (const row of rows.slice(0, 2)) { // 같은 버튼의 실제 서로 다른 기한 조회가 Gump 입력에서 실행된다.
        assert.ok(contains(row, /\?ResetDeadlines@ButtonGump@/u)); assert.ok(contains(row, /\?Handle@ButtonGump@/u)); assert.ok(contains(row, /\?Route@GumpInput@/u));
    }
    const deadlines = rows.slice(0, 2).map(row => row.stack.find(frame => /\?ResetDeadlines@ButtonGump@/u.test(frame.name)).address);
    assert.notEqual(deadlines[0], deadlines[1]); assert.ok(contains(rows[2], /\?StartLanLobby@UberGump@/u)); assert.ok(contains(rows[2], /\?ClientUnixSeconds@/u));
});

test('Host70 접두의 누락 마감·조회 순번 손상은 보관된 정상3조회로 받아들이지 않는다', () => {
    assert.throws(() => parseCppTitleCallers(text.replace(/end\t3\r?\n?$/u, ''), symbols), /마감/u);
    assert.throws(() => parseCppTitleCallers(text.replace(/^2\t/mu, '4\t'), symbols), /순번/u);
});
