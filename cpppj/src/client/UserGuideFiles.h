// 사용자 맵 폴더(CustomMaps/D)의 사용자 제작 캠페인 안내(Guide*.<언어>)를 찾고 읽는다.
#pragma once
#include <cstdint>
#include <filesystem>
#include <optional>
#include <string>
#include <string_view>
#include <vector>

namespace netstorm::client { // 캠페인 목록이 쓰는 사용자 파일 입구다.
inline constexpr std::string_view kUserGuidePrefix="CustomMaps/D/"; // 목록이 기억하는 경로의 앞부분이다. 사용자 이름이 든 실제 경로 대신 써서 경로 길이 한도(256바이트)에 걸리지 않게 한다.
// 사용자 맵 폴더의 안내 파일만 읽는다. 파일을 만들거나 복사하지 않는다.
// 사용: TellFileMenus::SetUserGuides에 넘긴다. 게임을 관리자 권한이 필요한 곳에 설치해도 캠페인을 더할 수 있게 2026-12-31 CP1606에서 추가했다(CM-GUIDE-1).
class UserGuideFiles {
public:
    explicit UserGuideFiles(std::filesystem::path customMaps); // CustomMaps 폴더다. 없어도 되며 부를 때마다 다시 본다.
    std::vector<std::string> Match(std::string_view pattern) const; // d/guide*.<언어> 꼴의 패턴에만 답한다. 결과는 kUserGuidePrefix로 시작하는 이름순 경로다.
    std::optional<std::vector<std::uint8_t>> Read(std::string_view path) const; // Match가 준 경로를 읽는다. 그 언어 파일이 없으면 같은 이름의 영어 파일을 읽고, 둘 다 없으면 빈 값이다.
    static bool Owns(std::string_view path) { return path.starts_with(kUserGuidePrefix); } // 이 폴더에서 온 경로인지 본다.
private:
    std::filesystem::path directory_; // CustomMaps/D다.
};
}
