// 11.01 제품에서 두 유닛의 생산 단가를 타입 로딩 시 변경한다.
#pragma once
#include "o/RiftType.h"
#include <string_view>

namespace netstorm::client { // 원본 분석용 타입 판독과 제품 단가를 구분한다.
// 10.78 제품이 읽은 타입 정의에 새 단가를 추가한다. 다른 타입은 입력을 그대로 유지한다.
inline void ApplyProductUnitCost(std::string_view name, o::RiftTypeDefinition& definition) {
    if (name=="sunArcher") definition.properties.push_back({"cost",200.0});
    else if (name=="sunBlocker") definition.properties.push_back({"cost",300.0});
}
}
