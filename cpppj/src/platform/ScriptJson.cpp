// 신뢰된 JS 직렬화기의 UTF-16 문자열을 기존 JSON 문법 검사와 함께 보존한다.
#include "platform/ScriptJson.h"
#include <cstdio>
#include <cstdint>

namespace netstorm::platform { // 모드의 값 사본/로그만 사용하며 파일/게임 권한을 추가하지 않는다.
namespace { // JSON 원문의 이스케이프 위치를 읽는 보조다.
// 정확히 \uXXXX 한 단위만 읽는다. 잘못된 문법은 기존 파서가 최종 거절한다.
std::optional<std::uint32_t> EscapedUnit(std::string_view text, std::size_t index) {
    if (index + 6 > text.size() || text[index] != '\\' || text[index + 1] != 'u') return {};
    std::uint32_t value = 0;
    // 네16진수 문자를 같은 코드 단위로 조립한다.
    for (std::size_t digit = index + 2; digit < index + 6; ++digit) {
        const char ch = text[digit]; value <<= 4;
        if (ch >= '0' && ch <= '9') value |= ch - '0';
        else if (ch >= 'a' && ch <= 'f') value |= ch - 'a' + 10;
        else if (ch >= 'A' && ch <= 'F') value |= ch - 'A' + 10;
        else return {};
    }
    return value;
}
} // namespace

// 기본 파서가 거절하는 짝 없는 코드 단위만 내부 WTF-8로 바꾼다.
std::optional<Json> ParseScriptJson(std::string_view text) {
    std::string adapted; adapted.reserve(text.size()); bool quoted = false;
    // 따옴표/역슬래시의 원문 위치를 지키며 문자열 안의 실제 이스케이프만 처리한다.
    for (std::size_t index = 0; index < text.size(); ++index) {
        const char ch = text[index];
        if (ch == '"') { quoted = !quoted; adapted.push_back(ch); continue; }
        if (!quoted || ch != '\\' || index + 1 == text.size()) { adapted.push_back(ch); continue; }
        const auto unit = EscapedUnit(text, index);
        if (unit && *unit >= 0xd800 && *unit <= 0xdfff) {
            const auto low = EscapedUnit(text, index + 6);
            if (*unit <= 0xdbff && low && *low >= 0xdc00 && *low <= 0xdfff) { adapted.append(text.substr(index, 12)); index += 11; continue; }
            adapted.push_back(static_cast<char>(0xe0U | (*unit >> 12))); adapted.push_back(static_cast<char>(0x80U | ((*unit >> 6) & 63U))); adapted.push_back(static_cast<char>(0x80U | (*unit & 63U)));
            index += 5; continue;
        }
        adapted.push_back(ch); adapted.push_back(text[++index]); // 이스케이프된 따옴표/역슬래시를 새 문자열 경계로 오인하지 않는다.
    }
    return Json::Parse(adapted);
}

// 정상 UTF-8에는 나타나지 않는 ED A0..BF 80..BF 세 바이트만 처리한다.
bool AppendScriptSurrogateEscape(std::string& out, std::string_view text, std::size_t index) {
    if (index + 3 > text.size()) return false;
    const auto lead = static_cast<unsigned char>(text[index]), middle = static_cast<unsigned char>(text[index + 1]), tail = static_cast<unsigned char>(text[index + 2]);
    if (lead != 0xed || middle < 0xa0 || middle > 0xbf || tail < 0x80 || tail > 0xbf) return false;
    const auto code = ((lead & 15U) << 12) | ((middle & 63U) << 6) | (tail & 63U);
    char escaped[7]; std::snprintf(escaped, sizeof(escaped), "\\u%04x", code); out += escaped; return true;
}
// 로그는 유효 UTF-8로 유지하면서 손상된 코드 단위도 추적할 수 있다.
std::string EscapeScriptSurrogates(std::string_view text) {
    std::string out; out.reserve(text.size());
    // 대리 문자 외의 바이트는 기존 로그의 공백/개행/한국어 의미를 보존한다.
    for (std::size_t index = 0; index < text.size(); ++index) {
        if (AppendScriptSurrogateEscape(out, text, index)) index += 2;
        else out.push_back(text[index]);
    }
    return out;
}
} // namespace netstorm::platform
