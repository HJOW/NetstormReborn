// 대기실에서 고정한 원문/신뢰 자료를 게임/복구 요청까지 독립 소유한다.
#pragma once
#include "platform/ModLanConfig.h"
#include <memory>

namespace netstorm::client::modding { // 다음 설치 설정과 현재 전투의 고정 값을 분리한다.
// guest를 실행하지 않고 입장 구성과 같은 원문 사본을 보관한다.
struct ModLanSnapshot {
    std::vector<platform::modding::ModPackageResult> packages; // 검증한 활성 원문이며 다음 설정 변경의 영향을 받지 않는다.
    platform::modding::ModRuntimeSources sources; // 구성 해시에 사용한 실제 신뢰 원문이며 빈 구성에서는 비운다.
    platform::modding::ModLanConfig config; // 같은 사본으로 계산한 입장 선언이다.
};
std::shared_ptr<const ModLanSnapshot> FreezeModLanSnapshot(std::vector<platform::modding::ModPackageResult> packages,platform::modding::ModRuntimeSources sources); // 유효한 값 사본만 읽기 전용 전투 구성으로 공개한다.
} // namespace netstorm::client::modding
