// PE 정적 순서에 근거한 후처리 검사이며 전체 Editor 설치나 GUI 성공을 대신하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { applyExistingEditorAfterCheckpoint } from '../../webpj/www/editor/existing-editor-after-checkpoint.js';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { InputQueue } from '../../webpj/www/core/input-queue.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';

// 실제720BYTE State/기한/40칸 입력 큐와 원문 부모의 일반 확정/즉시 반복만 조립한다.
function scene() {
    const owner = new ClientLocalStateGlobals(), gameplay = new ClientGameplayGlobals(), input = new InputQueue(), blocks = owner.blocks(), trace = [], states = [];
    for (let block = 0; block < 5; block++) for (let word = 0; word < 36; word++) blocks[block][word] = block * 1000 + word; // 모든 인접 stale DWORD도 구별한다.
    blocks[1][0] = 99; blocks[2][0] = 0; blocks[3][0] = 1; blocks[4][0] = 0;
    const effects = { hud: (command) => { assert.equal(command, 0x0200003d); assert.equal(blocks[1][0], 99); trace.push('hud'); }, wallSeconds: () => { trace.push('wall'); return 100.5; }, requestMusic: (file) => { assert.equal(file, 'ser22.mus'); trace.push('music'); }, fortPalette: () => trace.push('palette'), islandCount: () => { trace.push('islands'); return 0; } };
    const body = new RawLocalMissionState(owner.state(), { player: gameplay.player }, { logState: (state) => states.push(state), invalidState: () => { throw new Error('예상 밖 State'); }, assertion: () => { throw new Error('예상 밖 immediate 중복'); }, parentState: (selected) => { assert.ok(selected === 1 || selected === 2); applyExistingEditorAfterCheckpoint(owner, input, effects); return LocalMissionParentResult.Commit; } });
    return { owner, gameplay, input, blocks, trace, states, effects, body };
}

test('실제 Run 확정과 다음 Poll의4 확정을 분리하며 다섯 블록 전체·같은 주변음 기한을 보존한다', () => {
    const s = scene(), entered = s.blocks[3].slice(), previous = s.blocks[1].slice(); s.body.run(); const expected = entered.slice(); expected[0] = 0;
    assert.deepEqual(s.blocks[0], previous); assert.deepEqual(s.blocks[1], entered); assert.deepEqual(s.blocks[2], expected); assert.deepEqual(s.blocks[3], expected); expected[0] = 4; assert.deepEqual(s.blocks[4], expected); assert.equal(s.owner.activityEnd().value, 110.5); assert.equal(s.owner.ambientSound().deadline, 110.5); assert.deepEqual(s.states, [1]); assert.deepEqual(s.trace, ['hud', 'wall', 'music', 'palette', 'islands']);
    assert.deepEqual(s.input.pop(false), { code: 0x02000022, x: 0, y: 0 }); assert.equal(s.input.empty, true);
    s.body.poll(); assert.deepEqual(s.states, [1, 4]); assert.deepEqual(s.blocks[0], entered); assert.deepEqual(s.blocks[1], expected); expected[0] = 0; assert.deepEqual(s.blocks[2], expected); assert.deepEqual(s.blocks[3], expected); assert.deepEqual(s.blocks[4], expected);
});

test('음악/palette/섬 getter 복귀 뒤의 현재 State/명령을 읽고 battleOver 조기 귀환을 보존한다', () => {
    const three = scene(); three.effects.fortPalette = () => { three.blocks[3][0] = 3; }; delete three.effects.islandCount; applyExistingEditorAfterCheckpoint(three.owner, three.input, three.effects); assert.equal(three.blocks[4][0], 4); assert.equal(three.input.empty, true);
    const command = scene(); command.effects.islandCount = () => { command.owner.addIslandCommand().value = 0xa3010123; return 0; }; applyExistingEditorAfterCheckpoint(command.owner, command.input, command.effects); assert.deepEqual(command.input.pop(false), { code: 0x03000123, x: 0, y: 0 });
    const battle = scene(); let calls = 0; battle.effects.requestMusic = () => { battle.blocks[3][0] = 6; }; battle.effects.battleOver = () => calls++; delete battle.effects.fortPalette; delete battle.effects.islandCount; applyExistingEditorAfterCheckpoint(battle.owner, battle.input, battle.effects); assert.equal(calls, 1); assert.equal(battle.owner.activityEnd().value, 110.5); assert.equal(battle.blocks[4][0], 0); assert.equal(battle.input.empty, true);
    const populated = scene(); populated.effects.islandCount = () => 1; applyExistingEditorAfterCheckpoint(populated.owner, populated.input, populated.effects); assert.equal(populated.blocks[4][0], 4); assert.equal(populated.input.empty, true);
});

test('즉시14만 같은 Run에서 처리하고 누락 하위/후속 실패 때 앞선 기한/State 효과를 남긴다', () => {
    const immediate = scene(); immediate.effects.fortPalette = () => immediate.body.request(14); immediate.body.run(); assert.deepEqual(immediate.states, [1, 14]); assert.equal(immediate.blocks[1][0], 14); assert.equal(immediate.blocks[4][0], 0); assert.equal(immediate.input.empty, false);
    const missing = scene(), old = missing.blocks[0].slice(), phase = missing.blocks[1].slice(); delete missing.effects.fortPalette; assert.throws(() => missing.body.run(), /fortPalette/u); assert.deepEqual(missing.trace, ['hud', 'wall', 'music']); assert.equal(missing.owner.activityEnd().value, 110.5); assert.deepEqual(missing.blocks[0], old); assert.deepEqual(missing.blocks[1], phase); assert.equal(missing.blocks[3][0], 1); assert.equal(missing.blocks[4][0], 0); assert.equal(missing.input.empty, true);
    const late = scene(); delete late.effects.islandCount; assert.throws(() => applyExistingEditorAfterCheckpoint(late.owner, late.input, late.effects), /islandCount/u); assert.equal(late.blocks[4][0], 4); assert.equal(late.input.empty, true);
});
