// 11차 난이도의 인공지능별 행동 속도(core/ai-pace.js)를 확인한다. cpppj `AiDifficultyTests.cpp` 의 AiPace 검사와 같은 값이다. (2027-01-02 WB04-E3097)
import test from 'node:test';
import assert from 'node:assert/strict';
import { AiPace, paceOf } from '../www/core/ai-pace.js';
import { AiDifficulty, aiCycleFactor } from '../www/core/ai-difficulty.js';
import { RawAiBrainMemory } from '../www/core/raw-ai-brain.js';
import { SKIRMISH_MAX_AI, SKIRMISH_START_ISLANDS } from '../www/core/skirmish-setup.js';

test('행동 속도: 보통은 원본 상수와 같고 다른 단계는 모든 대기에 같은 배율을 쓴다', () => {
    const normal = new AiPace();
    assert.deepEqual([normal.wait(20), normal.budget(1000), normal.budget(500)], [20, 1000, 500]);
    normal.placeBuilding(10); assert.equal(normal.finishBuilding(22), 0); // 원본처럼 완공되면 바로 풀린다.
    assert.equal(normal.unitReady(7, true, 1) && normal.unitReady(7, false, 9), true);
    const easy = new AiPace(); easy.reset(aiCycleFactor(AiDifficulty.Easy));
    assert.deepEqual([easy.wait(20), easy.budget(1000), easy.finishBuilding(5)], [40, 500, 0]);
    easy.placeBuilding(10); easy.placeSupply(12);
    assert.deepEqual([easy.finishBuilding(22), easy.resting(33.9), easy.resting(34), easy.finishSupply(18), easy.finishBuilding(30), easy.resting(30), normal.resting(0)], [34, true, false, 24, 0, false, false]); // 짓는 데 걸린 시간을 한 번만 더 쉰다.
    const slow = new AiPace(); slow.reset(aiCycleFactor(AiDifficulty.VeryEasy)); slow.placeBuilding(10);
    assert.deepEqual([slow.finishBuilding(20), slow.budget(500), slow.budget(1)], [50, 125, 1]);
    const fast = new AiPace(); fast.reset(aiCycleFactor(AiDifficulty.VeryHard)); fast.placeBuilding(10);
    assert.deepEqual([fast.wait(20), fast.budget(1000), fast.finishBuilding(20), fast.unitReady(1, false, 0)], [10, 2000, 0, true]);
});

test('행동 속도: 유닛마다 이동한 시간만큼 따로 쉬고 본체마다 속도가 다르다', () => {
    const easy = new AiPace(); easy.reset(2);
    assert.equal(easy.unitReady(1, false, 0), true); // 첫 명령은 기다리지 않는다.
    easy.unitReady(1, true, 1); easy.unitReady(1, true, 5);
    assert.deepEqual([easy.unitReady(1, false, 5.1), easy.unitReady(1, false, 8.9), easy.unitReady(1, false, 9), easy.unitReady(2, false, 5.1)], [false, false, true, true]);
    easy.unitReady(1, true, 10); easy.reset(2); assert.equal(easy.unitReady(1, false, 10.5), true); // 새 인공지능은 이전 기록을 잇지 않는다.
    const memory = new RawAiBrainMemory(0x1000, () => {}), first = memory.allocate(8), second = memory.allocate(8);
    paceOf(memory, first).reset(2);
    assert.deepEqual([paceOf(memory, first).factor, paceOf(memory, second).factor], [2, 1]);
    memory.free(first); assert.throws(() => memory.pace(first), RangeError);
});

test('스커미시 시작 섬: 신전과 워크샾 세 기가 들어가지 않는 영역을 쓰지 않는다', () => {
    const names = SKIRMISH_START_ISLANDS.map(({ fort, territory }) => `${fort}:${territory}`);
    assert.ok(names.length >= SKIRMISH_MAX_AI + 1);
    for (const small of ['FWOS9:3', 'Imp3:5', 'Thundere:1', 'Thundere:2', 'school5:0', 'school5:1', 'school5:2', 'sw_m2:2', 'tnron42:5']) assert.equal(names.includes(small), false, small); // 섬이 좁은 영역이 되돌아오지 않게 한다.
});
