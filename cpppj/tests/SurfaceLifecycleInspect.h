// 선택적인 원본 자산 검사는 일반 CTest와 분리하며 게임 실행 없이 읽기만 한다.
#pragma once
#include "o/RiftType.h"
#include <filesystem>

// 시험들이 함께 쓰는 도우미의 네임스페이스다. 이 파일에는 InspectSurfaceLifecycle 함수가 있다.
namespace netstorm::test {
// 두 판본의 실제 타입·SHP를 같은 Graph 활성 통합 검사에 공급한다.
void InspectSurfaceLifecycle(const std::filesystem::path& root,o::OriginalEdition edition);
}
