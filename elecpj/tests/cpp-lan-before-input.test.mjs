// 별도 C++ 세 창의 LAN72 입력 직전 스택과 Canonical 기록의 조회 수/역할별 벽시계를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs';

// 새 실행의 원시 스택·원래 입력과 같은 링커 기호이며 Canonical 전체 재생 입력과 합치지 않는다.
const folder = new URL('./fixtures/cpp-lan-before-input-e2219/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8'));
const symbols = fs.readFileSync(new URL('symbols.tsv', folder), 'utf8');
// 실제 이미지 안의 호출자만 판정한다. Windows 프레임은 outside_image 경계로 구분한다.
function contains(row, pattern) { return row.stack.some(frame => BigInt('0x' + frame.address) < BigInt(manifest.imageSize) && pattern.test(frame.name)); }
// 저장한 IEEE754 비트에서 벽시계를 그대로 읽으며 소수점 문자열로 재반올림하지 않는다.
function doubleFromBits(bits) { const data = new DataView(new ArrayBuffer(8)); data.setBigUint64(0, BigInt(bits), true); return data.getFloat64(0, true); }

test('실제 LAN72의 연결 완료 알림 조회와 대기실 제한 시간 조회는 입력 직전 별도 호출이다', () => {
    assert.equal(manifest.capture, 'E2219'); assert.deepEqual(manifest.selection, { state: 6, frame: 72, phase: 0 });
    assert.deepEqual(manifest.exitCodes, { host: 0, peer: 0, remote: 0 });
    for (const [file, expected] of Object.entries(manifest.files)) { // 실제 관측 파일의 원시 바이트와 해시를 확인한다.
        const bytes = fs.readFileSync(new URL(file, folder)); assert.equal(bytes.length, expected.bytes); assert.equal(createHash('sha256').update(bytes).digest('hex'), expected.sha256);
    }
    for (const role of ['host', 'peer', 'remote']) { // 같은 실행/같은72프레임의 Capture0→입력 직전2를 대조한다.
        const rows = parseCppTitleCallers(fs.readFileSync(new URL(role + '72.tsv', folder), 'utf8'), symbols), { boundaries, queries } = manifest.clients[role], [begin, end] = boundaries;
        assert.deepEqual([begin[0], end[0], begin[2], end[2], begin[10], end[10]], ['0', '2', '72', '72', '6', '6']);
        assert.equal(rows.length, queries); assert.equal(rows[0].offset, Number(begin[1]) + 1); assert.equal(rows.at(-1).offset + 1, Number(end[1])); assert.ok(rows.every(row => row.kind === 1));
        const input = JSON.parse(fs.readFileSync(new URL(role + '-input.json', folder), 'utf8')), args = input.request.params.arguments, response = JSON.parse(input.result.content[0].text);
        assert.deepEqual(args.actions, [{ op: 'click', arg: role === 'host' ? 'Host Local Battle' : 'Join Local Battle' }]); assert.equal(input.result.isError, false); assert.equal(response.frame - args.wait_frames, 70); assert.ok(response.frame >= 72);
        assert.ok(contains(rows.at(-1), /\?Poll@LanBattleLobby@/u)); assert.ok(contains(rows.at(-1), /\?PollMissionPackets@UberGump@/u));
        if (role === 'remote') {
            assert.equal(queries, 2); assert.ok(contains(rows[0], /\?CompleteConnection@LocalTcpTransport@/u)); assert.ok(contains(rows[0], /\?Notify@LocalTcpTransport@/u)); assert.ok(contains(rows[0], /\?Dispatch@RawPacketDispatch@/u));
            assert.equal(contains(rows[1], /\?CompleteConnection@LocalTcpTransport@/u), false);
        } else assert.equal(queries, 1);
    }
});

test('Canonical LAN72의 조회 수는 별도 관측과 같지만 같은70프레임의 역할별 실제 벽시계는 다르다', () => {
    const canonical = new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url), source = JSON.parse(fs.readFileSync(new URL('manifest.json', canonical), 'utf8')), walls = [];
    for (const role of ['host', 'peer', 'remote']) { // 원래 전체 프레임 표의 해시를 확인하고 비교할 읽기 경계만 고른다.
        const bytes = gunzipSync(fs.readFileSync(new URL(role + '.frames.tsv.gz', canonical))), expected = source.frameSummary[role]; assert.equal(bytes.length, expected.frameBytes); assert.equal(createHash('sha256').update(bytes).digest('hex'), expected.frameSha256);
        const rows = bytes.toString('utf8').split(/\r?\n/u).map(line => line.split('\t')), begin = rows.find(row => row[0] === '0' && row[2] === '72'), end = rows.find(row => row[0] === '2' && row[2] === '72');
        assert.equal(Number(end[1]) - Number(begin[1]) - 1, manifest.clients[role].queries);
        walls.push(doubleFromBits(rows.find(row => row[0] === '0' && row[2] === '70')[4]));
    }
    assert.deepEqual(walls, [274662.064, 274673.033, 274684.041]); assert.ok(walls[1] - walls[0] > 10); assert.ok(walls[2] - walls[1] > 10);
});
