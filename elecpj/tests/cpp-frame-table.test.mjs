// 실제 C++ 프레임의 세 관측 위치와 덤프 순간을 구별하고 같은 시각 기록과의 연결을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { parseCppFrameTable } from '../tools/cpp-frame-table.mjs';
import { CppTimeTapeSource } from '../tools/cpp-time-tape.mjs';

// 첫 두 경계 관측의 같은 실행 자료이며 중간 MCP 경계를 아직 기록하지 않은 전투다.
const folder = new URL('./fixtures/cpp-lan-frames-e2199/', import.meta.url), input = readCppLanReplayInput(fileURLToPath(folder));

test('실제 캡처 프레임은 바쁜 메시지 펌프와 구별되고 종료 도중 열린 마지막 프레임도 보존된다', () => {
    assert.equal(input.frameScheduleAvailable, true);
    // Python의 독립 행 집계와 시각 기록의 모든 경계를 대조한다.
    for (const [index, client] of input.clients.entries()) {
        const table = client.frameTable, expected = input.manifest.frameSummary[client.role];
        assert.equal(table.rows.length, expected.boundaries); assert.equal(table.completedFrames, [1892, 1100, 310][index]);
        assert.equal(table.incompleteLastFrame, true); assert.equal(table.rows[0].frame, 2); assert.equal(table.rows.at(-1).frame, expected.lastFrame);
        assert.equal(table.frameTimeChanges.length, [0, 1, 1][index]);
        if (table.frameTimeChanges.length) assert.equal(table.frameTimeChanges[0].frame, 2);
        const source = new CppTimeTapeSource(client.timeTape);
        // 첫 게임 프레임 앞의 실제 초기 호출만 소비하고 바쁜 메시지 펌프 수억 회를 실행하지 않는다.
        while (source.position().nextKind !== 4) {
            assert.ok(source.position().consumed < 1000);
            const kind = source.position().nextKind;
            if (kind === 1) source.milliseconds(); else if (kind === 2) source.unixSeconds(); else source.advanceFixed();
        }
        const position = source.position(); assert.throws(() => source.frameBoundary(1), /순서 불일치/u); assert.deepEqual(source.position(), position);
        source.frameBoundary(0); assert.equal(source.position().consumed, table.rows[0].offset);
    }
});

test('MCP 덤프 순간의 난수는 Capture 직후나 표시 뒤 관측으로 대체하지 않는다', () => {
    let changed = 0;
    // 초기/후속 여섯 덤프의 같은 프레임 번호와 원문 난수를 각각 비교한다.
    for (const client of input.clients) for (const label of ['begin', 'settled']) {
        const dump = client.snapshots[label].dump.rows, frame = Number(dump.get('frame')[1]), row = client.frameTable.rows.find(value => value.frame === frame && value.phase === 1);
        assert.equal(row.gameBits, dump.get('frame')[2]);
        if ([row.gameRandom, row.crtRandom].join(',') !== dump.get('random').slice(1).join(',')) changed++;
    }
    assert.equal(changed, 6);
});

test('프레임 표의 빠진 행·잘못된 호출 위치·누락 마감은 원시 자료로 거부한다', () => {
    const text = gunzipSync(fs.readFileSync(new URL('host.frames.tsv.gz', folder))).toString('utf8'), client = input.clients[0], lines = text.trimEnd().split('\n');
    const missing = lines.slice(); missing.splice(2, 1); assert.throws(() => parseCppFrameTable(missing.join('\n'), client.timeTape), /순서|경계/u);
    const cells = lines[1].split('\t'); cells[1] = String(Number(cells[1]) + 1); const moved = lines.slice(); moved[1] = cells.join('\t');
    assert.throws(() => parseCppFrameTable(moved.join('\n'), client.timeTape), /위치/u);
    assert.throws(() => parseCppFrameTable(lines.slice(0, -1).join('\n'), client.timeTape), /마감/u);
});

test('MCP 직전 관측은 여섯 실제 덤프의 시각·난수와 모든 패킷의 원래 프레임에 정확히 대응한다', () => {
    const captured = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));
    let dumps = 0, packets = 0;
    // 두 실행은 혼합하지 않으며 두 번째 실행 내부의 모든 경계/덤프/패킷만 결합한다.
    for (const client of captured.clients) {
        const expected = captured.manifest.frameSummary[client.role], rows = client.frameTable.rows, starts = new Map(rows.filter(row => row.phase === 0).map(row => [row.frame, row]));
        assert.equal(client.frameTable.completedFrames, expected.completedFrames); assert.equal(rows.filter(row => row.phase === 2).length, expected.inputBoundaries);
        // 원래 송수신 레코드의 프레임·벽시각 비트가 그 실행의 캡처 시각과 같아야 한다.
        for (const packet of client.packets) { assert.equal(starts.get(packet.frame)?.wallBits, packet.wallBits); packets++; }
        // 덤프 요청은 MCP BeforeInput에서 처리되므로 그 위치의 원래 난수 전체를 비교한다.
        for (const label of ['begin', 'settled']) {
            const dump = client.snapshots[label].dump.rows, frame = Number(dump.get('frame')[1]), row = rows.find(value => value.frame === frame && value.phase === 2);
            assert.equal(row.gameBits, dump.get('frame')[2]); assert.deepEqual([row.gameRandom, row.crtRandom].map(String), dump.get('random').slice(1)); dumps++;
        }
    }
    assert.equal(dumps, 6); assert.ok(packets > 400);
});
