// 활성 원문과 입장 해시가 서로 다른 설정에서 나오지 않게 한 번에 고정한다.
#include "client/ModLanSnapshot.h"
#include <utility>

namespace netstorm::client::modding { // 파일/VM/게임 RNG를 호출하지 않는 값 경계다.
// 활성 목록이 비었으면 신뢰 실행 자료도 보유하지 않는다.
std::shared_ptr<const ModLanSnapshot> FreezeModLanSnapshot(std::vector<platform::modding::ModPackageResult> packages,platform::modding::ModRuntimeSources sources) {
    const auto config=platform::modding::MakeModLanConfig(packages,sources);
    if(packages.empty())sources={};
    return std::make_shared<const ModLanSnapshot>(ModLanSnapshot{std::move(packages),std::move(sources),config});
}
} // namespace netstorm::client::modding
