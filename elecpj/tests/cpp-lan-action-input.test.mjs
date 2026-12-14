// 같은 E2199 실행의 동작 원문·응답 프레임을 후속 재생과 연결한다. 게임/창을 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { fileURLToPath } from 'node:url';
import { readCppLanReplayInput } from '../tools/cpp-lan-replay-input.mjs';
import { parseCppLanActions, readCppLanActionInput } from '../tools/cpp-lan-action-input.mjs';

// 이전 전체 시각/패킷과 같은 실행본 해시를 확인한 뒤 별도 선택 기록을 읽는다.
const replay = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-frame-input-e2199/', import.meta.url)));
const folder = fileURLToPath(new URL('./fixtures/cpp-lan-actions-e2211/', import.meta.url));

test('세 원래 MCP 입력은 문자35·확인42·Connect63·Host/Join70과 호스트 Start1669를 보존한다', () => {
    const result = readCppLanActionInput(folder, replay); assert.equal(result.manifest.sourceCapture, 'E2199');
    for (const [index, client] of result.clients.entries()) { // 세 고유 이름과 호스트/참가자 선택을 혼합하지 않는다.
        const expected = index === 0 ? [3, 35, 42, 63, 70, 1669] : [3, 35, 42, 63, 70];
        assert.deepEqual(client.actions.map(action => action.frame), expected);
        assert.deepEqual(client.actions.slice(0, 5).map(action => action.argument), ['Multiplayer', ['SceneHost', 'ScenePeer', 'SceneRemote'][index], 'screen:480,420', 'screen:40,746', index === 0 ? 'Host Local Battle' : 'Join Local Battle']);
        assert.equal(client.actions[1].operation, 'text'); assert.equal(client.actions[1].responseFrame, 40); assert.equal(client.actions[1].waitFrames, 5);
        if (index === 0) assert.equal(client.actions[5].argument, 'Start Battle');
    }
    assert.throws(() => readCppLanActionInput(folder, { ...replay, manifest: { ...replay.manifest, exeSha256: '0'.repeat(64) } }), /같은 실행/u);
});

test('잘못된 동작 수명·오류 응답·프레임 역행은 입력을 진행하지 않고 거부한다', () => {
    const original = JSON.parse(fs.readFileSync(new URL('./fixtures/cpp-lan-actions-e2211/actions.json', import.meta.url), 'utf8')).host;
    const invalid = structuredClone(original); invalid[1].result.isError = true;
    assert.throws(() => parseCppLanActions(JSON.stringify(invalid), 'host'), /수명/u);
    const reversed = structuredClone(original); reversed[1].result.content[0].text = JSON.stringify({ frame: 6, screen: { width: 1024, height: 768 } });
    assert.throws(() => parseCppLanActions(JSON.stringify(reversed), 'host'), /순서/u);
    assert.throws(() => parseCppLanActions('[]', 'host'), /배열/u);
});

// 실제 생산·건설 수집의 우클릭과 미리보기 이동도 종류·인수를 바꾸지 않고 보존한다.
test('자원 반납 수집의 우클릭·포인터 입력을 좌클릭으로 정규화하지 않는다', () => {
    const original = JSON.parse(fs.readFileSync(new URL('./fixtures/cpp-lan-actions-e2211/actions.json', import.meta.url), 'utf8')).host;
    const records = structuredClone(original.slice(0, 2));
    records[0].request.params.arguments.actions[0] = { op: 'right', arg: 'screen:520,383' };
    records[1].request.params.arguments.actions[0] = { op: 'pointer', arg: '0,600,420' };
    const parsed = parseCppLanActions(JSON.stringify(records), 'peer');
    assert.deepEqual(parsed.map(action => [action.operation, action.argument]), [['right', 'screen:520,383'], ['pointer', '0,600,420']]);
    records[0].request.params.arguments.actions[0].op = 'inject';
    assert.throws(() => parseCppLanActions(JSON.stringify(records), 'peer'), /동작/u);
});

// Escape의 빈 인수는 실제 취소이며 임의 문자열/빈 클릭으로 바꾸지 않는다.
test('실제 미리보기 취소 Escape의 빈 인수를 보존하고 잘못된 인수는 거부한다', () => {
    const original = JSON.parse(fs.readFileSync(new URL('./fixtures/cpp-lan-actions-e2211/actions.json', import.meta.url), 'utf8')).host;
    const records = structuredClone(original.slice(0, 1));
    records[0].request.params.arguments.actions[0] = { op: 'esc', arg: '' };
    assert.deepEqual(parseCppLanActions(JSON.stringify(records), 'peer').map(value => [value.operation, value.argument]), [['esc', '']]);
    records[0].request.params.arguments.actions[0].arg = 'other';
    assert.throws(() => parseCppLanActions(JSON.stringify(records), 'peer'), /동작/);
    records[0].request.params.arguments.actions[0] = { op: 'click', arg: '' };
    assert.throws(() => parseCppLanActions(JSON.stringify(records), 'peer'), /동작/);
});
