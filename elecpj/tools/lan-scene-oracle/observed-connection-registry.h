// 현재 연결 등록표와 실제 노드의 논리 관계를 장치 호출 없이 관측한다.
#pragma once
#include <string>
// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다.
namespace netstorm::o { class RawConnectionRegistry; }
namespace netstorm::observation { // 제품과 별도인 읽기 전용 관측 범위다.
std::string DumpObservedConnectionRegistry(o::RawConnectionRegistry& registry); // 표와 현재 노드만 읽고 TSV로 쓴다.
}
