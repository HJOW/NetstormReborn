// 편집 중인 시나리오의 설정값을 현재 게임 설정으로 풀어 미리 보인다.
// 2026-12-31 CP-NSMAP-3: 언어별 파일의 생성·저장·복사는 EditorMapStore가 맡으므로 여기서 뺐다.
#pragma once
#include "client/ScenarioDocument.h"
#include "o/ConfigInterface.h"
#include <string>
#include <string_view>

namespace netstorm::client { // 게임 설정을 바꾸지 않는 계산만 한다.
// 문서 값과 설정 상속을 반영한 시나리오 필드의 실효값을 돌려준다. 현재 Config를 별도 Registry에 복제해 전역 상태를 바꾸지 않는다.
std::string ResolveEditorScenarioField(o::ConfigInterface& config,const ScenarioDocument& document,std::string_view key);
}
