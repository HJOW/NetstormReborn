// CPP1493의 다섯 단계·정수 경계·간헐천 기본값 계약을 독립 기대값으로 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { AiDifficulty, applyAiDifficulty, addAllyDifficultyMoney, addEnemyDifficultyResources, difficultyGeyserCapacity, friendlyStartBonus } from '../www/core/ai-difficulty.js';

// 실제 600BYTE 설정에서 세 주기·시작 SP·채취 목표를 준비한다.
function settings(collectors = 6, money = 2500) {
    const bytes = new Uint8Array(600), view = new DataView(bytes.buffer); // 원문 little endian 설정이다.
    // 세 주기는 같은 단정도 초기값을 사용한다.
    for (const offset of [0x220, 0x224, 0x228]) view.setFloat32(offset, 2, true);
    view.setInt32(0x22c, money, true); view.setInt32(0x234, collectors, true);
    return bytes;
}

test('다섯 단계: 주기·채취·적 시작 SP와 간헐천 용량이 확정 계약을 따른다', () => {
    // 저장 번호순이 아닌 실제 표시 순서와 단계별 독립 기대값이다.
    for (const [level, cycle, collectors, money, capacity] of [[4, 8, 3, 2500, 4000], [1, 4, 4, 2500, 3000], [2, 2, 6, 2500, 3000], [3, 2, 7, 3500, 2000], [5, 1, 8, 4500, 2000]]) {
        const original = settings(), result = applyAiDifficulty(addEnemyDifficultyResources(original, level), level), view = new DataView(result.buffer); // 실제 순서대로 적 가산 뒤 AI 주기를 적용한다.
        assert.deepEqual([view.getFloat32(0x220, true), view.getFloat32(0x224, true), view.getFloat32(0x228, true), view.getInt32(0x234, true), view.getInt32(0x22c, true)], [cycle, cycle, cycle, collectors, money]);
        assert.deepEqual(original, settings());
        assert.equal(difficultyGeyserCapacity(3000, level, true), capacity);
        assert.equal(difficultyGeyserCapacity(3000, level, false), 3000);
        assert.equal(difficultyGeyserCapacity(3500, level, true), 3500);
    }
});

test('쉬운 단계는 0도 최소1·음수 보존이며 정수 2/3 내림이 signed 최대까지 정확하다', () => {
    // 원래 목표의 홀수·0·음수·큰 정수 경계를 확인한다.
    for (const [count, easy, veryEasy] of [[0, 1, 1], [1, 1, 1], [5, 3, 2], [-1, -1, -1], [2147483647, 1431655764, 1073741823]]) {
        assert.equal(new DataView(applyAiDifficulty(settings(count), AiDifficulty.Easy).buffer).getInt32(0x234, true), easy);
        assert.equal(new DataView(applyAiDifficulty(settings(count), AiDifficulty.VeryEasy).buffer).getInt32(0x234, true), veryEasy);
    }
});

// AGENTS.md 11차(2026-12-27)의 플레이어·동맹 시작 자금이다. (E3038)
test('동맹 가산은 아주 쉬움 2000·쉬움 1000만 더하고 채취 목표와 입력을 바꾸지 않는다', () => {
    // 저장 번호별 독립 기대값이다. 범위 밖 값은 가산하지 않는다.
    for (const [level, bonus] of [[4, 2000], [1, 1000], [2, 0], [3, 0], [5, 0], [0, 0], [99, 0]]) {
        const original = settings(), view = new DataView(addAllyDifficultyMoney(original, level).buffer);
        assert.equal(friendlyStartBonus(level), bonus);
        assert.deepEqual([view.getInt32(0x22c, true), view.getInt32(0x234, true)], [2500 + bonus, 6]);
        assert.deepEqual(original, settings());
    }
    assert.equal(new DataView(addAllyDifficultyMoney(settings(6, 2147483000), 4).buffer).getInt32(0x22c, true), 2147483647);
    assert.throws(() => addAllyDifficultyMoney(new Uint8Array(599), 4), RangeError);
});

test('적 가산은 signed 상한 포화·음수 채취 보존·600BYTE 범위 거부를 지킨다', () => {
    // 높은 두 난이도의 동일한 포화 정책을 검사한다.
    for (const level of [AiDifficulty.Hard, AiDifficulty.VeryHard]) {
        const capped = new DataView(addEnemyDifficultyResources(settings(2147483647, 2147483640), level).buffer); // 덧셈이 음수로 감기면 안 된다.
        assert.equal(capped.getInt32(0x22c, true), 2147483647); assert.equal(capped.getInt32(0x234, true), 2147483647);
        assert.equal(new DataView(addEnemyDifficultyResources(settings(-1), level).buffer).getInt32(0x234, true), -1);
    }
    // 튜토리얼 1~6은 시작 자금만 빼고 채취 목표는 그대로 더한다. (2026-12-27 E3039)
    const noMoney = new DataView(addEnemyDifficultyResources(settings(), AiDifficulty.VeryHard, false).buffer);
    assert.deepEqual([noMoney.getInt32(0x22c, true), noMoney.getInt32(0x234, true)], [2500, 8]);
    assert.throws(() => addEnemyDifficultyResources(new Uint8Array(599), 3), RangeError);
    assert.deepEqual(addEnemyDifficultyResources(settings(), 99), settings());
});
