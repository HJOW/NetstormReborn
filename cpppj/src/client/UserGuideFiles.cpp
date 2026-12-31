// 사용자 맵 폴더에서 캠페인 안내 파일을 찾고 읽는다. 게임 폴더와 공식 캠페인은 다루지 않는다.
#include "client/UserGuideFiles.h"
#include "o/BaseFile.h"
#include "o/OriginalText.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <array>

namespace netstorm::client { // 캠페인 목록이 쓰는 사용자 파일 입구다.
namespace { // 이름 규칙이다.
constexpr std::string_view kGuidePattern="d/guide*."; // 원본 설정 userSpec이 언어 앞까지 만드는 패턴이다.
constexpr std::array<std::string_view,7> kLanguages{"english","french","german","spanish","japanese","portuguese","korean"}; // 게임이 아는 언어 확장자다.
// 파일 이름이 guide로 시작하고 요청한 언어 확장자로 끝나는지 대소문자를 무시하고 본다.
bool GuideName(std::string_view name,std::string_view language) {
    const auto lower=o::AsciiLower(name);return lower.starts_with("guide") && lower.ends_with("."+std::string(language)) && name.find_first_of("/\\:")==name.npos;
}
}
UserGuideFiles::UserGuideFiles(std::filesystem::path customMaps):directory_(std::move(customMaps)/"D") {} // 파일은 아직 보지 않는다.
std::vector<std::string> UserGuideFiles::Match(std::string_view pattern) const {
    auto text=o::AsciiLower(pattern);std::replace(text.begin(),text.end(),'\\','/');if (text.starts_with("./")) text.erase(0,2);if (text.starts_with('/')) text.erase(0,1);
    if (!text.starts_with(kGuidePattern)) return {}; // 공식 캠페인 등 다른 목록에는 끼어들지 않는다.
    const auto language=text.substr(kGuidePattern.size());if (std::find(kLanguages.begin(),kLanguages.end(),language)==kLanguages.end()) return {};
    std::vector<std::string> result;std::error_code error;
    for (std::filesystem::directory_iterator item(directory_,error),end;!error && item!=end;item.increment(error)) { // 폴더가 없거나 읽을 수 없으면 빈 목록이다.
        std::error_code ignored;const auto name=platform::PathToUtf8(item->path().filename());
        if (GuideName(name,language) && item->is_regular_file(ignored)) result.push_back(std::string(kUserGuidePrefix)+name);
    }
    std::sort(result.begin(),result.end(),[](const auto& a,const auto& b) { return o::AsciiLower(a)<o::AsciiLower(b); });return result; // OS의 열거 순서에 기대지 않는다.
}
std::optional<std::vector<std::uint8_t>> UserGuideFiles::Read(std::string_view path) const {
    if (!Owns(path)) return {};
    const auto name=path.substr(kUserGuidePrefix.size());const auto dot=name.find_last_of('.');if (dot==name.npos || !GuideName(name,o::AsciiLower(name.substr(dot+1)))) return {}; // 안내 파일 이름만 받아 폴더 밖을 읽지 않는다.
    for (const auto& candidate:{std::string(name),std::string(name.substr(0,dot))+".english"}) { // 요청 언어 다음에 영어를 찾는다.
        const auto file=directory_/platform::PathFromUtf8(candidate);std::error_code error;if (!std::filesystem::is_regular_file(file,error)) continue;
        try { return o::ReadFileBytes(file); } catch (const std::exception&) { return {}; } // 다른 프로그램이 잡고 있는 파일 하나 때문에 목록 전체를 막지 않는다.
    }
    return {};
}
}
