// WB mod-api/mod-input의 호스트 검증 의미를 같은 네이티브 InputQueue에 적용한다.
#include "client/ModInputBoundary.h"
#include "platform/ModContract.h"
#include <algorithm>
#include <array>
#include <cmath>
#include <initializer_list>
#include <string_view>

namespace netstorm::client::modding { // 공개 값/입력 외 원본 명령 번호나 객체 참조는 노출하지 않는다.
namespace { // 효과 없는 검증과 원래 가상 키 변환이다.
using platform::Json; // JSON 사본 경계의 값 형식이다.
namespace limits = platform::modding; // WB와 공유하는 이름/한도 선언이다.
// 조건이 틀리면 큐를 변경하기 전에 공통 인수 오류를 낸다.
void Require(bool value, const char* message) { if (!value) throw ModBoundaryError(message); }
// 허용/필수 필드를 정확히 비교한다. Json은 getter/symbol/비열거 속성을 만들 수 없다.
void Fields(const Json& value, std::initializer_list<std::string_view> names) {
    Require(value.IsObject() && value.Members().size() == names.size(), "모드 객체 필드 개수 오류");
    // 빠진 값과 알 수 없는 값을 모두 거절한다.
    for (const auto name : names) Require(value.Has(name), "모드 객체 필드 누락");
}
// JS Number.isInteger와 같은 유한 정수 범위 검사다. -0은0으로 허용한다.
bool Integer(const Json& value, double minimum, double maximum) {
    const auto number = value.AsDouble();
    return value.IsNumber() && std::isfinite(number) && std::trunc(number) == number && number >= minimum && number <= maximum;
}
// UTF-8/WTF-8 내부 문자열의 JS UTF-16 code unit 수를 계산한다. 메시지 직렬화 바이트 수와 구별한다.
std::size_t Utf16Length(std::string_view value) {
    std::size_t count = 0, index = 0;
    // 보조 평면은2칸, 그 밖의 코드 포인트는1칸이다.
    while (index < value.size()) {
        const auto lead = static_cast<unsigned char>(value[index++]);
        if (lead < 0x80) { ++count; continue; }
        unsigned following = 0;
        std::uint32_t code = 0, minimum = 0;
        if (lead >= 0xc2 && lead <= 0xdf) { following = 1; code = lead & 31; minimum = 0x80; }
        else if (lead >= 0xe0 && lead <= 0xef) { following = 2; code = lead & 15; minimum = 0x800; }
        else if (lead >= 0xf0 && lead <= 0xf4) { following = 3; code = lead & 7; minimum = 0x10000; }
        else throw ModBoundaryError("모드 문자열 UTF-8 오류");
        Require(value.size() - index >= following, "잘린 모드 문자열 UTF-8");
        // 정해진 연속 바이트만 읽고 overlong/범위 밖 값은 거절한다.
        for (unsigned byte = 0; byte < following; ++byte) {
            const auto next = static_cast<unsigned char>(value[index++]);
            Require((next & 0xc0) == 0x80, "모드 문자열 연속 바이트 오류");
            code = code << 6 | (next & 63);
        }
        Require(code >= minimum && code <= 0x10ffff, "모드 문자열 코드 포인트 오류");
        count += code >= 0x10000 ? 2 : 1;
    }
    return count;
}
// 공개 session-N 형식의 증가 문자열만 허용한다. 원문 SID를 문자열로 노출하지 않는다.
bool SessionId(const Json& value) {
    if (!value.IsString()) return false;
    const auto text = value.AsString();
    return text.size() <= 32 && text.size() > 8 && text.starts_with("session-") && text[8] >= '1' && text[8] <= '9'
        && text.find_first_not_of("0123456789", 8) == std::string::npos;
}
// 메시지64KiB는 직렬화한 UTF-8 바이트로 계산한다.
void MessageSize(const Json& value) { Require(value.Dump().size() <= limits::kMaxMessageBytes, "모드 메시지 바이트 한도 초과"); }
// 검증을 통과한 공개 키를 원래 문자/가상 키 코드로 바꾼다.
std::uint32_t KeyCode(const std::string& key) {
    if (key == "ArrowLeft") return 0x250000;
    if (key == "ArrowRight") return 0x270000;
    if (key == "ArrowUp") return 0x260000;
    if (key == "ArrowDown") return 0x280000;
    return static_cast<unsigned char>(key.front());
}
}

// 경계 인수 오류만 다루며 실제 게임 내부 오류를 빈 성공으로 바꾸지 않는다.
ModBoundaryError::ModBoundaryError(std::string message) : std::runtime_error(std::move(message)) {}
// 공통 ModError의 인수 코드다.
const char* ModBoundaryError::Code() const { return "invalidArgument"; }

// 현재 WB 공개 사본의 값/목록 순서/동맹과 화면 영역을 검증한다.
platform::Json ValidateModSnapshot(const platform::Json& snapshot) {
    Fields(snapshot, {"state", "players", "selection"});
    const auto& state = snapshot["state"];
    Fields(state, {"sessionId", "mission", "gameSeconds", "localOwner", "paused", "logicalSize", "mapRect"});
    Require(state["sessionId"].IsNull() || SessionId(state["sessionId"]), "모드 미션 식별자 오류");
    Require(state["mission"].IsNull() || (state["mission"].IsString() && Utf16Length(state["mission"].AsString()) <= 128), "모드 미션 이름 오류");
    Require(state["gameSeconds"].IsNumber() && std::isfinite(state["gameSeconds"].AsDouble()) && state["gameSeconds"].AsDouble() >= 0 && state["paused"].IsBool(), "모드 게임 시각/정지 오류");
    Require(state["localOwner"].IsNull() || Integer(state["localOwner"], 1, 8), "모드 로컬 소유자 오류");
    if (state["sessionId"].IsNull()) Require(state["mission"].IsNull() && state["gameSeconds"].AsDouble() == 0 && state["localOwner"].IsNull(), "미션 없는 상태 필드 오류");
    else Require(state["mission"].IsString() && !state["mission"].AsString().empty(), "모드 미션 이름 누락");
    const auto& size = state["logicalSize"]; const auto& rect = state["mapRect"];
    Fields(size, {"width", "height"}); Fields(rect, {"left", "top", "right", "bottom"});
    Require(Integer(size["width"], 1, 16384) && Integer(size["height"], 1, 16384), "모드 논리 화면 크기 오류");
    Require(Integer(rect["left"], 0, size["width"].AsDouble() - 1) && Integer(rect["top"], 0, size["height"].AsDouble() - 1)
        && Integer(rect["right"], rect["left"].AsDouble() + 1, size["width"].AsDouble()) && Integer(rect["bottom"], rect["top"].AsDouble() + 1, size["height"].AsDouble()), "모드 지도 영역 오류");
    Require(snapshot["players"].IsArray() && snapshot["players"].Items().size() <= 8, "모드 플레이어 목록 오류");
    std::int64_t previousOwner = 0;
    // 실제 참가자 오름차순과 자신을 제외한 방향별 동맹 목록을 확인한다.
    for (const auto& player : snapshot["players"].Items()) {
        Fields(player, {"owner", "stormPower", "allies"});
        Require(Integer(player["owner"], static_cast<double>(previousOwner + 1), 8) && Integer(player["stormPower"], 0, 0xffffffffU), "모드 플레이어 번호/자원 오류");
        previousOwner = player["owner"].AsInt();
        Require(player["allies"].IsArray() && player["allies"].Items().size() <= 7, "모드 동맹 목록 오류");
        std::int64_t previousAlly = 0;
        // 중복/자기 동맹/번호 역전을 거절한다.
        for (const auto& ally : player["allies"].Items()) {
            Require(Integer(ally, static_cast<double>(previousAlly + 1), 8) && ally.AsInt() != previousOwner, "모드 동맹 번호 오류");
            previousAlly = ally.AsInt();
        }
    }
    const auto& selection = snapshot["selection"];
    if (!selection.IsNull()) {
        Fields(selection, {"typeId", "owner", "health"});
        Require(Integer(selection["typeId"], 0, 255) && Integer(selection["owner"], 0, 8) && Integer(selection["health"], 0, 0xffffffffU), "모드 대표 선택 오류");
    }
    if (state["sessionId"].IsNull()) Require(snapshot["players"].Items().empty() && selection.IsNull(), "미션 없는 목록 오류");
    MessageSize(snapshot);
    return snapshot;
}

// 등록 시 공개되는 미션 없는 기본 사본을 만든다.
platform::Json EmptyModSnapshot(int width, int height) {
    return ValidateModSnapshot(Json::MakeObject().Set("state", Json::MakeObject().Set("sessionId", nullptr).Set("mission", nullptr).Set("gameSeconds", 0).Set("localOwner", nullptr).Set("paused", false)
        .Set("logicalSize", Json::MakeObject().Set("width", width).Set("height", height)).Set("mapRect", Json::MakeObject().Set("left", 0).Set("top", 0).Set("right", width).Set("bottom", height)))
        .Set("players", Json::MakeArray()).Set("selection", nullptr));
}

// 입력/로그 전체를 먼저 검증해 위조된 부분 출력의 선행 효과를 막는다.
platform::Json ValidateModOutput(const platform::Json& output, std::uint64_t eventSequence, const std::string& sessionId) {
    Fields(output, {"eventSequence", "commands", "logs"});
    Require(eventSequence <= 9007199254740991ULL && Integer(output["eventSequence"], 0, 9007199254740991.0) && output["eventSequence"].AsInt() == static_cast<std::int64_t>(eventSequence), "모드 출력 사건 번호 불일치");
    Require(output["commands"].IsArray() && output["commands"].Items().size() <= limits::kMaxCommandsPerEvent && output["logs"].IsArray() && output["logs"].Items().size() <= limits::kMaxLogsPerEvent, "모드 출력 개수 한도");
    if (!eventSequence) Require(output["commands"].Items().empty(), "모드 등록 중 명령 금지");
    // 결과 번호/세션/정규화된 인수를 모두 검사한 뒤에만 큐를 사용한다.
    for (std::size_t index = 0; index < output["commands"].Items().size(); ++index) {
        const auto& command = output["commands"].Items()[index]; Fields(command, {"commandId", "sessionId", "name", "args"});
        Require(Integer(command["commandId"], static_cast<double>(index + 1), static_cast<double>(index + 1)) && command["sessionId"].IsString() && command["sessionId"].AsString() == sessionId, "모드 명령 번호/미션 불일치");
        const auto name = command["name"].AsString(); Require(name == "click" || name == "pressKey", "공개하지 않은 원본 명령");
        const auto& args = command["args"];
        if (name == "click") Fields(args, {"x", "y", "button", "modifiers"}); else Fields(args, {"key", "modifiers"});
        Fields(args["modifiers"], {"shift", "control"});
        Require(args["modifiers"]["shift"].IsBool() && args["modifiers"]["control"].IsBool(), "모드 보조 키 형식 오류");
        if (name == "click") Require(Integer(args["x"], 0, 16383) && Integer(args["y"], 0, 16383) && (args["button"].AsString() == "left" || args["button"].AsString() == "right"), "모드 클릭 인수 오류");
        else Require(args["key"].IsString() && std::find(limits::kKeyNames.begin(), limits::kKeyNames.end(), args["key"].AsString()) != limits::kKeyNames.end(), "모드 키 요청 오류");
    }
    // 로그의 횟수/길이/레벨도 호스트에서 다시 확인한다.
    for (const auto& log : output["logs"].Items()) {
        Fields(log, {"level", "text"}); const auto level = log["level"].AsString();
        Require((level == "info" || level == "warn" || level == "error") && log["text"].IsString() && Utf16Length(log["text"].AsString()) <= limits::kMaxLogCharacters, "모드 로그 형식/길이 오류");
    }
    MessageSize(output);
    return output;
}

// 기존 사람 입력 뒤에 FIFO로 추가하고 두 사건을 넣을 수 없으면 아무것도 넣지 않는다.
ModInputResult QueueModOutput(const platform::Json& input, std::uint64_t eventSequence, const std::string& sessionId,
    const platform::Json& currentSnapshot, InputQueue& queue, bool blocked, ModPointer pointer) {
    const auto output = ValidateModOutput(input, eventSequence, sessionId), snapshot = ValidateModSnapshot(currentSnapshot);
    ModInputResult result;
    // 실제 수용/거절은 각 요청 순서대로 확정하며 앞선 정상 수용을 뒤 포화 때문에 되돌리지 않는다.
    for (const auto& command : output["commands"].Items()) {
        std::string error;
        if (snapshot["state"]["sessionId"].IsNull()) error = "noSession";
        else if (snapshot["state"]["sessionId"].AsString() != command["sessionId"].AsString()) error = "staleSession";
        else if (blocked || snapshot["state"]["paused"].AsBool()) error = "inputBlocked";
        const auto& args = command["args"]; const bool click = command["name"].AsString() == "click";
        if (error.empty() && click && (args["x"].AsInt() >= snapshot["state"]["logicalSize"]["width"].AsInt() || args["y"].AsInt() >= snapshot["state"]["logicalSize"]["height"].AsInt())) error = "invalidArgument";
        if (error.empty()) {
            const auto modifiers = (args["modifiers"]["shift"].AsBool() ? InputCode::kShift : 0U) | (args["modifiers"]["control"].AsBool() ? InputCode::kControl : 0U);
            const auto native = click ? (args["button"].AsString() == "left" ? InputCode::kLeftButton : InputCode::kRightButton) : KeyCode(args["key"].AsString());
            const auto target = click ? ModPointer{static_cast<std::int32_t>(args["x"].AsInt()), static_cast<std::int32_t>(args["y"].AsInt())} : pointer;
            const std::array<InputEvent, 2> events{{{native | modifiers, target.x, target.y}, {native | modifiers | InputCode::kRelease, target.x, target.y}}};
            if (!queue.TryPushBatch(events)) error = "queueFull";
            else if (click) { pointer = target; result.pointer = target; }
        }
        result.results.Push(Json::MakeObject().Set("eventSequence", eventSequence).Set("commandId", command["commandId"]).Set("status", error.empty() ? "queued" : "rejected").Set("code", error.empty() ? Json{} : Json(error)));
    }
    return result;
}
} // namespace netstorm::client::modding
