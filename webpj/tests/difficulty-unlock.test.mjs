// 공식 결과 해금·플레이 당시 난이도·저장 재로딩과 Reset All의 계약을 검사한다. 자연 승패 재현과 구분한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { updateDifficultyUnlocks } from '../www/core/ai-difficulty.js';
import { difficultyChoices, readDifficultyUnlocks, recordDifficultyMissionResult } from '../www/core/difficulty-option.js';
import { Settings, SETTINGS_STORAGE_KEY } from '../www/platform/settings.js';
import { resetGameStorage } from '../www/platform/reset-storage.js';
import { ClientCampaignGuide } from '../www/core/client-campaign-guide.js';
import { GameData, ARCHIVE_PATH, SETUP_PATH } from '../www/assets/game-data.js';
import { readData } from './helpers.mjs';
import { Netstorm } from '../www/netstorm.js';

// localStorage와 같은 세 메서드를 독립 메모리에 제공한다.
function storage() {
    const values = new Map(); // 재로딩 사이에 보존하는 원문 JSON이다.
    return { getItem: key => values.get(key) ?? null, setItem: (key, text) => values.set(key, text), removeItem: key => values.delete(key) };
}

test('공식 세 미션의 쉬움/보통 패배만 아주 쉬움을 해금하며 나머지 모든 단계·결과는 보존한다', () => {
    // 양끝 해금 조건을 모든 단계와 확정/미확정 결과 조합으로 대조한다.
    for (const mission of ['TheWarBegins', 'MasterOfWhirligigs', 'SaveTheIsland', 'FinalConfrontation', 'Skirmish', 'Tutorial1', 'TheWarBegins.fort']) {
        // 난이도는 저장된 번호의 실제 의미를 사용한다.
        for (const level of [1, 2, 3, 4, 5]) {
            // 승리·패배·중단은 서로 다른 결과다.
            for (const result of ['victory', 'defeat', 'other']) {
                const expectedEasy = ['TheWarBegins', 'MasterOfWhirligigs', 'SaveTheIsland'].includes(mission) && [1, 2].includes(level) && result === 'defeat'; // 독립 기대 조건이다.
                const expectedHard = mission === 'FinalConfrontation' && [2, 3].includes(level) && result === 'victory'; // 최종 승리는 창 없는 계산만 확인한다.
                const before = { veryEasy: false, veryHard: false }; // 함수가 입력을 바꾸면 안 된다.
                assert.deepEqual(updateDifficultyUnlocks(before, mission.toUpperCase(), level, result, true), { veryEasy: expectedEasy, veryHard: expectedHard });
                assert.deepEqual(before, { veryEasy: false, veryHard: false });
                assert.deepEqual(updateDifficultyUnlocks(before, mission, level, result, false), before);
                assert.deepEqual(updateDifficultyUnlocks({ veryEasy: true, veryHard: true }, mission, level, result, true), { veryEasy: true, veryHard: true });
            }
        }
    }
});

test('실제 표시된 결과만 저장하고 현재 선택 변경과 무관하며 재로딩·Reset All에 반영한다', () => {
    const source = storage(), settings = new Settings({ storage: source }); // 기존 버전1 JSON 형식을 그대로 쓴다.
    settings.set('difficulty', 3);
    const context = { mission: 'SaveTheIsland', startingDifficulty: 2, officialCampaign: true }; // 보통으로 시작한 미션이다.
    assert.equal(recordDifficultyMissionResult(settings, context, 'Failed', false), false);
    assert.equal(recordDifficultyMissionResult(settings, { ...context, officialCampaign: false }, 'Failed', true), false);
    assert.equal(recordDifficultyMissionResult(settings, context, 'Briefing', true), false);
    assert.equal(settings.get('difficultyVeryEasyUnlocked'), 0);
    assert.equal(recordDifficultyMissionResult(settings, context, 'GoodTeamDead', true), true);
    assert.equal(recordDifficultyMissionResult(settings, context, 'Failed', true), false);
    const reloaded = new Settings({ storage: source }); // 프로세스/페이지 수명과 분리해 저장을 다시 읽는다.
    assert.equal(reloaded.get('difficultyVeryEasyUnlocked'), 1); assert.equal(reloaded.get('difficultyVeryHardUnlocked'), 0); assert.equal(reloaded.get('difficulty'), 3);
    assert.deepEqual(difficultyChoices(3, readDifficultyUnlocks(key => reloaded.get(key))).map(choice => choice.number), [4, 1, 2, 3]);
    assert.equal(recordDifficultyMissionResult(reloaded, { mission: 'FinalConfrontation', startingDifficulty: 3, officialCampaign: true }, 'BadTeamDead', true), true);
    reloaded.set('difficulty', 5); resetGameStorage(source);
    assert.equal(source.getItem(SETTINGS_STORAGE_KEY), null);
    const reset = new Settings({ storage: source }); // 새 프로필은 다시 기본 세 단계다.
    assert.deepEqual(readDifficultyUnlocks(key => reset.get(key)), { veryEasy: false, veryHard: false });
    assert.deepEqual(difficultyChoices(reset.get('difficulty')).map(choice => choice.number), [1, 2, 3]);
});

test('실제 Guide는 미션 생성 시 해금된 난이도를 고정하고 다음 미션에서만 새 선택을 읽는다', () => {
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' }); // 제품 Script와 Config다.
    const authority = {}, records = new Uint8Array(1620), game = { authority: () => authority, borrowed: () => false, denySalvage: 0, denyAscend: 0 }; // 월드 없이 생성/반납의 실제 계약만 제공한다.
    const guide = new ClientCampaignGuide(data, game, { records: () => records }, { authority, links: { mission: false } }); // 실제 Guide와 Runtime을 사용한다.
    try {
        data.setInt('difficulty', 1); guide.begin('TheWarBegins'); assert.equal(guide.current().runtime.difficultyAtStart, 1);
        data.setInt('difficulty', 3); assert.equal(guide.current().runtime.difficultyAtStart, 1);
        guide.close(); guide.begin('SaveTheIsland'); assert.equal(guide.current().runtime.difficultyAtStart, 3);
        guide.close(); data.setInt('difficulty', 5); guide.begin('TheWarBegins'); assert.equal(guide.current().runtime.difficultyAtStart, 2);
        guide.close(); data.setInt('difficultyVeryHardUnlocked', 1); guide.begin('TheWarBegins'); assert.equal(guide.current().runtime.difficultyAtStart, 5);
    } finally { guide.dispose(); }
});

test('앱 결과 소비는 실제 창·공식 파일과 단독 미션만 허용하고 데모·작업본·스커미시·LAN을 제외한다', () => {
    // 각 제외 경계를 한 번에 하나씩 선택해 기본 공식 미션과 대조한다.
    for (const excluded of ['none', 'no-window', 'demo', 'editor', 'test-battle', 'source', 'skirmish', 'lan']) {
        const app = new Netstorm(), runtime = { difficultyAtStart: 2, gate: { demo: excluded === 'demo' ? 1 : 0 }, mode64: excluded === 'test-battle' ? 1 : 0 }; // 결과 소비자만 검사하며 게임을 실행하지 않는다.
        app._settings = new Settings(); app._mainMenu = { dialog: excluded === 'no-window' ? null : {} };
        app._clientGameplay = { world: { missionPost: excluded !== 'lan', editor: excluded === 'editor' } };
        app._clientGuide = { current: () => ({ runtime, script: { name: excluded === 'skirmish' ? 'Skirmish' : 'TheWarBegins', fileSource: () => excluded === 'source' ? (() => null) : null } }) };
        assert.equal(app._recordDifficultyMissionResult('Failed'), excluded === 'none', excluded);
        assert.equal(app._settings.get('difficultyVeryEasyUnlocked'), excluded === 'none' ? 1 : 0, excluded);
    }
});
