// 복원 결과를 외부 이미지 도구에서 검토할 수 있게 하는 새 출력 어댑터.
#pragma once
#include <cstdint>
#include <filesystem>
#include <span>

// Windows와 파일·로그·모드처럼 게임 밖 장치를 다루는 네임스페이스다. 이 파일에는 WriteBitmap 함수가 있다.
namespace netstorm::platform {
// RGBA 픽셀을 투명도를 갖는 BMP V4(BGRA, 위에서 아래로 저장) 파일로 기록한다.
void WriteBitmap(const std::filesystem::path& path, std::uint32_t width, std::uint32_t height,
    std::span<const std::uint8_t> rgba);
}
