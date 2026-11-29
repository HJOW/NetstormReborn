// 출력 프레임 품질 값과 명령을 엄격하게 해석하여 숫자 FPS 선택을 되살리지 않는다.
#include "client/FrameRateOption.h"
#include <algorithm>
#include <cctype>
#include <charconv>
#include <string>

namespace netstorm::client { // 값 해석의 구현이다.
// 향상만 명시 선택으로 보존하고 나머지는 원본 기준 기본이다.
int NormalizeFrameQuality(int configured) { return configured==1 ? 1 : 0; }
// 한 자리0/1만 허용하여 옛 FPS 숫자와 부호·공백·선행0을 명령으로 인정하지 않는다.
std::optional<int> ParseFrameQualityTarget(std::string_view target) {
    std::string lower(target);
    for (auto& c : lower) c = static_cast<char>(std::tolower(static_cast<unsigned char>(c))); // 대소문자를 무시한다.
    constexpr std::string_view prefix = "patch1101.setframequality("; // 품질 모드 전용 명령 접두다.
    if (lower.rfind(prefix, 0) != 0 || lower.empty() || lower.back() != ')') return std::nullopt;
    const std::string_view digits = std::string_view(lower).substr(prefix.size(), lower.size() - prefix.size() - 1);
    int value{};
    const auto [end, error] = std::from_chars(digits.data(), digits.data() + digits.size(), value);
    if (error != std::errc{} || end != digits.data() + digits.size() || digits.size()!=1) return std::nullopt;
    if (std::find(kFrameQualityChoices.begin(), kFrameQualityChoices.end(), value) == kFrameQualityChoices.end()) return std::nullopt; // 선택지 밖은 거부한다.
    return value;
}
// 원문처럼 대소문자를 무시하되 폐기한 명령은 어떤 인자여도 실행하지 않는다.
bool IsLegacyFrameRateTarget(std::string_view target) {
    constexpr std::string_view prefix="patch1101.setframerate("; // 이전 제품이 저장/메뉴에 쓰던 접두다.
    if (target.size()<prefix.size()) return false;
    for (std::size_t index=0;index<prefix.size();++index) { // 명령 머리만 비교하며 원본 입력을 수정하지 않는다.
        if (std::tolower(static_cast<unsigned char>(target[index]))!=prefix[index]) return false;
    }
    return true;
}
}
