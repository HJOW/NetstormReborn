// 실제 CPP 관측과 파일 정책을 통해 컨트롤러의 페이지/보류 변경/저장 경계를 확인한다.
import '../../webpj/tests/nan-exact.mjs';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import { EditorScenarioController, EditorScenarioCommand, isEditorScenarioCommand } from '../src/editor/editor-scenario-controller.js';
import { EditorScenarioModel } from '../src/editor/editor-scenario-model.js';
import { ScenarioDocument } from '../src/editor/scenario-document.js';
import { makeScenarioOriginalReader, scenarioDigest, scenarioSampleBytes } from './scenario-model-oracle-support.mjs';
import { makeScenarioControllerMemory, scenarioControllerRows } from './scenario-controller-oracle-support.mjs';

test('CPP 컨트롤러16흐름의11236행·페이지·입력·저장 바이트가 일치한다', () => {
    const bytes = fs.readFileSync(new URL('./fixtures/editor-scenario-controller-cpp.json', import.meta.url));
    assert.equal(scenarioDigest(bytes), '7552ae32136f42a84fdff8677ad21e1c6b723e6dd0ee3a655b806579329d4a25');
    const fixture = JSON.parse(bytes), original = makeScenarioOriginalReader(); assert.equal(fixture.schema, 1); assert.equal(fixture.cases.length, 16); assert.equal(fixture.cases.reduce((sum, item) => sum + item.rows, 0), 11236);
    for (const sample of fixture.cases) { // 실제 CPP에서 고정한 관측값과 현재 제품 공개 API 결과를 대조한다.
        const input = sample.missing ? null : scenarioSampleBytes(sample, original); assert.equal(input === null ? null : scenarioDigest(input), sample.inputSha256);
        const actual = scenarioControllerRows(sample, input); assert.equal(actual.trimEnd().split('\n').length, sample.rows, sample.id + ' 행'); assert.equal(scenarioDigest(actual), sample.nativeSha256, sample.id + ' CPP 관측');
        assert.equal(input === null ? null : scenarioDigest(input), sample.inputSha256, sample.id + ' 원문 보존');
    }
});

test('시나리오 페이지는 고정 필드·실효 보기/원시 입력·로컬/사제 표시를 구별한다', () => {
    const bytes = ScenarioDocument.fromUtf8('[Header]\nmyStartMoney={money|23}\nai2Off=0\n[A.]\nold\n').serialize(), memory = makeScenarioControllerMemory({}, bytes), controller = new EditorScenarioController(memory.files, 'MAP', { localOwner: 3 });
    const priests = [], page = controller.page(0, (owner) => { priests.push(owner); return owner === 2; });
    assert.equal(controller.dirty(), false); assert.equal(memory.state.writes, 0); assert.equal(controller.map(), 'MAP'); assert.equal(controller.path(), 'D/MAP.english'); assert.ok(page.length < 40);
    assert.deepEqual(priests, [1, 2, 4, 5, 6, 7, 8]); assert.equal(page.find((item) => item.parameter === 13).enabled, false); assert.ok(page.some((item) => item.label === 'AI 2 / 사제 배치 있음'));
    assert.equal(controller.edit(4).initial, '{money|23}'); assert.ok(controller.page(1).some((item) => item.parameter === 4 && item.label.endsWith('23 [식]')));
    controller.apply(4, '{money|23}'); controller.apply(67, '0'); assert.equal(controller.dirty(), false); assert.equal(memory.state.writes, 0);
    assert.equal(controller.edit(4096).maximum, 1000); assert.equal(controller.edit(4096).multiline, true);
    for (let code = EditorScenarioCommand.Open; code <= EditorScenarioCommand.Inherit; code++) assert.equal(isEditorScenarioCommand(code), true); // 여섯 확장 명령만 기존 관문에서 허용한다.
    assert.equal(isEditorScenarioCommand(EditorScenarioCommand.Open - 1), false); assert.equal(isEditorScenarioCommand(EditorScenarioCommand.Inherit + 1), false);
});

test('시나리오 저장 실패/재시도는 보류 문서를 보존하고 성공 뒤 새 기준을 사용한다', () => {
    const memory = makeScenarioControllerMemory({}, null), controller = new EditorScenarioController(memory.files, 'MAP', { knownTechnology: (name) => ['Priest', 'Temple'].includes(name) });
    assert.equal(controller.dirty(), true); controller.apply(4, '9876'); controller.apply(5, 'Priest;Temple'); controller.apply(64, '한글 AI'); controller.apply(69, '1;3'); controller.apply(4096, '<h2>한글 안내</h2>\n$Button=Go!,DoNothing,0\n');
    memory.state.fail = true; assert.throws(() => controller.save(true), /atomic/u); assert.equal(controller.dirty(), true); assert.equal(controller.edit(4).initial, '9876'); assert.equal(memory.state.writes, 0);
    memory.state.fail = false; controller.save(true); assert.equal(controller.dirty(), false); assert.equal(memory.state.writes, 1);
    const reopened = new EditorScenarioModel(memory.files.open('MAP').document); assert.equal(reopened.player().startingMoney, 9876); assert.equal(reopened.ai(2).fields.get('Name').effective, '한글 AI'); assert.equal(reopened.ai(2).allyMask, 10); assert.ok(reopened.document().section('A.').includes('한글 안내'));
    controller.apply(4, '9999'); controller.save(true); assert.equal(controller.dirty(), false); assert.equal(new EditorScenarioModel(memory.files.open('MAP').document).player().startingMoney, 9999);
});
