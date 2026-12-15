// 현재 표면 TYPE의 복원된 필드를 원래 폭으로 관측한다.
#pragma once
#include <span>
#include <string>
namespace netstorm::o { struct RiftTypeRecord; } // 실제 장기 TYPE 원소는 호출자가 소유한다.
namespace netstorm::observation { // 제품 상태를 변경하지 않는 관측 범위다.
std::string DumpObservedSurfaceTypes(std::span<const o::RiftTypeRecord> types); // 표 전체를 순서대로 TSV로 반환한다.
}
