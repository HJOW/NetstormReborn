// elecpj 로컬 MCP 에이전트의 배치 가능 좌표 조회(WB/EL-MCP-1)가 웹 GameAgentHost를 거쳐 실제 월드의 다리·유닛 배치 좌표를 돌려주고,
// 조회가 게임 상태를 바꾸지 않으며 돌려준 좌표에 실제로 놓이는지 확인한다. 월드 장면은 webpj 시험과 같은 지원 모듈을 쓴다. (2026-12-23 WB/EL-MCP-1)
import test from 'node:test';
import assert from 'node:assert/strict';
import { createElectronMcpAgent } from '../src/platform/mcp-agent.js';
import { scene, stateDigest, placeAt, holdBridge, holdWindTower, moveToFirstLegal } from '../../webpj/tests/placement-candidates-support.mjs';

// 에이전트가 쓰는 앱 값이다. 조회 경로는 Canvas를 그리지 않으므로 문서/창은 수명 확인용 최소 값만 둔다.
function agentFor(s) {
    const app = { ...s.app, _abort: new AbortController(), canvas: { ownerDocument: { defaultView: {} } }, _audio: null };
    return { app, agent: createElectronMcpAgent(app) };
}

test('elecpj MCP: 다리를 집은 상태의 배치 좌표 조회는 상태를 바꾸지 않고 실제로 놓인다', () => {
    const s = scene(); const { app, agent } = agentFor(s);
    try {
        assert.deepEqual(agent.netstorm_placement_candidates(), { holding: false, reason: 'notHolding', candidates: [] });
        const bridgeType = holdBridge(s); assert.ok(moveToFirstLegal(s), '처음 허용 위치');
        const before = stateDigest(s), result = agent.netstorm_placement_candidates({ radius: 5, limit: 8 });
        assert.deepEqual(stateDigest(s), before, '조회 전후 게임 상태');
        assert.equal(result.holding, true); assert.equal(result.type, bridgeType); assert.ok(result.candidates.length > 0);
        assert.equal(placeAt(s, result.candidates[0])[4], bridgeType);
    } finally { app._abort.abort(); s.world.dispose(); }
});

test('elecpj MCP: 유닛(윈드 타워)을 집은 상태의 배치 좌표에 실제로 놓인다', () => {
    const s = scene(); const { app, agent } = agentFor(s);
    try {
        assert.equal(holdWindTower(s), 142);
        assert.ok(moveToFirstLegal(s), '유닛의 처음 허용 위치');
        const before = stateDigest(s), result = agent.netstorm_placement_candidates({ radius: 8, limit: 6 });
        assert.deepEqual(stateDigest(s), before, '조회 전후 게임 상태');
        assert.equal(result.type, 142); assert.ok(result.candidates.length > 0);
        assert.equal(placeAt(s, result.candidates.at(-1))[4], 142);
        assert.throws(() => agent.netstorm_placement_candidates({ radius: 99 }), /반경/u);
    } finally { app._abort.abort(); s.world.dispose(); }
});
