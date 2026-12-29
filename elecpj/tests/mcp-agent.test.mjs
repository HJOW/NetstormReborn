// Electron MCP 도구가 웹 게임 호스트를 같은 앱 수명에서 재사용하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createElectronMcpAgent } from '../src/platform/mcp-agent.js';

test('아홉 도구는 같은 호스트를 사용하고 반납 뒤 새 게임 호스트를 만든다', async () => {
    const app = { _abort: new AbortController() }, hosts = [];
    // 실제 Canvas 대신 호출과 반납만 기록해 수명 경계를 독립 검증한다.
    const makeHost = value => {
        assert.equal(value, app);
        const host = { disposed: 0, getState: () => 'state', dialog: () => 'dialog', dialogClick: input => input, view: input => input, input: input => input, capture: () => 'png', startRecording: input => input, stopRecording: input => input, placementCandidates: input => ({ radius: input.radius }), dispose: async () => { host.disposed++; } };
        hosts.push(host); return host;
    };
    const agent = createElectronMcpAgent(app, makeHost);
    assert.equal(Object.isFrozen(agent), true); assert.equal(agent.netstorm_get_state(), 'state');
    assert.deepEqual(agent.netstorm_input({ type: 'key' }), { type: 'key' }); assert.equal(agent.netstorm_capture(), 'png');
    assert.deepEqual(agent.netstorm_placement_candidates({ radius: 3 }), { radius: 3 }); assert.deepEqual(agent.netstorm_placement_candidates(), { radius: undefined }); // 배치 좌표 조회(WB/EL-MCP-1)
    assert.equal(agent.netstorm_dialog(), 'dialog'); assert.deepEqual(agent.netstorm_dialog_click({ index: 0 }), { index: 0 }); assert.deepEqual(agent.netstorm_view(), {}); // 메시지 창·플레이 조회(EL-MCP-2)
    assert.deepEqual(agent.netstorm_recording_start({ framesPerSecond: 10 }), { framesPerSecond: 10 });
    assert.deepEqual(agent.netstorm_recording_stop({ download: true }), { download: true }); assert.equal(hosts.length, 1);
    app._abort.abort(); await Promise.resolve(); assert.equal(hosts[0].disposed, 1);
    assert.throws(() => agent.netstorm_get_state(), /수명/u);
    app._abort = new AbortController(); assert.equal(agent.netstorm_get_state(), 'state'); assert.equal(hosts.length, 2);
    app._abort.abort(); await Promise.resolve(); assert.equal(hosts[1].disposed, 1);
});
