// JavaScript의 짝 없는 UTF-16 코드 단위를 JSON 값과 유효 UTF-8 로그에 보존한다.
#pragma once
#include "platform/Json.h"
#include <cstddef>
#include <optional>
#include <string>
#include <string_view>

namespace netstorm::platform { // 기본 MCP JSON 파서의 엄격한 대리쌍 정책은 바꾸지 않는다.
// JS JSON.stringify 출력 전용이다. 짝 없는 대리 문자는 내부 WTF-8로 보존하고 Dump는 다시 \uXXXX로 쓴다.
std::optional<Json> ParseScriptJson(std::string_view text);
// 내부 WTF-8 대리 문자만 표시 가능한 \uXXXX로 바꾸고 나머지 UTF-8/개행은 그대로 둔다.
std::string EscapeScriptSurrogates(std::string_view text);
// index의3바이트가 대리 문자이면 \uXXXX를 덧붙이고 true다. 호출자는 그3바이트를 건너뛴다.
bool AppendScriptSurrogateEscape(std::string& out, std::string_view text, std::size_t index);
} // namespace netstorm::platform
