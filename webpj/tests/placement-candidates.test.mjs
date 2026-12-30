// 배치 가능 좌표 조회(WB/EL-MCP-1)가 다리·유닛 각각 실제로 놓이는 좌표를 돌려주고 게임 상태를 바꾸지 않는지 실제 TheWarBegins 월드로 검사한다.
// 조회 결과 좌표를 실제 커서 갱신과 UserInput 좌클릭으로 놓아 건설 요청(25BYTE 3e)이 나가는 것까지 확인한다. (2026-12-23 WB/EL-MCP-1)
import test from 'node:test';
import assert from 'node:assert/strict';
import { findPlacementCandidates, PLACEMENT_CANDIDATE_LIMITS } from '../www/platform/placement-candidates.js';
import { scene, stateDigest, placeAt, holdBridge, holdWindTower, moveToFirstLegal } from './placement-candidates-support.mjs';

test('배치 좌표 조회: 집은 것이 없으면 빈 목록이고 입력 범위를 검사한다', () => {
    const s = scene();
    try {
        assert.deepEqual(findPlacementCandidates(s.app), { holding: false, reason: 'notHolding', candidates: [] });
        assert.deepEqual(findPlacementCandidates({ _campaignWorld: null, _layout: s.app._layout }), { holding: false, reason: 'noWorld', candidates: [] });
        assert.throws(() => findPlacementCandidates(s.app, { radius: 0 }), /반경/u); assert.throws(() => findPlacementCandidates(s.app, { radius: PLACEMENT_CANDIDATE_LIMITS.maxRadius + 1 }), /반경/u);
        assert.throws(() => findPlacementCandidates(s.app, { limit: 1.5 }), /후보 수/u); assert.throws(() => findPlacementCandidates(s.app, []), /입력 객체/u);
    } finally { s.world.dispose(); }
});

test('배치 좌표 조회: 다리를 집은 상태에서 돌려준 좌표에 실제로 놓이고 조회는 상태를 바꾸지 않는다', () => {
    const s = scene();
    try {
        const bridgeType = holdBridge(s);
        // 섬 위 한 점에 커서를 둔다(조회의 중심). 처음 허용 위치는 실제 커서 판정으로 찾는다.
        assert.ok(moveToFirstLegal(s), '처음 허용 위치');
        const before = stateDigest(s), result = findPlacementCandidates(s.app, { radius: 6, limit: 12 });
        assert.deepEqual(stateDigest(s), before, '조회 전후 게임 상태');
        assert.equal(result.holding, true); assert.equal(result.type, bridgeType); assert.ok(result.candidates.length > 0);
        assert.ok(result.candidates.every((value, index, list) => !index || list[index - 1].distance <= value.distance), '거리순');
        // 돌려준 모든 좌표가 실제 커서 판정에서도 허용되는지 확인하고 첫 좌표에 실제로 놓는다.
        for (const candidate of result.candidates) { s.cursor.update(candidate.x, candidate.y); assert.equal(s.drop.legal, 1, `후보 ${candidate.cellX},${candidate.cellY}`); }
        const packet = placeAt(s, result.candidates[0]); assert.equal(packet[4], bridgeType);
    } finally { s.world.dispose(); }
});

test('배치 좌표 조회: 유닛(윈드 타워)을 집은 상태에서 돌려준 좌표에 실제로 놓인다', () => {
    const s = scene();
    try {
        assert.equal(holdWindTower(s), 142);
        assert.ok(moveToFirstLegal(s), '유닛의 처음 허용 위치');
        const before = stateDigest(s), result = findPlacementCandidates(s.app, { radius: 8, limit: 10 });
        assert.deepEqual(stateDigest(s), before, '조회 전후 게임 상태');
        assert.equal(result.holding, true); assert.equal(result.type, 142); assert.ok(result.candidates.length > 0);
        // 조회된 후보 좌표마다 커서를 옮겨 실제 배치 판정이 허용인지 확인한다.
        for (const candidate of result.candidates) { s.cursor.update(candidate.x, candidate.y); assert.equal(s.drop.legal, 1, `후보 ${candidate.cellX},${candidate.cellY}`); }
        const packet = placeAt(s, result.candidates.at(-1)); assert.equal(packet[4], 142);
    } finally { s.world.dispose(); }
});
