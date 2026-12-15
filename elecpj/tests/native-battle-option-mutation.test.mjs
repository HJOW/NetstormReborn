// 실제 옵션 변경의 경계와 음향 전후 부분 쓰기를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {battleOptionGameType,cycleBattleOption,setBattleOptionChoice,addBattleExcludedType,removeBattleExcludedType,battleTypeExcluded} from '../src/editor/native-battle-option-mutation.js';

test('선택값은 BYTE 감김과 표 상한 및 음향 실패 순서를 지킨다', () => {
 const options = new Uint8Array(87); options[0] = 4; let sounds = 0;
 cycleBattleOption(options, 0, () => { assert.equal(options[0], 4); sounds += 1; }); assert.equal(battleOptionGameType(options), 0); assert.equal(sounds, 1);
 options[1] = 255; cycleBattleOption(options, 1, () => {}); assert.equal(options[1], 0);
 assert.throws(() => cycleBattleOption(options, 1, () => { throw new Error('sound'); }), /sound/u); assert.equal(options[1], 0);
 setBattleOptionChoice(options, 1, -1); setBattleOptionChoice(options, 1, 3); assert.equal(options[1], 0); setBattleOptionChoice(options, 1, 2); assert.equal(options[1], 2);
 assert.throws(() => setBattleOptionChoice(options, 22, 0), /표 범위/u); setBattleOptionChoice(options, 22, -1);
});

test('제외 목록 중복과 상한, 소리 실패 전후의 쓰기를 지킨다', () => {
 const options = new Uint8Array(87); let sounds = 0; const play = () => { sounds += 1; };
 assert.equal(addBattleExcludedType(options, 7, play), 1); assert.equal(addBattleExcludedType(options, 7, play), 1); assert.equal(sounds, 1);
 assert.equal(battleTypeExcluded(options, 7), 1); assert.equal(battleTypeExcluded(options, 263), 0);
 assert.throws(() => addBattleExcludedType(options, 8, () => { throw new Error('sound'); }), /sound/u); assert.deepEqual([...options.slice(22,25)], [2,7,8]);
 assert.throws(() => removeBattleExcludedType(options, 7, () => { throw new Error('sound'); }), /sound/u); assert.deepEqual([...options.slice(22,25)], [2,8,8]);
 assert.equal(removeBattleExcludedType(options, 8, play), 1); assert.equal(options[22], 1); options[22] = 40; assert.equal(addBattleExcludedType(options, 250, play), 0);
 assert.throws(() => removeBattleExcludedType(new Uint8Array([0]), 1, play), /읽기 범위/u);
});
