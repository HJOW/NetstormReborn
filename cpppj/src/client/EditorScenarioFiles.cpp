// 파일/설정의 실제 owner를 공유하고 원문 부재/사용자 삭제/손상을 서로 바꾸지 않는다.
#include "client/EditorScenarioFiles.h"
#include "client/EditorMapCatalogFiles.h"
#include "client/EditorFiles.h" // workspace->Files()의 WriteAtomic 선언을 위해 완전한 형식이 필요하다(S1 컴파일 교정, 1277).
#include "platform/Utf8Path.h"
#include "o/OriginalText.h"
#include <algorithm>
#include <filesystem>
#include <stdexcept>
#include <utility>

namespace netstorm::client { // 시나리오 편집 파일은 게임 전역 상태와 분리한다.
namespace { // 실제 Config 스냅샷과 경로 identity만 처리한다.
// 현재 Config의 등록 순서/이름/본문을 독립 Registry에 복제하는 짧은 계산 수명이다.
struct Snapshot {
    o::ConfigRegistry registry; // 실제 Registry를 변경하지 않는 독립 등록표다.
    std::vector<std::unique_ptr<o::Config>> objects; // 각 설정 본문/Prefix를 현재 순서대로 소유한다.
    o::Config* configuration{}; // 원래 ConfigInterface::Configuration에 대응하는 사본이다.
    // 외부 mission 파일을 새로 읽지 않으며 현재 메모리의 이름/본문/로컬 환경 정책만 복제한다.
    explicit Snapshot(o::ConfigInterface& source) {
        registry.environment=source.Registry().environment;registry.registryValue=source.Registry().registryValue;
        for (const auto* original:source.Registry().Objects()) { // 같은 순서여야 bare/이름 붙은 조회의 우선순위가 보존된다.
            auto name=original->Prefix();if (!name.empty()) name.pop_back();auto copy=name.empty() ? std::make_unique<o::Config>(registry):std::make_unique<o::Config>(registry,name); // 이름 없는 Configuration은 빈 이름("")이 아니라 이름 없음이어야 bare 키 조회 순서가 원본과 같다(S1 컴파일 시험 교정, 1277).
            if (original->IsValid()) copy->Assign(original->Text());copy->environmentEnabled=original->environmentEnabled;
            if (original==&source.Configuration()) configuration=copy.get();objects.push_back(std::move(copy));
        }
        if (!configuration) throw std::logic_error("시나리오 경로의 실제 Configuration 사본 누락");
    }
};
}
// 마지막 mission 사본이 staged 문서여야 변경한 값의 실제 상속/치환을 미리 볼 수 있다.
std::string ResolveEditorScenarioField(o::ConfigInterface& config,const ScenarioDocument& document,std::string_view key) { Snapshot snapshot(config);o::Config mission(snapshot.registry,"mission");mission.Assign(document.Text());return mission.Get("mission."+std::string(key)).value_or(""); }
}
