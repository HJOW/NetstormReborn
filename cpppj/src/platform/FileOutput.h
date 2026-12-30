// 새로 쓰는 코드: 클론이 만든 파일(설정 저장·검사 보고서)을 디스크에 쓴다.
#pragma once
#include <cstdint>
#include <filesystem>
#include <span>

// Windows와 파일·로그·모드처럼 게임 밖 장치를 다루는 네임스페이스다. 이 파일에는 WriteFileBytes 함수가 있다.
namespace netstorm::platform {
// 바이트를 그대로 파일에 쓴다. 상위 폴더가 없으면 만든다. 실패하면 예외를 던진다.
void WriteFileBytes(const std::filesystem::path& path, std::span<const std::uint8_t> bytes);
}
