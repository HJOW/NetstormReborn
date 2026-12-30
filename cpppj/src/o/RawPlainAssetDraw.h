// 원본 TYPE 기본 프레임/빈 추가 그림을 공유하는 자산의 실제 Draw 분배 조건이다.
#pragma once
#include <cstdint>
#include <span>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 IsPlainAssetDraw 함수가 있다.
namespace netstorm::o {
// 검증한 TYPE/VT 쌍만 일반 Draw로 연결한다. 다른 파생의 전용 그림을 생략하지 않는다.
bool IsPlainAssetDraw(std::span<const std::uint8_t> raw);
}
