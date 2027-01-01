// 편집 중인 시나리오의 설정값을 현재 게임 설정으로 푸는 함수를 검사한다. 맵 파일의 열기와 저장은 editor-map-store.test.mjs가 맡는다. (2026-12-31 EL-NSMAP-2: 언어별 파일 정책 시험 제거)
import assert from 'node:assert/strict';
import test from 'node:test';
import { resolveEditorScenarioField } from '../../webpj/www/editor/editor-scenario-files.js';
import { ScenarioDocument } from '../../webpj/www/editor/scenario-document.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';

// 실제 Config 등록/치환을 사용하며 경로를 공통 함수 안에 하드코딩하지 않는다.
function configuration() {
    const registry = new ConfigRegistry(), config = new Config(registry);
    config.assign('DataDir=D\ncurrentLanguage=korean\nwhere={DataDir}/{local.1}.{currentLanguage}\nmissionSpec={where}\nbase=42\n');
    return { registry, configuration: config };
}

test('시나리오 설정값은 실제 Config 순서로 풀리고 전역 설정은 바뀌지 않는다', () => {
    const config = configuration(), text = config.configuration.text, local = new Config(config.registry, 'local'); local.assign('1=ORIGINAL\n'); const before = config.registry.objects;
    const document = ScenarioDocument.fromUtf8('[Header]\nmyStartMoney={base}\n'); assert.equal(resolveEditorScenarioField(config, document, 'myStartMoney'), '42');
    document.setLiteral('myStartMoney', '500'); assert.equal(resolveEditorScenarioField(config, document, 'myStartMoney'), '500'); assert.equal(resolveEditorScenarioField(config, document, 'none'), '');
    assert.equal(config.configuration.text, text); assert.deepEqual(config.registry.objects, before); assert.equal(local.text, '1=ORIGINAL\n');
});
