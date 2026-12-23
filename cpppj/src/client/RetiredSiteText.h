// 중단 사이트 안내만 읽기 단계에서 바꾸며 원본 파일과 명령을 보존한다.
#pragma once
#include <cstdint>
#include <optional>
#include <span>
#include <string_view>
#include <vector>
namespace netstorm::client { // 클론의 표시 정책이며 원본 Config/FILE 몸체와 분리한다.
inline constexpr std::string_view kSupportUrl="https://github.com/HJOW/NetstormReborn"; // 기술 지원 공개 주소다.
std::optional<std::vector<std::uint8_t>> RewriteRetiredSiteBytes(std::string_view path,std::span<const std::uint8_t> bytes); // 바뀐 안내만 BOM 포함 UTF-8 사본으로 반환한다.
}
