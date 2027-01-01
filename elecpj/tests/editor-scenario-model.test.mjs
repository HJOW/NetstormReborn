// cpppj ScenarioDocumentTests의 모델 계약과 실제600BYTE 소비자·원문 보존을 검사한다.
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { EditorScenarioModel, ScenarioValueOrigin as Origin } from '../../webpj/www/editor/editor-scenario-model.js';
import { ScenarioDocument } from '../../webpj/www/editor/scenario-document.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';

// 원본 CP1252/ASCII 입력을 정규화 없이 문서로 읽는다.
const plain = (text) => ScenarioDocument.fromBytes(Buffer.from(text, 'latin1'));

test('시나리오 모델은 기본/공통/owner/빈 값/명시0과 실제 가산·600BYTE를 구별한다', () => {
    const document = plain('[Header]\nmyStartMoney=4294967295tail\nmyTech="sunWalker;windBattery"\naiStartMoney=8000\nai2StartMoney=""\naiOff=1\nai2Off=0\naiTech=all\nai2Tech=""\naiColor=red\nai2Color=none\naiAllyList="1;3"\nai2AllyList="4"\naiAbility="!BUILD_BRIDGES"\nai2Ability="BUILD_BRIDGES"\n'), original = document.serialize(), context = { localOwner: 3, startingSp: 100, stuffRefreshRate: 9 }, model = new EditorScenarioModel(document, context);
    const player = model.player(), ai = model.ai(2); assert.equal(player.owner, 3); assert.equal(player.startingMoney, -1); assert.equal(player.technology.effective, 'sunWalker;windBattery'); assert.equal(ai.settings.length, 600);
    assert.deepEqual([ai.fields.get('StartMoney').raw, ai.fields.get('StartMoney').effective, ai.fields.get('StartMoney').origin], ['', '8000', Origin.CommonAi]);
    assert.deepEqual([ai.fields.get('Off').effective, ai.fields.get('Off').origin], ['0', Origin.OwnerAi]); assert.equal(ai.fields.get('Tech').effective, 'all'); assert.deepEqual([ai.fields.get('Color').effective, ai.fields.get('Color').origin], ['red', Origin.CommonAi]); assert.equal(ai.fields.get('StuffRefreshRate').effective, '9.000000'); assert.equal(ai.allyMask, 26); assert.equal(ai.fields.get('AllyList').origin, Origin.CombinedAi); assert.ok(ai.abilityMask & (1 << 12)); assert.deepEqual(model.document().serialize(), original);
    assert.equal(model.inheritAi(2, 'Off'), true); assert.equal(model.ai(2).fields.get('Off').effective, '1'); assert.deepEqual(document.serialize(), original); assert.throws(() => model.ai(9), /1~8/u);
    const defaults = new EditorScenarioModel(plain('[Header]\n'), context).ai(2); assert.equal(defaults.fields.get('StartMoney').effective, '4100'); assert.equal(defaults.abilityMask, 0xffff); assert.equal(defaults.allyMask, 0);
});

test('시나리오 미리보기는 명시 staged Config만 사용하고 미지 대본/능력과 원시 식을 보존한다', () => {
    const document = plain('[Header]\nmyStartMoney={external.money|23}\nmyAllyList=2\naiAbility=UNKNOWN_LEGACY\nai2Tech={external.tech|all}\n[A.]\n$while={external.repeat}\n'), original = document.serialize(), isolated = new EditorScenarioModel(document);
    assert.equal(isolated.field('myStartMoney').dynamic, true); assert.equal(isolated.player().startingMoney, 23); assert.ok(isolated.ai(2).diagnostics.length); assert.deepEqual(isolated.document().serialize(), original);
    const model = new EditorScenarioModel(document, { resolve: (staged, key) => {
        const registry = new ConfigRegistry(), external = new Config(registry, 'external'), mission = new Config(registry, 'mission'); external.assign('money=7000\ntech=all\n'); mission.assign(staged.text); return mission.get('mission.' + key) ?? '';
    } });
    assert.equal(model.player().startingMoney, 7000); assert.equal(model.set('myStartMoney', '9000'), true); assert.equal(model.player().startingMoney, 9000); assert.ok(model.document().text.includes('myAllyList=2\naiAbility=UNKNOWN_LEGACY\nai2Tech={external.tech|all}')); assert.deepEqual(document.serialize(), original);
});

test('시나리오 새 지원 값만 검증하고 거부 시 문서 바이트를 그대로 보존한다', () => {
    const model = new EditorScenarioModel(plain('[Header]\nunknown={x}\nmyTech=OLD_UNKNOWN\n'), { knownTechnology: (name) => ['sunWalker', 'windBattery'].includes(name) });
    for (const [key, value] of [['myStartMoney', '+2147483647'], ['myTech', 'sunWalker;windBattery'], ['techAllowed', 'deny;all;allow;sunWalker'], ['ai2Name', '가나다라마바사'], ['ai2Color', 'blue'], ['ai2TimeBetweenMoves', '1.5'], ['ai2Ability', '!BUILD_BRIDGES']]) assert.equal(model.set(key, value), true); // 실제 C++ 지원 필드의 새 값만 순서대로 변경한다.
    assert.equal(model.ai(2).fields.get('Name').effective, '가나다라마바사');
    const valid = model.document().serialize();
    for (const [key, value] of [['myStartMoney', '2147483648'], ['myStartMoney', '+-1'], ['myTech', 'notARealType'], ['myTech', 'all;;sunWalker'], ['ai2Name', 'n'.repeat(30)], ['ai2Color', 'cyan'], ['ai2TimeBetweenMoves', 'inf'], ['ai2TimeBetweenMoves', '1 '], ['ai2AllyList', '9'], ['ai2Ability', 'GUESS_ABILITY'], ['unknown', '1'], ['myAllyList', '2']]) { // 각 거부가 앞선 정상 변경을 되돌리거나 새 입력을 남기지 않는지 확인한다.
        assert.throws(() => model.set(key, value)); assert.deepEqual(model.document().serialize(), valid);
    }
    assert.equal(model.setBriefing('<h2>한글 브리핑</h2>'), true); assert.equal(model.document().section('A.'), '<h2>한글 브리핑</h2>\n');
});

test('AI rate는 실제 binary32의 짝수 반올림·음수0·큰 정수·C hex/NaN 표현을 보존한다', () => {
    const model = new EditorScenarioModel(plain('[Header]\naiTimeBetweenMoves=nan\nai2TimeBetweenMoves=-nan\nai3TimeBetweenMoves=0.0078125\nai4TimeBetweenMoves=-0\nai5TimeBetweenMoves=1e38\nai6TimeBetweenMoves=nan(ind)\n'));
    assert.equal(model.ai(1).fields.get('TimeBetweenMoves').effective, 'nan'); assert.equal(model.ai(2).fields.get('TimeBetweenMoves').effective, '-nan'); assert.equal(model.ai(3).fields.get('TimeBetweenMoves').effective, '0.007812'); assert.equal(model.ai(4).fields.get('TimeBetweenMoves').effective, '-0.000000'); assert.equal(model.ai(5).fields.get('TimeBetweenMoves').effective, '99999996802856924650656260769173209088.000000'); assert.equal(model.ai(6).fields.get('TimeBetweenMoves').effective, '-nan(ind)');
    assert.equal(model.set('ai2TimeBetweenMoves', '-0x0p999999'), true); assert.equal(model.ai(2).fields.get('TimeBetweenMoves').effective, '-0.000000');
    assert.equal(model.set('ai2TimeBetweenMoves', '0x1' + '0'.repeat(300) + 'p-1200'), true); assert.equal(model.ai(2).fields.get('TimeBetweenMoves').effective, '1.000000');
    assert.deepEqual(EditorScenarioModel.aiColors(), ['none', 'blue', 'red', 'white', 'green', 'purple', 'yellow', 'lightblue', 'orange']); assert.equal(EditorScenarioModel.aiAbilities().length, 13);
});
