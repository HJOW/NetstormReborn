// 옵션 메뉴 Difficulty(난이도)의 선택지·Tell 대상 해석·메뉴 항목과 설정 연결을 검사한다. 계산은 ai-difficulty.test.mjs 가 맡는다. 게임을 실행하지 않는다. (2026-11-20 WB04-E1096)
import test from 'node:test';
import assert from 'node:assert/strict';
import { availableDifficulty, difficultyChoices, parseDifficultyTarget, readDifficultyUnlocks } from '../www/core/difficulty-option.js';
import { buildOptionsItems } from '../www/ui/option-menus.js';
import { Settings } from '../www/platform/settings.js';

test('난이도 선택지: 설정이 없거나 범위 밖이면 보통에 체크하고 1·3 은 쉬움·어려움에 체크한다', () => {
    const checked = (value) => difficultyChoices(value).filter((choice) => choice.checked).map((choice) => choice.label);
    // 설정이 없거나 범위 밖인 값은 모두 보통에 체크되는지 확인한다.
    for (const value of [0, undefined, null, 2, 4, 99, -1]) assert.deepEqual(checked(value), ['Normal'], String(value));
    assert.deepEqual(checked(1), ['Easy']); assert.deepEqual(checked(3), ['Hard']);
    assert.deepEqual(difficultyChoices(0).map((choice) => [choice.label, choice.number]), [['Easy', 1], ['Normal', 2], ['Hard', 3]]);
});

test('Tell 대상: 1~5 의 숫자 하나만 받고 대소문자는 무시하며 그 밖은 null 이다', () => {
    assert.equal(parseDifficultyTarget('Patch1101.SetDifficulty(1)'), 1); assert.equal(parseDifficultyTarget('patch1101.setdifficulty(3)'), 3); assert.equal(parseDifficultyTarget('PATCH1101.SETDIFFICULTY(2)'), 2); assert.equal(parseDifficultyTarget('Patch1101.SetDifficulty(4)'), 4); assert.equal(parseDifficultyTarget('Patch1101.SetDifficulty(5)'), 5);
    // 형식에 맞지 않는 Tell 대상은 null 인지 확인한다.
    for (const bad of ['Patch1101.SetDifficulty(0)', 'Patch1101.SetDifficulty(6)', 'Patch1101.SetDifficulty(01)', 'Patch1101.SetDifficulty(-1)', 'Patch1101.SetDifficulty(2', 'Patch1101.SetDifficulty( 2)', 'Patch1101.SetLanguage(1)', '', null, undefined]) assert.equal(parseDifficultyTarget(bad), null, String(bad));
});

test('메인 메뉴 Options: Difficulty 하위 목록이 Frame Output 다음에 있고 설정을 따르며 원본 비교 항목에는 없다', () => {
    const settings = new Settings(), items = buildOptionsItems(settings);
    assert.deepEqual(items.slice(0, 3).map((item) => item.label), ['Language', 'Frame Output', 'Difficulty']);
    const level = items[2];
    assert.deepEqual(level.items.map((item) => [item.label, item.checked, item.command.name, item.command.argument]),
        [['Easy', false, 'Tell', 'Patch1101.SetDifficulty(1)'], ['Normal', true, 'Tell', 'Patch1101.SetDifficulty(2)'], ['Hard', false, 'Tell', 'Patch1101.SetDifficulty(3)']]);
    settings.set('difficulty', 3); assert.deepEqual(buildOptionsItems(settings)[2].items.map((item) => item.checked), [false, false, true]);
    assert.equal(buildOptionsItems(settings, { includeAll: true }).some((item) => item.label === 'Difficulty'), false);
});

// 해금 상태와 저장값·직접 명령이 동일한 선택 경계를 사용한다.
test('양끝 난이도: 기본 숨김·저장값 보통·해금 후 순서와 한국어 문구', () => {
    const settings = new Settings(); // 빈 프로필은 양끝이 잠긴다.
    const unlocks = () => readDifficultyUnlocks((key) => settings.get(key)); // 메뉴와 같은 getter다.
    assert.equal(availableDifficulty(4, unlocks()), 2); assert.equal(availableDifficulty(5, unlocks()), 2);
    settings.set('difficultyVeryEasyUnlocked', 1); settings.set('difficultyVeryHardUnlocked', 1); settings.set('difficulty', 4);
    assert.deepEqual(difficultyChoices(4, unlocks(), 'korean').map((choice) => [choice.number, choice.label, choice.checked]), [[4, '아주 쉬움', true], [1, 'Easy', false], [2, 'Normal', false], [3, 'Hard', false], [5, '아주 어려움', false]]);
    assert.deepEqual(buildOptionsItems(settings, { language: 'korean' })[2].items.map((item) => item.label), ['아주 쉬움', 'Easy', 'Normal', 'Hard', '아주 어려움']);
    assert.equal(availableDifficulty(5, unlocks()), 5);
});
