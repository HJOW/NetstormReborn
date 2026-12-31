// 편집 중인 시나리오의 설정값을 현재 게임 설정으로 풀어 보인다. 파일과 실제 전역 설정은 읽거나 바꾸지 않는다.
// 2026-12-31 EL-NSMAP-2: 언어별 파일을 열고 저장하던 정책은 없앴다. 맵 파일은 editor-map-store.js가 맡는다.
import { Config, ConfigRegistry } from '../../../webpj/www/assets/config.js';

// 현재 등록 순서/Prefix/본문/환경 정책만 복제한다. 실제 전역이나 외부 mission 파일을 읽고 수정하지 않는다.
function snapshot(source) {
    if (!(source?.registry instanceof ConfigRegistry) || !(source.configuration instanceof Config)) throw new TypeError('시나리오 경로의 실제 Config 소유자 누락');
    const registry = new ConfigRegistry({ environment: source.registry.environment, registryValue: source.registry.registryValue });
    let configuration = null;
    // 같은 순서와 이름 없는 Configuration을 유지해야 실제 bare/이름 붙은 조회 우선순위가 같다.
    for (const original of source.registry.objects) {
        const copy = new Config(registry, original.prefix ? original.prefix.slice(0, -1) : null);
        if (original.text !== null) copy.assign(original.text);
        copy.environmentEnabled = original.environmentEnabled;
        if (original === source.configuration) configuration = copy;
    }
    if (!configuration) throw new Error('시나리오 경로의 실제 Configuration 사본 누락');
    return { registry, configuration };
}

// 마지막 mission 사본만 staged 문서로 바꾸어 현재 실제 전역 문맥에서 해당 필드를 미리 본다.
export function resolveEditorScenarioField(config, document, key) {
    const copy = snapshot(config), mission = new Config(copy.registry, 'mission');
    mission.assign(document.text);
    return mission.get('mission.' + key) ?? '';
}
